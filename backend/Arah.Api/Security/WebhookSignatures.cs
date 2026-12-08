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
    /// <summary>Notificação assinada vale por esta janela (o <c>ts</c> assinado); fora dela, é reenvio antigo.</summary>
    public static readonly TimeSpan MercadoPagoMaxAge = TimeSpan.FromMinutes(5);

    /// <summary>
    /// O <c>ts</c> da assinatura está dentro de <see cref="MercadoPagoMaxAge"/> de <paramref name="nowUtc"/>
    /// (aceita segundos ou milissegundos).
    /// </summary>
    public static bool IsFreshMercadoPago(string? signatureHeader, DateTimeOffset nowUtc)
    {
        var ts = Part(signatureHeader, "ts");
        if (!long.TryParse(ts, NumberStyles.None, CultureInfo.InvariantCulture, out var value)) return false;
        var at = value > 100_000_000_000 ? DateTimeOffset.FromUnixTimeMilliseconds(value) : DateTimeOffset.FromUnixTimeSeconds(value);
        return (nowUtc - at).Duration() <= MercadoPagoMaxAge;
    }

    private static string? Part(string? header, string name)
    {
        if (string.IsNullOrWhiteSpace(header)) return null;
        foreach (var part in header.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = part.Split('=', 2, StringSplitOptions.TrimEntries);
            if (kv.Length == 2 && kv[0].Equals(name, StringComparison.OrdinalIgnoreCase)) return kv[1];
        }

        return null;
    }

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
