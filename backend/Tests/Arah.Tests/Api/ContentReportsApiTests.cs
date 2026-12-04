using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Api.Contracts.Moderation;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Stays;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Modules.Moderation.Domain.Work;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Denúncia de conteúdo das funções da comunidade: só membro denuncia, não o próprio, sem duplicar;
/// a fila da curadoria mostra o que foi denunciado e o motivo; aprovada, o conteúdo sai do ar.
/// </summary>
public sealed class ContentReportsApiTests
{
    [Fact]
    public async Task ReportingAListing_GoesToCuration_WithWhatAndWhy_AndApprovalPausesIt()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var ct = CancellationToken.None;
        var host = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"host-{Guid.NewGuid()}");
        var neighbor = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"neighbor-{Guid.NewGuid()}");
        var outsider = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"outsider-{Guid.NewGuid()}");
        var territoryId = Guid.NewGuid();

        Guid listingId;
        using (var scope = factory.Services.CreateScope())
        {
            var memberships = scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>();
            foreach (var (userId, role) in new[] { (host.User.Id, MembershipRole.Resident), (neighbor.User.Id, MembershipRole.Visitor) })
            {
                await memberships.AddAsync(
                    new TerritoryMembership(Guid.NewGuid(), userId, territoryId, role,
                        role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None,
                        null, null, DateTime.UtcNow),
                    ct);
            }

            var created = await scope.ServiceProvider.GetRequiredService<StayService>().CreateListingAsync(host.User.Id, territoryId,
                new StayListingInput("Quarto suspeito", "Texto", StayKind.PrivateRoom, 2, 10000, 1, null, StayListingStatus.Active), ct);
            Assert.True(created.IsSuccess, created.Message);
            listingId = created.Value!.Listing.Id;
        }

        var url = $"api/v1/reports/content/stay-listing/{listingId}";
        var body = new ReportRequest("SPAM", "Anúncio repetido");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(url, body)).StatusCode);

        AuthTestHelper.SetupAuthenticatedClient(client, outsider.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(url, body)).StatusCode);

        AuthTestHelper.SetupAuthenticatedClient(client, host.Token);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(url, body)).StatusCode);

        AuthTestHelper.SetupAuthenticatedClient(client, neighbor.Token);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PostAsJsonAsync($"api/v1/reports/content/foguete/{listingId}", body)).StatusCode);
        var first = await client.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal("STAYLISTING", (await first.Content.ReadFromJsonAsync<ReportResponse>())!.TargetType);
        var again = await client.PostAsJsonAsync(url, body);
        Assert.True((await again.Content.ReadFromJsonAsync<ReportResponse>())!.IsDuplicate);

        using (var scope = factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var item = Assert.Single(await sp.GetRequiredService<IWorkItemRepository>()
                .ListAsync(WorkItemType.ModerationCase, null, territoryId, ct));
            using var payload = JsonDocument.Parse(item.PayloadJson!);
            Assert.Equal("STAYLISTING", payload.RootElement.GetProperty("targetType").GetString());
            Assert.Equal("SPAM", payload.RootElement.GetProperty("reason").GetString());
            Assert.Equal("Quarto suspeito", payload.RootElement.GetProperty("targetLabel").GetString());

            var decided = await sp.GetRequiredService<ModerationCaseService>()
                .DecideAsync(item.Id, host.User.Id, WorkItemOutcome.Approved, "procede", ct);
            Assert.True(decided.IsSuccess, decided.Error);
            Assert.Equal(StayListingStatus.Paused, (await sp.GetRequiredService<IStayRepository>().GetListingAsync(listingId, ct))!.Status);
        }
    }

    [Fact]
    public async Task ApprovedReportOnAGroupBuy_CancelsItThroughTheNormalPath()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var ct = CancellationToken.None;
        var organizer = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"org-{Guid.NewGuid()}");
        var neighbor = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"nb-{Guid.NewGuid()}");
        var territoryId = Guid.NewGuid();

        Guid groupBuyId;
        using (var scope = factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var memberships = sp.GetRequiredService<ITerritoryMembershipRepository>();
            foreach (var userId in new[] { organizer.User.Id, neighbor.User.Id })
            {
                await memberships.AddAsync(
                    new TerritoryMembership(Guid.NewGuid(), userId, territoryId, MembershipRole.Resident,
                        ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow),
                    ct);
            }

            var groupBuys = sp.GetRequiredService<GroupBuyService>();
            var created = await groupBuys.CreateAsync(organizer.User.Id,
                new CreateGroupBuyInput(territoryId, "Café duvidoso", null, "kg", 10,
                    new[] { new Arah.Domain.GroupBuys.GroupBuyTier(1, 1000) }, DateTime.UtcNow.AddDays(3)), ct);
            Assert.True(created.IsSuccess, created.Message);
            groupBuyId = created.Value!.Summary.GroupBuy.Id;
            Assert.True((await groupBuys.JoinAsync(neighbor.User.Id, groupBuyId, 1, ct)).IsSuccess);
        }

        AuthTestHelper.SetupAuthenticatedClient(client, neighbor.Token);
        var report = await client.PostAsJsonAsync($"api/v1/reports/content/group-buy/{groupBuyId}", new ReportRequest("OTHER", null));
        Assert.Equal(HttpStatusCode.Created, report.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var item = Assert.Single(await sp.GetRequiredService<IWorkItemRepository>()
                .ListAsync(WorkItemType.ModerationCase, null, territoryId, ct));
            var decided = await sp.GetRequiredService<ModerationCaseService>()
                .DecideAsync(item.Id, neighbor.User.Id, WorkItemOutcome.Approved, null, ct);
            Assert.True(decided.IsSuccess, decided.Error);
            var groupBuy = await sp.GetRequiredService<IGroupBuyRepository>().GetByIdAsync(groupBuyId, ct);
            Assert.Equal(Arah.Domain.GroupBuys.GroupBuyStatus.Cancelled, groupBuy!.Status);
        }
    }
}
