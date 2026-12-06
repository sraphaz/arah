using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Journeys.Onboarding;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Geo;
using Arah.Domain.Territories;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Entrada direta pelo bairro pela API (journeys/onboarding/locate e search-places), com o OSM e o IBGE
/// trocados por respostas fixas: sem token 401, coordenada inválida 400, bairro novo 200, sem território 404,
/// e a busca devolvendo território e cidade do IBGE.
/// </summary>
public sealed class TerritoryEntryApiTests
{
    private static readonly Territory City = new(Guid.NewGuid(), null, "São Sebastião", "Município", TerritoryStatus.Active,
        "São Sebastião", "SP", -23.1, -44.9, DateTime.UtcNow, null, new[]
        {
            new TerritoryBoundaryPoint(-23.0, -45.0),
            new TerritoryBoundaryPoint(-23.0, -44.8),
            new TerritoryBoundaryPoint(-23.2, -44.8),
            new TerritoryBoundaryPoint(-23.2, -45.0)
        });

    private sealed class FixedMunicipality : IMunicipalityTerritoryProvisioningService
    {
        public Task<MunicipalityTerritoryProvisioningResult?> SuggestOrCreateAsync(
            double latitude, double longitude, string? city, string? stateCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(TerritoryGeometry.Contains(City, latitude, longitude, 0)
                ? MunicipalityTerritoryProvisioningResult.FromTerritory(City, 0, created: false, ibgeCode: 3550704)
                : null);
    }

    private sealed class FixedNeighborhood : INeighborhoodResolver
    {
        public Task<NeighborhoodPlace?> ResolveAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
            Task.FromResult<NeighborhoodPlace?>(new NeighborhoodPlace("Juquehy", latitude, longitude, null));
    }

    private sealed class FixedDirectory : IIbgeMunicipalityDirectory
    {
        public Task<IReadOnlyList<IbgeMunicipality>> SearchAsync(string query, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<IbgeMunicipality>>(new[] { new IbgeMunicipality(3110301, "Juquiá", "SP") });
    }

    [Fact]
    public async Task LocateAndSearch_ThroughTheApi()
    {
        using var baseFactory = new ApiFactory();
        using var factory = baseFactory.WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            s.AddScoped<IMunicipalityTerritoryProvisioningService, FixedMunicipality>();
            s.AddSingleton<INeighborhoodResolver, FixedNeighborhood>();
            s.AddSingleton<IIbgeMunicipalityDirectory, FixedDirectory>();
        }));
        using var client = factory.CreateClient();
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ITerritoryRepository>().AddAsync(City, CancellationToken.None);
        }

        const string locate = "api/v2/journeys/onboarding/locate";
        const string search = "api/v2/journeys/onboarding/search-places?q=Juq";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(locate, new LocateTerritoryRequest(-23.01, -44.99))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(search)).StatusCode);

        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", $"entry-{Guid.NewGuid()}");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(locate, new LocateTerritoryRequest(91, -44.99))).StatusCode);

        var entered = await client.PostAsJsonAsync(locate, new LocateTerritoryRequest(-23.01, -44.99));
        Assert.Equal(HttpStatusCode.OK, entered.StatusCode);
        var body = await entered.Content.ReadFromJsonAsync<LocateTerritoryResponse>();
        Assert.Equal("Juquehy", body!.Name);
        Assert.True(body.IsNeighborhood);
        Assert.True(body.Created);
        Assert.Equal(City.Id, body.MunicipalityId);
        Assert.Equal(0, body.PeopleCount);

        // Fora de qualquer município conhecido: 404 (o app oferece a busca pelo nome).
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(locate, new LocateTerritoryRequest(-10, -50))).StatusCode);

        var found = await client.GetFromJsonAsync<SearchPlacesResponse>(search);
        Assert.Contains(found!.Items, i => i.TerritoryId == body.TerritoryId && i.IsNeighborhood);
        Assert.Contains(found.Items, i => i.TerritoryId == null && i.IbgeCode == 3110301 && i.State == "SP");
    }
}
