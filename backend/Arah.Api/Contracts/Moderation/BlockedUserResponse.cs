namespace Arah.Api.Contracts.Moderation;

/// <summary>Pessoa bloqueada, com o nome, para a tela "Contas bloqueadas".</summary>
public sealed record BlockedUserResponse(Guid UserId, string DisplayName, DateTime BlockedAtUtc);
