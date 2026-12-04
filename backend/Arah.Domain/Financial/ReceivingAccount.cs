using System.Text.RegularExpressions;

namespace Arah.Domain.Financial;

/// <summary>Documento de quem recebe: pessoa física (CPF) ou jurídica (CNPJ).</summary>
public enum ReceivingDocumentType
{
    Cpf = 1,
    Cnpj = 2
}

/// <summary>Tipo da chave Pix para onde o dinheiro vai.</summary>
public enum PixKeyType
{
    Cpf = 1,
    Cnpj = 2,
    Email = 3,
    Phone = 4,
    Random = 5
}

/// <summary>Situação da conta de recebimento no provedor de pagamento.</summary>
public enum ReceivingAccountStatus
{
    /// <summary>Enviada ao provedor, esperando análise (ou o provedor ainda não está configurado).</summary>
    Pending = 1,

    /// <summary>Pronta para receber: vendas, estadias e compras coletivas caem aqui.</summary>
    Active = 2,

    /// <summary>O provedor recusou; o motivo vem em <see cref="ReceivingAccount.StatusReason"/>.</summary>
    Rejected = 3
}

/// <summary>
/// "Receber pelo Arah": para onde vai o dinheiro de quem vende, hospeda ou organiza compra coletiva.
/// Uma por pessoa. O provedor (ex.: subconta do Asaas) devolve o id da conta usado nos repasses e no split.
/// </summary>
public sealed class ReceivingAccount
{
    public const int MaxHolderName = 120;
    public const int MaxPixKey = 77;

    public ReceivingAccount(
        Guid id,
        Guid userId,
        string holderName,
        ReceivingDocumentType documentType,
        string document,
        PixKeyType pixKeyType,
        string pixKey,
        ReceivingAccountStatus status,
        string? providerAccountId,
        string? statusReason,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (userId == Guid.Empty) throw new ArgumentException("User is required.", nameof(userId));

        Id = id;
        UserId = userId;
        CreatedAtUtc = createdAtUtc;
        (HolderName, DocumentType, Document, PixKeyType, PixKey) = Validate(holderName, documentType, document, pixKeyType, pixKey);
        Status = status;
        ProviderAccountId = string.IsNullOrWhiteSpace(providerAccountId) ? null : providerAccountId.Trim();
        StatusReason = string.IsNullOrWhiteSpace(statusReason) ? null : statusReason.Trim();
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; }
    public Guid UserId { get; }
    public string HolderName { get; private set; }
    public ReceivingDocumentType DocumentType { get; private set; }

    /// <summary>Só os dígitos.</summary>
    public string Document { get; private set; }
    public PixKeyType PixKeyType { get; private set; }

    /// <summary>Normalizada: dígitos para CPF, CNPJ e telefone (+55...), minúsculas para e-mail.</summary>
    public string PixKey { get; private set; }
    public ReceivingAccountStatus Status { get; private set; }
    public string? ProviderAccountId { get; private set; }
    public string? StatusReason { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    public bool IsActive => Status == ReceivingAccountStatus.Active && ProviderAccountId is not null;

    /// <summary>Troca os dados. Devolve true quando algo mudou (o provedor precisa saber de novo).</summary>
    public bool Update(
        string holderName,
        ReceivingDocumentType documentType,
        string document,
        PixKeyType pixKeyType,
        string pixKey,
        DateTime nowUtc)
    {
        var next = Validate(holderName, documentType, document, pixKeyType, pixKey);
        if (next == (HolderName, DocumentType, Document, PixKeyType, PixKey))
        {
            return false;
        }

        // Documento diferente é outra pessoa (física ou jurídica) no provedor: a conta antiga não serve.
        if (next.Document != Document)
        {
            ProviderAccountId = null;
        }

        (HolderName, DocumentType, Document, PixKeyType, PixKey) = next;
        Status = ReceivingAccountStatus.Pending;
        StatusReason = null;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>O que o provedor respondeu.</summary>
    public void SetProviderResult(string? providerAccountId, ReceivingAccountStatus status, string? reason, DateTime nowUtc)
    {
        if (!string.IsNullOrWhiteSpace(providerAccountId))
        {
            ProviderAccountId = providerAccountId.Trim();
        }

        Status = status;
        StatusReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAtUtc = nowUtc;
    }

    private static (string Name, ReceivingDocumentType DocumentType, string Document, PixKeyType PixKeyType, string PixKey) Validate(
        string holderName,
        ReceivingDocumentType documentType,
        string document,
        PixKeyType pixKeyType,
        string pixKey)
    {
        var name = (holderName ?? string.Empty).Trim();
        if (name.Length < 3 || name.Length > MaxHolderName)
            throw new ArgumentException("Holder name must have 3 to 120 characters.", nameof(holderName));
        if (!Enum.IsDefined(documentType))
            throw new ArgumentException("Invalid document type.", nameof(documentType));

        var digits = BrazilianDocument.Digits(document);
        var validDocument = documentType == ReceivingDocumentType.Cpf
            ? BrazilianDocument.IsValidCpf(digits)
            : BrazilianDocument.IsValidCnpj(digits);
        if (!validDocument)
            throw new ArgumentException(documentType == ReceivingDocumentType.Cpf ? "Invalid CPF." : "Invalid CNPJ.", nameof(document));

        if (!Enum.IsDefined(pixKeyType))
            throw new ArgumentException("Invalid Pix key type.", nameof(pixKeyType));
        var key = NormalizePixKey(pixKeyType, pixKey)
                  ?? throw new ArgumentException("Invalid Pix key.", nameof(pixKey));

        return (name, documentType, digits, pixKeyType, key);
    }

    /// <summary>Chave Pix no formato do Banco Central, ou null se não vale para o tipo.</summary>
    public static string? NormalizePixKey(PixKeyType type, string? key)
    {
        var raw = (key ?? string.Empty).Trim();
        if (raw.Length == 0 || raw.Length > MaxPixKey) return null;
        switch (type)
        {
            case PixKeyType.Cpf:
            {
                var d = BrazilianDocument.Digits(raw);
                return BrazilianDocument.IsValidCpf(d) ? d : null;
            }
            case PixKeyType.Cnpj:
            {
                var d = BrazilianDocument.Digits(raw);
                return BrazilianDocument.IsValidCnpj(d) ? d : null;
            }
            case PixKeyType.Email:
            {
                var email = raw.ToLowerInvariant();
                return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ? email : null;
            }
            case PixKeyType.Phone:
            {
                var d = BrazilianDocument.Digits(raw);
                // DDD + número (10 ou 11 dígitos), com ou sem o 55 na frente.
                if (d.Length is 12 or 13 && d.StartsWith("55", StringComparison.Ordinal)) d = d[2..];
                return d.Length is 10 or 11 && d[0] != '0' ? "+55" + d : null;
            }
            case PixKeyType.Random:
            {
                // Chave aleatória: um UUID.
                return Guid.TryParse(raw, out var g) ? g.ToString() : null;
            }
            default:
                return null;
        }
    }
}

/// <summary>CPF e CNPJ: só dígitos e dígitos verificadores.</summary>
public static class BrazilianDocument
{
    public static string Digits(string? text) =>
        new((text ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    public static bool IsValidCpf(string digits)
    {
        if (digits.Length != 11 || digits.Distinct().Count() == 1) return false;
        return CheckDigit(digits, 9, 10) == digits[9] - '0' && CheckDigit(digits, 10, 11) == digits[10] - '0';

        static int CheckDigit(string d, int count, int startWeight)
        {
            var sum = 0;
            for (var i = 0; i < count; i++) sum += (d[i] - '0') * (startWeight - i);
            var rest = sum % 11;
            return rest < 2 ? 0 : 11 - rest;
        }
    }

    public static bool IsValidCnpj(string digits)
    {
        if (digits.Length != 14 || digits.Distinct().Count() == 1) return false;
        int[] w1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        int[] w2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        return CheckDigit(digits, w1) == digits[12] - '0' && CheckDigit(digits, w2) == digits[13] - '0';

        static int CheckDigit(string d, int[] weights)
        {
            var sum = 0;
            for (var i = 0; i < weights.Length; i++) sum += (d[i] - '0') * weights[i];
            var rest = sum % 11;
            return rest < 2 ? 0 : 11 - rest;
        }
    }
}
