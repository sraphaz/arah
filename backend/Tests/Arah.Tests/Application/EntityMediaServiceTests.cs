using Arah.Application.Interfaces.Media;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Media;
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

        public MediaOwnerType OwnerType => MediaOwnerType.Demand;

        public Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Owners.TryGetValue(ownerId, out var o) ? new MediaOwnerAccess(o.Territory, o.Owner == userId) : null);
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
        var service = new EntityMediaService(assets, attachments, storage.Object, config, unitOfWork, new IMediaOwnerResolver[] { owner }.Concat(extra));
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
}
