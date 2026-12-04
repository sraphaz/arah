using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>Implementação Postgres de IDemandRepository usando SharedDbContext.</summary>
public sealed class PostgresDemandRepository : IDemandRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresDemandRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public Task AddAsync(Demand demand, CancellationToken cancellationToken)
    {
        _dbContext.Demands.Add(demand.ToRecord());
        return Task.CompletedTask;
    }

    public async Task UpdateAsync(Demand demand, CancellationToken cancellationToken)
    {
        var record = await _dbContext.Demands.FirstOrDefaultAsync(d => d.Id == demand.Id, cancellationToken);
        if (record is null)
        {
            return;
        }

        record.Status = demand.Status;
        record.AcceptedOfferId = demand.AcceptedOfferId;
        record.UpdatedAtUtc = demand.UpdatedAtUtc;
    }

    public async Task<bool> TryAcceptAsync(Guid demandId, Guid offerId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        // UPDATE ... WHERE Status = Active: o banco decide quem chega primeiro.
        var changed = await _dbContext.Demands
            .Where(d => d.Id == demandId && d.Status == DemandStatus.Active)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(d => d.Status, DemandStatus.Accepted)
                    .SetProperty(d => d.AcceptedOfferId, (Guid?)offerId)
                    .SetProperty(d => d.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return changed == 1;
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
        CancellationToken cancellationToken)
    {
        var statusList = statuses.ToList();
        var records = await _dbContext.Demands
            .AsNoTracking()
            .Where(d => d.TerritoryId == territoryId && statusList.Contains(d.Status))
            .OrderByDescending(d => d.CreatedAtUtc)
            .ThenBy(d => d.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<Demand>> ListByCreatorAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.Demands
            .AsNoTracking()
            .Where(d => d.TerritoryId == territoryId && d.CreatedByUserId == userId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task AddOfferAsync(DemandOffer offer, CancellationToken cancellationToken)
    {
        _dbContext.DemandOffers.Add(offer.ToRecord());
        return Task.CompletedTask;
    }

    public async Task UpdateOfferAsync(DemandOffer offer, CancellationToken cancellationToken)
    {
        var record = await _dbContext.DemandOffers.FirstOrDefaultAsync(o => o.Id == offer.Id, cancellationToken);
        if (record is null)
        {
            return;
        }

        record.Status = offer.Status;
        record.UpdatedAtUtc = offer.UpdatedAtUtc;
    }

    public async Task<DemandOffer?> GetOfferAsync(Guid offerId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.DemandOffers.AsNoTracking().FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken);
        return record?.ToDomain();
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
