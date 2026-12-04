using Arah.Application.Interfaces;
using Arah.Domain.GroupBuys;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Implementação Postgres de IGroupBuyRepository usando SharedDbContext. Entrar, sair e
/// mudar o status são comandos condicionais executados na hora: o banco decide quando
/// duas ações acontecem juntas (ex.: alguém entra no mesmo instante em que a compra fecha).
/// </summary>
public sealed class PostgresGroupBuyRepository : IGroupBuyRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresGroupBuyRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public Task AddAsync(GroupBuy groupBuy, CancellationToken cancellationToken)
    {
        _dbContext.GroupBuys.Add(groupBuy.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<GroupBuy?> GetByIdAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.GroupBuys.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupBuyId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<GroupBuy>> ListOpenByTerritoryAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.GroupBuys
            .AsNoTracking()
            .Where(g => g.TerritoryId == territoryId && g.Status == GroupBuyStatus.Open)
            .OrderBy(g => g.DeadlineUtc)
            .ThenBy(g => g.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<GroupBuy>> ListMineAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.GroupBuys
            .AsNoTracking()
            .Where(g => g.TerritoryId == territoryId &&
                        (g.OrganizerUserId == userId ||
                         _dbContext.GroupBuyParticipants.Any(p => p.GroupBuyId == g.Id && p.UserId == userId)))
            .OrderByDescending(g => g.CreatedAtUtc)
            .ThenBy(g => g.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<bool> TryChangeStatusAsync(Guid groupBuyId, GroupBuyStatus from, GroupBuyStatus to, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var changed = await _dbContext.GroupBuys
            .Where(g => g.Id == groupBuyId && g.Status == from)
            .ExecuteUpdateAsync(
                set => set.SetProperty(g => g.Status, to).SetProperty(g => g.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return changed == 1;
    }

    public async Task<bool> TryUpsertParticipantAsync(GroupBuyParticipant participant, DateTime nowUtc, CancellationToken cancellationToken)
    {
        // Só grava se a compra estiver aberta e no prazo, no mesmo comando.
        var written = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO group_buy_participants ("GroupBuyId", "UserId", "Quantity", "JoinedAtUtc", "UpdatedAtUtc")
            SELECT {participant.GroupBuyId}, {participant.UserId}, {participant.Quantity}, {participant.JoinedAtUtc}, {participant.UpdatedAtUtc}
            WHERE EXISTS (
                SELECT 1 FROM group_buys g
                WHERE g."Id" = {participant.GroupBuyId} AND g."Status" = {(int)GroupBuyStatus.Open} AND g."DeadlineUtc" > {nowUtc})
            ON CONFLICT ("GroupBuyId", "UserId") DO UPDATE
            SET "Quantity" = EXCLUDED."Quantity", "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc"
            """,
            cancellationToken);
        return written == 1;
    }

    public async Task<bool> TryRemoveParticipantAsync(Guid groupBuyId, Guid userId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var removed = await _dbContext.GroupBuyParticipants
            .Where(p => p.GroupBuyId == groupBuyId && p.UserId == userId &&
                        _dbContext.GroupBuys.Any(g => g.Id == groupBuyId && g.Status == GroupBuyStatus.Open && g.DeadlineUtc > nowUtc))
            .ExecuteDeleteAsync(cancellationToken);
        return removed == 1;
    }

    public async Task<GroupBuyParticipant?> GetParticipantAsync(Guid groupBuyId, Guid userId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.GroupBuyParticipants
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.GroupBuyId == groupBuyId && p.UserId == userId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<GroupBuyParticipant>> ListParticipantsAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.GroupBuyParticipants
            .AsNoTracking()
            .Where(p => p.GroupBuyId == groupBuyId)
            .OrderBy(p => p.JoinedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, GroupBuyTotals>> GetTotalsAsync(IReadOnlyCollection<Guid> groupBuyIds, CancellationToken cancellationToken)
    {
        var ids = groupBuyIds.ToList();
        var rows = await _dbContext.GroupBuyParticipants
            .AsNoTracking()
            .Where(p => ids.Contains(p.GroupBuyId))
            .GroupBy(p => p.GroupBuyId)
            .Select(g => new { g.Key, Total = g.Sum(p => p.Quantity), Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.Key, r => new GroupBuyTotals(r.Total, r.Count));
    }
}
