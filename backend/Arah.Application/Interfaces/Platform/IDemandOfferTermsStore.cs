using Arah.Domain.Demands;

namespace Arah.Application.Interfaces;

/// <summary>
/// Como algo oferecido ao território fica disponível (Onda 3 — inventário voluntário). Só vender tem preço; bem comum
/// não é de ninguém e não se vende.
/// </summary>
public enum OfferMode
{
    Sell = 1,
    Share = 2,
    Lend = 3,
    Donate = 4,
    Commons = 5
}

/// <summary>
/// Condições de uma oferta ("ofereço"): modo, condições de uso e, em serviços, os dias e horários. A oferta em si
/// continua sendo o pedido (FASE19).
/// </summary>
public sealed record DemandOfferTerms(
    Guid DemandId, Guid OwnerUserId, OfferMode Mode, string? Conditions, DateTime CreatedAtUtc, IReadOnlyList<WeeklySlot> WeeklySlots);

/// <summary>Condições das ofertas, guardadas ao lado do pedido (tabela própria, sem mudar o modelo do pedido).</summary>
public interface IDemandOfferTermsStore
{
    Task UpsertAsync(DemandOfferTerms terms, CancellationToken cancellationToken);

    /// <summary>
    /// Troca só os horários; modo e condições ficam como estão. Oferta ainda sem condições guardadas entra como venda
    /// (sem modo = vender). Falso quando a oferta não está mais aberta: nada é gravado, nem se ela fechar (ou a conta
    /// for excluída) durante a troca.
    /// </summary>
    Task<bool> TrySetWeeklySlotsAsync(
        Guid demandId, Guid ownerUserId, IReadOnlyList<WeeklySlot> slots, DateTime createdAtUtc, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, DemandOfferTerms>> GetManyAsync(IReadOnlyCollection<Guid> demandIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<DemandOfferTerms>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken);

    /// <summary>Exclusão de conta (LGPD): as condições escritas pela pessoa saem.</summary>
    Task DeleteByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken);
}
