using System.Globalization;
using System.Text;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Geo;
using Arah.Domain.Territories;
using Microsoft.Extensions.Logging;

namespace Arah.Application.Services;

/// <summary>Raio de um bairro novo quando o mapa não tem o contorno dele.</summary>
public sealed class TerritoryEntryOptions
{
    public const string SectionName = "TerritoryEntry";

    public double NeighborhoodRadiusKm { get; set; } = 1.5;

    /// <summary>Até onde procurar territórios menores já cadastrados em volta do ponto.</summary>
    public double ExistingSearchRadiusKm { get; set; } = 30;
}

/// <summary>Território em que a pessoa entra e quem já está nele.</summary>
/// <param name="PeopleCount">Pessoas com vínculo antes desta (0 = ela é a primeira pessoa ali).</param>
/// <param name="ResidentCount">Moradores cadastrados (0 = ninguém mora ali pelo app ainda).</param>
public sealed record TerritoryEntryResult(
    Territory Territory,
    Territory? Municipality,
    bool IsNeighborhood,
    bool Created,
    int PeopleCount,
    int ResidentCount);

/// <summary>Resultado da busca por nome: um território ativo ou um município do IBGE ainda sem território.</summary>
public sealed record TerritoryPlaceMatch(
    Guid? TerritoryId,
    string Name,
    string? City,
    string? StateCode,
    int? IbgeCode,
    bool IsNeighborhood);

/// <summary>
/// Entrada direta no território (F14-entrada-por-bairro): o bairro onde a pessoa está, criado na hora
/// dentro do município se ainda não existe, sem aprovação; sem bairro, o município.
/// </summary>
public sealed class TerritoryEntryService
{
    private static readonly char[] Separators = { ' ', '-', '_', '/', '.', ',' };

    private readonly IMunicipalityTerritoryProvisioningService _municipalities;
    private readonly INeighborhoodResolver _neighborhoods;
    private readonly INeighborhoodTerritoryRepository _neighborhoodClaims;
    private readonly ITerritoryRepository _territories;
    private readonly TerritoryService _territoryService;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IIbgeMunicipalityDirectory? _directory;
    private readonly TerritoryEntryOptions _options;
    private readonly ILogger<TerritoryEntryService> _logger;

    public TerritoryEntryService(
        IMunicipalityTerritoryProvisioningService municipalities,
        INeighborhoodResolver neighborhoods,
        INeighborhoodTerritoryRepository neighborhoodClaims,
        ITerritoryRepository territories,
        TerritoryService territoryService,
        ITerritoryMembershipRepository memberships,
        ILogger<TerritoryEntryService> logger,
        TerritoryEntryOptions? options = null,
        IIbgeMunicipalityDirectory? directory = null)
    {
        _municipalities = municipalities;
        _neighborhoods = neighborhoods;
        _neighborhoodClaims = neighborhoodClaims;
        _territories = territories;
        _territoryService = territoryService;
        _memberships = memberships;
        _logger = logger;
        _options = options ?? new TerritoryEntryOptions();
        _directory = directory;
    }

    public async Task<TerritoryEntryResult?> ResolveAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var municipalityResult = await _municipalities.SuggestOrCreateAsync(latitude, longitude, null, null, cancellationToken);
        var municipality = municipalityResult is null
            ? null
            : await _territories.GetByIdAsync(municipalityResult.TerritoryId, cancellationToken);

        // 1. Já existe um território menor ativo que contém o ponto (bairro do Arah, mesmo antigo e sem pai).
        var existing = await FindInnerTerritoryAsync(latitude, longitude, municipality, cancellationToken);
        if (existing is not null)
        {
            return await WithCountsAsync(existing, municipality, isNeighborhood: true, created: false, cancellationToken);
        }

        if (municipality is null)
        {
            return null;
        }

        // 2. Bairro do mapa: o território dele, criado agora se preciso.
        var place = await _neighborhoods.ResolveAsync(latitude, longitude, cancellationToken);
        if (place is null || string.IsNullOrWhiteSpace(place.Name) || Slug(place.Name) == Slug(municipality.Name))
        {
            return await WithCountsAsync(municipality, municipality, isNeighborhood: false, created: false, cancellationToken);
        }

        var slug = Slug(place.Name);
        if (await _neighborhoodClaims.GetNeighborhoodTerritoryIdAsync(municipality.Id, slug, cancellationToken) is { } knownId &&
            await _territories.GetByIdAsync(knownId, cancellationToken) is { } known)
        {
            return known.Status == TerritoryStatus.Active
                ? await WithCountsAsync(known, municipality, isNeighborhood: true, created: false, cancellationToken)
                // Bairro desativado pela administração: a pessoa entra no município.
                : await WithCountsAsync(municipality, municipality, isNeighborhood: false, created: false, cancellationToken);
        }

        var polygon = place.BoundaryPolygon is { Count: >= 3 } p && TerritoryGeometry.IsInsidePolygon(p, latitude, longitude)
            ? p
            : null;
        var created = await _territoryService.CreateAsync(
            place.Name.Trim(),
            $"Bairro de {municipality.Name}. Contorno do OpenStreetMap quando existe.",
            municipality.City,
            municipality.State,
            polygon is null ? latitude : place.Latitude,
            polygon is null ? longitude : place.Longitude,
            cancellationToken,
            radiusKm: polygon is null ? _options.NeighborhoodRadiusKm : null,
            boundaryPolygon: polygon,
            status: TerritoryStatus.Active,
            parentTerritoryId: municipality.Id);
        if (!created.Success || created.Territory is null)
        {
            _logger.LogWarning("Falha ao criar o bairro {Name} em {Municipality}: {Error}", place.Name, municipality.Name, created.Error);
            return await WithCountsAsync(municipality, municipality, isNeighborhood: false, created: false, cancellationToken);
        }

        var territory = created.Territory;
        Guid owner;
        try
        {
            owner = await _neighborhoodClaims.ClaimNeighborhoodAsync(municipality.Id, slug, territory.Id, DateTime.UtcNow, cancellationToken);
        }
        catch
        {
            // Sem o vínculo, o bairro recém-criado não pode ficar ativo (viraria duplicado).
            await _territoryService.UpdateStatusAsync(territory.Id, TerritoryStatus.Inactive, CancellationToken.None);
            throw;
        }

        if (owner != territory.Id)
        {
            // Outra pessoa criou o mesmo bairro ao mesmo tempo: fica o dela.
            await _territoryService.UpdateStatusAsync(territory.Id, TerritoryStatus.Inactive, CancellationToken.None);
            var winner = await _territories.GetByIdAsync(owner, cancellationToken);
            return winner is { Status: TerritoryStatus.Active }
                ? await WithCountsAsync(winner, municipality, isNeighborhood: true, created: false, cancellationToken)
                : await WithCountsAsync(municipality, municipality, isNeighborhood: false, created: false, cancellationToken);
        }

        return await WithCountsAsync(territory, municipality, isNeighborhood: true, created: true, cancellationToken);
    }

    /// <summary>Busca por nome: territórios ativos e municípios do IBGE que ainda não são território.</summary>
    public async Task<IReadOnlyList<TerritoryPlaceMatch>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        var q = query?.Trim() ?? string.Empty;
        if (q.Length < 2) return Array.Empty<TerritoryPlaceMatch>();
        limit = Math.Clamp(limit, 1, 30);

        var territories = (await _territoryService.SearchAsync(q, null, null, cancellationToken))
            .Where(t => t.Status == TerritoryStatus.Active)
            .Take(limit)
            .ToList();
        var matches = territories
            .Select(t => new TerritoryPlaceMatch(t.Id, t.Name, t.City, t.State, null, IsNeighborhood(t)))
            .ToList();

        if (_directory is not null && matches.Count < limit)
        {
            var known = territories
                .Where(t => !IsNeighborhood(t))
                .Select(t => $"{Slug(t.City)}|{t.State.ToUpperInvariant()}")
                .ToHashSet();
            IReadOnlyList<IbgeMunicipality> municipalities;
            try
            {
                municipalities = await _directory.SearchAsync(q, limit, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Sem o IBGE, a busca segue com os territórios que já existem.
                _logger.LogWarning(ex, "Busca de municípios do IBGE falhou para {Query}", q);
                municipalities = Array.Empty<IbgeMunicipality>();
            }

            foreach (var m in municipalities)
            {
                if (matches.Count >= limit) break;
                if (known.Contains($"{Slug(m.Name)}|{m.StateCode.ToUpperInvariant()}")) continue;
                matches.Add(new TerritoryPlaceMatch(null, m.Name, m.Name, m.StateCode, m.IbgeCode, false));
            }
        }

        return matches;
    }

    /// <summary>Um bairro tem nome diferente do município (o território do município leva o nome dele).</summary>
    public static bool IsNeighborhood(Territory territory) =>
        territory.ParentTerritoryId is not null || Slug(territory.Name) != Slug(territory.City);

    /// <summary>Nome comparável: minúsculo, sem acento e sem pontuação ("Jardim São José" = "jardim-sao-jose").</summary>
    public static string Slug(string value)
    {
        var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        var slug = string.Join('-', builder.ToString().Split(Separators, StringSplitOptions.RemoveEmptyEntries));
        return slug.Length > 160 ? slug[..160] : slug;
    }

    private async Task<Territory?> FindInnerTerritoryAsync(
        double latitude,
        double longitude,
        Territory? municipality,
        CancellationToken cancellationToken)
    {
        var nearby = await _territories.NearbyAsync(latitude, longitude, _options.ExistingSearchRadiusKm, 200, cancellationToken);
        return nearby
            .Where(t => t.Status == TerritoryStatus.Active && t.Id != municipality?.Id && IsNeighborhood(t))
            // Só quem tem contorno ou raio próprio: sem isso não dá para dizer que o ponto está dentro.
            .Where(t => t.BoundaryPolygon is { Count: >= 3 } || t.RadiusKm is > 0)
            .Where(t => TerritoryGeometry.Contains(t, latitude, longitude, 0))
            .OrderBy(ApproxAreaKm2)
            .FirstOrDefault();
    }

    private static double ApproxAreaKm2(Territory t)
    {
        if (t.BoundaryPolygon is { Count: >= 3 } polygon)
        {
            // Área do retângulo que envolve o contorno: basta para escolher o menor.
            var latSpan = (polygon.Max(p => p.Latitude) - polygon.Min(p => p.Latitude)) * 111;
            var lngSpan = (polygon.Max(p => p.Longitude) - polygon.Min(p => p.Longitude)) * 111 * Math.Cos(t.Latitude * Math.PI / 180);
            return Math.Abs(latSpan * lngSpan);
        }

        var r = t.RadiusKm ?? 0;
        return Math.PI * r * r;
    }

    private async Task<TerritoryEntryResult> WithCountsAsync(
        Territory territory,
        Territory? municipality,
        bool isNeighborhood,
        bool created,
        CancellationToken cancellationToken)
    {
        var people = await _memberships.ListUserIdsByTerritoryAsync(territory.Id, null, cancellationToken);
        var residents = await _memberships.ListResidentUserIdsAsync(territory.Id, cancellationToken);
        return new TerritoryEntryResult(territory, municipality, isNeighborhood, created, people.Count, residents.Count);
    }
}
