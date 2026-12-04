using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Fiscal;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.Shared;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>KYC comercial pela API: pacote fiscal ativo, cadastro só da dona, conferência da administração e o gate de pagamentos.</summary>
public sealed class MerchantFiscalProfileApiTests
{
    // AC-62a-4
    [Fact]
    public async Task FiscalProfile_OwnerOnly_ReviewedByAdmins_AndGatesPayments()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = TestIds.Territory2;

        var admin = await AuthTestHelper.LoginForTokenAsync(client, "google", "admin-external");
        AuthTestHelper.SetAuthHeader(client, admin);
        (await client.PutAsJsonAsync($"api/v1/territories/{territoryId}/payment-methods",
            new UpsertTerritoryPaymentMethodsRequest(new[] { "Pix" }, "mock-psp"))).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync($"api/v1/territories/{territoryId}/fiscal-pack",
            new UpsertTerritoryFiscalPackBindingRequest("brazil.v1", "Active", "3550308"))).EnsureSuccessStatusCode();

        var owner = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"kyc-owner-{Guid.NewGuid()}");
        var stranger = await AuthTestHelper.LoginForTokenAsync(client, "google", $"kyc-other-{Guid.NewGuid()}");
        var store = new Store(Guid.NewGuid(), territoryId, owner.User.Id, "Peixaria da Marta", null, StoreStatus.Active, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow);
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IStoreRepository>().AddAsync(store, CancellationToken.None);
        }

        var url = $"api/v1/stores/{store.Id}/fiscal-profile";
        AuthTestHelper.SetAuthHeader(client, owner.Token);
        var status = await client.GetFromJsonAsync<MerchantFiscalStatusResponse>(url);
        Assert.True(status!.Required);
        Assert.False(status.CanSell);
        Assert.Equal("3550308", status.DefaultMunicipalityIbge);

        // Sem cadastro aprovado, pagamentos não ligam.
        var payments = await client.PostAsJsonAsync($"api/v1/stores/{store.Id}/payments/enable", new { enabled = true });
        Assert.Equal(HttpStatusCode.BadRequest, payments.StatusCode);
        Assert.Contains("fiscal", await payments.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(url,
            new SubmitMerchantFiscalProfileRequest("Rg", "529.982.247-25", "Marta Souza", null, "PessoaFisica", null))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(url,
            new SubmitMerchantFiscalProfileRequest("Cpf", "529.982.247-26", "Marta Souza", null, "PessoaFisica", null))).StatusCode);
        var sent = await client.PutAsJsonAsync(url,
            new SubmitMerchantFiscalProfileRequest("Cpf", "529.982.247-25", "Marta Souza", null, "PessoaFisica", null));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        Assert.Equal("Pending", (await sent.Content.ReadFromJsonAsync<MerchantFiscalStatusResponse>())!.Profile!.KycStatus);

        // Outra pessoa não vê o documento da loja, nem confere.
        AuthTestHelper.SetAuthHeader(client, stranger);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("api/v1/admin/merchant-fiscal-profiles")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"api/v1/admin/merchant-fiscal-profiles/{store.Id}/approve",
            new ApproveMerchantFiscalProfileRequest(1))).StatusCode);

        AuthTestHelper.SetAuthHeader(client, admin);
        var queue = await client.GetFromJsonAsync<List<MerchantFiscalReviewItemResponse>>("api/v1/admin/merchant-fiscal-profiles?status=Pending");
        var item = Assert.Single(queue!, i => i.StoreId == store.Id);
        Assert.Equal("Peixaria da Marta", item.StoreName);
        var revision = item.Profile.Revision;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(
            $"api/v1/admin/merchant-fiscal-profiles/{store.Id}/reject", new RejectMerchantFiscalProfileRequest("", revision))).StatusCode);
        // Versão que não é a enviada: 409.
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(
            $"api/v1/admin/merchant-fiscal-profiles/{store.Id}/approve", new ApproveMerchantFiscalProfileRequest(revision + 1))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"api/v1/admin/merchant-fiscal-profiles/{store.Id}/approve", new ApproveMerchantFiscalProfileRequest(revision))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(
            $"api/v1/admin/merchant-fiscal-profiles/{store.Id}/approve", new ApproveMerchantFiscalProfileRequest(revision))).StatusCode);

        AuthTestHelper.SetAuthHeader(client, owner.Token);
        var approved = await client.GetFromJsonAsync<MerchantFiscalStatusResponse>(url);
        Assert.True(approved!.CanSell);
        Assert.Equal("Approved", approved.Profile!.KycStatus);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"api/v1/stores/{Guid.NewGuid()}/fiscal-profile")).StatusCode);
    }
}
