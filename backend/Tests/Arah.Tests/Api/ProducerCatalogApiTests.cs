using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Common;
using Arah.Api.Contracts.Marketplace;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>"Produzo aqui" pela API (AC-F17-19): quem cuida da loja marca, e a edição da loja não apaga a marca.</summary>
public sealed class ProducerCatalogApiTests
{
    [Fact]
    public async Task WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync($"api/v1/stores/producers?territoryId={Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PutAsJsonAsync($"api/v1/stores/{Guid.NewGuid()}/produces-locally", new { enabled = true })).StatusCode);
    }

    [Fact]
    public async Task TheOwner_EntersAndLeavesTheCatalog_AndEditingTheStoreKeepsTheMark()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        var owner = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"producer-{Guid.NewGuid()}");
        var stranger = await AuthTestHelper.LoginForTokenAsync(client, "google", $"other-{Guid.NewGuid()}");
        var now = DateTime.UtcNow;
        var store = new Store(Guid.NewGuid(), territoryId, owner.User.Id, "Horta da Lúcia", null, StoreStatus.Active, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now);
        var tomato = new StoreItem(Guid.NewGuid(), territoryId, store.Id, ItemType.Product, "Tomate", null, null, null,
            ItemPricingType.Fixed, 12, "BRL", "kg", null, null, ItemStatus.Active, now, now);
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IStoreRepository>().AddAsync(store, CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IStoreItemRepository>().AddAsync(tomato, CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>().AddAsync(
                new TerritoryMembership(Guid.NewGuid(), owner.User.Id, territoryId, MembershipRole.Resident,
                    ResidencyVerification.None, null, null, now), CancellationToken.None);
        }
        SetMarket(on: true);

        var mark = $"api/v1/stores/{store.Id}/produces-locally";
        AuthTestHelper.SetAuthHeader(client, stranger);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(mark, new { enabled = true })).StatusCode);

        AuthTestHelper.SetAuthHeader(client, owner.Token);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"api/v1/stores/{Guid.NewGuid()}/produces-locally", new { enabled = true })).StatusCode);
        Assert.Empty(await ProducersAsync());

        (await client.PutAsJsonAsync(mark, new { enabled = true })).EnsureSuccessStatusCode();
        // Como um app antigo, que não conhece a marca.
        var edited = await client.PatchAsJsonAsync($"api/v1/stores/{store.Id}", new { displayName = "Horta da Dona Lúcia" });
        Assert.True((await edited.Content.ReadFromJsonAsync<StoreResponse>())!.ProducesLocally);
        var producer = Assert.Single(await ProducersAsync());
        Assert.Equal("Horta da Dona Lúcia", producer.StoreName);
        Assert.Equal("Tomate", Assert.Single(producer.Products).Title);

        // O carrinho mostra a mesma loja, com a mesma marca.
        var added = await client.PostAsJsonAsync("api/v1/cart/items", new AddCartItemRequest(territoryId, tomato.Id, 1, null));
        Assert.True((await added.Content.ReadFromJsonAsync<CartItemResponse>())!.Store.ProducesLocally);

        (await client.PutAsJsonAsync(mark, new { enabled = false })).EnsureSuccessStatusCode();
        Assert.Empty(await ProducersAsync());

        // Com o mercado desligado, nem o catálogo nem a marca respondem.
        SetMarket(on: false);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(mark, new { enabled = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"api/v1/stores/producers?territoryId={territoryId}")).StatusCode);

        void SetMarket(bool on)
        {
            using var scope = factory.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<IFeatureFlagService>().SetEnabledFlags(
                territoryId, on ? new[] { FeatureFlag.MarketplaceEnabled } : Array.Empty<FeatureFlag>());
            scope.ServiceProvider.GetRequiredService<FeatureFlagCacheService>().InvalidateFlags(territoryId);
        }

        async Task<IReadOnlyList<LocalProducerResponse>> ProducersAsync() =>
            (await client.GetFromJsonAsync<PagedResponse<LocalProducerResponse>>($"api/v1/stores/producers?territoryId={territoryId}"))!.Items;
    }
}
