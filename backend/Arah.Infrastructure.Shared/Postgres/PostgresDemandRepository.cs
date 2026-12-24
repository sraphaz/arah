using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Demands;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Implementação Postgres de IDemandRepository usando SharedDbContext. As mudanças
/// de estado são UPDATE/INSERT condicionais executados na hora: o banco decide quem
/// chega primeiro quando duas ações acontecem juntas.
/// </summary>
public sealed class PostgresDemandRepository : IDemandRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresDemandRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public Task AddAsync(Demand demand, CancellationToken cancellationToken)
    {
        _dbContext.Demands.Add(demand.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<Demand?> GetByIdAsync(Guid demandId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.Demands.AsNoTracking().FirstOrDefaultAsync(d => d.Id == demandId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<Demand>> ListByTerritoryAsync(
        Guid territoryId,
        IReadOnlyCollection<DemandStatus> statuses,
        int skip,
        int take,
        CancellationToken cancellationToken,
        DemandKind? kind = null,
        DemandDirection? direction = null,
        DemandSearch? search = null)
    {
        var statusList = statuses.ToList();
        var query = _dbContext.Demands
            .AsNoTracking()
            .Where(d => d.TerritoryId == territoryId && statusList.Contains(d.Status))
            .Where(d => (kind == null || d.Kind == kind) && (direction == null ? d.Direction != DemandDirection.Trade : d.Direction == direction));

        var records = await ApplySearch(query, search)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ThenBy(d => d.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<Demand>> ListByCreatorAsync(
        Guid territoryId,
        Guid userId,
        DemandKind? kind,
        int skip,
        int take,
        CancellationToken cancellationToken,
        DemandDirection? direction = null,
        DemandSearch? search = null)
    {
        var query = _dbContext.Demands
            .AsNoTracking()
            .Where(d => d.TerritoryId == territoryId && d.CreatedByUserId == userId);
        if (kind is not null)
        {
            query = query.Where(d => d.Kind == kind);
        }

        query = direction is null
            ? query.Where(d => d.Direction != DemandDirection.Trade)
            : query.Where(d => d.Direction == direction);

        var records = await ApplySearch(query, search)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ThenBy(d => d.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    /// <summary>A regra de <see cref="DemandSearch.Matches"/> em SQL.</summary>
    private static IQueryable<DemandRecord> ApplySearch(IQueryable<DemandRecord> query, DemandSearch? search)
    {
        if (search is null) return query;

        if (search.Category is { } category)
        {
            var lowered = category.ToLowerInvariant();
            query = query.Where(d => d.Category != null && d.Category.ToLower() == lowered);
        }

        if (search.NeededFromUtc is { } from) query = query.Where(d => d.NeededByUtc >= from);
        if (search.NeededUntilUtc is { } until) query = query.Where(d => d.NeededByUtc <= until);
        if (search.MinBudgetCents is { } min) query = query.Where(d => d.BudgetCents >= min);
        if (search.MaxBudgetCents is { } max) query = query.Where(d => d.BudgetCents <= max);
        return query;
    }

    public async Task<bool> TryChangeStatusAsync(
        Guid demandId,
        IReadOnlyCollection<DemandStatus> from,
        DemandStatus to,
        Guid? acceptedOfferId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var fromList = from.ToList();
        var query = _dbContext.Demands.Where(d => d.Id == demandId && fromList.Contains(d.Status));
        var changed = to == DemandStatus.Accepted
            ? await query.ExecuteUpdateAsync(
                set => set
                    .SetProperty(d => d.Status, to)
                    .SetProperty(d => d.AcceptedOfferId, acceptedOfferId)
                    .SetProperty(d => d.UpdatedAtUtc, nowUtc),
                cancellationToken)
            : await query.ExecuteUpdateAsync(
                set => set
                    .SetProperty(d => d.Status, to)
                    .SetProperty(d => d.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return changed == 1;
    }

    public async Task<bool> TryAddOfferAsync(DemandOffer offer, CancellationToken cancellationToken)
    {
        // O índice único parcial (DemandId, OfferedByUserId) WHERE Status IN (Pending, Accepted)
        // barra a segunda oferta em aberto da mesma pessoa, mesmo em pedidos simultâneos.
        var inserted = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO demand_offers ("Id", "DemandId", "OfferedByUserId", "Message", "PriceCents", "Availability", "Status", "CreatedAtUtc", "UpdatedAtUtc")
            VALUES ({offer.Id}, {offer.DemandId}, {offer.OfferedByUserId}, {offer.Message}, {offer.PriceCents}, {offer.Availability}, {(int)offer.Status}, {offer.CreatedAtUtc}, {offer.UpdatedAtUtc})
            ON CONFLICT ("DemandId", "OfferedByUserId") WHERE "Status" IN (1, 2) DO NOTHING
            """,
            cancellationToken);
        return inserted == 1;
    }

    public async Task<bool> TryChangeOfferStatusAsync(
        Guid offerId,
        DemandOfferStatus from,
        DemandOfferStatus to,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var changed = await _dbContext.DemandOffers
            .Where(o => o.Id == offerId && o.Status == from)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(o => o.Status, to)
                    .SetProperty(o => o.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return changed == 1;
    }

    public async Task<bool> TryProposeCounterAsync(
        Guid offerId,
        DemandCounterProposal counter,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var changed = await _dbContext.DemandOffers
            .Where(o => o.Id == offerId && o.Status == DemandOfferStatus.Pending && o.CounterProposedAtUtc == null)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(o => o.CounterPriceCents, counter.PriceCents)
                    .SetProperty(o => o.CounterAvailability, counter.Availability)
                    .SetProperty(o => o.CounterProposedAtUtc, (DateTime?)counter.ProposedAtUtc)
                    .SetProperty(o => o.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return changed == 1;
    }

    public async Task<bool> TryAcceptCounterAsync(Guid offerId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        // Num UPDATE, o lado direito lê os valores de antes: os termos passam para a oferta e a contraproposta sai.
        var changed = await WithOpenCounter(offerId)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(o => o.Status, DemandOfferStatus.Accepted)
                    .SetProperty(o => o.PriceCents, o => o.CounterPriceCents ?? o.PriceCents)
                    .SetProperty(o => o.Availability, o => o.CounterAvailability ?? o.Availability)
                    .SetProperty(o => o.CounterPriceCents, (long?)null)
                    .SetProperty(o => o.CounterAvailability, (string?)null)
                    .SetProperty(o => o.CounterProposedAtUtc, (DateTime?)null)
                    .SetProperty(o => o.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return changed == 1;
    }

    public async Task<bool> TryDeclineCounterAsync(Guid offerId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var changed = await WithOpenCounter(offerId)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(o => o.CounterPriceCents, (long?)null)
                    .SetProperty(o => o.CounterAvailability, (string?)null)
                    .SetProperty(o => o.CounterProposedAtUtc, (DateTime?)null)
                    .SetProperty(o => o.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return changed == 1;
    }

    private IQueryable<DemandOfferRecord> WithOpenCounter(Guid offerId) =>
        _dbContext.DemandOffers.Where(o =>
            o.Id == offerId && o.Status == DemandOfferStatus.Pending && o.CounterProposedAtUtc != null);

    public async Task<DemandOffer?> GetOfferAsync(Guid offerId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.DemandOffers.AsNoTracking().FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<DemandOffer>> ListOffersByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.DemandOffers
            .AsNoTracking()
            .Where(o => o.OfferedByUserId == userId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ThenBy(o => o.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<DemandOffer>> ListOffersAsync(Guid demandId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.DemandOffers
            .AsNoTracking()
            .Where(o => o.DemandId == demandId)
            .OrderBy(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountOpenOffersAsync(
        IReadOnlyCollection<Guid> demandIds,
        CancellationToken cancellationToken)
    {
        var ids = demandIds.ToList();
        var counts = await _dbContext.DemandOffers
            .AsNoTracking()
            .Where(o => ids.Contains(o.DemandId) &&
                        (o.Status == DemandOfferStatus.Pending || o.Status == DemandOfferStatus.Accepted))
            .GroupBy(o => o.DemandId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return counts.ToDictionary(c => c.Key, c => c.Count);
    }
}
