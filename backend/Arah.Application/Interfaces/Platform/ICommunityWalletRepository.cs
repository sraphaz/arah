using Arah.Domain.Wallets;

namespace Arah.Application.Interfaces;

public enum WalletWriteOutcome
{
    Done,

    /// <summary>Saldo insuficiente (na carteira de quem envia ou na caixa comum).</summary>
    InsufficientBalance,

    /// <summary>Teto mensal de créditos do território atingido.</summary>
    CapReached,

    /// <summary>A mesma chave já foi usada: devolve o lançamento que já existe.</summary>
    Duplicate
}

/// <summary>Resultado de uma escrita na carteira. <see cref="Entry"/> é a perna de quem pediu.</summary>
public sealed record WalletWrite(WalletWriteOutcome Outcome, CommunityLedgerEntry? Entry);

/// <summary>Quanto existe no território e quanto de crédito já foi dado no mês.</summary>
public sealed record CurrencySupply(long InCirculation, long CreditedThisMonth);

/// <summary>
/// Livro de lançamentos da carteira territorial. Só acrescenta; saldos são somas. Envios e créditos
/// conferem o saldo (ou o teto) e gravam sob trava, então dois pedidos ao mesmo tempo não passam juntos.
/// </summary>
public interface ICommunityWalletRepository
{
    Task<long> GetBalanceAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Lançamentos da pessoa no território, mais recentes primeiro.</summary>
    Task<IReadOnlyList<CommunityLedgerEntry>> ListEntriesAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Todos os lançamentos da pessoa, em qualquer território (exportação de dados).</summary>
    Task<IReadOnlyList<CommunityLedgerEntry>> ListEntriesByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Grava as duas pernas do envio se quem envia tiver saldo. Com a mesma chave de quem envia,
    /// não grava de novo e devolve <see cref="WalletWriteOutcome.Duplicate"/>.
    /// </summary>
    Task<WalletWrite> TryTransferAsync(CommunityLedgerEntry debit, CommunityLedgerEntry credit, CancellationToken cancellationToken);

    /// <summary>Grava o crédito comunitário se o território não passar do teto no mês.</summary>
    Task<WalletWrite> TryCreditAsync(CommunityLedgerEntry credit, long monthlyCap, DateTime monthStartUtc, CancellationToken cancellationToken);

    /// <summary>Créditos comunitários do território (lista pública), mais recentes primeiro.</summary>
    Task<IReadOnlyList<CommunityLedgerEntry>> ListCreditsAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken);

    Task<CurrencySupply> GetSupplyAsync(Guid territoryId, DateTime monthStartUtc, CancellationToken cancellationToken);
}

/// <summary>
/// Caixa comum do território, no mesmo livro da carteira. Pôr e usar conferem o saldo e gravam sob trava,
/// então nem a carteira nem a caixa ficam negativas.
/// </summary>
public interface ICommunityFundRepository
{
    Task<long> GetFundBalanceAsync(Guid territoryId, CancellationToken cancellationToken);

    /// <summary>Tudo o que entrou na caixa e saiu dela, mais recentes primeiro.</summary>
    Task<IReadOnlyList<CommunityLedgerEntry>> ListFundEntriesAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Grava se quem põe tiver saldo na carteira.</summary>
    Task<WalletWrite> TryContributeAsync(CommunityLedgerEntry contribution, CancellationToken cancellationToken);

    /// <summary>Grava se a caixa tiver o valor.</summary>
    Task<WalletWrite> TryAllocateAsync(CommunityLedgerEntry allocation, CancellationToken cancellationToken);
}

/// <summary>Ajustes da moeda por território (sem registro: valem os padrões do deploy).</summary>
public interface ICommunityWalletSettingsRepository
{
    Task<CommunityWalletSettings?> GetAsync(Guid territoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Grava os ajustes do território (cria ou substitui) e, junto, o que mudou neles. Grava na hora.
    /// <paramref name="defaults"/>: o que valia, se o território ainda não tinha ajustes.
    /// </summary>
    Task SaveAsync(CommunityWalletSettings settings, CommunityWalletSettings defaults, CancellationToken cancellationToken);

    /// <summary>Histórico dos ajustes do território, mais recentes primeiro.</summary>
    Task<IReadOnlyList<CurrencyRulesRevision>> ListRevisionsAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken);
}
