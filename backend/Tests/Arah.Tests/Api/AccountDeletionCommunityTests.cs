using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Application.Services.Payments;
using Arah.Domain.Deliveries;
using Arah.Domain.Events;
using Arah.Domain.Demands;
using Arah.Domain.Financial;
using Arah.Domain.GroupBuys;
using Arah.Domain.Membership;
using Arah.Domain.Stays;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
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

    private sealed record Setup(ApiFactory Factory, HttpClient Client, Guid TerritoryId, Guid Leaving, Guid Neighbor, string LeavingRefreshToken = "");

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

        return new Setup(factory, client, territoryId, leaving.User.Id, neighbor.User.Id, leaving.RefreshToken);
    }

    private static T Ok<T>(CommunityResult<T> result)
    {
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    [Fact]
    public async Task DeletingTheAccount_ClosesShopAndEvents_ExportsEverything_AndRevokesTheLogin()
    {
        var s = await CreateAsync();
        using var ownedFactory = s.Factory;
        using var ownedClient = s.Client;
        var ct = CancellationToken.None;
        var now = DateTime.UtcNow;
        var storeId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var sold = Guid.NewGuid();
        var bought = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        Guid avatarId;
        using (var scope = s.Factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            await sp.GetRequiredService<IStoreRepository>().AddAsync(new Store(storeId, s.TerritoryId, s.Leaving, "Ateliê da Maré", null,
                StoreStatus.Active, true, StoreContactVisibility.Public, null, null, null, null, null, null, now, now), ct);
            await sp.GetRequiredService<IStoreItemRepository>().AddAsync(new StoreItem(itemId, s.TerritoryId, storeId, ItemType.Product,
                "Cesto de palha", null, null, null, ItemPricingType.Fixed, 80m, "BRL", null, null, null, ItemStatus.Active, now, now), ct);
            var checkouts = sp.GetRequiredService<ICheckoutRepository>();
            await checkouts.AddAsync(new Checkout(sold, s.TerritoryId, s.Neighbor, storeId, CheckoutStatus.AwaitingPayment, "BRL",
                80m, 8m, 88m, now, now), ct);
            await checkouts.AddAsync(new Checkout(bought, s.TerritoryId, s.Leaving, Guid.NewGuid(), CheckoutStatus.Created, "BRL",
                20m, 2m, 22m, now, now), ct);
            await sp.GetRequiredService<ITerritoryEventRepository>().AddAsync(new TerritoryEvent(eventId, s.TerritoryId, "Mutirão da praia",
                null, now.AddDays(5), null, -23.5, -45.1, null, s.Leaving, MembershipRole.Resident, EventStatus.Scheduled, now, now), ct);
            var avatar = new Arah.Domain.Media.MediaAsset(Guid.NewGuid(), s.Leaving, Arah.Domain.Media.MediaType.Image, "image/jpeg",
                $"avatars/{s.Leaving}.jpg", 1024, 64, 64, "checksum", now, null, null);
            await sp.GetRequiredService<Arah.Application.Interfaces.Media.IMediaAssetRepository>().AddAsync(avatar, ct);
            var users = sp.GetRequiredService<IUserRepository>();
            var me = (await users.GetByIdAsync(s.Leaving, ct))!;
            me.UpdateAvatar(avatar.Id);
            await users.UpdateAsync(me, ct);
            avatarId = avatar.Id;
            await sp.GetRequiredService<IUnitOfWork>().CommitAsync(ct);
        }

        // A exportação traz loja, produto e os dois pedidos (como vendedora e como compradora).
        using (var export = JsonDocument.Parse(await s.Client.GetStringAsync("api/v1/users/me/export")))
        {
            var platform = export.RootElement.GetProperty("platform");
            Assert.Equal("Ateliê da Maré", platform.GetProperty("stores")[0].GetProperty("displayName").GetString());
            Assert.Equal(1, platform.GetProperty("storeItems").GetArrayLength());
            var roles = platform.GetProperty("orders").EnumerateArray().Select(o => o.GetProperty("role").GetString()).OrderBy(r => r).ToList();
            Assert.Equal(new[] { "Buyer", "Seller" }, roles);
            Assert.True(platform.TryGetProperty("chatMessages", out _));
            Assert.True(platform.TryGetProperty("mapEntities", out _));
            Assert.True(platform.TryGetProperty("mediaAssets", out _));
            Assert.True(platform.TryGetProperty("subscriptions", out _));
        }

        Assert.Equal(HttpStatusCode.OK, (await s.Client.DeleteAsync("api/v1/users/me")).StatusCode);

        using (var scope = s.Factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var store = (await sp.GetRequiredService<IStoreRepository>().GetByIdAsync(storeId, ct))!;
            Assert.Equal(StoreStatus.Paused, store.Status);
            Assert.False(store.PaymentsEnabled);
            Assert.Equal(ItemStatus.Archived, (await sp.GetRequiredService<IStoreItemRepository>().GetByIdAsync(itemId, ct))!.Status);
            var checkouts = sp.GetRequiredService<ICheckoutRepository>();
            Assert.Equal(CheckoutStatus.Canceled, (await checkouts.GetByIdAsync(sold, ct))!.Status);
            Assert.Equal(CheckoutStatus.Canceled, (await checkouts.GetByIdAsync(bought, ct))!.Status);
            Assert.Equal(EventStatus.Canceled, (await sp.GetRequiredService<ITerritoryEventRepository>().GetByIdAsync(eventId, ct))!.Status);
            var photo = await sp.GetRequiredService<Arah.Application.Interfaces.Media.IMediaAssetRepository>().GetByIdAsync(avatarId, ct);
            // Apagada: o repositório não devolve mídia apagada (ou devolve marcada como apagada).
            Assert.True(photo is null || photo.IsDeleted);
        }

        // O login de antes da exclusão não vale mais: nem o token, nem a renovação.
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Client.GetAsync("api/v1/users/me/export")).StatusCode);
        using var anonymous = s.Factory.CreateClient();
        var refresh = await anonymous.PostAsJsonAsync("api/v1/auth/refresh", new { refreshToken = s.LeavingRefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task DeletingTheAccount_WaitsForPaidSalesToBePaidOut()
    {
        var s = await CreateAsync();
        using var ownedFactory = s.Factory;
        using var ownedClient = s.Client;
        using (var scope = s.Factory.Services.CreateScope())
        {
            var balance = new SellerBalance(Guid.NewGuid(), s.TerritoryId, s.Leaving, "BRL");
            balance.AddPendingAmount(9_000);
            await scope.ServiceProvider.GetRequiredService<ISellerBalanceRepository>().AddAsync(balance, CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().CommitAsync(CancellationToken.None);
        }

        var refused = await s.Client.DeleteAsync("api/v1/users/me");

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("payout", await refused.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await s.Client.GetAsync("api/v1/users/me/export")).StatusCode);
    }

    [Fact]
    public async Task DeletingTheAccount_RemovesReceivingAccount_AndClosesWhatWasOpen()
    {
        var s = await CreateAsync();
        using var _ = s.Factory;
        using var __ = s.Client;
        var ct = CancellationToken.None;

        Guid demandId, offerId, groupBuyId, joinedGroupBuyId, listingId, guestRequestId, deliveryId, runId, pickedUpId;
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
            await sp.GetRequiredService<IDemandOfferTermsStore>().UpsertAsync(new DemandOfferTerms(demandId, s.Leaving, OfferMode.Lend,
                "Devolver limpa", DateTime.UtcNow, [new WeeklySlot(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 30))]), ct);
            var neighborDemand = Ok(await demands.CreateAsync(s.Neighbor,
                new CreateDemandInput(s.TerritoryId, DemandKind.Service, "Pintar muro", "Pequeno", null, null, null, DemandVisibility.Public), ct));
            offerId = Ok(await demands.OfferAsync(s.Leaving, neighborDemand.Id, new CreateOfferInput("Eu pinto", 5000, null), ct)).Id;

            var tiers = new[] { new GroupBuyTier(1, 1000) };
            groupBuyId = Ok(await groupBuys.CreateAsync(s.Leaving,
                new CreateGroupBuyInput(s.TerritoryId, "Café", null, "kg", 10, tiers, DateTime.UtcNow.AddDays(5), GroupBuyRecurrence.Weekly, "Minha casa"), ct)).Summary.GroupBuy.Id;
            Ok(await groupBuys.JoinAsync(s.Leaving, groupBuyId, 1, ct));
            Ok(await groupBuys.SetNextItemsAsync(s.Leaving, groupBuyId, new[] { "Pão", "Mel" }, ct));
            Ok(await groupBuys.VoteNextItemsAsync(s.Leaving, groupBuyId, new[] { "Mel" }, ct));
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
                new StayListingInput("Quarto", "Com janela", StayKind.PrivateRoom, 2, 10000, 1, null, StayListingStatus.Active,
                    Amenities: StayAmenities.Wifi, WeekNightlyPriceCents: 8000), ct)).Listing.Id;
            Ok(await stays.SetLocationAsync(s.Leaving, listingId, new StayPointInput(-23.76, -45.63, 500), ct));
            Ok(await stays.BlockDatesAsync(s.Leaving, listingId, Today.AddDays(20), Today.AddDays(25), ct));
            var neighborListing = Ok(await stays.CreateListingAsync(s.Neighbor, s.TerritoryId,
                new StayListingInput("Casa", "Perto do mar", StayKind.WholeHome, 4, 20000, 1, null, StayListingStatus.Active), ct)).Listing.Id;
            Ok(await sp.GetRequiredService<StayFavoriteService>().AddAsync(s.Leaving, neighborListing, ct));
            await sp.GetRequiredService<IStayReviewRepository>().TryAddAsync(
                new StayReview(Guid.NewGuid(), Guid.NewGuid(), neighborListing, s.Leaving, 5, "Voltaria", DateTime.UtcNow), ct);
            guestRequestId = Ok(await stays.RequestAsync(s.Leaving, neighborListing, Today.AddDays(10), Today.AddDays(12), 1, null, ct)).Request.Id;

            Ok(await deliveries.SetCourierAsync(s.Leaving, s.TerritoryId, CourierVehicle.Bicycle, true, ct));
            deliveryId = Ok(await deliveries.CreateAsync(s.Leaving,
                new CreateDeliveryInput(s.TerritoryId, "Padaria", "Casa 4", "Pão", DeliverySize.Small, null), ct)).Request.Id;
            runId = Ok(await deliveries.CreateAsync(s.Neighbor,
                new CreateDeliveryInput(s.TerritoryId, "Mercado", "Casa 9", "Sacolas", DeliverySize.Small, null), ct)).Request.Id;
            Ok(await deliveries.AcceptAsync(s.Leaving, runId, ct));
            pickedUpId = Ok(await deliveries.CreateAsync(s.Neighbor,
                new CreateDeliveryInput(s.TerritoryId, "Farmácia", "Casa 9", "Caixa", DeliverySize.Small, null), ct)).Request.Id;
            Ok(await deliveries.AcceptAsync(s.Leaving, pickedUpId, ct));
            Ok(await deliveries.PickUpAsync(s.Leaving, pickedUpId, ct));
            Assert.True((await deliveries.ShareLocationAsync(s.Leaving, pickedUpId, -23.7, -45.6, ct)).IsSuccess);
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
            var terms = Assert.Single(community.GetProperty("offerTerms").EnumerateArray());
            Assert.Equal("Devolver limpa", terms.GetProperty("conditions").GetString());
            var slot = Assert.Single(terms.GetProperty("weeklySlots").EnumerateArray());
            Assert.Equal(("Monday", "09:00:00", "12:30:00"),
                (slot.GetProperty("day").GetString(), slot.GetProperty("from").GetString(), slot.GetProperty("to").GetString()));
            Assert.Equal(2, community.GetProperty("groupBuys").GetArrayLength());
            Assert.Equal(1, community.GetProperty("stayListings").GetArrayLength());
            Assert.Equal(-23.76, community.GetProperty("stayListings")[0].GetProperty("latitude").GetDouble());
            Assert.Equal(-45.63, community.GetProperty("stayListings")[0].GetProperty("longitude").GetDouble());
            Assert.Equal(500, community.GetProperty("stayListings")[0].GetProperty("regionRadiusMeters").GetInt32());
            Assert.InRange(community.GetProperty("stayListings")[0].GetProperty("regionLatitude").GetDouble(), -23.77, -23.75);
            Assert.Equal("Wifi", Assert.Single(community.GetProperty("stayListings")[0].GetProperty("amenities").EnumerateArray()).GetString());
            Assert.Equal(8000, community.GetProperty("stayListings")[0].GetProperty("weekNightlyPriceCents").GetInt64());
            var blocked = Assert.Single(community.GetProperty("stayListings")[0].GetProperty("blocks").EnumerateArray());
            Assert.Equal(Today.AddDays(20).ToString("yyyy-MM-dd"), blocked.GetProperty("from").GetString());
            Assert.Equal(1, community.GetProperty("stayRequests").GetArrayLength());
            Assert.Equal(1, community.GetProperty("stayFavorites").GetArrayLength());
            Assert.Equal("Voltaria", Assert.Single(community.GetProperty("stayReviews").EnumerateArray()).GetProperty("comment").GetString());
            Assert.Equal(1, community.GetProperty("courierProfiles").GetArrayLength());
            Assert.Equal(3, community.GetProperty("deliveries").GetArrayLength());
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
            Assert.Empty(await sp.GetRequiredService<IDemandOfferTermsStore>().ListByOwnerAsync(s.Leaving, ct));

            var groupBuyRepo = sp.GetRequiredService<IGroupBuyRepository>();
            Assert.Equal(GroupBuyStatus.Cancelled, (await groupBuyRepo.GetByIdAsync(groupBuyId, ct))!.Status);
            Assert.Null((await groupBuyRepo.GetByIdAsync(groupBuyId, ct))!.Pickup);
            Assert.Empty((await groupBuyRepo.GetParticipantAsync(groupBuyId, s.Leaving, ct))!.NextItemVotes);
            Assert.Null(await groupBuyRepo.GetParticipantAsync(joinedGroupBuyId, s.Leaving, ct));

            var stayRepo = sp.GetRequiredService<IStayRepository>();
            Assert.Equal(StayListingStatus.Paused, (await stayRepo.GetListingAsync(listingId, ct))!.Status);
            Assert.Empty(await stayRepo.ListBlocksAsync(listingId, null, ct));
            Assert.Empty(await sp.GetRequiredService<IStayFavoriteRepository>().ListAllAsync(s.Leaving, 0, 10, ct));
            Assert.Empty(await sp.GetRequiredService<IStayReviewRepository>().ListByAuthorAsync(s.Leaving, 0, 10, ct));
            Assert.Null((await stayRepo.GetListingAsync(listingId, ct))!.Location);
            Assert.Equal(StayRequestStatus.Cancelled, (await stayRepo.GetRequestAsync(guestRequestId, ct))!.Status);

            var deliveryRepo = sp.GetRequiredService<IDeliveryRepository>();
            Assert.Equal(DeliveryStatus.Cancelled, (await deliveryRepo.GetRequestAsync(deliveryId, ct))!.Status);
            var run = (await deliveryRepo.GetRequestAsync(runId, ct))!;
            Assert.Equal(DeliveryStatus.Open, run.Status);
            Assert.Null(run.CourierUserId);
            Assert.False((await deliveryRepo.GetCourierAsync(s.TerritoryId, s.Leaving, ct))!.IsAvailable);

            // A corrida já retirada continua, sem a posição; um envio que ainda estava a caminho não entra.
            Assert.Equal(DeliveryStatus.PickedUp, (await deliveryRepo.GetRequestAsync(pickedUpId, ct))!.Status);
            Assert.Null(await deliveryRepo.GetCourierLocationAsync(pickedUpId, ct));
            Assert.False(await deliveryRepo.TrySetCourierLocationAsync(
                pickedUpId, s.Leaving, new CourierLocation(-23.7, -45.6, DateTime.UtcNow), ct));
        }
    }
}
