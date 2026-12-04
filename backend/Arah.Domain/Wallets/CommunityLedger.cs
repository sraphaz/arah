namespace Arah.Domain.Wallets;

/// <summary>Tipo do lançamento na carteira territorial.</summary>
public enum LedgerEntryKind
{
    /// <summary>Uma das pernas de um envio entre vizinhos (débito em quem envia, crédito em quem recebe).</summary>
    Transfer = 1,

    /// <summary>Crédito comunitário dado pela curadoria por uma contribuição (é assim que a moeda nasce).</summary>
    Credit = 2,

    /// <summary>Estorno: o lançamento contrário de outro. Nada é apagado nem editado.</summary>
    Reversal = 3
}

/// <summary>A moeda territorial (FASE22). Nesta entrega, a mesma em todos os territórios.</summary>
public static class CommunityCurrency
{
    public const string Name = "Aratá";
    public const string Symbol = "A̧";

    /// <summary>Maior envio de uma vez.</summary>
    public const long MaxTransfer = 10_000;

    /// <summary>Maior crédito comunitário de uma vez.</summary>
    public const long MaxCredit = 500;

    /// <summary>Teto padrão de créditos comunitários por território e mês.</summary>
    public const long DefaultMonthlyCreditCap = 5_000;

    public const int MaxNoteLength = 140;
    /// <summary>Tamanho máximo da chave que o app manda.</summary>
    public const int MaxIdempotencyKeyLength = 64;

    /// <summary>Tamanho máximo da chave gravada (o serviço pode prefixá-la).</summary>
    public const int MaxStoredIdempotencyKeyLength = 120;

    /// <summary>Início do mês (UTC) usado no teto de créditos.</summary>
    public static DateTime MonthStartUtc(DateTime nowUtc) => new(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
}

/// <summary>
/// Lançamento imutável da carteira territorial. O saldo de uma pessoa num território é a soma dos
/// lançamentos dela ali; nada muda o saldo por fora (regra do domínio Carteira Aratá).
/// </summary>
public sealed class CommunityLedgerEntry
{
    public CommunityLedgerEntry(
        Guid id,
        Guid territoryId,
        Guid accountUserId,
        long amount,
        LedgerEntryKind kind,
        Guid operationId,
        Guid? counterpartyUserId,
        string? note,
        string? idempotencyKey,
        DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (accountUserId == Guid.Empty) throw new ArgumentException("Account is required.", nameof(accountUserId));
        if (operationId == Guid.Empty) throw new ArgumentException("Operation is required.", nameof(operationId));
        if (amount == 0) throw new ArgumentException("Amount cannot be zero.", nameof(amount));
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Invalid kind.", nameof(kind));
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > CommunityCurrency.MaxNoteLength })
            throw new ArgumentException($"Note must have at most {CommunityCurrency.MaxNoteLength} characters.", nameof(note));
        idempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (idempotencyKey is { Length: > CommunityCurrency.MaxStoredIdempotencyKeyLength })
            throw new ArgumentException("Idempotency key is too long.", nameof(idempotencyKey));

        Id = id;
        TerritoryId = territoryId;
        AccountUserId = accountUserId;
        Amount = amount;
        Kind = kind;
        OperationId = operationId;
        CounterpartyUserId = counterpartyUserId;
        Note = note;
        IdempotencyKey = idempotencyKey;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }

    /// <summary>De quem é a carteira deste lançamento.</summary>
    public Guid AccountUserId { get; }

    /// <summary>Positivo entra, negativo sai (em Aratá inteiros).</summary>
    public long Amount { get; }
    public LedgerEntryKind Kind { get; }

    /// <summary>Junta as pernas de uma mesma operação (as duas de um envio).</summary>
    public Guid OperationId { get; }

    /// <summary>O outro lado: quem recebeu ou enviou; num crédito, o curador que deu.</summary>
    public Guid? CounterpartyUserId { get; }
    public string? Note { get; }

    /// <summary>Chave de quem pediu (na perna que inicia): repetir o pedido não lança de novo.</summary>
    public string? IdempotencyKey { get; }
    public DateTime CreatedAtUtc { get; }
}
