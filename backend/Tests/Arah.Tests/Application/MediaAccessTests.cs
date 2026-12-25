using Arah.Application.Services;
using Arah.Domain.Chat;
using Arah.Domain.Demands;
using Arah.Domain.Feed;
using Arah.Domain.Media;
using Arah.Domain.Membership;
using Arah.Domain.Projects;
using Arah.Infrastructure.InMemory;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Auditoria 08/12, M5: mídia aberta pelo id só para quem pode ver o dono dela (quem enviou, participante da
/// conversa, quem vê o post); o link entregue pelo download direto vale 15 minutos.
/// </summary>
public sealed class MediaAccessTests
{
    private sealed record Fixture(MediaAccessService Service, InMemoryDataStore Data, InMemorySharedStore Shared,
        InMemoryMediaAttachmentRepository Attachments, InMemoryTerritoryMembershipRepository Memberships,
        InMemoryProjectRepository Projects, InMemoryDemandRepository Demands);

    private static Fixture Create()
    {
        var data = new InMemoryDataStore();
        var shared = new InMemorySharedStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var evaluator = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var attachments = new InMemoryMediaAttachmentRepository(data);
        var projects = new InMemoryProjectRepository(shared);
        var demands = new InMemoryDemandRepository(shared);
        var service = new MediaAccessService(
            attachments,
            new InMemoryFeedRepository(data),
            new InMemoryChatMessageRepository(data),
            new InMemoryChatConversationParticipantRepository(data),
            evaluator,
            users,
            projects,
            demands);
        return new Fixture(service, data, shared, attachments, memberships, projects, demands);
    }

    private static MediaAsset Asset(Guid uploader) =>
        new(Guid.NewGuid(), uploader, MediaType.Image, "image/jpeg", $"media/{Guid.NewGuid():N}.jpg", 10, 1, 1, "x", DateTime.UtcNow, null, null);

    private static Task Attach(Fixture f, MediaAsset asset, MediaOwnerType type, Guid ownerId) =>
        f.Attachments.AddAsync(new MediaAttachment(Guid.NewGuid(), asset.Id, type, ownerId, 0, DateTime.UtcNow));

    [Fact]
    public void DirectLink_IsShortLived()
    {
        Assert.Equal(TimeSpan.FromMinutes(15), MediaAccessService.DirectLinkTtl);
    }

    [Fact]
    public async Task UnattachedMedia_OnlyTheUploader()
    {
        var f = Create();
        var ana = Guid.NewGuid();
        var asset = Asset(ana);
        Assert.True(await f.Service.CanViewAsync(asset, ana, CancellationToken.None));
        Assert.False(await f.Service.CanViewAsync(asset, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact] // AC-F19-14
    public async Task DemandOfferMedia_OnlyWhoAskedAndWhoOffered()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var (creator, offerer) = (Guid.NewGuid(), Guid.NewGuid());
        var now = DateTime.UtcNow;
        var demand = new Demand(Guid.NewGuid(), Guid.NewGuid(), creator, DemandKind.Item, "Escada", "", null, null, null,
            DemandVisibility.Public, DemandStatus.Active, null, now, now);
        var offer = new DemandOffer(Guid.NewGuid(), demand.Id, offerer, "Empresto a minha", null, null, DemandOfferStatus.Pending, now, now);
        await f.Demands.AddAsync(demand, ct);
        await f.Demands.TryAddOfferAsync(offer, ct);
        var asset = Asset(offerer);
        await Attach(f, asset, MediaOwnerType.DemandOffer, offer.Id);

        Assert.True(await f.Service.CanViewAsync(asset, offerer, ct));
        Assert.True(await f.Service.CanViewAsync(asset, creator, ct));
        Assert.False(await f.Service.CanViewAsync(asset, Guid.NewGuid(), ct));
    }

    [Fact]
    public async Task ChatMedia_OnlyActiveParticipants()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var ana = Guid.NewGuid();
        var bruno = Guid.NewGuid();
        var saiu = Guid.NewGuid();
        var conversation = Guid.NewGuid();
        var participants = new InMemoryChatConversationParticipantRepository(f.Data);
        await participants.AddAsync(new ConversationParticipant(conversation, ana, ConversationParticipantRole.Owner, DateTime.UtcNow, null, null, null, null), ct);
        await participants.AddAsync(new ConversationParticipant(conversation, bruno, ConversationParticipantRole.Member, DateTime.UtcNow, null, null, null, null), ct);
        await participants.AddAsync(new ConversationParticipant(conversation, saiu, ConversationParticipantRole.Member, DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), null, null, null), ct);
        var message = new ChatMessage(Guid.NewGuid(), conversation, ana, MessageContentType.Media, null, null, DateTime.UtcNow, null, null, null);
        await new InMemoryChatMessageRepository(f.Data).AddAsync(message, ct);
        var asset = Asset(ana);
        await Attach(f, asset, MediaOwnerType.ChatMessage, message.Id);

        Assert.True(await f.Service.CanViewAsync(asset, bruno, ct));
        Assert.False(await f.Service.CanViewAsync(asset, saiu, ct));
        Assert.False(await f.Service.CanViewAsync(asset, Guid.NewGuid(), ct));
    }

    [Fact]
    public async Task PostMedia_FollowsThePostVisibility()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var territory = Guid.NewGuid();
        var author = Guid.NewGuid();
        var feed = new InMemoryFeedRepository(f.Data);

        var publicPost = new CommunityPost(Guid.NewGuid(), territory, author, "Feira", "Sábado", PostType.General, PostVisibility.Public, PostStatus.Published, null, DateTime.UtcNow);
        var residentsPost = new CommunityPost(Guid.NewGuid(), territory, author, "Reunião", "Só moradores", PostType.General, PostVisibility.ResidentsOnly, PostStatus.Published, null, DateTime.UtcNow);
        var hiddenPost = new CommunityPost(Guid.NewGuid(), territory, author, "Oculto", "Moderado", PostType.General, PostVisibility.Public, PostStatus.Hidden, null, DateTime.UtcNow);
        foreach (var post in new[] { publicPost, residentsPost, hiddenPost }) await feed.AddPostAsync(post, ct);

        var onPublic = Asset(author);
        var onResidents = Asset(author);
        var onHidden = Asset(author);
        await Attach(f, onPublic, MediaOwnerType.Post, publicPost.Id);
        await Attach(f, onResidents, MediaOwnerType.Post, residentsPost.Id);
        await Attach(f, onHidden, MediaOwnerType.Post, hiddenPost.Id);

        var visitor = Guid.NewGuid();
        var resident = Guid.NewGuid();
        var verified = new TerritoryMembership(Guid.NewGuid(), resident, territory, MembershipRole.Resident,
            ResidencyVerification.None, null, null, DateTime.UtcNow);
        verified.AddGeoVerification(DateTime.UtcNow);
        await f.Memberships.AddAsync(verified, ct);
        var unverified = Guid.NewGuid();
        await f.Memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), unverified, territory, MembershipRole.Resident,
            ResidencyVerification.None, null, null, DateTime.UtcNow), ct);

        Assert.True(await f.Service.CanViewAsync(onPublic, visitor, ct));
        Assert.False(await f.Service.CanViewAsync(onResidents, visitor, ct));
        // Mesma regra do feed: "só moradores" exige residência verificada.
        Assert.False(await f.Service.CanViewAsync(onResidents, unverified, ct));
        Assert.True(await f.Service.CanViewAsync(onResidents, resident, ct));
        Assert.False(await f.Service.CanViewAsync(onHidden, resident, ct));
        Assert.True(await f.Service.CanViewAsync(onHidden, author, ct));
    }

    [Fact]
    public async Task ProfilePhoto_IsVisibleToLoggedInPeople_DeletedMediaToNobody()
    {
        var f = Create();
        var ct = CancellationToken.None;
        // Como no app: a foto fica no cadastro (AvatarMediaAssetId), sem anexo.
        var ana = Guid.NewGuid();
        var users = new InMemoryUserRepository(f.Shared);
        var user = new Arah.Domain.Users.User(ana, "Ana", $"{ana:N}@example.com", null, $"DOC-{ana:N}", null, null, "google", ana.ToString("N"), DateTime.UtcNow);
        var avatar = Asset(ana);
        user.UpdateAvatar(avatar.Id);
        await users.AddAsync(user, ct);
        Assert.True(await f.Service.CanViewAsync(avatar, Guid.NewGuid(), ct));

        // Foto antiga, trocada por outra: volta a ser só de quem enviou.
        var old = Asset(ana);
        Assert.False(await f.Service.CanViewAsync(old, Guid.NewGuid(), ct));

        // Anexo de perfil (outros fluxos) também vale.
        var attached = Asset(Guid.NewGuid());
        await Attach(f, attached, MediaOwnerType.User, ana);
        Assert.True(await f.Service.CanViewAsync(attached, Guid.NewGuid(), ct));

        avatar.Delete(ana, DateTime.UtcNow);
        Assert.False(await f.Service.CanViewAsync(avatar, ana, CancellationToken.None));
    }

    [Fact]
    public async Task ProjectMedia_IsVisibleToTerritoryMembers_WhileTheProjectIsVisible()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var organizer = Guid.NewGuid();
        var neighbor = Guid.NewGuid();
        var territory = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await f.Memberships.AddAsync(new TerritoryMembership(
            Guid.NewGuid(), neighbor, territory, MembershipRole.Visitor, ResidencyVerification.None, null, null, now), ct);
        var project = new Project(
            Guid.NewGuid(), territory, organizer, "Horta da escola", "Canteiros para a merenda", ProjectArea.Food,
            ProjectStatus.Active, null, false, now, now);
        await f.Projects.AddAsync(project, ct);
        var hidden = new Project(
            Guid.NewGuid(), territory, organizer, "Oculto", "Oculto pela moderação", ProjectArea.Other,
            ProjectStatus.Active, null, true, now, now);
        await f.Projects.AddAsync(hidden, ct);
        var photo = Asset(organizer);
        var hiddenPhoto = Asset(organizer);
        await Attach(f, photo, MediaOwnerType.Project, project.Id);
        await Attach(f, hiddenPhoto, MediaOwnerType.Project, hidden.Id);

        Assert.True(await f.Service.CanViewAsync(photo, neighbor, ct));
        Assert.False(await f.Service.CanViewAsync(photo, Guid.NewGuid(), ct));
        Assert.False(await f.Service.CanViewAsync(hiddenPhoto, neighbor, ct));
    }
}
