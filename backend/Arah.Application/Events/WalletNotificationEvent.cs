namespace Arah.Application.Events;

public enum WalletNotificationKind
{
    /// <summary>Um vizinho enviou Aratá.</summary>
    Received,

    /// <summary>A curadoria deu um crédito comunitário.</summary>
    Credited,

    /// <summary>A curadoria apoiou a pessoa com a caixa comum.</summary>
    FundAllocated
}

/// <summary>Aviso da carteira territorial para quem recebeu.</summary>
public sealed record WalletNotificationEvent(
    Guid RecipientUserId,
    WalletNotificationKind Kind,
    Guid TerritoryId,
    long Amount,
    string FromName,
    string? Note,
    DateTime OccurredAtUtc,
    string CurrencyName,
    string CurrencySymbol) : IAppEvent;
