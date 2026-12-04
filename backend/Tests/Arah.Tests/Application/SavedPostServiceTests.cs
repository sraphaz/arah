using Arah.Application.Common;
using Arah.Application.Services;
using Arah.Domain.Feed;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Salvos seguem a regra do feed: quem não pode ver o post não guarda nem lista,
/// e o que sai da vista não ocupa lugar na página.
/// </summary>
public sealed class SavedPostServiceTests
{
    private sealed record Fixture(
        SavedPostService Service,
        InMemoryFeedRepository Feed,
        InMemorySavedPostRepository Saved,
        InMemoryUserBlockRepository Blocks,
        Guid TerritoryId);

    private static Fixture Create()
    {
        var ds = new InMemoryDataStore();
        var shared = new InMemorySharedStore();
        var membershipRepo = new InMemoryTerritoryMembershipRepository(shared);
        var settingsRepo = new InMemoryMembershipSettingsRepository(shared);
        var userRepo = new InMemoryUserRepository(shared);
        var accessRules = new MembershipAccessRules(membershipRepo, settingsRepo, userRepo, new InMemoryFeatureFlagService());
        var accessEvaluator = new AccessEvaluator(
            membershipRepo,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            accessRules,
            CacheTestHelper.CreateDistributedCacheService());
        var feed = new InMemoryFeedRepository(ds);
        var saved = new InMemorySavedPostRepository(shared);
        var blocks = new InMemoryUserBlockRepository(ds);
        var service = new SavedPostService(saved, feed, userRepo, accessEvaluator, blocks, new InMemoryUnitOfWork());
        return new Fixture(service, feed, saved, blocks, ds.Territories[0].Id);
    }

    private static async Task<CommunityPost> AddPostAsync(
        Fixture f,
        PostVisibility visibility = PostVisibility.Public,
        PostStatus status = PostStatus.Published,
        Guid? authorId = null)
    {
        var post = new CommunityPost(
            Guid.NewGuid(),
            f.TerritoryId,
            authorId ?? Guid.NewGuid(),
            "Título",
            "Conteúdo",
            PostType.General,
            visibility,
            status,
            null,
            DateTime.UtcNow);
        await f.Feed.AddPostAsync(post, CancellationToken.None);
        return post;
    }

    [Fact]
    public async Task Save_ResidentsOnlyPost_ByNonResident_IsNotFound()
    {
        var f = Create();
        var userId = Guid.NewGuid();
        var post = await AddPostAsync(f, PostVisibility.ResidentsOnly);

        var outcome = await f.Service.SaveAsync(userId, post.Id, CancellationToken.None);

        Assert.Equal(SavePostOutcome.PostNotFound, outcome);
        Assert.False(await f.Saved.ExistsAsync(userId, post.Id, CancellationToken.None));
    }

    [Fact]
    public async Task List_HidesResidentsOnlyAndBlockedAuthors()
    {
        var f = Create();
        var userId = Guid.NewGuid();
        var blockedAuthor = Guid.NewGuid();
        var visible = await AddPostAsync(f);
        var residentsOnly = await AddPostAsync(f, PostVisibility.ResidentsOnly);
        var fromBlocked = await AddPostAsync(f, authorId: blockedAuthor);
        var now = DateTime.UtcNow;
        // Guardados antes (ex.: quando ainda morava ou antes do bloqueio).
        await f.Saved.AddAsync(new SavedPost(userId, residentsOnly.Id, f.TerritoryId, now), CancellationToken.None);
        await f.Saved.AddAsync(new SavedPost(userId, fromBlocked.Id, f.TerritoryId, now.AddMinutes(-1)), CancellationToken.None);
        await f.Saved.AddAsync(new SavedPost(userId, visible.Id, f.TerritoryId, now.AddMinutes(-2)), CancellationToken.None);
        await f.Blocks.AddAsync(new UserBlock(userId, blockedAuthor, now), CancellationToken.None);

        var page = await f.Service.ListAsync(userId, 1, 50, CancellationToken.None);

        Assert.Equal(visible.Id, Assert.Single(page.Items).PostId);
        Assert.False(page.HasMore);
    }

    [Fact]
    public async Task List_HiddenNewest_DoesNotTakeThePageSlot()
    {
        var f = Create();
        var userId = Guid.NewGuid();
        var hidden = await AddPostAsync(f, status: PostStatus.Hidden);
        var older = await AddPostAsync(f);
        var oldest = await AddPostAsync(f);
        var now = DateTime.UtcNow;
        await f.Saved.AddAsync(new SavedPost(userId, hidden.Id, f.TerritoryId, now), CancellationToken.None);
        await f.Saved.AddAsync(new SavedPost(userId, older.Id, f.TerritoryId, now.AddMinutes(-1)), CancellationToken.None);
        await f.Saved.AddAsync(new SavedPost(userId, oldest.Id, f.TerritoryId, now.AddMinutes(-2)), CancellationToken.None);

        var first = await f.Service.ListAsync(userId, 1, 1, CancellationToken.None);
        var second = await f.Service.ListAsync(userId, 2, 1, CancellationToken.None);

        Assert.Equal(older.Id, Assert.Single(first.Items).PostId);
        Assert.True(first.HasMore);
        Assert.Equal(oldest.Id, Assert.Single(second.Items).PostId);
        Assert.False(second.HasMore);
    }

    [Fact]
    public async Task List_HugePageNumber_ReturnsEmptyWithoutOverflow()
    {
        var f = Create();
        var userId = Guid.NewGuid();
        var post = await AddPostAsync(f);
        await f.Service.SaveAsync(userId, post.Id, CancellationToken.None);

        var page = await f.Service.ListAsync(userId, int.MaxValue, SavedPostService.MaxPageSize, CancellationToken.None);

        Assert.Empty(page.Items);
        Assert.False(page.HasMore);
    }
}
