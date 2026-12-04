using Arah.Application.Common;

namespace Arah.Application.Interfaces;

/// <summary>
/// Provedor de pagamento (PSP) visto pelo Arah, sem nada específico de um fornecedor. Cobrar,
/// consultar, estornar e ler o aviso que o provedor manda (webhook) passam por aqui; trocar de
/// provedor (Asaas, Mercado Pago, Stripe...) é escrever outra implementação desta interface e
/// mudar a configuração <c>Payments:Provider</c>. Nenhuma tela, serviço ou tabela do Arah conhece
/// ids, status ou formatos do provedor.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>Nome curto do provedor (ex.: "asaas"), usado na rota do webhook e nos logs.</summary>
    string Name { get; }

    /// <summary>
    /// Cria uma cobrança. Para Pix devolve o copia e cola; para cartão, a página de pagamento do provedor.
    /// Idempotente pela <see cref="ChargeRequest.Reference"/>: se já houver uma cobrança em aberto com o
    /// mesmo valor e forma para essa referência, ela é devolvida em vez de criar outra.
    /// </summary>
    Task<OperationResult<ProviderCharge>> CreateChargeAsync(ChargeRequest request, CancellationToken cancellationToken);

    /// <summary>Consulta a cobrança no provedor (fonte de verdade do status).</summary>
    Task<OperationResult<ProviderCharge>> GetChargeAsync(string providerChargeId, CancellationToken cancellationToken);

    /// <summary>Estorna tudo (<paramref name="amountCents"/> null) ou parte.</summary>
    Task<OperationResult<ProviderCharge>> RefundAsync(string providerChargeId, long? amountCents, string? reason, CancellationToken cancellationToken);

    /// <summary>
    /// Lê um aviso do provedor. Confere a autenticidade (token ou assinatura) e traduz para o
    /// formato do Arah. Não confia no corpo para decidir: quem recebe deve consultar
    /// <see cref="GetChargeAsync"/> antes de mudar qualquer estado.
    /// </summary>
    PaymentWebhookEvent ParseWebhook(IReadOnlyDictionary<string, string> headers, string body);
}

/// <summary>Mensagens de erro que os provedores usam e que o resto do Arah reconhece.</summary>
public static class PaymentProviderErrors
{
    /// <summary>Falha passageira (fora do ar, 5xx, limite de requisições, tempo esgotado): vale tentar de novo.</summary>
    public const string Unavailable = "Payment provider unavailable. Try again.";
}

/// <summary>Forma de pagamento pedida a quem paga.</summary>
public enum ChargeMethod
{
    Pix = 1,

    /// <summary>Cartão, na página de pagamento do provedor: o Arah nunca toca nos dados do cartão.</summary>
    Card = 2
}

/// <summary>Situação de uma cobrança, em termos do Arah.</summary>
public enum ChargeStatus
{
    Pending = 1,
    Paid = 2,
    Failed = 3,
    Cancelled = 4,
    Refunded = 5,

    /// <summary>Quem pagou contestou (chargeback) ou o provedor está analisando.</summary>
    Disputed = 6
}

/// <summary>Quem paga. CPF/CNPJ é exigido pela maioria dos provedores brasileiros.</summary>
public sealed record ChargePayer(Guid UserId, string Name, string? Email, string? CpfCnpj);

/// <summary>
/// Parte de uma cobrança que vai direto para outra conta no provedor (split). O
/// <see cref="RecipientAccountId"/> é o id da conta do recebedor no provedor, guardado no cadastro de
/// recebedores. Use valor fixo ou percentual (do valor líquido, depois da taxa do provedor).
/// </summary>
public sealed record ChargeSplit(string RecipientAccountId, long? FixedCents, decimal? Percent);

/// <summary>
/// Pedido de cobrança. <see cref="Reference"/> é o id do Arah (checkout, reserva, adesão) e volta em
/// toda consulta e aviso: é assim que se sabe a que a cobrança pertence.
/// </summary>
public sealed record ChargeRequest(
    Guid Reference,
    long AmountCents,
    ChargeMethod Method,
    ChargePayer Payer,
    string Description,
    DateOnly DueDate,
    IReadOnlyList<ChargeSplit> Splits);

/// <summary>Uma cobrança como o Arah enxerga.</summary>
public sealed record ProviderCharge(
    string ProviderChargeId,
    Guid? Reference,
    ChargeStatus Status,
    long AmountCents,
    string? PixCopyPaste,
    string? PixQrCodePngBase64,
    string? PaymentUrl,
    DateTime? PaidAtUtc,
    string? FailureReason);

/// <summary>
/// Aviso do provedor já traduzido. <see cref="Authentic"/> falso: ignore (e responda 401).
/// <see cref="ProviderChargeId"/> null: aviso que não é de cobrança (ex.: transferência) — só confirme o recebimento.
/// </summary>
public sealed record PaymentWebhookEvent(
    bool Authentic,
    string? EventId,
    string? EventType,
    string? ProviderChargeId,
    Guid? Reference,
    ChargeStatus? Status)
{
    public static PaymentWebhookEvent Rejected { get; } = new(false, null, null, null, null, null);
}
