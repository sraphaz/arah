using System.Collections.Concurrent;
using Arah.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Pedidos de lugar em memória (testes e ambiente sem Postgres).</summary>
public sealed class PlaceClaimMemory : IPlaceClaimStore
{
    private readonly ConcurrentDictionary<Guid, PlaceClaim> _claims = new();
    private readonly object _gate = new();

    public Task<PlaceClaim> AddAsync(PlaceClaim claim, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var open = _claims.Values.FirstOrDefault(c => c.MapEntityId == claim.MapEntityId &&
                c.ClaimantUserId == claim.ClaimantUserId && c.Status == PlaceClaimStatus.Pending);
            if (open is not null)
            {
                return Task.FromResult(open);
            }

            _claims[claim.Id] = claim;
            return Task.FromResult(claim);
        }
    }

    public Task<PlaceClaim?> GetAsync(Guid claimId, CancellationToken cancellationToken) =>
        Task.FromResult(_claims.TryGetValue(claimId, out var claim) ? claim : null);

    public Task<IReadOnlyList<PlaceClaim>> ListByTerritoryAsync(Guid territoryId, PlaceClaimStatus? status, CancellationToken cancellationToken)
    {
        IReadOnlyList<PlaceClaim> list = _claims.Values
            .Where(c => c.TerritoryId == territoryId && (status is null || c.Status == status))
            .OrderBy(c => c.CreatedAtUtc)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<PlaceClaim>> ListByPlaceAsync(Guid mapEntityId, CancellationToken cancellationToken)
    {
        IReadOnlyList<PlaceClaim> list = _claims.Values.Where(c => c.MapEntityId == mapEntityId).OrderBy(c => c.CreatedAtUtc).ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<PlaceClaim>> ListByClaimantAsync(Guid claimantUserId, Guid territoryId, CancellationToken cancellationToken)
    {
        IReadOnlyList<PlaceClaim> list = _claims.Values
            .Where(c => c.ClaimantUserId == claimantUserId && c.TerritoryId == territoryId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<bool> DecideAsync(Guid claimId, PlaceClaimStatus status, DateTime decidedAtUtc, Guid decidedByUserId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_claims.TryGetValue(claimId, out var claim) || claim.Status != PlaceClaimStatus.Pending)
            {
                return Task.FromResult(false);
            }

            _claims[claimId] = claim with { Status = status, DecidedAtUtc = decidedAtUtc, DecidedByUserId = decidedByUserId };
            return Task.FromResult(true);
        }
    }
}
