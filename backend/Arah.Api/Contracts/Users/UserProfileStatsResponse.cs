namespace Arah.Api.Contracts.Users;

/// <summary>
/// Resposta com estatísticas de contribuição territorial de um usuário.
/// <c>Connections</c> só vem quando a pessoa mostra as conexões no perfil e quem vê tem permissão.
/// </summary>
public sealed record UserProfileStatsResponse(
    Guid UserId,
    int PostsCreated,
    int EventsCreated,
    int EventsParticipated,
    int TerritoriesMember,
    int EntitiesConfirmed,
    int? Connections = null);
