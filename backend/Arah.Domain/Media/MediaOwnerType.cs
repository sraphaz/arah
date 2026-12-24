namespace Arah.Domain.Media;

/// <summary>
/// Tipos de entidades que podem possuir mídias.
/// </summary>
public enum MediaOwnerType
{
    /// <summary>
    /// Usuário (avatar/foto de perfil)
    /// </summary>
    User = 1,

    /// <summary>
    /// Post do feed
    /// </summary>
    Post = 2,

    /// <summary>
    /// Evento territorial
    /// </summary>
    Event = 3,

    /// <summary>
    /// Item do marketplace (anúncio)
    /// </summary>
    StoreItem = 4,

    /// <summary>
    /// Mensagem de chat
    /// </summary>
    ChatMessage = 5,

    /// <summary>
    /// Pedido ou oferta de Demandas (FASE19)
    /// </summary>
    Demand = 6,

    /// <summary>
    /// Anúncio de hospedagem (FASE18)
    /// </summary>
    StayListing = 7,

    /// <summary>
    /// Compra coletiva (FASE17)
    /// </summary>
    GroupBuy = 8,

    /// <summary>
    /// Espaço de bem-estar (FASE51)
    /// </summary>
    WellnessSpace = 9,

    /// <summary>
    /// Serviço de bem-estar (FASE51)
    /// </summary>
    WellnessOffering = 10,

    /// <summary>Projeto do território (FASE63): fotos do lugar, do antes e do andamento.</summary>
    Project = 11,

    /// <summary>Oferta de um vizinho para um pedido (FASE19): só quem pediu e quem ofereceu veem.</summary>
    DemandOffer = 12
}