namespace Arah.Application.Interfaces;

/// <summary>
/// Camada da plataforma (FASE66): percentual global sobre a venda, com vigência. A mais recente já em vigor vale;
/// as futuras ficam agendadas (aviso mínimo). Sem nenhuma em vigor, vale a regra antiga (divisão da taxa).
/// </summary>
public sealed record PlatformLayerRate(
    Guid Id,
    decimal Percent,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset CreatedAtUtc,
    Guid? CreatedByUserId);

public interface IPlatformLayerRateStore
{
    Task<IReadOnlyList<PlatformLayerRate>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(PlatformLayerRate rate, CancellationToken cancellationToken);
}
