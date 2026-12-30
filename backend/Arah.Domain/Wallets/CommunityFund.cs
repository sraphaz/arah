namespace Arah.Domain.Wallets;

/// <summary>
/// Caixa comum do território (FASE22). Não é uma conta: cada movimento é um lançamento na carteira de quem
/// pôs ou de quem recebeu, e o que há na caixa é a soma desses lançamentos com o sinal trocado.
/// </summary>
public static class CommunityFund
{
    public const int MinPurposeLength = 3;

    /// <summary>Sai da carteira de quem põe e entra na caixa.</summary>
    public static CommunityLedgerEntry Contribution(Guid territoryId, Guid contributorId, long amount, string? idempotencyKey, DateTime nowUtc) =>
        new(Guid.NewGuid(), territoryId, contributorId, -Positive(amount), LedgerEntryKind.FundContribution, Guid.NewGuid(),
            null, null, idempotencyKey is null ? null : $"fund-in:{idempotencyKey}", nowUtc);

    /// <summary>Sai da caixa e entra na carteira de quem a curadoria apoia, dizendo para quê.</summary>
    public static CommunityLedgerEntry Allocation(
        Guid territoryId, Guid recipientId, Guid curatorId, long amount, string purpose, string? idempotencyKey, DateTime nowUtc) =>
        new(Guid.NewGuid(), territoryId, recipientId, Positive(amount), LedgerEntryKind.FundAllocation, Guid.NewGuid(),
            curatorId, purpose, idempotencyKey is null ? null : $"fund-out:{curatorId:N}:{idempotencyKey}", nowUtc);

    /// <summary>Quanto o lançamento muda a caixa: positivo entrou nela, negativo saiu.</summary>
    public static long ChangeOf(CommunityLedgerEntry entry) => -entry.Amount;

    private static long Positive(long amount) =>
        amount > 0 ? amount : throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.");
}
