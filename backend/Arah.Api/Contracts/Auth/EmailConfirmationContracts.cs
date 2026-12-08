namespace Arah.Api.Contracts.Auth;

/// <summary>Link de confirmação de e-mail recebido.</summary>
public sealed record ConfirmEmailRequest(string? Token);

/// <summary>E-mail da conta e se ele já foi confirmado; <c>MustConfirm</c> diz se algo está bloqueado por isso.</summary>
public sealed record EmailStatusResponse(string? Email, bool Confirmed, bool MustConfirm);

/// <summary>Refresh token deste aparelho, para encerrar a sessão dele.</summary>
public sealed record LogoutRequest(string? RefreshToken);
