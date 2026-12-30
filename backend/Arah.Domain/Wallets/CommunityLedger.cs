namespace Arah.Domain.Wallets;

/// <summary>Tipo do lançamento na carteira territorial.</summary>
public enum LedgerEntryKind
{
    /// <summary>Uma das pernas de um envio entre vizinhos (débito em quem envia, crédito em quem recebe).</summary>
    Transfer = 1,

    /// <summary>Crédito comunitário dado pela curadoria por uma contribuição (é assim que a moeda nasce).</summary>
    Credit = 2,

    /// <summary>Estorno: o lançamento contrário de outro. Nada é apagado nem editado.</summary>
    Reversal = 3,

    /// <summary>Um membro pôs parte do saldo na caixa comum do território.</summary>
    FundContribution = 4,

    /// <summary>A curadoria usou a caixa comum para apoiar alguém do território.</summary>
    FundAllocation = 5
}

/// <summary>Limites técnicos da carteira (formato dos dados, não regra de negócio).</summary>
public static class CommunityCurrency
{
    public const int MaxNoteLength = 140;

    /// <summary>Tamanho máximo da chave que o app manda.</summary>
    public const int MaxIdempotencyKeyLength = 64;

    /// <summary>Tamanho máximo da chave gravada (o serviço pode prefixá-la).</summary>
    public const int MaxStoredIdempotencyKeyLength = 120;

    /// <summary>Início do mês (UTC) usado no teto de créditos.</summary>
    public static DateTime MonthStartUtc(DateTime nowUtc) => new(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
}

/// <summary>
/// Como a moeda funciona num território: nome, símbolo, teto mensal de créditos, máximos por envio e
/// por crédito e os atalhos de valor do app. Cada território ajusta os seus; sem ajuste, valem os
/// padrões do deploy.
/// </summary>
public sealed class CommunityWalletSettings
{
    public const int MaxNameLength = 40;
    public const int MaxSymbolLength = 6;
    public const int MaxPresets = 6;

    public CommunityWalletSettings(
        Guid territoryId,
        string currencyName,
        string currencySymbol,
        long monthlyCreditCap,
        long maxTransfer,
        long maxCredit,
        IReadOnlyList<long> transferPresets,
        IReadOnlyList<long> creditPresets,
        DateTime updatedAtUtc,
        Guid? updatedByUserId)
    {
        currencyName = currencyName?.Trim() ?? string.Empty;
        currencySymbol = currencySymbol?.Trim() ?? string.Empty;
        if (currencyName.Length is 0 or > MaxNameLength)
            throw new ArgumentException($"Currency name must have 1 to {MaxNameLength} characters.", nameof(currencyName));
        if (currencySymbol.Length is 0 or > MaxSymbolLength)
            throw new ArgumentException($"Currency symbol must have 1 to {MaxSymbolLength} characters.", nameof(currencySymbol));
        if (monthlyCreditCap < 0) throw new ArgumentException("Monthly credit cap cannot be negative.", nameof(monthlyCreditCap));
        if (maxTransfer < 1) throw new ArgumentException("Max transfer must be at least 1.", nameof(maxTransfer));
        if (maxCredit < 1) throw new ArgumentException("Max credit must be at least 1.", nameof(maxCredit));

        TerritoryId = territoryId;
        CurrencyName = currencyName;
        CurrencySymbol = currencySymbol;
        MonthlyCreditCap = monthlyCreditCap;
        MaxTransfer = maxTransfer;
        MaxCredit = maxCredit;
        TransferPresets = Clean(transferPresets, maxTransfer, nameof(transferPresets));
        CreditPresets = Clean(creditPresets, maxCredit, nameof(creditPresets));
        UpdatedAtUtc = updatedAtUtc;
        UpdatedByUserId = updatedByUserId;
    }

    public Guid TerritoryId { get; }
    public string CurrencyName { get; }
    public string CurrencySymbol { get; }

    /// <summary>Teto de créditos comunitários por mês (0 = a curadoria não cria moeda).</summary>
    public long MonthlyCreditCap { get; }
    public long MaxTransfer { get; }
    public long MaxCredit { get; }

    /// <summary>Atalhos de valor no "Enviar" (em ordem, sem repetidos, até o máximo do envio).</summary>
    public IReadOnlyList<long> TransferPresets { get; }

    /// <summary>Atalhos de valor no "Dar créditos".</summary>
    public IReadOnlyList<long> CreditPresets { get; }
    public DateTime UpdatedAtUtc { get; }

    /// <summary>Quem ajustou por último (null: padrão do deploy).</summary>
    public Guid? UpdatedByUserId { get; }

    private static IReadOnlyList<long> Clean(IReadOnlyList<long>? presets, long max, string paramName)
    {
        var list = (presets ?? Array.Empty<long>()).Distinct().OrderBy(v => v).ToList();
        if (list.Count > MaxPresets) throw new ArgumentException($"At most {MaxPresets} shortcuts.", paramName);
        if (list.Any(v => v < 1 || v > max)) throw new ArgumentException("Shortcuts must be between 1 and the maximum.", paramName);
        return list;
    }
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
