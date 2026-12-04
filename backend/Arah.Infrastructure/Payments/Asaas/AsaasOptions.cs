namespace Arah.Infrastructure.Payments.Asaas;

/// <summary>
/// Configuração do Asaas (seção <c>Payments:Asaas</c>). A chave de API e o token do webhook são
/// segredos: ficam em variáveis de ambiente do deploy (<c>Payments__Asaas__ApiKey</c>,
/// <c>Payments__Asaas__WebhookToken</c>), nunca no repositório nem no app.
/// </summary>
public sealed class AsaasOptions
{
    public const string SectionName = "Payments:Asaas";

    /// <summary>Sandbox por padrão; em produção, <c>https://api.asaas.com/v3/</c>.</summary>
    public string BaseUrl { get; set; } = "https://api-sandbox.asaas.com/v3/";

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Token configurado no painel do Asaas para os webhooks (não é a chave de API).</summary>
    public string WebhookToken { get; set; } = string.Empty;

    /// <summary>Tempo máximo de cada chamada ao Asaas.</summary>
    public int TimeoutSeconds { get; set; } = 20;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(WebhookToken);
}
