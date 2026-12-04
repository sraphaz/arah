namespace Arah.Api.Contracts.Payments;

/// <summary>
/// "Receber pelo Arah". DocumentType: Cpf | Cnpj. PixKeyType: Cpf | Cnpj | Email | Phone | Random.
/// O documento é obrigatório a cada envio (a resposta só mostra mascarado).
/// </summary>
public sealed record SaveReceivingAccountRequest(
    string? HolderName,
    string? DocumentType,
    string? Document,
    string? PixKeyType,
    string? PixKey);

/// <summary>
/// A conta de quem recebe. Status: Pending (em análise) | Active (recebendo) | Rejected (ver StatusReason).
/// O documento vem mascarado; a chave Pix vem inteira (é da própria pessoa).
/// </summary>
public sealed record ReceivingAccountResponse(
    string HolderName,
    string DocumentType,
    string DocumentMasked,
    string PixKeyType,
    string PixKey,
    string Status,
    string? StatusReason,
    bool CanReceive,
    DateTime UpdatedAtUtc);
