namespace Arah.Application.Models;

public enum FeatureFlag
{
    AlertPosts = 1,
    EventPosts = 2,
    MarketplaceEnabled = 3,

    // Chat module (territory-scoped)
    ChatEnabled = 4,
    ChatTerritoryPublicChannel = 5,
    ChatTerritoryResidentsChannel = 6,
    ChatGroups = 7,
    ChatDmEnabled = 8,
    ChatMediaEnabled = 9,

    // Media module (territory-scoped)
    MediaImagesEnabled = 10,
    MediaVideosEnabled = 11,
    MediaAudioEnabled = 12,
    ChatMediaImagesEnabled = 13,
    ChatMediaAudioEnabled = 14,

    // Connections / Círculo de Amigos (territory-scoped)
    ConnectionsEnabled = 15,
    ConnectionsFeedPrioritize = 16,

    /// <summary>
    /// Acesso remoto ao território: quando ativo, ignora a exigência de convergência geolocalização para ver/participar do território.
    /// Configurável por território; por usuário usa SystemPermission RemoteAccessToTerritory (sys admin tem por padrão).
    /// </summary>
    RemoteAccessToTerritoryEnabled = 17,

    /// <summary>
    /// Trava a edição de posts no território: ligado, quem publicou não pode mais editar (só apagar e publicar
    /// de novo). Desligado (padrão), editar funciona como sempre.
    /// </summary>
    PostEditingDisabled = 18,

    /// <summary>
    /// Inteligência territorial: sinais externos (clima, desastres) que tocam o território vão para a
    /// fila da curadoria (TI-2). Desligado, o território não recebe nada.
    /// </summary>
    IntelligenceEnabled = 19
}
