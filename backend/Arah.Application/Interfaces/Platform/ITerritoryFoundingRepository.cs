using Arah.Domain.Territories;

namespace Arah.Application.Interfaces;

/// <summary>Fundações de territórios: no máximo uma por território (a chave garante).</summary>
public interface ITerritoryFoundingRepository
{
    Task<TerritoryFounding?> GetAsync(Guid territoryId, CancellationToken cancellationToken);

    /// <summary>Grava a fundação se o território ainda não tiver uma. Devolve se gravou (quem chegou primeiro funda).</summary>
    Task<bool> TryAddAsync(TerritoryFounding founding, CancellationToken cancellationToken);

    /// <summary>
    /// Desfaz a fundação gravada quando o resto do passo falhou. Só apaga a fundação daquela
    /// curadoria (<paramref name="founderCapabilityId"/>): nunca a de quem fundou depois.
    /// </summary>
    Task RemoveAsync(Guid territoryId, Guid founderCapabilityId, CancellationToken cancellationToken);

    /// <summary>Marca a curadoria como confirmada (fundação encerrada).</summary>
    Task MarkEstablishedAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken);
}

/// <summary>Município do IBGE ↔ território: um território por código, mesmo com dois cadastros ao mesmo tempo.</summary>
public interface IMunicipalityTerritoryRepository
{
    Task<Guid?> GetTerritoryIdAsync(int ibgeCode, CancellationToken cancellationToken);

    /// <summary>Liga o código ao território se ninguém ligou antes. Devolve o território que ficou com o código.</summary>
    Task<Guid> ClaimAsync(int ibgeCode, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken);
}

/// <summary>
/// Bairro ↔ território: o mesmo bairro (nome normalizado dentro do município) nunca vira dois territórios,
/// mesmo com duas pessoas chegando ao mesmo tempo.
/// </summary>
public interface INeighborhoodTerritoryRepository
{
    Task<Guid?> GetNeighborhoodTerritoryIdAsync(Guid parentTerritoryId, string slug, CancellationToken cancellationToken);

    /// <summary>Liga o bairro ao território se ninguém ligou antes. Devolve o território que ficou com o bairro.</summary>
    Task<Guid> ClaimNeighborhoodAsync(Guid parentTerritoryId, string slug, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken, Guid? createdByUserId = null);

    /// <summary>Quantos bairros a pessoa fez passar a existir desde <paramref name="sinceUtc"/> (limite contra criação em massa).</summary>
    Task<int> CountCreatedByAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Reserva o bairro para a pessoa só se ela criou menos de <paramref name="maxPerUser"/> bairros desde
    /// <paramref name="sinceUtc"/>. Conferir o limite e reservar é uma operação só (pedidos simultâneos da mesma
    /// pessoa, em qualquer instância, não passam juntos do limite). Devolve o território que ficou com o bairro,
    /// ou null quando ninguém ficou com ele e a pessoa já está no limite.
    /// </summary>
    Task<Guid?> ClaimNeighborhoodWithinQuotaAsync(
        Guid parentTerritoryId, string slug, Guid territoryId, DateTime nowUtc,
        Guid createdByUserId, DateTime sinceUtc, int maxPerUser, CancellationToken cancellationToken);

    /// <summary>Desfaz a reserva do bairro, se ainda for deste território (a criação dele falhou).</summary>
    Task ReleaseNeighborhoodAsync(Guid parentTerritoryId, string slug, Guid territoryId, CancellationToken cancellationToken);
}
