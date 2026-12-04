using Arah.Domain.Financial;

namespace Arah.Application.Interfaces;

/// <summary>O que o provedor precisa para abrir a conta de quem recebe.</summary>
public sealed record ReceivingAccountRegistration(
    Guid UserId,
    string HolderName,
    ReceivingDocumentType DocumentType,
    string Document,
    PixKeyType PixKeyType,
    string PixKey,
    string? Email,
    string? ExistingProviderAccountId);

/// <summary>Resposta do provedor: id da conta (quando criada), situação e motivo.</summary>
public sealed record ReceivingAccountProviderResult(string? ProviderAccountId, ReceivingAccountStatus Status, string? Reason);

/// <summary>
/// Abre ou atualiza a conta de recebimento no provedor (no Asaas, uma subconta). Neutro como
/// <see cref="IPaymentProvider"/>: trocar de provedor é trocar a implementação.
/// </summary>
public interface IReceivingAccountProvider
{
    Task<ReceivingAccountProviderResult> RegisterAsync(ReceivingAccountRegistration registration, CancellationToken cancellationToken);
}
