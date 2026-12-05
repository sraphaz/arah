using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Payout;
using Arah.Tests.Shared;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Gestão financeira do território: a curadoria nomeia um morador, que passa a ver as finanças do território
/// (resumo, consolidado, saldo, configuração de repasses) sem ser administrador do sistema; ao sair, perde o acesso.
/// </summary>
public sealed class TerritoryFinanceControllerTests
{
    private static readonly Guid Territory = TestIds.Territory2; // morador e curadoria semeados aqui

    private static async Task<HttpClient> ClientAsAsync(ApiFactory factory, string externalId)
    {
        var client = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(client, await AuthTestHelper.LoginForTokenAsync(client, "google", externalId));
        return client;
    }

    [Fact]
    public async Task CuratorAppointsAResident_WhoThenSeesTheFinances_UntilLeaving()
    {
        using var factory = new ApiFactory();
        using var resident = await ClientAsAsync(factory, "resident-external");
        using var curator = await ClientAsAsync(factory, "curator-external");
        var finance = $"api/v1/territories/{Territory}/finance";
        var consolidated = $"api/v1/territories/{Territory}/payouts/consolidated?from=2026-01-01T00:00:00Z&to=2026-12-31T00:00:00Z";

        // Antes: o morador não vê nem nomeia.
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync(finance)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync(consolidated)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync($"{finance}/managers/candidates")).StatusCode);

        // A curadoria acha o morador e nomeia.
        var candidates = await curator.GetFromJsonAsync<List<FinanceCandidateResponse>>($"{finance}/managers/candidates?q=");
        Assert.Contains(candidates!, c => c.UserId == TestIds.ResidentUser);
        var appoint = await curator.PostAsJsonAsync($"{finance}/managers", new AppointFinanceManagerRequest(TestIds.ResidentUser));
        Assert.Equal(HttpStatusCode.OK, appoint.StatusCode);
        var team = await appoint.Content.ReadFromJsonAsync<TerritoryFinanceTeamResponse>();
        Assert.Contains(team!.Managers, m => m.UserId == TestIds.ResidentUser);
        Assert.True(team.CanManageTeam);

        // Nomear de novo: 409.
        Assert.Equal(HttpStatusCode.Conflict,
            (await curator.PostAsJsonAsync($"{finance}/managers", new AppointFinanceManagerRequest(TestIds.ResidentUser))).StatusCode);

        // Agora o morador vê o resumo, o consolidado e a configuração de repasses (sem poder nomear).
        var overview = await resident.GetAsync(finance);
        Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
        var body = await overview.Content.ReadFromJsonAsync<TerritoryFinanceOverviewResponse>();
        Assert.False(body!.CanManageTeam);
        Assert.Equal(HttpStatusCode.OK, (await resident.GetAsync(consolidated)).StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, (await resident.GetAsync($"api/v1/territories/{Territory}/platform-financial/balance")).StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, (await resident.GetAsync($"api/v1/territories/{Territory}/payout-config")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await resident.PostAsJsonAsync($"{finance}/managers", new AppointFinanceManagerRequest(TestIds.CuratorUser))).StatusCode);

        // O morador sai por conta própria e perde o acesso.
        Assert.Equal(HttpStatusCode.OK, (await resident.DeleteAsync($"{finance}/managers/{TestIds.ResidentUser}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync(finance)).StatusCode);
    }

    [Fact]
    public async Task OnlyVerifiedResidentsCanBeAppointed_CuratorsDoNotSeeTheNumbers_AndPeriodsAreChecked()
    {
        using var factory = new ApiFactory();
        using var curator = await ClientAsAsync(factory, "curator-external");
        var finance = $"api/v1/territories/{Territory}/finance";

        Assert.Equal(HttpStatusCode.BadRequest,
            (await curator.PostAsJsonAsync($"{finance}/managers", new AppointFinanceManagerRequest(Guid.NewGuid()))).StatusCode);
        // A curadoria nomeia, mas só a gestão financeira (ou o administrador) vê os números.
        Assert.Equal(HttpStatusCode.Forbidden, (await curator.GetAsync(finance)).StatusCode);
        using var admin = await ClientAsAsync(factory, "admin-external");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{finance}?days=0")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{finance}?days=7")).StatusCode);
    }
}
