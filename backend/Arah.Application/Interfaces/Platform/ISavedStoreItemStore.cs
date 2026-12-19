namespace Arah.Application.Interfaces;

/// <summary>Um item do Mercado guardado por alguém (aba Mercado de Salvos).</summary>
public sealed record SavedStoreItemEntry(Guid ItemId, Guid TerritoryId, DateTime SavedAtUtc);

/// <summary>Itens do Mercado que cada pessoa guardou. Guardar de novo não duplica.</summary>
public interface ISavedStoreItemStore
{
    Task SaveAsync(Guid userId, Guid itemId, Guid territoryId, DateTime savedAtUtc, CancellationToken cancellationToken);

    Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken);

    /// <summary>Mais recentes primeiro.</summary>
    Task<IReadOnlyList<SavedStoreItemEntry>> ListAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);
}
