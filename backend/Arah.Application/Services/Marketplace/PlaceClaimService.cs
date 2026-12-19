using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Map.Domain;
using Arah.Modules.Marketplace.Application.Interfaces;

namespace Arah.Application.Services;

public enum PlaceClaimOutcome
{
    Created,
    AlreadyPending,
    NeedsStore,
    PlaceNotFound,
    AlreadyOwned
}

public enum PlaceClaimDecisionOutcome
{
    Done,
    NotFound,
    Forbidden,
    AlreadyDecided,
    PlaceTaken
}

/// <summary>Pedido com os nomes que a curadoria e a pessoa leem.</summary>
public sealed record PlaceClaimView(
    PlaceClaim Claim,
    string PlaceName,
    string? PlaceCategory,
    string StoreName,
    string ClaimantName);

/// <summary>Loja confirmada de um lugar do mapa.</summary>
public sealed record PlaceStoreLink(Guid StoreId, string StoreName);

/// <summary>
/// "Esta loja é minha": quem já abriu loja no território pede para ligar a loja a um lugar do mapa
/// (importado das fontes abertas ou sugerido por alguém). A curadoria confirma o dono; um lugar tem no
/// máximo uma loja confirmada. Sem curadoria, ninguém vira dono de um comércio só por dizer que é.
/// </summary>
public sealed class PlaceClaimService
{
    private readonly IPlaceClaimStore _claims;
    private readonly IMapRepository _map;
    private readonly IStoreRepository _stores;
    private readonly IUserRepository _users;
    private readonly AccessEvaluator _access;
    private readonly Func<DateTime> _clock;

    public PlaceClaimService(
        IPlaceClaimStore claims,
        IMapRepository map,
        IStoreRepository stores,
        IUserRepository users,
        AccessEvaluator access,
        Func<DateTime>? clock = null)
    {
        _claims = claims;
        _map = map;
        _stores = stores;
        _users = users;
        _access = access;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public async Task<(PlaceClaimOutcome Outcome, PlaceClaim? Claim)> ClaimAsync(
        Guid userId, Guid territoryId, Guid mapEntityId, CancellationToken cancellationToken)
    {
        var place = await _map.GetByIdAsync(mapEntityId, cancellationToken);
        if (place is null || place.TerritoryId != territoryId || place.Status == MapEntityStatus.Rejected)
        {
            return (PlaceClaimOutcome.PlaceNotFound, null);
        }

        var store = await _stores.GetByOwnerAsync(territoryId, userId, cancellationToken);
        if (store is null)
        {
            return (PlaceClaimOutcome.NeedsStore, null);
        }

        var existing = await _claims.ListByPlaceAsync(mapEntityId, cancellationToken);
        if (existing.FirstOrDefault(c => c.Status == PlaceClaimStatus.Approved) is { } owner)
        {
            return owner.ClaimantUserId == userId
                ? (PlaceClaimOutcome.AlreadyPending, owner)
                : (PlaceClaimOutcome.AlreadyOwned, null);
        }

        if (existing.FirstOrDefault(c => c.Status == PlaceClaimStatus.Pending && c.ClaimantUserId == userId) is { } mine)
        {
            return (PlaceClaimOutcome.AlreadyPending, mine);
        }

        var claim = new PlaceClaim(Guid.NewGuid(), territoryId, mapEntityId, userId, store.Id, PlaceClaimStatus.Pending,
            _clock(), null, null);
        var saved = await _claims.AddAsync(claim, cancellationToken);
        return saved.Id == claim.Id ? (PlaceClaimOutcome.Created, saved) : (PlaceClaimOutcome.AlreadyPending, saved);
    }

    public Task<bool> IsCuratorAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        _access.HasCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, cancellationToken);

    /// <summary>Pedidos do território para a curadoria (nulo se quem pede não é da curadoria).</summary>
    public async Task<IReadOnlyList<PlaceClaimView>?> ListForCurationAsync(
        Guid curatorUserId, Guid territoryId, PlaceClaimStatus? status, CancellationToken cancellationToken)
    {
        if (!await IsCuratorAsync(curatorUserId, territoryId, cancellationToken))
        {
            return null;
        }

        var claims = await _claims.ListByTerritoryAsync(territoryId, status, cancellationToken);
        return await ViewsAsync(claims, cancellationToken);
    }

    public async Task<IReadOnlyList<PlaceClaimView>> ListMineAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        var claims = await _claims.ListByClaimantAsync(userId, territoryId, cancellationToken);
        return await ViewsAsync(claims, cancellationToken);
    }

    public async Task<PlaceClaimDecisionOutcome> DecideAsync(
        Guid curatorUserId, Guid territoryId, Guid claimId, bool approve, CancellationToken cancellationToken)
    {
        var claim = await _claims.GetAsync(claimId, cancellationToken);
        if (claim is null || claim.TerritoryId != territoryId)
        {
            return PlaceClaimDecisionOutcome.NotFound;
        }

        if (!await IsCuratorAsync(curatorUserId, territoryId, cancellationToken))
        {
            return PlaceClaimDecisionOutcome.Forbidden;
        }

        if (claim.Status != PlaceClaimStatus.Pending)
        {
            return PlaceClaimDecisionOutcome.AlreadyDecided;
        }

        if (approve)
        {
            var others = await _claims.ListByPlaceAsync(claim.MapEntityId, cancellationToken);
            if (others.Any(c => c.Status == PlaceClaimStatus.Approved))
            {
                return PlaceClaimDecisionOutcome.PlaceTaken;
            }
        }

        var decided = await _claims.DecideAsync(
            claimId, approve ? PlaceClaimStatus.Approved : PlaceClaimStatus.Rejected, _clock(), curatorUserId, cancellationToken);
        if (decided)
        {
            return PlaceClaimDecisionOutcome.Done;
        }

        // Outra decisão chegou antes: ou este pedido já foi decidido, ou o lugar ganhou dono.
        var now = await _claims.GetAsync(claimId, cancellationToken);
        return now is not null && now.Status == PlaceClaimStatus.Pending
            ? PlaceClaimDecisionOutcome.PlaceTaken
            : PlaceClaimDecisionOutcome.AlreadyDecided;
    }

    /// <summary>Loja confirmada do lugar, para o mapa mostrar "Loja na Arah" (nulo se não há).</summary>
    public async Task<PlaceStoreLink?> StoreForPlaceAsync(Guid territoryId, Guid mapEntityId, CancellationToken cancellationToken)
    {
        var owner = (await _claims.ListByPlaceAsync(mapEntityId, cancellationToken))
            .FirstOrDefault(c => c.Status == PlaceClaimStatus.Approved && c.TerritoryId == territoryId);
        if (owner is null)
        {
            return null;
        }

        var store = await _stores.GetByIdAsync(owner.StoreId, cancellationToken);
        return store is null || store.Status == Arah.Modules.Marketplace.Domain.StoreStatus.Archived
            ? null
            : new PlaceStoreLink(store.Id, store.DisplayName);
    }

    /// <summary>O pedido com os nomes (lugar, loja, pessoa).</summary>
    public async Task<PlaceClaimView> ViewAsync(PlaceClaim claim, CancellationToken cancellationToken) =>
        (await ViewsAsync(new[] { claim }, cancellationToken))[0];

    private async Task<IReadOnlyList<PlaceClaimView>> ViewsAsync(IReadOnlyList<PlaceClaim> claims, CancellationToken cancellationToken)
    {
        if (claims.Count == 0)
        {
            return Array.Empty<PlaceClaimView>();
        }

        var stores = (await _stores.ListByIdsAsync(claims.Select(c => c.StoreId).Distinct().ToList(), cancellationToken))
            .ToDictionary(s => s.Id, s => s.DisplayName);
        var users = (await _users.ListByIdsAsync(claims.Select(c => c.ClaimantUserId).Distinct().ToList(), cancellationToken))
            .ToDictionary(u => u.Id, u => u.DisplayName);
        var views = new List<PlaceClaimView>(claims.Count);
        foreach (var claim in claims)
        {
            var place = await _map.GetByIdAsync(claim.MapEntityId, cancellationToken);
            views.Add(new PlaceClaimView(
                claim,
                place?.Name ?? "—",
                place?.Category,
                stores.TryGetValue(claim.StoreId, out var storeName) ? storeName : "—",
                users.TryGetValue(claim.ClaimantUserId, out var userName) ? userName : "—"));
        }

        return views;
    }
}
