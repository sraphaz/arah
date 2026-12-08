using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Arah.Api.Security;

/// <summary>
/// Assinatura dos webhooks de assinatura (auditoria 08/12, M7): sem segredo configurado, só o ambiente de
/// desenvolvimento aceita o evento; em qualquer outro ambiente (inclusive sem variável de ambiente), recusa.
/// </summary>
public static class WebhookSignatures
{
    /// <summary>Evento sem segredo configurado: só em desenvolvimento.</summary>
    public static bool AllowWithoutSecret(IWebHostEnvironment environment) => environment.IsDevelopment();

    /// <summary>
    /// Mercado Pago (formato atual): cabeçalho <c>x-signature: ts=...,v1=...</c>; v1 é o HMAC-SHA256 (hex) do
    /// manifesto <c>id:{data.id};request-id:{x-request-id};ts:{ts};</c>, com <c>data.id</c> em minúsculas.
    /// Partes ausentes (id ou request-id) saem do manifesto, como a documentação indica.
    /// </summary>
    public static bool VerifyMercadoPago(string? signatureHeader, string? requestId, string? dataId, string secret)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader) || string.IsNullOrEmpty(secret)) return false;

        string? ts = null, v1 = null;
        foreach (var part in signatureHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = part.Split('=', 2, StringSplitOptions.TrimEntries);
            if (kv.Length != 2) continue;
            if (kv[0].Equals("ts", StringComparison.OrdinalIgnoreCase)) ts = kv[1];
            else if (kv[0].Equals("v1", StringComparison.OrdinalIgnoreCase)) v1 = kv[1];
        }

        if (string.IsNullOrEmpty(ts) || string.IsNullOrEmpty(v1)) return false;

        var manifest = new StringBuilder();
        if (!string.IsNullOrEmpty(dataId)) manifest.Append("id:").Append(dataId.ToLowerInvariant()).Append(';');
        if (!string.IsNullOrEmpty(requestId)) manifest.Append("request-id:").Append(requestId).Append(';');
        manifest.Append("ts:").Append(ts).Append(';');

        var expected = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(manifest.ToString())))
            .ToLower(CultureInfo.InvariantCulture);
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(v1.ToLowerInvariant()));
    }
}
