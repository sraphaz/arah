namespace Arah.Modules.Moderation.Domain.Work;

/// <summary>
/// Tipos de itens de trabalho (fila genérica) para fallback humano.
/// </summary>
public enum WorkItemType
{
    IdentityVerification = 1,
    ResidencyVerification = 2,
    AssetCuration = 3,
    ModerationCase = 4,

    /// <summary>Proposta de território desenhada no mapa, conferida pela curadoria do território-mãe.</summary>
    TerritoryProposal = 5,
    Other = 99
}
