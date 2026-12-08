namespace Arah.Modules.Map.Domain;

/// <summary>
/// Tipos específicos de lugar no mapa (ícone e filtro). Mais finos que a categoria (estabelecimento,
/// espaço público...): a categoria diz quem cuida; o tipo diz o que é.
/// </summary>
public static class MapPlaceKind
{
    public const string Waterfall = "waterfall";
    public const string Beach = "beach";
    public const string Peak = "peak";
    public const string Viewpoint = "viewpoint";
    public const string Nature = "nature";
    public const string Park = "park";
    public const string Camping = "camping";
    public const string Lodging = "lodging";
    public const string Food = "food";
    public const string Shop = "shop";
    public const string Health = "health";
    public const string School = "school";
    public const string Worship = "worship";
    public const string Government = "government";
    public const string Bank = "bank";
    public const string Fuel = "fuel";
    public const string Attraction = "attraction";
    public const string Sport = "sport";
    public const string Service = "service";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Waterfall, Beach, Peak, Viewpoint, Nature, Park, Camping, Lodging, Food, Shop, Health, School,
        Worship, Government, Bank, Fuel, Attraction, Sport, Service
    };

    /// <summary>Tipo conhecido em minúsculas, ou nulo.</summary>
    public static string? Normalize(string? kind)
    {
        var key = kind?.Trim().ToLowerInvariant();
        return key is not null && All.Contains(key) ? key : null;
    }
}
