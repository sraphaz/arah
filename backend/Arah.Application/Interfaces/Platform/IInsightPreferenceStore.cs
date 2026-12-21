namespace Arah.Application.Interfaces;

/// <summary>
/// Escolhas sobre as sugestões da Visão do território (Onda 3): cada pessoa pode dispensar uma sugestão e a curadoria
/// pode desligar uma regra no território. Nenhuma regra é obrigatória.
/// </summary>
public interface IInsightPreferenceStore
{
    /// <summary>Dispensa a sugestão para a pessoa (repetir não duplica).</summary>
    Task DismissAsync(Guid userId, Guid territoryId, string insightKey, DateTime atUtc, CancellationToken cancellationToken);

    Task<IReadOnlySet<string>> ListDismissedAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken);

    /// <summary>Regras desligadas no território (as que não aparecem estão ligadas).</summary>
    Task<IReadOnlySet<string>> ListDisabledRulesAsync(Guid territoryId, CancellationToken cancellationToken);

    Task SetRuleEnabledAsync(Guid territoryId, string rule, bool enabled, Guid byUserId, DateTime atUtc, CancellationToken cancellationToken);

    /// <summary>Exclusão de conta (LGPD): as sugestões dispensadas pela pessoa saem.</summary>
    Task DeleteByUserAsync(Guid userId, CancellationToken cancellationToken);
}
