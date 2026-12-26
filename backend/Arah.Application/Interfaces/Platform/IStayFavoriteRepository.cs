using Arah.Domain.Stays;

namespace Arah.Application.Interfaces;

/// <summary>Uma hospedagem que a pessoa marcou para ver depois.</summary>
public sealed record StayFavorite(Guid ListingId, DateTime CreatedAtUtc);

/// <summary>As hospedagens favoritas de cada pessoa (FASE18). São só dela: quem hospeda não vê nem conta.</summary>
public interface IStayFavoriteRepository
{
    /// <summary>Marca. Marcar de novo não duplica nem muda a ordem.</summary>
    Task AddAsync(Guid userId, StayFavorite favorite, CancellationToken cancellationToken);

    Task RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken);

    /// <summary>Quais de <paramref name="listingIds"/> a pessoa marcou.</summary>
    Task<IReadOnlySet<Guid>> MarkedAsync(Guid userId, IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken);

    /// <summary>
    /// As favoritas que estão no ar no território, a marcada por último primeiro, sem as de
    /// <paramref name="excludedHostIds"/>.
    /// </summary>
    Task<IReadOnlyList<StayListing>> ListActiveAsync(
        Guid userId, Guid territoryId, IReadOnlyCollection<Guid> excludedHostIds, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Todas as que a pessoa marcou, no ar ou não (exportação de dados).</summary>
    Task<IReadOnlyList<StayFavorite>> ListAllAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Desmarca todas (exclusão de conta).</summary>
    Task ClearAsync(Guid userId, CancellationToken cancellationToken);
}
