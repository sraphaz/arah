using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Stays;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>
/// Favoritas da hospedagem (FASE18): a pessoa marca para ver depois. Pausada, ou de quem ela bloqueou, a hospedagem
/// some da lista e volta quando reaparece.
/// </summary>
public sealed class StayFavoriteService
{
    private readonly IStayFavoriteRepository _favorites;
    private readonly StayService _stays;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IUserBlockRepository _blocks;
    private readonly IUserRepository _users;

    public StayFavoriteService(
        IStayFavoriteRepository favorites,
        StayService stays,
        ITerritoryMembershipRepository memberships,
        IUserBlockRepository blocks,
        IUserRepository users)
    {
        _favorites = favorites;
        _stays = stays;
        _memberships = memberships;
        _blocks = blocks;
        _users = users;
    }

    /// <summary>Marca uma hospedagem que a pessoa consegue ver. Quem hospeda não marca a própria.</summary>
    public async Task<CommunityResult<bool>> AddAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        var seen = await _stays.GetListingAsync(userId, listingId, cancellationToken);
        if (!seen.IsSuccess)
        {
            return CommunityResult<bool>.Fail(seen.Error!.Value, seen.Message ?? "Stay not found.");
        }

        if (seen.Value!.IsHost)
        {
            return CommunityResult<bool>.Fail(CommunityError.Invalid, "You cannot favorite your own stay.");
        }

        await _favorites.AddAsync(userId, new StayFavorite(listingId, DateTime.UtcNow), cancellationToken);
        return CommunityResult<bool>.Ok(true);
    }

    /// <summary>Desmarca, mesmo que a hospedagem não apareça mais para a pessoa.</summary>
    public Task RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken) =>
        _favorites.RemoveAsync(userId, listingId, cancellationToken);

    /// <summary>Quais de <paramref name="listingIds"/> a pessoa marcou.</summary>
    public Task<IReadOnlySet<Guid>> MarkedAsync(Guid userId, IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken) =>
        _favorites.MarkedAsync(userId, listingIds, cancellationToken);

    /// <summary>As favoritas no ar no território (só membros), a marcada por último primeiro.</summary>
    public async Task<StayListingPage> ListAsync(
        Guid userId, Guid territoryId, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var (skip, size) = StayService.Page(pageNumber, pageSize);
        if (skip is null || await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is null)
        {
            return new StayListingPage(Array.Empty<StayListingView>(), false);
        }

        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        var rows = await _favorites.ListActiveAsync(userId, territoryId, blocked.ToList(), skip.Value, size + 1, cancellationToken);
        var page = rows.Take(size).ToList();
        var hosts = (await _users.ListByIdsAsync(page.Select(l => l.HostUserId).Distinct().ToList(), cancellationToken))
            .ToDictionary(u => u.Id, u => u.DisplayName);
        var views = page
            .Select(l => new StayListingView(
                l, hosts.GetValueOrDefault(l.HostUserId) ?? string.Empty, IsHost: false, Array.Empty<StayBookedRange>()))
            .ToList();
        return new StayListingPage(views, rows.Count > size);
    }
}
