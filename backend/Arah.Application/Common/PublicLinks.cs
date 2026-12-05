namespace Arah.Application.Common;

/// <summary>
/// Endereço público do app, usado nos links de e-mails e avisos. Vem da configuração <c>BaseUrl</c>
/// (variável de ambiente <c>BaseUrl</c> no deploy); nada fica escrito no código. Sem configuração, os
/// links saem relativos (só o caminho). Valor inválido impede a API de subir.
/// </summary>
public sealed class PublicLinks
{
    public const string ConfigurationKey = "BaseUrl";

    public PublicLinks(string? baseUrl)
    {
        BaseUrl = string.IsNullOrWhiteSpace(baseUrl) ? string.Empty : baseUrl.Trim().TrimEnd('/');
        if (BaseUrl.Length > 0 && !Uri.TryCreate(BaseUrl, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException($"{ConfigurationKey} must be an absolute URL (got '{baseUrl}').");
        }
    }

    /// <summary>Endereço base, sem barra no fim; vazio quando não configurado.</summary>
    public string BaseUrl { get; }

    public bool IsConfigured => BaseUrl.Length > 0;

    /// <summary>Link para um caminho do app (ex.: <c>/orders/{id}</c>).</summary>
    public string For(string path) => BaseUrl + (path.StartsWith('/') ? path : "/" + path);
}
