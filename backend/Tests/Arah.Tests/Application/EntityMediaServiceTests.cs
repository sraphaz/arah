using Arah.Application.Interfaces.Media;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Demands;
using Arah.Domain.Media;
using Arah.Domain.Projects;
using Arah.Domain.Stays;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Moq;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// FASE10: fotos e vídeos de pedidos, ofertas, hospedagens e compras coletivas — quem troca,
/// quais arquivos valem, ordem (a primeira é a capa) e a leitura em lote para listas.
/// </summary>
public sealed class EntityMediaServiceTests
{
    private sealed class FakeOwner : IMediaOwnerResolver
    {
        public Dictionary<Guid, (Guid Territory, Guid Owner)> Owners { get; } = new();

        /// <summary>Segura a resposta deste dono, como se a troca parasse logo depois de conferir a permissão.</summary>
        public Dictionary<Guid, Task> Holds { get; } = new();

        public MediaOwnerType OwnerType { get; init; } = MediaOwnerType.Demand;

        public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
        {
            if (Holds.Remove(ownerId, out var hold)) await hold;
            return Owners.TryGetValue(ownerId, out var o) ? new MediaOwnerAccess(o.Territory, o.Owner == userId) : null;
        }
    }

    private sealed record Fixture(EntityMediaService Service, InMemoryMediaAssetRepository Assets, FakeOwner Owner);

    private static Fixture Create(params IMediaOwnerResolver[] extra)
    {
        var data = new InMemoryDataStore();
        var assets = new InMemoryMediaAssetRepository(data);
        var attachments = new InMemoryMediaAttachmentRepository(data);
        var storage = new Mock<IMediaStorageService>();
        storage.Setup(s => s.GetUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, TimeSpan? _, CancellationToken _) => $"/media/{key}");
        var unitOfWork = new InMemoryUnitOfWork();
        var config = new TerritoryMediaConfigService(
            new InMemoryTerritoryMediaConfigRepository(data), new InMemoryFeatureFlagService(), unitOfWork, new InMemoryGlobalMediaLimits());
        var owner = new FakeOwner();
        var service = new EntityMediaService(assets, attachments, storage.Object, config, unitOfWork, new InMemoryMediaOwnerLock(),
            new IMediaOwnerResolver[] { owner }.Concat(extra));
        return new Fixture(service, assets, owner);
    }

    private static async Task<Guid> UploadAsync(Fixture f, Guid userId, MediaType type = MediaType.Image, string mime = "image/jpeg", long size = 1024)
    {
        var id = Guid.NewGuid();
        await f.Assets.AddAsync(new MediaAsset(id, userId, type, mime, $"k/{id}", size, null, null, "sum", DateTime.UtcNow, null, null));
        return id;
    }

    [Fact]
    public async Task Owner_ReplacesPhotos_InOrder_AndListsComeBackInBatch()
    {
        var f = Create();
        var owner = Guid.NewGuid();
        var demandA = Guid.NewGuid();
        var demandB = Guid.NewGuid();
        f.Owner.Owners[demandA] = (Guid.NewGuid(), owner);
        f.Owner.Owners[demandB] = (Guid.NewGuid(), owner);
        var photo1 = await UploadAsync(f, owner);
        var photo2 = await UploadAsync(f, owner);
        var video = await UploadAsync(f, owner, MediaType.Video, "video/quicktime", 5 * 1024 * 1024);

        var result = await f.Service.ReplaceAsync(MediaOwnerType.Demand, demandA, owner, new[] { photo2, video, photo1, photo2 }, CancellationToken.None);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(new[] { photo2, video, photo1 }, result.Value!.Select(m => m.Id));
        Assert.Equal(MediaType.Video, result.Value![1].Type);
        Assert.Equal($"/media/k/{photo2}", result.Value![0].Url);

        var listed = await f.Service.ListAsync(MediaOwnerType.Demand, new[] { demandA, demandB }, CancellationToken.None);
        Assert.Equal(3, listed[demandA].Count);
        Assert.False(listed.ContainsKey(demandB));

        // Lista vazia tira todas.
        var cleared = await f.Service.ReplaceAsync(MediaOwnerType.Demand, demandA, owner, Array.Empty<Guid>(), CancellationToken.None);
        Assert.True(cleared.IsSuccess);
        Assert.Empty(cleared.Value!);
        Assert.Empty(await f.Service.ListAsync(MediaOwnerType.Demand, new[] { demandA }, CancellationToken.None));
    }

    [Fact] // #720
    public async Task DemandOfferPhotos_ComeWithTheApiLink_NeverTheStorageOne()
    {
        var offers = new FakeOwner { OwnerType = MediaOwnerType.DemandOffer };
        var f = Create(offers);
        var (offerer, offer) = (Guid.NewGuid(), Guid.NewGuid());
        offers.Owners[offer] = (Guid.NewGuid(), offerer);
        var photo = await UploadAsync(f, offerer);

        var saved = await f.Service.ReplaceAsync(MediaOwnerType.DemandOffer, offer, offerer, new[] { photo }, CancellationToken.None);
        var listed = await f.Service.ListAsync(MediaOwnerType.DemandOffer, new[] { offer }, CancellationToken.None);

        Assert.Equal($"/api/v1/media/{photo}", Assert.Single(saved.Value!).Url);
        Assert.Equal($"/api/v1/media/{photo}", Assert.Single(listed[offer]).Url);
    }

    [Fact]
    public async Task OnlyTheOwner_Changes_AndOnlyWithOwnUploads()
    {
        var f = Create();
        var owner = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var demand = Guid.NewGuid();
        f.Owner.Owners[demand] = (Guid.NewGuid(), owner);
        var strangersPhoto = await UploadAsync(f, stranger);

        var forbidden = await f.Service.ReplaceAsync(MediaOwnerType.Demand, demand, stranger, new[] { strangersPhoto }, CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, forbidden.Error);

        var notMine = await f.Service.ReplaceAsync(MediaOwnerType.Demand, demand, owner, new[] { strangersPhoto }, CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, notMine.Error);

        var missing = await f.Service.ReplaceAsync(MediaOwnerType.Demand, Guid.NewGuid(), owner, Array.Empty<Guid>(), CancellationToken.None);
        Assert.Equal(CommunityError.NotFound, missing.Error);

        var unsupported = await f.Service.ReplaceAsync(MediaOwnerType.GroupBuy, demand, owner, Array.Empty<Guid>(), CancellationToken.None);
        Assert.Equal(CommunityError.NotFound, unsupported.Error);
        Assert.False(f.Service.Supports(MediaOwnerType.GroupBuy));
    }

    [Fact]
    public async Task Limits_TwoVideos_TooMany_AndAudioAreRefused()
    {
        var f = Create();
        var owner = Guid.NewGuid();
        var demand = Guid.NewGuid();
        f.Owner.Owners[demand] = (Guid.NewGuid(), owner);

        var v1 = await UploadAsync(f, owner, MediaType.Video, "video/mp4");
        var v2 = await UploadAsync(f, owner, MediaType.Video, "video/mp4");
        var twoVideos = await f.Service.ReplaceAsync(MediaOwnerType.Demand, demand, owner, new[] { v1, v2 }, CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, twoVideos.Error);

        var audio = await UploadAsync(f, owner, MediaType.Audio, "audio/mpeg");
        var withAudio = await f.Service.ReplaceAsync(MediaOwnerType.Demand, demand, owner, new[] { audio }, CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, withAudio.Error);

        var many = new List<Guid>();
        for (var i = 0; i < 11; i++) many.Add(await UploadAsync(f, owner));
        var tooMany = await f.Service.ReplaceAsync(MediaOwnerType.Demand, demand, owner, many, CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, tooMany.Error);
    }

    [Fact] // AC-F10M-5
    public async Task ChangesOfTheSameOwner_RunOneAtATime_AndTheLastListStays()
    {
        var f = Create();
        var owner = Guid.NewGuid();
        var (demand, otherDemand) = (Guid.NewGuid(), Guid.NewGuid());
        f.Owner.Owners[demand] = (Guid.NewGuid(), owner);
        f.Owner.Owners[otherDemand] = (Guid.NewGuid(), owner);
        var (photo1, photo2, photo3) = (await UploadAsync(f, owner), await UploadAsync(f, owner), await UploadAsync(f, owner));
        var release = new TaskCompletionSource();
        f.Owner.Holds[demand] = release.Task;

        var first = f.Service.ReplaceAsync(MediaOwnerType.Demand, demand, owner, new[] { photo1, photo2 }, CancellationToken.None);
        var second = f.Service.ReplaceAsync(MediaOwnerType.Demand, demand, owner, new[] { photo3 }, CancellationToken.None);
        var otherOwner = f.Service.ReplaceAsync(MediaOwnerType.Demand, otherDemand, owner, new[] { photo3 }, CancellationToken.None);

        // A segunda espera a primeira; outro dono não espera ninguém.
        Assert.True((await otherOwner).IsSuccess);
        Assert.False(second.IsCompleted);

        release.SetResult();
        Assert.Equal(new[] { photo1, photo2 }, (await first).Value!.Select(m => m.Id));
        Assert.Equal(new[] { photo3 }, (await second).Value!.Select(m => m.Id));
        var listed = await f.Service.ListAsync(MediaOwnerType.Demand, new[] { demand }, CancellationToken.None);
        Assert.Equal(new[] { photo3 }, listed[demand].Select(m => m.Id));
    }

    [Fact]
    public async Task StayListing_OnlyTheHost_ChangesPhotos()
    {
        var stays = new InMemoryStayRepository(new InMemorySharedStore());
        var host = Guid.NewGuid();
        var listing = new StayListing(
            Guid.NewGuid(), Guid.NewGuid(), host, "Quarto na serra", "Vista para o vale", StayKind.PrivateRoom,
            2, 15000, 1, "", StayListingStatus.Active, DateTime.UtcNow, DateTime.UtcNow);
        await stays.AddListingAsync(listing, CancellationToken.None);
        var f = Create(new StayListingMediaOwnerResolver(stays));
        var photo = await UploadAsync(f, host);

        var ok = await f.Service.ReplaceAsync(MediaOwnerType.StayListing, listing.Id, host, new[] { photo }, CancellationToken.None);
        Assert.True(ok.IsSuccess, ok.Message);

        var guest = await f.Service.ReplaceAsync(MediaOwnerType.StayListing, listing.Id, Guid.NewGuid(), Array.Empty<Guid>(), CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, guest.Error);
    }

    [Fact] // AC-F19-14
    public async Task DemandOffer_OnlyWhoOffered_UpToThreePhotos_WhileItWaits()
    {
        var demands = new InMemoryDemandRepository(new InMemorySharedStore());
        var creator = Guid.NewGuid();
        var offerer = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var demand = new Demand(Guid.NewGuid(), Guid.NewGuid(), creator, DemandKind.Item, "Escada", "", null, null, null,
            DemandVisibility.Public, DemandStatus.Active, null, now, now);
        var offer = new DemandOffer(Guid.NewGuid(), demand.Id, offerer, "Empresto a minha", null, null, DemandOfferStatus.Pending, now, now);
        await demands.AddAsync(demand, CancellationToken.None);
        await demands.TryAddOfferAsync(offer, CancellationToken.None);
        var f = Create(new DemandOfferMediaOwnerResolver(demands));
        var photos = new List<Guid>();
        for (var i = 0; i < 4; i++) photos.Add(await UploadAsync(f, offerer));
        var video = await UploadAsync(f, offerer, MediaType.Video, "video/mp4");

        Task<CommunityResult<IReadOnlyList<EntityMediaItem>>> Replace(Guid userId, params Guid[] ids) =>
            f.Service.ReplaceAsync(MediaOwnerType.DemandOffer, offer.Id, userId, ids, CancellationToken.None);

        Assert.Equal(CommunityError.Invalid, (await Replace(offerer, photos.ToArray())).Error);
        Assert.Equal(CommunityError.Invalid, (await Replace(offerer, video)).Error);
        Assert.Equal(CommunityError.Forbidden, (await Replace(creator)).Error);
        // Para quem não participa, a oferta não existe.
        Assert.Equal(CommunityError.NotFound, (await Replace(Guid.NewGuid())).Error);
        Assert.Equal(3, (await Replace(offerer, photos.Take(3).ToArray())).Value!.Count);

        await demands.TrySelectOfferAsync(demand.Id, offer.Id, null, now, CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, (await Replace(offerer, photos[0])).Error);
    }

    [Fact]
    public async Task Project_OnlyOrganizersChangePhotos_WhileTheProjectIsOpen()
    {
        var projects = new InMemoryProjectRepository(new InMemorySharedStore());
        var organizer = Guid.NewGuid();
        var participant = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var project = new Project(
            Guid.NewGuid(), Guid.NewGuid(), organizer, "Mata ciliar", "Replantar a margem", ProjectArea.Regeneration,
            ProjectStatus.Active, null, false, now, now);
        await projects.AddAsync(project, CancellationToken.None);
        await projects.TryAddParticipantAsync(new ProjectParticipant(project.Id, organizer, ProjectRole.Organizer, now), CancellationToken.None);
        await projects.TryAddParticipantAsync(new ProjectParticipant(project.Id, participant, ProjectRole.Participant, now), CancellationToken.None);
        var f = Create(new ProjectMediaOwnerResolver(projects));
        var before = await UploadAsync(f, organizer);
        var after = await UploadAsync(f, organizer);

        var ok = await f.Service.ReplaceAsync(MediaOwnerType.Project, project.Id, organizer, new[] { before, after }, CancellationToken.None);
        var byParticipant = await f.Service.ReplaceAsync(MediaOwnerType.Project, project.Id, participant, Array.Empty<Guid>(), CancellationToken.None);
        var listed = await f.Service.ListAsync(MediaOwnerType.Project, new[] { project.Id }, CancellationToken.None);
        project.Complete(now);
        await projects.UpdateAsync(project, CancellationToken.None);
        var afterDone = await f.Service.ReplaceAsync(MediaOwnerType.Project, project.Id, organizer, new[] { after }, CancellationToken.None);

        Assert.True(ok.IsSuccess, ok.Message);
        Assert.Equal(new[] { before, after }, listed[project.Id].Select(m => m.Id));
        Assert.Equal(CommunityError.Forbidden, byParticipant.Error);
        Assert.Equal(CommunityError.Forbidden, afterDone.Error);
    }
}
