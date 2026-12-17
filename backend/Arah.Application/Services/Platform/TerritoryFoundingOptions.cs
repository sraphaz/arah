using Arah.Application.Models;

namespace Arah.Application.Services;

/// <summary>Fase de fundação de territórios novos (valores do deploy, seção <c>TerritoryFounding</c>).</summary>
public sealed class TerritoryFoundingOptions
{
    public const string SectionName = "TerritoryFounding";

    /// <summary>Liga a fundação automática (a primeira pessoa que confirma residência funda).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Moradores verificados que encerram a fundação.</summary>
    public int ResidentGoal { get; set; } = 10;

    /// <summary>Dias de curadoria provisória da pessoa fundadora.</summary>
    public int MaxDays { get; set; } = 90;

    /// <summary>Quantas pessoas a eleição de curadoria elege (as mais votadas).</summary>
    public int CuratorSeats { get; set; } = 3;

    /// <summary>
    /// Funções que o território já tem ligadas ao ser fundado (a curadoria desliga o que não quiser em
    /// Funções do território). Sem valor no deploy vale <see cref="BuiltInDefaultFeatures"/>.
    /// </summary>
    public FeatureFlag[]? DefaultFeatures { get; set; }

    /// <summary>
    /// Básico de um território vivo: avisos e eventos no feed, mercado, fotos nas publicações e conexões
    /// entre moradores. Chat e acesso remoto ficam a critério da curadoria.
    /// </summary>
    public static readonly IReadOnlyList<FeatureFlag> BuiltInDefaultFeatures = new[]
    {
        FeatureFlag.AlertPosts,
        FeatureFlag.EventPosts,
        FeatureFlag.MarketplaceEnabled,
        FeatureFlag.MediaImagesEnabled,
        FeatureFlag.ConnectionsEnabled,
    };

    /// <summary>A lista efetiva: a do deploy, ou a padrão quando o deploy não informa.</summary>
    public IReadOnlyList<FeatureFlag> EffectiveDefaultFeatures =>
        DefaultFeatures is { Length: > 0 } configured ? configured : BuiltInDefaultFeatures;
}

/// <summary>Conferência de residência pela localização (seção <c>ResidencyGeo</c>).</summary>
public sealed class ResidencyGeoOptions
{
    public const string SectionName = "ResidencyGeo";

    /// <summary>Raio (km) usado quando o território não tem contorno nem raio próprio.</summary>
    public double DefaultRadiusKm { get; set; } = 5.0;
}
