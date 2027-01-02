using Arah.Application.Interfaces;
using Arah.Domain.Demands;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Condições das ofertas em memória (dev e testes).</summary>
public sealed class InMemoryDemandOfferTermsStore : IDemandOfferTermsStore
{
    private readonly InMemorySharedStore _store;
    private readonly object _gate = new();
    private readonly Dictionary<Guid, DemandOfferTerms> _terms = new();

    public InMemoryDemandOfferTermsStore(InMemorySharedStore store) => _store = store;

    public Task UpsertAsync(DemandOfferTerms terms, CancellationToken cancellationToken)
    {
        lock (_gate) _terms[terms.DemandId] = terms;
        return Task.CompletedTask;
    }

    public Task<bool> TrySetWeeklySlotsAsync(
        Guid demandId, Guid ownerUserId, IReadOnlyList<WeeklySlot> slots, DateTime createdAtUtc, CancellationToken cancellationToken)
    {
        // O mesmo cadeado de quem cancela a oferta: entre conferir e gravar, ela não fecha (como o FOR SHARE no Postgres).
        lock (_store.Demands)
        lock (_gate)
        {
            var open = _store.Demands.Any(d => d.Id == demandId && d.CreatedByUserId == ownerUserId && d.Status == DemandStatus.Active);
            if (!open) return Task.FromResult(false);
            _terms[demandId] = _terms.TryGetValue(demandId, out var current)
                ? current with { WeeklySlots = slots }
                : new DemandOfferTerms(demandId, ownerUserId, OfferMode.Sell, null, createdAtUtc, slots);
        }

        return Task.FromResult(true);
    }

    public Task<IReadOnlyDictionary<Guid, DemandOfferTerms>> GetManyAsync(IReadOnlyCollection<Guid> demandIds, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            IReadOnlyDictionary<Guid, DemandOfferTerms> found = demandIds.Distinct()
                .Where(_terms.ContainsKey)
                .ToDictionary(id => id, id => _terms[id]);
            return Task.FromResult(found);
        }
    }

    public Task<IReadOnlyList<DemandOfferTerms>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            IReadOnlyList<DemandOfferTerms> mine = _terms.Values.Where(t => t.OwnerUserId == ownerUserId).OrderBy(t => t.CreatedAtUtc).ToList();
            return Task.FromResult(mine);
        }
    }

    public Task DeleteByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            foreach (var id in _terms.Where(kv => kv.Value.OwnerUserId == ownerUserId).Select(kv => kv.Key).ToList())
            {
                _terms.Remove(id);
            }
        }

        return Task.CompletedTask;
    }
}
