namespace Arah.Application.Services;

/// <summary>
/// Regras de quando um termo de uso ou política de privacidade vale para todo mundo.
/// </summary>
public static class PolicyApplicability
{
    /// <summary>
    /// Sem papéis, capacidades nem permissões exigidos: o documento vale para qualquer usuário
    /// (ex.: os termos gerais da plataforma).
    /// </summary>
    public static bool IsUniversal(string? requiredRoles, string? requiredCapabilities, string? requiredSystemPermissions) =>
        IsEmptyList(requiredRoles) && IsEmptyList(requiredCapabilities) && IsEmptyList(requiredSystemPermissions);

    /// <summary>Ativo, já em vigor e ainda não expirado em <paramref name="nowUtc"/>.</summary>
    public static bool IsInEffect(bool isActive, DateTime effectiveDate, DateTime? expirationDate, DateTime nowUtc) =>
        isActive && effectiveDate <= nowUtc && (expirationDate is null || expirationDate.Value > nowUtc);

    private static bool IsEmptyList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return true;
        var trimmed = json.Trim();
        return trimmed == "[]" || trimmed == "null";
    }
}
