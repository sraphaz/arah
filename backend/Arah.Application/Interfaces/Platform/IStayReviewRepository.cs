using Arah.Domain.Stays;

namespace Arah.Application.Interfaces;

/// <summary>Média das notas (1 a 5) e quantas são.</summary>
public sealed record StayRating(double Average, int Count);

/// <summary>As avaliações de quem se hospedou (FASE18).</summary>
public interface IStayReviewRepository
{
    /// <summary>Grava, se a estadia ainda não tem avaliação e a conta de quem escreve não foi excluída. False se não gravou.</summary>
    Task<bool> TryAddAsync(StayReview review, CancellationToken cancellationToken);

    /// <summary>As de uma hospedagem, mais recentes primeiro, sem as de <paramref name="excludedAuthorIds"/>.</summary>
    Task<IReadOnlyList<StayReview>> ListAsync(
        Guid listingId, IReadOnlyCollection<Guid> excludedAuthorIds, int skip, int take, CancellationToken cancellationToken);

    /// <summary>A nota de cada hospedagem, sem as de <paramref name="excludedAuthorIds"/>. Sem avaliação, não vem.</summary>
    Task<IReadOnlyDictionary<Guid, StayRating>> RatingsAsync(
        IReadOnlyCollection<Guid> listingIds, IReadOnlyCollection<Guid> excludedAuthorIds, CancellationToken cancellationToken);

    /// <summary>Quais destas estadias já têm avaliação.</summary>
    Task<IReadOnlySet<Guid>> ReviewedAsync(IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken);

    /// <summary>
    /// As que a pessoa escreveu (exportação de dados), mais antigas primeiro: uma nova entra no fim e não desloca as
    /// páginas já lidas.
    /// </summary>
    Task<IReadOnlyList<StayReview>> ListByAuthorAsync(Guid authorUserId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Apaga as que a pessoa escreveu (exclusão de conta).</summary>
    Task ClearAsync(Guid authorUserId, CancellationToken cancellationToken);
}
