namespace Arah.Api.Contracts.Auth;

/// <summary>Nova senha com o link de recuperação (e-mail da conta, token do link e a senha nova).</summary>
public sealed record ResetPasswordRequest(string? Email, string? Token, string? NewPassword);
