using System.Text.Json;
using Arah.Application.Interfaces.Geo;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Infrastructure.Geo;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Entrada direta no território do bairro (F14-entrada-por-bairro): bairro existente, bairro novo como
/// filho do município, sem duplicar, município quando não há bairro, quem já está ali e a busca por nome.
/// </summary>
public sealed class TerritoryEntryServiceTests
{
    // Município de ~20 km; o ponto fica perto do canto noroeste.
    private static readonly IReadOnlyList<TerritoryBoundaryPoint> CitySquare = new[]
    {
        new TerritoryBoundaryPoint(-23.0, -45.0),
        new TerritoryBoundaryPoint(-23.0, -44.8),
        new TerritoryBoundaryPoint(-23.2, -44.8),
        new TerritoryBoundaryPoint(-23.2, -45.0)
    };

    private static readonly IReadOnlyList<TerritoryBoundaryPoint> BairroSquare = new[]
    {
        new TerritoryBoundaryPoint(-23.0, -45.0),
        new TerritoryBoundaryPoint(-23.0, -44.98),
        new TerritoryBoundaryPoint(-23.02, -44.98),
        new TerritoryBoundaryPoint(-23.02, -45.0)
    };

    private const double Lat = -23.01;
    private const double Lng = -44.99;

    private sealed class FakeMunicipalities : IMunicipalityTerritoryProvisioningService
    {
        public Territory? Municipality { get; set; }
        public bool Fails { get; set; }

        public Task<MunicipalityTerritoryProvisioningResult?> SuggestOrCreateAsync(
            double latitude, double longitude, string? city, string? stateCode, CancellationToken cancellationToken = default) =>
            Fails ? throw new HttpRequestException("IBGE fora do ar") : Task.FromResult(Municipality is null
                ? null
                : MunicipalityTerritoryProvisioningResult.FromTerritory(Municipality, 0, created: false, ibgeCode: 3550704));
    }

    private sealed class FakeNeighborhoods : INeighborhoodResolver
    {
        public NeighborhoodPlace? Place { get; set; }
        public bool Fails { get; set; }

        public Task<NeighborhoodPlace?> ResolveAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
            Fails ? throw new TaskCanceledException("Nominatim: tempo esgotado") : Task.FromResult(Place);
    }

    private sealed class FakeDirectory : IIbgeMunicipalityDirectory
    {
        public Task<IReadOnlyList<IbgeMunicipality>> SearchAsync(string query, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<IbgeMunicipality>>(new[]
            {
                new IbgeMunicipality(3550704, "São Sebastião", "SP"),
                new IbgeMunicipality(5300108, "São Sebastião do Paraíso", "MG")
            });
    }

    private sealed record Fixture(
        TerritoryEntryService Service,
        InMemorySharedStore Shared,
        FakeMunicipalities Municipalities,
        FakeNeighborhoods Neighborhoods,
        InMemoryTerritoryMembershipRepository Memberships,
        Territory City);

    private static Fixture Create()
    {
        var shared = new InMemorySharedStore();
        var city = new Territory(Guid.NewGuid(), null, "São Sebastião", "Município", TerritoryStatus.Active, "São Sebastião", "SP",
            -23.1, -44.9, DateTime.UtcNow, null, CitySquare);
        shared.Territories.Add(city);
        var territories = new InMemoryTerritoryRepository(shared);
        var municipalities = new FakeMunicipalities { Municipality = city };
        var neighborhoods = new FakeNeighborhoods();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var service = new TerritoryEntryService(
            municipalities,
            neighborhoods,
            new InMemoryTerritoryFoundingRepository(shared),
            territories,
            new TerritoryService(territories, new InMemoryUnitOfWork()),
            memberships,
            NullLogger<TerritoryEntryService>.Instance,
            new TerritoryEntryOptions(),
            new FakeDirectory());
        return new Fixture(service, shared, municipalities, neighborhoods, memberships, city);
    }

    [Fact]
    public async Task InsideAnExistingNeighborhood_EntersIt()
    {
        var f = Create();
        // Bairro antigo do piloto: sem pai, com contorno próprio.
        var camburi = new Territory(Guid.NewGuid(), null, "Camburi", null, TerritoryStatus.Active, "São Sebastião", "SP",
            -23.01, -44.99, DateTime.UtcNow, null, BairroSquare);
        f.Shared.Territories.Add(camburi);
        f.Neighborhoods.Place = new NeighborhoodPlace("Outro nome", Lat, Lng, null);

        var result = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(camburi.Id, result!.Territory.Id);
        Assert.True(result.IsNeighborhood);
        Assert.False(result.Created);
        Assert.Null(result.Municipality); // bairro antigo, sem pai

        // OSM e IBGE fora do ar: quem está num bairro conhecido entra mesmo assim.
        f.Municipalities.Fails = true;
        f.Neighborhoods.Fails = true;
        var offline = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);
        Assert.Equal(camburi.Id, offline!.Territory.Id);
    }

    [Fact]
    public async Task NewNeighborhood_BecomesAnActiveChildOfTheMunicipality()
    {
        var f = Create();
        f.Neighborhoods.Place = new NeighborhoodPlace("Juquehy", -23.01, -44.99, BairroSquare);

        var withPolygon = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);

        Assert.NotNull(withPolygon);
        Assert.True(withPolygon!.Created);
        Assert.True(withPolygon.IsNeighborhood);
        Assert.Equal("Juquehy", withPolygon.Territory.Name);
        Assert.Equal(TerritoryStatus.Active, withPolygon.Territory.Status);
        Assert.Equal(f.City.Id, withPolygon.Territory.ParentTerritoryId);
        Assert.Equal("São Sebastião", withPolygon.Territory.City);
        Assert.Equal(BairroSquare.Count, withPolygon.Territory.BoundaryPolygon!.Count);

        // Sem contorno no mapa: raio padrão em volta do ponto.
        var g = Create();
        g.Neighborhoods.Place = new NeighborhoodPlace("Boiçucanga", Lat, Lng, null);
        var withRadius = await g.Service.ResolveAsync(Lat, Lng, CancellationToken.None);
        Assert.True(withRadius!.Created);
        Assert.Null(withRadius.Territory.BoundaryPolygon);
        Assert.Equal(new TerritoryEntryOptions().NeighborhoodRadiusKm, withRadius.Territory.RadiusKm);
    }

    [Fact]
    public async Task SameNeighborhood_NeverBecomesTwoTerritories()
    {
        var f = Create();
        f.Neighborhoods.Place = new NeighborhoodPlace("Barra do Sahy", Lat, Lng, null);
        var first = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);

        // Mesmo bairro escrito de outro jeito, num ponto fora do raio do primeiro.
        f.Neighborhoods.Place = new NeighborhoodPlace("barra do  SAHY", -23.15, -44.85, null);
        var second = await f.Service.ResolveAsync(-23.15, -44.85, CancellationToken.None);

        Assert.Equal(first!.Territory.Id, second!.Territory.Id);
        Assert.False(second.Created);
        Assert.Single(f.Shared.Territories, t => t.Name == "Barra do Sahy");
        // A reserva aponta para o território criado: o id foi reservado antes de ele existir.
        Assert.Equal(first.Territory.Id, f.Shared.NeighborhoodTerritories[(f.City.Id, "barra-do-sahy")]);
        Assert.Equal("barra-do-sahy", TerritoryEntryService.Slug("Barra do Sahy"));
        Assert.Equal("jardim-sao-jose", TerritoryEntryService.Slug("Jardim São José"));
    }

    [Fact]
    public async Task NewNeighborhoods_ArePerPersonLimited()
    {
        var f = Create();
        var person = Guid.NewGuid();
        var limit = new TerritoryEntryOptions().MaxNewNeighborhoodsPerUserPerDay;
        // Pontos distantes entre si (fora do raio de 1,5 km um do outro), cada um um bairro novo.
        for (var i = 0; i < limit; i++)
        {
            var lat = -23.01 - i * 0.04;
            f.Neighborhoods.Place = new NeighborhoodPlace($"Bairro {i}", lat, Lng, null);
            var created = await f.Service.ResolveAsync(lat, Lng, CancellationToken.None, person);
            Assert.True(created!.Created);
        }

        // Passou do limite: entra no município, sem criar outro bairro.
        f.Neighborhoods.Place = new NeighborhoodPlace("Bairro demais", -23.18, Lng, null);
        var blocked = await f.Service.ResolveAsync(-23.18, Lng, CancellationToken.None, person);
        Assert.Equal(f.City.Id, blocked!.Territory.Id);
        Assert.DoesNotContain(f.Shared.Territories, t => t.Name == "Bairro demais");

        // Outra pessoa ainda cria.
        var other = await f.Service.ResolveAsync(-23.18, Lng, CancellationToken.None, Guid.NewGuid());
        Assert.True(other!.Created);
    }

    [Fact]
    public async Task WithoutNeighborhood_EntersTheMunicipality()
    {
        var f = Create();
        f.Neighborhoods.Place = null;
        var rural = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);
        Assert.Equal(f.City.Id, rural!.Territory.Id);
        Assert.False(rural.IsNeighborhood);

        // O "bairro" do mapa é a própria cidade: também é o município.
        f.Neighborhoods.Place = new NeighborhoodPlace("Sao Sebastiao", Lat, Lng, null);
        var sameName = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);
        Assert.Equal(f.City.Id, sameName!.Territory.Id);

        // OSM fora do ar depois de achar o município: entra no município.
        f.Neighborhoods.Fails = true;
        var osmDown = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);
        Assert.Equal(f.City.Id, osmDown!.Territory.Id);
        f.Neighborhoods.Fails = false;

        f.Municipalities.Municipality = null;
        f.Neighborhoods.Place = new NeighborhoodPlace("Juquehy", Lat, Lng, null);
        Assert.Null(await f.Service.ResolveAsync(-10, -50, CancellationToken.None));

        // IBGE fora do ar e nenhum bairro conhecido: não resolve (o app oferece a busca).
        f.Municipalities.Fails = true;
        Assert.Null(await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None));
    }

    [Fact]
    public async Task ReportsPeopleAndResidentsAlreadyThere()
    {
        var f = Create();
        f.Neighborhoods.Place = null;
        var empty = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);
        Assert.Equal(0, empty!.PeopleCount);
        Assert.Equal(0, empty.ResidentCount);

        await f.Memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), Guid.NewGuid(), f.City.Id, MembershipRole.Visitor,
            ResidencyVerification.None, null, null, DateTime.UtcNow), CancellationToken.None);
        var resident = new TerritoryMembership(Guid.NewGuid(), Guid.NewGuid(), f.City.Id, MembershipRole.Resident,
            ResidencyVerification.None, null, null, DateTime.UtcNow);
        resident.AddGeoVerification(DateTime.UtcNow);
        await f.Memberships.AddAsync(resident, CancellationToken.None);
        // Morador cadastrado sem verificação também conta como morador.
        await f.Memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), Guid.NewGuid(), f.City.Id, MembershipRole.Resident,
            ResidencyVerification.None, null, null, DateTime.UtcNow), CancellationToken.None);

        var withPeople = await f.Service.ResolveAsync(Lat, Lng, CancellationToken.None);
        Assert.Equal(3, withPeople!.PeopleCount);
        Assert.Equal(2, withPeople.ResidentCount);
    }

    [Fact]
    public async Task Search_ReturnsTerritoriesAndMunicipalities()
    {
        var f = Create();
        var bairro = new Territory(Guid.NewGuid(), f.City.Id, "São Francisco", null, TerritoryStatus.Active, "São Sebastião", "SP",
            -23.05, -44.95, DateTime.UtcNow, 1.5);
        f.Shared.Territories.Add(bairro);
        f.Shared.Territories.Add(new Territory(Guid.NewGuid(), null, "São Velho", null, TerritoryStatus.Inactive, "X", "SP",
            -23.05, -44.95, DateTime.UtcNow, 1.5));

        var results = await f.Service.SearchAsync("São", 10, CancellationToken.None);

        // Territórios ativos primeiro; o município que já é território não se repete; o outro vem do IBGE.
        Assert.Contains(results, r => r.TerritoryId == f.City.Id && !r.IsNeighborhood);
        Assert.Contains(results, r => r.TerritoryId == bairro.Id && r.IsNeighborhood);
        Assert.DoesNotContain(results, r => r.Name == "São Velho");
        Assert.DoesNotContain(results, r => r.TerritoryId is null && r.Name == "São Sebastião");
        Assert.Contains(results, r => r.TerritoryId is null && r.IbgeCode == 5300108 && r.StateCode == "MG");
        Assert.Empty(await f.Service.SearchAsync("S", 10, CancellationToken.None));
    }

    [Fact]
    public void Nominatim_ReadsTheNeighborhoodAndItsBoundary()
    {
        using var suburb = JsonDocument.Parse("""
            {"addresstype":"suburb","name":"Camburi","lat":"-23.77","lon":"-45.65",
             "geojson":{"type":"Polygon","coordinates":[[[-45.66,-23.76],[-45.64,-23.76],[-45.64,-23.78],[-45.66,-23.78],[-45.66,-23.76]]]}}
            """);
        var place = NominatimNeighborhoodResolver.Parse(suburb.RootElement, -23.77, -45.65);
        Assert.Equal("Camburi", place!.Name);
        Assert.Equal(5, place.BoundaryPolygon!.Count);
        Assert.Equal(-23.76, place.BoundaryPolygon[0].Latitude);
        Assert.Equal(-45.66, place.BoundaryPolygon[0].Longitude);

        using var city = JsonDocument.Parse("""
            {"addresstype":"city","name":"São Sebastião","address":{"neighbourhood":"Centro","city":"São Sebastião"}}
            """);
        var fromAddress = NominatimNeighborhoodResolver.Parse(city.RootElement, -23.8, -45.4);
        Assert.Equal("Centro", fromAddress!.Name);
        Assert.Null(fromAddress.BoundaryPolygon);

        using var rural = JsonDocument.Parse("""{"addresstype":"city","name":"São Sebastião","address":{"city":"São Sebastião"}}""");
        Assert.Null(NominatimNeighborhoodResolver.Parse(rural.RootElement, -23.8, -45.4));
    }
}
