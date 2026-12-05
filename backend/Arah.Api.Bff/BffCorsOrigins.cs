namespace Arah.Bff;

/// <summary>
/// Origens que podem chamar o BFF pelo navegador (Flutter web): localhost em qualquer porta, mais as
/// origens exatas de <c>Bff:AllowedOrigins</c> (ex.: o site onde a versão web do app foi publicada).
/// Apps Android/iOS não usam CORS.
/// </summary>
public static class BffCorsOrigins
{
    public const string ConfigurationKey = "Bff:AllowedOrigins";

    public static bool IsAllowed(string? origin, IReadOnlyCollection<string> configuredOrigins)
    {
        if (string.IsNullOrEmpty(origin) || !Uri.TryCreate(origin, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host == "127.0.0.1")
        {
            return true;
        }

        var normalized = uri.GetLeftPart(UriPartial.Authority);
        return configuredOrigins.Any(configured =>
            Uri.TryCreate(configured?.Trim(), UriKind.Absolute, out var allowed)
            && allowed.Scheme == Uri.UriSchemeHttps
            && string.Equals(allowed.GetLeftPart(UriPartial.Authority), normalized, StringComparison.OrdinalIgnoreCase));
    }
}
