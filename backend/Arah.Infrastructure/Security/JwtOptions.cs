namespace Arah.Infrastructure.Security;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "Arah";
    public string Audience { get; set; } = "Arah";
    public string SigningKey { get; set; } = "dev-only-change-me";
    /// <summary>Validade do token de acesso. Curta: a sessão continua pela renovação (refresh) e um token vazado dura pouco.</summary>
    public int ExpirationMinutes { get; set; } = 15;
}
