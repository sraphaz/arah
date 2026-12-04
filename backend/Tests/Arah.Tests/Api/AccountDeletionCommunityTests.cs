using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Application.Services.Payments;
using Arah.Domain.Deliveries;
using Arah.Domain.Demands;
using Arah.Domain.Financial;
using Arah.Domain.GroupBuys;
using Arah.Domain.Membership;
using Arah.Domain.Stays;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Exclusão de conta e exportação (LGPD) cobrem as funções da comunidade: a conta de recebimento
/// some, o que estava em andamento é encerrado com as regras de cada função, e a exportação traz tudo.
/// Usa o contêiner real da API (as mesmas dependências de produção, em memória).
/// </summary>
public sealed class AccountDeletionCommunityTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Setup(ApiFactory Factory, HttpClient Client, Guid TerritoryId, Guid Leaving, Guid Neighbor);

    private static async Task<Setup> CreateAsync()
    {
        var factory = new ApiFactory();
        var client = factory.CreateClient();
        var leaving = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"leaving-{Guid.NewGuid()}");
        var neighbor = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"neighbor-{Guid.NewGuid()}");
        AuthTestHelper.SetupAuthenticatedClient(client, leaving.Token);
        var territoryId = Guid.NewGuid();

        using var scope = factory.Services.CreateScope();
        var memberships = scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>();
        foreach (var userId in new[] { leaving.User.Id, neighbor.User.Id })
        {
            await memberships.AddAsync(
                new TerritoryMembership(Guid.NewGuid(), userId, territoryId, MembershipRole.Resident,
                    ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow),
                CancellationToken.None);
        }

        return new Setup(factory, client, territoryId, leaving.User.Id, neighbor.User.Id);
    }

    private static T Ok<T>(CommunityResult<T> result)
    {
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    [Fact]
    public async Task DeletingTheAccount_RemovesReceivingAccount_AndClosesWhatWasOpen()
    {
        var s = await CreateAsync();
        using var _ = s.Factory;
        using var __ = s.Client;
        var ct = CancellationToken.None;

        Guid demandId, offerId, groupBuyId, joinedGroupBuyId, listingId, guestRequestId, deliveryId, runId;
        using (var scope = s.Factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var demands = sp.GetRequiredService<DemandService>();
            var groupBuys = sp.GetRequiredService<GroupBuyService>();
            var stays = sp.GetRequiredService<StayService>();
            var deliveries = sp.GetRequiredService<DeliveryService>();

            Ok(await sp.GetRequiredService<ReceivingAccountService>().SaveAsync(s.Leaving,
                new ReceivingAccountInput("Pessoa Que Sai", ReceivingDocumentType.Cpf, "529.982.247-25", PixKeyType.Email, "sai@exemplo.com"), ct));

            demandId = Ok(await demands.CreateAsync(s.Leaving,
                new CreateDemandInput(s.TerritoryId, DemandKind.Item, "Furadeira", "Por um dia", null, null, null, DemandVisibility.Public), ct)).Id;
            var neighborDemand = Ok(await demands.CreateAsync(s.Neighbor,
                new CreateDemandInput(s.TerritoryId, DemandKind.Service, "Pintar muro", "Pequeno", null, null, null, DemandVisibility.Public), ct));
            offerId = Ok(await demands.OfferAsync(s.Leaving, neighborDemand.Id, new CreateOfferInput("Eu pinto", 5000, null), ct)).Id;

            var tiers = new[] { new GroupBuyTier(1, 1000) };
            groupBuyId = Ok(await groupBuys.CreateAsync(s.Leaving,
                new CreateGroupBuyInput(s.TerritoryId, "Café", null, "kg", 10, tiers, DateTime.UtcNow.AddDays(5)), ct)).Summary.GroupBuy.Id;
            joinedGroupBuyId = Ok(await groupBuys.CreateAsync(s.Neighbor,
                new CreateGroupBuyInput(s.TerritoryId, "Mel", null, "pote", 10, tiers, DateTime.UtcNow.AddDays(5)), ct)).Summary.GroupBuy.Id;
            Ok(await groupBuys.JoinAsync(s.Leaving, joinedGroupBuyId, 2, ct));

            // A rodada em que entrou passa do prazo e continua aberta: sair pelo app já não dá,
            // mas a exclusão tem de tirar a adesão mesmo assim.
            var store = sp.GetRequiredService<InMemorySharedStore>();
            lock (store.GroupBuys)
            {
                var i = store.GroupBuys.FindIndex(g => g.Id == joinedGroupBuyId);
                var g = store.GroupBuys[i];
                store.GroupBuys[i] = new GroupBuy(g.Id, g.TerritoryId, g.OrganizerUserId, g.Title, g.Description, g.Unit,
                    g.GoalQuantity, g.Tiers, DateTime.UtcNow.AddHours(-1), GroupBuyStatus.Open, g.CreatedAtUtc, DateTime.UtcNow);
            }

            listingId = Ok(await stays.CreateListingAsync(s.Leaving, s.TerritoryId,
                new StayListingInput("Quarto", "Com janela", StayKind.PrivateRoom, 2, 10000, 1, null, StayListingStatus.Active), ct)).Listing.Id;
            var neighborListing = Ok(await stays.CreateListingAsync(s.Neighbor, s.TerritoryId,
                new StayListingInput("Casa", "Perto do mar", StayKind.WholeHome, 4, 20000, 1, null, StayListingStatus.Active), ct)).Listing.Id;
            guestRequestId = Ok(await stays.RequestAsync(s.Leaving, neighborListing, Today.AddDays(10), Today.AddDays(12), 1, null, ct)).Request.Id;

            Ok(await deliveries.SetCourierAsync(s.Leaving, s.TerritoryId, CourierVehicle.Bicycle, true, ct));
            deliveryId = Ok(await deliveries.CreateAsync(s.Leaving,
                new CreateDeliveryInput(s.TerritoryId, "Padaria", "Casa 4", "Pão", DeliverySize.Small, null), ct)).Request.Id;
            runId = Ok(await deliveries.CreateAsync(s.Neighbor,
                new CreateDeliveryInput(s.TerritoryId, "Mercado", "Casa 9", "Sacolas", DeliverySize.Small, null), ct)).Request.Id;
            Ok(await deliveries.AcceptAsync(s.Leaving, runId, ct));
        }

        // A exportação (LGPD) traz as funções novas, com a conta de recebimento completa.
        var export = await s.Client.GetAsync("api/v1/users/me/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        using (var json = JsonDocument.Parse(await export.Content.ReadAsStringAsync()))
        {
            var community = json.RootElement.GetProperty("community");
            Assert.Equal("52998224725", community.GetProperty("receivingAccount").GetProperty("document").GetString());
            Assert.Equal(1, community.GetProperty("demands").GetArrayLength());
            Assert.Equal(1, community.GetProperty("demandOffers").GetArrayLength());
            Assert.Equal(2, community.GetProperty("groupBuys").GetArrayLength());
            Assert.Equal(1, community.GetProperty("stayListings").GetArrayLength());
            Assert.Equal(1, community.GetProperty("stayRequests").GetArrayLength());
            Assert.Equal(1, community.GetProperty("courierProfiles").GetArrayLength());
            Assert.Equal(2, community.GetProperty("deliveries").GetArrayLength());
        }

        var deleted = await s.Client.DeleteAsync("api/v1/users/me");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

        using (var scope = s.Factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            Assert.Null(await sp.GetRequiredService<IReceivingAccountRepository>().GetByUserAsync(s.Leaving, ct));

            var demandRepo = sp.GetRequiredService<IDemandRepository>();
            Assert.Equal(DemandStatus.Cancelled, (await demandRepo.GetByIdAsync(demandId, ct))!.Status);
            Assert.Equal(DemandOfferStatus.Withdrawn, (await demandRepo.GetOfferAsync(offerId, ct))!.Status);

            var groupBuyRepo = sp.GetRequiredService<IGroupBuyRepository>();
            Assert.Equal(GroupBuyStatus.Cancelled, (await groupBuyRepo.GetByIdAsync(groupBuyId, ct))!.Status);
            Assert.Null(await groupBuyRepo.GetParticipantAsync(joinedGroupBuyId, s.Leaving, ct));

            var stayRepo = sp.GetRequiredService<IStayRepository>();
            Assert.Equal(StayListingStatus.Paused, (await stayRepo.GetListingAsync(listingId, ct))!.Status);
            Assert.Equal(StayRequestStatus.Cancelled, (await stayRepo.GetRequestAsync(guestRequestId, ct))!.Status);

            var deliveryRepo = sp.GetRequiredService<IDeliveryRepository>();
            Assert.Equal(DeliveryStatus.Cancelled, (await deliveryRepo.GetRequestAsync(deliveryId, ct))!.Status);
            var run = (await deliveryRepo.GetRequestAsync(runId, ct))!;
            Assert.Equal(DeliveryStatus.Open, run.Status);
            Assert.Null(run.CourierUserId);
            Assert.False((await deliveryRepo.GetCourierAsync(s.TerritoryId, s.Leaving, ct))!.IsAvailable);
        }
    }
}
