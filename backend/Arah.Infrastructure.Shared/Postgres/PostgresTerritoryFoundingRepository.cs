using Arah.Application.Interfaces;
using Arah.Domain.Territories;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Fundações e município ↔ território no Postgres. As chaves primárias (território; código do IBGE)
/// com ON CONFLICT DO NOTHING decidem quem chegou primeiro, sem trava extra.
/// </summary>
public sealed class PostgresTerritoryFoundingRepository : ITerritoryFoundingRepository, IMunicipalityTerritoryRepository, INeighborhoodTerritoryRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresTerritoryFoundingRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public async Task<TerritoryFounding?> GetAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var r = await _dbContext.TerritoryFoundings.AsNoTracking().FirstOrDefaultAsync(f => f.TerritoryId == territoryId, cancellationToken);
        return r is null
            ? null
            : new TerritoryFounding(r.TerritoryId, r.FounderUserId, r.FounderCapabilityId, r.ResidentGoal,
                DateTime.SpecifyKind(r.StartedAtUtc, DateTimeKind.Utc),
                DateTime.SpecifyKind(r.EndsAtUtc, DateTimeKind.Utc),
                r.EstablishedAtUtc is { } e ? DateTime.SpecifyKind(e, DateTimeKind.Utc) : null);
    }

    public async Task<bool> TryAddAsync(TerritoryFounding f, CancellationToken cancellationToken)
    {
        var inserted = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO territory_foundings ("TerritoryId", "FounderUserId", "FounderCapabilityId", "ResidentGoal",
                "StartedAtUtc", "EndsAtUtc", "EstablishedAtUtc")
            VALUES ({f.TerritoryId}, {f.FounderUserId}, {f.FounderCapabilityId}, {f.ResidentGoal},
                {f.StartedAtUtc}, {f.EndsAtUtc}, {f.EstablishedAtUtc})
            ON CONFLICT ("TerritoryId") DO NOTHING
            """,
            cancellationToken);
        return inserted == 1;
    }

    public async Task RemoveAsync(Guid territoryId, Guid founderCapabilityId, CancellationToken cancellationToken) =>
        await _dbContext.TerritoryFoundings
            .Where(f => f.TerritoryId == territoryId && f.FounderCapabilityId == founderCapabilityId)
            .ExecuteDeleteAsync(cancellationToken);

    public async Task MarkEstablishedAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken) =>
        await _dbContext.TerritoryFoundings
            .Where(f => f.TerritoryId == territoryId && f.EstablishedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.EstablishedAtUtc, nowUtc), cancellationToken);

    public async Task<Guid?> GetTerritoryIdAsync(int ibgeCode, CancellationToken cancellationToken) =>
        await _dbContext.MunicipalityTerritories.AsNoTracking()
            .Where(m => m.IbgeCode == ibgeCode)
            .Select(m => (Guid?)m.TerritoryId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Guid> ClaimAsync(int ibgeCode, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO municipality_territories ("IbgeCode", "TerritoryId", "CreatedAtUtc")
            VALUES ({ibgeCode}, {territoryId}, {nowUtc})
            ON CONFLICT ("IbgeCode") DO NOTHING
            """,
            cancellationToken);
        return (await GetTerritoryIdAsync(ibgeCode, cancellationToken))!.Value;
    }

    // neighborhood_territories não está no modelo do SharedDbContext: só SQL (a tabela vem da migração do ArahDbContext).
    public async Task<Guid?> GetNeighborhoodTerritoryIdAsync(Guid parentTerritoryId, string slug, CancellationToken cancellationToken)
    {
        var ids = await _dbContext.Database
            .SqlQuery<Guid>($"""SELECT "TerritoryId" AS "Value" FROM neighborhood_territories WHERE "ParentTerritoryId" = {parentTerritoryId} AND "Slug" = {slug}""")
            .ToListAsync(cancellationToken);
        return ids.Count == 0 ? null : ids[0];
    }

    public async Task<Guid> ClaimNeighborhoodAsync(Guid parentTerritoryId, string slug, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken, Guid? createdByUserId = null)
    {
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO neighborhood_territories ("ParentTerritoryId", "Slug", "TerritoryId", "CreatedAtUtc", "CreatedByUserId")
            VALUES ({parentTerritoryId}, {slug}, {territoryId}, {nowUtc}, {createdByUserId})
            ON CONFLICT ("ParentTerritoryId", "Slug") DO NOTHING
            """,
            cancellationToken);
        return (await GetNeighborhoodTerritoryIdAsync(parentTerritoryId, slug, cancellationToken))!.Value;
    }

    public async Task<Guid?> ClaimNeighborhoodWithinQuotaAsync(
        Guid parentTerritoryId, string slug, Guid territoryId, DateTime nowUtc,
        Guid createdByUserId, DateTime sinceUtc, int maxPerUser, CancellationToken cancellationToken)
    {
        // Trava por pessoa (advisory lock da transação): a contagem e a reserva da mesma pessoa não se cruzam,
        // nem entre instâncias. A inserção é outro comando, então enxerga o que a trava anterior deixou gravado.
        async Task<Guid?> Work()
        {
            var lockKey = createdByUserId.ToString("N");
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", cancellationToken);
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO neighborhood_territories ("ParentTerritoryId", "Slug", "TerritoryId", "CreatedAtUtc", "CreatedByUserId")
                SELECT {parentTerritoryId}, {slug}, {territoryId}, {nowUtc}, {createdByUserId}
                WHERE (SELECT COUNT(*) FROM neighborhood_territories
                       WHERE "CreatedByUserId" = {createdByUserId} AND "CreatedAtUtc" >= {sinceUtc}) < {maxPerUser}
                ON CONFLICT ("ParentTerritoryId", "Slug") DO NOTHING
                """,
                cancellationToken);
            return await GetNeighborhoodTerritoryIdAsync(parentTerritoryId, slug, cancellationToken);
        }

        if (_dbContext.Database.CurrentTransaction is not null)
        {
            return await Work();
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            var owner = await Work();
            await transaction.CommitAsync(cancellationToken);
            return owner;
        });
    }

    public async Task<int> CountCreatedByAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        var counts = await _dbContext.Database
            .SqlQuery<int>($"""SELECT COUNT(*)::int AS "Value" FROM neighborhood_territories WHERE "CreatedByUserId" = {userId} AND "CreatedAtUtc" >= {sinceUtc}""")
            .ToListAsync(cancellationToken);
        return counts.Count == 0 ? 0 : counts[0];
    }

    public async Task ReleaseNeighborhoodAsync(Guid parentTerritoryId, string slug, Guid territoryId, CancellationToken cancellationToken) =>
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""DELETE FROM neighborhood_territories WHERE "ParentTerritoryId" = {parentTerritoryId} AND "Slug" = {slug} AND "TerritoryId" = {territoryId}""",
            cancellationToken);
}
