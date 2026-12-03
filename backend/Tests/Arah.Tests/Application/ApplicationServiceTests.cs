using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Events;
using Arah.Domain.Feed;
using Arah.Domain.Health;
using Arah.Modules.Map.Domain;
using Arah.Modules.Marketplace.Domain;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

public sealed class ApplicationServiceTests
{
    private static readonly Guid ActiveTerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid PilotTerritoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly IEventBus EventBus = new NoOpEventBus();
    private static readonly InMemorySharedStore SharedStore = new();

    private static (MembershipAccessRules rules, AccessEvaluator evaluator) CreateAccessEvaluator(
        InMemorySharedStore sharedStore,
        ITerritoryMembershipRepository membershipRepository,
        IUserRepository userRepository,
        IDistributedCacheService? cache = null)
    {
        var settingsRepository = new InMemoryMembershipSettingsRepository(sharedStore);
        var capabilityRepository = new InMemoryMembershipCapabilityRepository(sharedStore);
        var featureFlags = new InMemoryFeatureFlagService();

        var rules = new MembershipAccessRules(
            membershipRepository,
            settingsRepository,
            userRepository,
            featureFlags);

        var systemPermissionRepository = new InMemorySystemPermissionRepository(sharedStore);
        var cacheService = cache ?? CacheTestHelper.CreateDistributedCacheService();
        var evaluator = new AccessEvaluator(
            membershipRepository,
            capabilityRepository,
            systemPermissionRepository,
            rules,
            cacheService);

        return (rules, evaluator);
    }

    [Fact]
    public async Task FeedService_ValidatesInputsAndFlags()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);

        var invalid = await service.CreatePostAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            "",
            "",
            PostType.General,
            PostVisibility.Public,
            PostStatus.Published,
            null,
            new List<GeoAnchorInput>
            {
                new(-23.0, -45.0, "POST")
            },
            null,
            null,
            CancellationToken.None);

        Assert.False(invalid.IsSuccess);

        var disabledAlert = await service.CreatePostAsync(
            PilotTerritoryId,
            Guid.NewGuid(),
            "Titulo",
            "Conteudo",
            PostType.Alert,
            PostVisibility.Public,
            PostStatus.Published,
            null,
            new List<GeoAnchorInput>
            {
                new(-23.0, -45.0, "POST")
            },
            null,
            null,
            CancellationToken.None);

        Assert.False(disabledAlert.IsSuccess);

        var likeMissing = await service.LikeAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            "session:1",
            null,
            CancellationToken.None);

        Assert.False(likeMissing);

        var feedRepository = new InMemoryFeedRepository(dataStore);
        var residentOnlyPost = new CommunityPost(
            Guid.NewGuid(),
            ActiveTerritoryId,
            Guid.NewGuid(),
            "Title",
            "Content",
            PostType.General,
            PostVisibility.ResidentsOnly,
            PostStatus.Published,
            null,
            DateTime.UtcNow);
        await feedRepository.AddPostAsync(residentOnlyPost, CancellationToken.None);

        var likeBlocked = await service.LikeAsync(
            ActiveTerritoryId,
            residentOnlyPost.Id,
            "session:2",
            null,
            CancellationToken.None);

        Assert.False(likeBlocked);
    }

    [Fact]
    public async Task FeedService_BlocksNonResidentCommentAndShare()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);
        var feedRepository = new InMemoryFeedRepository(dataStore);

        var post = new CommunityPost(
            Guid.NewGuid(),
            ActiveTerritoryId,
            Guid.NewGuid(),
            "Title",
            "Content",
            PostType.General,
            PostVisibility.Public,
            PostStatus.Published,
            null,
            DateTime.UtcNow);

        await feedRepository.AddPostAsync(post, CancellationToken.None);

        var comment = await service.CommentAsync(
            ActiveTerritoryId,
            post.Id,
            Guid.NewGuid(),
            "Comentario",
            CancellationToken.None);

        Assert.False(comment.IsSuccess);

        var share = await service.ShareAsync(
            ActiveTerritoryId,
            post.Id,
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.False(share.IsSuccess);
    }

    [Fact]
    public async Task MapService_AllowsSuggestionsAndHandlesMissingEntities()
    {
        var dataStore = new InMemoryDataStore();
        var repository = new InMemoryMapRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var blockRepository = new InMemoryUserBlockRepository(dataStore);
        var relationRepository = new InMemoryMapEntityRelationRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new MapService(repository, accessEvaluator, auditLogger, blockRepository, relationRepository, unitOfWork);

        var suggestion = await service.SuggestAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            "Lugar",
            "espaço natural",
            -23.0,
            -45.0,
            CancellationToken.None);

        Assert.True(suggestion.IsSuccess);

        var validate = await service.ValidateAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            MapEntityStatus.Validated,
            CancellationToken.None);

        Assert.False(validate);

        var confirm = await service.ConfirmAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.False(confirm.IsSuccess);
    }

    [Fact]
    public async Task MapService_RelatesResidentToEntity()
    {
        var dataStore = new InMemoryDataStore();
        var repository = new InMemoryMapRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var settingsRepository = new InMemoryMembershipSettingsRepository(SharedStore);
        var capabilityRepository = new InMemoryMembershipCapabilityRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var featureFlags = new InMemoryFeatureFlagService();
        var membershipAccessRules = new MembershipAccessRules(
            membershipRepository,
            settingsRepository,
            userRepository,
            featureFlags);
        var systemPermissionRepository = new InMemorySystemPermissionRepository(SharedStore);
        var accessEvaluator = new AccessEvaluator(
            membershipRepository,
            capabilityRepository,
            systemPermissionRepository,
            membershipAccessRules,
            cache);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var blockRepository = new InMemoryUserBlockRepository(dataStore);
        var relationRepository = new InMemoryMapEntityRelationRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new MapService(repository, accessEvaluator, auditLogger, blockRepository, relationRepository, unitOfWork);

        var residentId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var entityId = dataStore.MapEntities[0].Id;

        var relation = await service.RelateAsync(
            ActiveTerritoryId,
            entityId,
            residentId,
            CancellationToken.None);

        Assert.True(relation.IsSuccess);
        Assert.NotNull(relation.Value);

        var duplicate = await service.RelateAsync(
            ActiveTerritoryId,
            entityId,
            residentId,
            CancellationToken.None);

        Assert.False(duplicate.IsSuccess);
        Assert.Equal("Relation already exists.", duplicate.Error);
    }

    [Fact]
    public async Task HealthService_ValidatesAlerts()
    {
        var dataStore = new InMemoryDataStore();
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var alertRepository = new InMemoryHealthAlertRepository(dataStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var featureFlags = new InMemoryFeatureFlagService();
        featureFlags.SetEnabledFlags(ActiveTerritoryId, new List<FeatureFlag> { FeatureFlag.AlertPosts });
        var featureFlagCache = new FeatureFlagCacheService(featureFlags, cache);
        var featureGuard = new TerritoryFeatureFlagGuard(featureFlagCache);
        var service = new HealthService(alertRepository, feedRepository, auditLogger, unitOfWork, featureGuard);

        var report = await service.ReportAlertAsync(
            ActiveTerritoryId,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            "Titulo",
            "Desc",
            CancellationToken.None);

        Assert.True(report.IsSuccess);

        var validated = await service.ValidateAlertAsync(
            ActiveTerritoryId,
            report.Value!.Id,
            Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Arah.Domain.Health.HealthAlertStatus.Validated,
            CancellationToken.None);

        Assert.True(validated);
        Assert.Contains(dataStore.Posts, post => post.Type == PostType.Alert);
    }

    [Fact]
    public async Task HealthService_ValidatedAlert_DoesNotCreatePostWhenAlertPostsDisabled()
    {
        var dataStore = new InMemoryDataStore();
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var alertRepository = new InMemoryHealthAlertRepository(dataStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var featureFlags = new InMemoryFeatureFlagService();
        featureFlags.SetEnabledFlags(ActiveTerritoryId, Array.Empty<FeatureFlag>());
        var featureFlagCache = new FeatureFlagCacheService(featureFlags, cache);
        var featureGuard = new TerritoryFeatureFlagGuard(featureFlagCache);
        var service = new HealthService(alertRepository, feedRepository, auditLogger, unitOfWork, featureGuard);

        var report = await service.ReportAlertAsync(
            ActiveTerritoryId,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            "Titulo",
            "Desc",
            CancellationToken.None);

        Assert.True(report.IsSuccess);

        var validated = await service.ValidateAlertAsync(
            ActiveTerritoryId,
            report.Value!.Id,
            Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Arah.Domain.Health.HealthAlertStatus.Validated,
            CancellationToken.None);

        Assert.True(validated);
        Assert.DoesNotContain(dataStore.Posts, post => post.Type == PostType.Alert);
    }

    [Fact]
    public async Task ReportService_DeduplicatesPostReports()
    {
        var dataStore = new InMemoryDataStore();
        var reportRepository = new InMemoryReportRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var sanctionRepository = new InMemorySanctionRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new ReportService(reportRepository, feedRepository, userRepository, sanctionRepository, mediaAttachmentRepository, auditLogger, EventBus, unitOfWork);

        var reporterId = Guid.NewGuid();
        var postId = dataStore.Posts[0].Id;

        var created = await service.ReportPostAsync(
            reporterId,
            postId,
            "SPAM",
            null,
            CancellationToken.None);

        Assert.True(created.created);
        Assert.NotNull(created.report);

        var duplicate = await service.ReportPostAsync(
            reporterId,
            postId,
            "SPAM",
            "repetido",
            CancellationToken.None);

        Assert.False(duplicate.created);
        Assert.Null(duplicate.report);
    }

    [Fact]
    public async Task ReportService_RejectsUnknownTargets()
    {
        var dataStore = new InMemoryDataStore();
        var reportRepository = new InMemoryReportRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var sanctionRepository = new InMemorySanctionRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new ReportService(reportRepository, feedRepository, userRepository, sanctionRepository, mediaAttachmentRepository, auditLogger, EventBus, unitOfWork);

        var missingPost = await service.ReportPostAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "SPAM",
            null,
            CancellationToken.None);

        Assert.Equal("Post not found.", missingPost.error);

        var missingUser = await service.ReportUserAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "SPAM",
            null,
            CancellationToken.None);

        Assert.Equal("User not found.", missingUser.error);
    }

    [Fact]
    public async Task UserBlockService_DeduplicatesBlocks()
    {
        var dataStore = new InMemoryDataStore();
        var blockRepository = new InMemoryUserBlockRepository(dataStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new UserBlockService(blockRepository, userRepository, auditLogger, unitOfWork);

        var blockerId = Guid.NewGuid();
        var blockedId = dataStore.Users[0].Id;

        var created = await service.BlockAsync(blockerId, blockedId, CancellationToken.None);
        Assert.True(created.created);
        Assert.NotNull(created.block);

        var duplicate = await service.BlockAsync(blockerId, blockedId, CancellationToken.None);
        Assert.False(duplicate.created);
        Assert.Null(duplicate.block);
    }

    [Fact]
    public async Task FeedService_FiltersBlockedAuthors()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);

        var blockerId = dataStore.Users[1].Id;
        var blockedId = dataStore.Users[0].Id;
        var blockRepository = new InMemoryUserBlockRepository(dataStore);

        await blockRepository.AddAsync(
            new UserBlock(blockerId, blockedId, DateTime.UtcNow),
            CancellationToken.None);

        var posts = await service.ListForTerritoryAsync(
            ActiveTerritoryId,
            blockerId,
            null,
            null,
            filterByInterests: false,
            prioritizeConnections: false,
            CancellationToken.None);

        Assert.Empty(posts);
    }

    [Fact]
    public async Task EventsService_SetsCreatedByMembershipForVisitor()
    {
        var dataStore = new InMemoryDataStore();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var featureFlags = new InMemoryFeatureFlagService();
        var mediaConfigRepository = new InMemoryTerritoryMediaConfigRepository(dataStore);
        var globalMediaLimits = new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            mediaConfigRepository,
            featureFlags,
            unitOfWork,
            globalMediaLimits);
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        var visitorId = Guid.NewGuid();
        await userRepository.AddAsync(
            new User(
                visitorId,
                "Visitante",
                "visitante@Arah.com",
                null,
                "DOC-1",
                "(00) 90000-0000",
                "Rua 1",
                "google",
                "visitor-external",
                DateTime.UtcNow),
            CancellationToken.None);

        var create = await service.CreateEventAsync(
            ActiveTerritoryId,
            visitorId,
            "Evento visitante",
            "Detalhes",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(1).AddHours(2),
            -23.0,
            -45.0,
            "Praça central",
            null,
            null,
            CancellationToken.None);

        Assert.True(create.IsSuccess);
        Assert.NotNull(create.Value);
        Assert.Equal(MembershipRole.Visitor, create.Value!.Event.CreatedByMembership);
    }

    [Fact]
    public async Task EventsService_SetsCreatedByMembershipForResident()
    {
        var dataStore = new InMemoryDataStore();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var featureFlags = new InMemoryFeatureFlagService();
        var mediaConfigRepository = new InMemoryTerritoryMediaConfigRepository(dataStore);
        var globalMediaLimits = new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            mediaConfigRepository,
            featureFlags,
            unitOfWork,
            globalMediaLimits);
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        var residentId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var create = await service.CreateEventAsync(
            ActiveTerritoryId,
            residentId,
            "Evento morador",
            "Detalhes",
            DateTime.UtcNow.AddDays(3),
            null,
            -23.1,
            -45.1,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.True(create.IsSuccess);
        Assert.NotNull(create.Value);
        Assert.Equal(MembershipRole.Resident, create.Value!.Event.CreatedByMembership);
    }

    [Fact]
    public async Task EventsService_UpsertsParticipation()
    {
        var dataStore = new InMemoryDataStore();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var featureFlags = new InMemoryFeatureFlagService();
        var mediaConfigRepository = new InMemoryTerritoryMediaConfigRepository(dataStore);
        var globalMediaLimits = new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            mediaConfigRepository,
            featureFlags,
            unitOfWork,
            globalMediaLimits);
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        var eventId = Guid.NewGuid();
        var territoryEvent = new TerritoryEvent(
            eventId,
            ActiveTerritoryId,
            "Mutirão",
            "Detalhes",
            DateTime.UtcNow.AddDays(5),
            null,
            -23.2,
            -45.2,
            null,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            MembershipRole.Resident,
            EventStatus.Scheduled,
            DateTime.UtcNow,
            DateTime.UtcNow);
        await eventRepository.AddAsync(territoryEvent, CancellationToken.None);

        var userId = Guid.NewGuid();
        await service.SetParticipationAsync(eventId, userId, EventParticipationStatus.Interested, CancellationToken.None);
        await service.SetParticipationAsync(eventId, userId, EventParticipationStatus.Confirmed, CancellationToken.None);

        Assert.Single(dataStore.EventParticipations);
        Assert.Equal(EventParticipationStatus.Confirmed, dataStore.EventParticipations[0].Status);
    }

    [Fact]
    public async Task EventsService_RemovesParticipation_Idempotently()
    {
        var dataStore = new InMemoryDataStore();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (_, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            new InMemoryTerritoryMediaConfigRepository(dataStore),
            new InMemoryFeatureFlagService(),
            unitOfWork,
            new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits());
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        var eventId = Guid.NewGuid();
        await eventRepository.AddAsync(new TerritoryEvent(
            eventId,
            ActiveTerritoryId,
            "Roda de conversa",
            null,
            DateTime.UtcNow.AddDays(3),
            null,
            -23.2,
            -45.2,
            null,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            MembershipRole.Resident,
            EventStatus.Scheduled,
            DateTime.UtcNow,
            DateTime.UtcNow), CancellationToken.None);

        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        await service.SetParticipationAsync(eventId, userId, EventParticipationStatus.Confirmed, CancellationToken.None);
        await service.SetParticipationAsync(eventId, otherId, EventParticipationStatus.Interested, CancellationToken.None);

        var first = await service.RemoveParticipationAsync(eventId, userId, CancellationToken.None);
        var again = await service.RemoveParticipationAsync(eventId, userId, CancellationToken.None);
        var missing = await service.RemoveParticipationAsync(Guid.NewGuid(), userId, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(again.IsSuccess);
        Assert.False(missing.IsSuccess);
        Assert.Single(dataStore.EventParticipations);
        Assert.Equal(otherId, dataStore.EventParticipations[0].UserId);
    }

    [Fact]
    public async Task EventsService_ListsByTerritoryAndCounts()
    {
        var dataStore = new InMemoryDataStore();
        dataStore.TerritoryEvents.Clear();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var featureFlags = new InMemoryFeatureFlagService();
        var mediaConfigRepository = new InMemoryTerritoryMediaConfigRepository(dataStore);
        var globalMediaLimits = new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            mediaConfigRepository,
            featureFlags,
            unitOfWork,
            globalMediaLimits);
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        var eventA = new TerritoryEvent(
            Guid.NewGuid(),
            ActiveTerritoryId,
            "Evento A",
            null,
            DateTime.UtcNow.AddDays(1),
            null,
            -23.2,
            -45.2,
            null,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            MembershipRole.Resident,
            EventStatus.Scheduled,
            DateTime.UtcNow,
            DateTime.UtcNow);
        var eventB = new TerritoryEvent(
            Guid.NewGuid(),
            ActiveTerritoryId,
            "Evento B",
            null,
            DateTime.UtcNow.AddDays(10),
            null,
            -23.25,
            -45.25,
            null,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            MembershipRole.Resident,
            EventStatus.Scheduled,
            DateTime.UtcNow,
            DateTime.UtcNow);
        await eventRepository.AddAsync(eventA, CancellationToken.None);
        await eventRepository.AddAsync(eventB, CancellationToken.None);

        await participationRepository.UpsertAsync(
            new EventParticipation(eventA.Id, Guid.NewGuid(), EventParticipationStatus.Confirmed, DateTime.UtcNow, DateTime.UtcNow),
            CancellationToken.None);
        await participationRepository.UpsertAsync(
            new EventParticipation(eventA.Id, Guid.NewGuid(), EventParticipationStatus.Interested, DateTime.UtcNow, DateTime.UtcNow),
            CancellationToken.None);

        var results = await service.ListEventsAsync(
            ActiveTerritoryId,
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(2),
            null,
            CancellationToken.None);

        Assert.Single(results);
        var summary = results[0];
        Assert.Equal(eventA.Id, summary.Event.Id);
        Assert.Equal(1, summary.ConfirmedCount);
        Assert.Equal(1, summary.InterestedCount);
    }

    [Fact]
    public async Task EventsService_FiltersNearbyEvents()
    {
        var dataStore = new InMemoryDataStore();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var featureFlags = new InMemoryFeatureFlagService();
        var mediaConfigRepository = new InMemoryTerritoryMediaConfigRepository(dataStore);
        var globalMediaLimits = new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            mediaConfigRepository,
            featureFlags,
            unitOfWork,
            globalMediaLimits);
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        var nearbyEvent = new TerritoryEvent(
            Guid.NewGuid(),
            ActiveTerritoryId,
            "Evento perto",
            null,
            DateTime.UtcNow.AddDays(1),
            null,
            -23.3501,
            -44.8912,
            null,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            MembershipRole.Resident,
            EventStatus.Scheduled,
            DateTime.UtcNow,
            DateTime.UtcNow);
        var farEvent = new TerritoryEvent(
            Guid.NewGuid(),
            ActiveTerritoryId,
            "Evento longe",
            null,
            DateTime.UtcNow.AddDays(1),
            null,
            -22.0,
            -44.0,
            null,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            MembershipRole.Resident,
            EventStatus.Scheduled,
            DateTime.UtcNow,
            DateTime.UtcNow);

        await eventRepository.AddAsync(nearbyEvent, CancellationToken.None);
        await eventRepository.AddAsync(farEvent, CancellationToken.None);

        var results = await service.GetEventsNearbyAsync(
            -23.35,
            -44.89,
            5,
            null,
            null,
            ActiveTerritoryId,
            CancellationToken.None);

        Assert.Single(results);
        Assert.Equal(nearbyEvent.Id, results[0].Event.Id);
    }

    [Fact]
    public async Task FeedService_AllowsPostsWithoutGeoAnchors()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);

        var created = await service.CreatePostAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            "Post sem geo",
            "Conteudo",
            PostType.General,
            PostVisibility.Public,
            PostStatus.Published,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.True(created.IsSuccess);
        Assert.NotNull(created.Value);
        Assert.DoesNotContain(dataStore.PostGeoAnchors, anchor => anchor.PostId == created.Value!.Id);
    }

    [Fact]
    public async Task FeedService_PersistsGeoAnchorsFromMediaMetadata()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);

        var created = await service.CreatePostAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            "Post com midia",
            "Conteudo",
            PostType.General,
            PostVisibility.Public,
            PostStatus.Published,
            null,
            new List<GeoAnchorInput>
            {
                new(-23.3701, -45.0201, "POST")
            },
            null,
            null,
            CancellationToken.None);

        Assert.True(created.IsSuccess);
        Assert.NotNull(created.Value);

        var anchors = dataStore.PostGeoAnchors.Where(anchor => anchor.PostId == created.Value!.Id).ToList();
        Assert.Single(anchors);
        Assert.Equal("POST", anchors[0].Type);
    }

    [Fact]
    public async Task FeedService_DeduplicatesAndLimitsGeoAnchors()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);

        var anchors = new List<GeoAnchorInput>
        {
            new(-23.123456, -45.123456, "POST"),
            new(-23.123459, -45.123459, "POST")
        };

        for (var i = 0; i < 60; i += 1)
        {
            anchors.Add(new GeoAnchorInput(-23.0 - i * 0.01, -45.0 - i * 0.01, "POST"));
        }

        var created = await service.CreatePostAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            "Post com muitas midias",
            "Conteudo",
            PostType.General,
            PostVisibility.Public,
            PostStatus.Published,
            null,
            anchors,
            null,
            null,
            CancellationToken.None);

        Assert.True(created.IsSuccess);
        Assert.NotNull(created.Value);

        var savedAnchors = dataStore.PostGeoAnchors.Where(anchor => anchor.PostId == created.Value!.Id).ToList();
        Assert.Equal(50, savedAnchors.Count);
    }

    [Fact]
    public async Task FeedService_FiltersByMapEntity()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);

        var entityId = dataStore.MapEntities[0].Id;
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var post = new CommunityPost(
            Guid.NewGuid(),
            ActiveTerritoryId,
            Guid.NewGuid(),
            "Post com entidade",
            "Conteudo",
            PostType.General,
            PostVisibility.Public,
            PostStatus.Published,
            entityId,
            DateTime.UtcNow);

        await feedRepository.AddPostAsync(post, CancellationToken.None);

        var filtered = await service.ListForTerritoryAsync(
            ActiveTerritoryId,
            Guid.NewGuid(),
            entityId,
            null,
            filterByInterests: false,
            prioritizeConnections: false,
            CancellationToken.None);

        Assert.Contains(filtered, item => item.MapEntityId == entityId);
    }

    [Fact]
    public async Task MembershipService_AllowsDocumentVerification()
    {
        var dataStore = new InMemoryDataStore();
        var repository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var territoryRepository = new InMemoryTerritoryRepository(SharedStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var settingsRepository = new InMemoryMembershipSettingsRepository(SharedStore);
        var service = new MembershipService(repository, settingsRepository, territoryRepository, auditLogger, unitOfWork);

        var userId = Guid.NewGuid();
        var membershipResult = await service.BecomeResidentAsync(userId, ActiveTerritoryId, CancellationToken.None);
        Assert.True(membershipResult.IsSuccess);
        var membership = membershipResult.Value!;

        var verifyResult = await service.VerifyResidencyByDocumentAsync(
            userId,
            ActiveTerritoryId,
            DateTime.UtcNow,
            CancellationToken.None);
        Assert.True(verifyResult.IsSuccess);

        var updated = await repository.GetByUserAndTerritoryAsync(userId, ActiveTerritoryId, CancellationToken.None);
        Assert.Equal(ResidencyVerification.DocumentVerified, updated!.ResidencyVerification);
    }

    [Fact]
    public async Task MembershipService_AllowsVisitorUpgradeToResident()
    {
        var dataStore = new InMemoryDataStore();
        var repository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var territoryRepository = new InMemoryTerritoryRepository(SharedStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var settingsRepository = new InMemoryMembershipSettingsRepository(SharedStore);
        var service = new MembershipService(repository, settingsRepository, territoryRepository, auditLogger, unitOfWork);

        var userId = Guid.NewGuid();

        var visitor = await service.EnterAsVisitorAsync(userId, ActiveTerritoryId, CancellationToken.None);

        var upgradedResult = await service.BecomeResidentAsync(userId, ActiveTerritoryId, CancellationToken.None);
        Assert.True(upgradedResult.IsSuccess);
        var upgraded = upgradedResult.Value!;

        Assert.Equal(visitor.Id, upgraded.Id);
        Assert.Equal(MembershipRole.Resident, upgraded.Role);
        // Como já há um Resident validado no território (do InMemoryDataStore), o novo Resident fica Unverified
        Assert.Equal(ResidencyVerification.None, upgraded.ResidencyVerification);
    }

    [Fact]
    public async Task ReportService_AppliesThresholdsForPostAndUser()
    {
        var dataStore = new InMemoryDataStore();
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var reportRepository = new InMemoryReportRepository(dataStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var sanctionRepository = new InMemorySanctionRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var service = new ReportService(
            reportRepository,
            feedRepository,
            userRepository,
            sanctionRepository,
            mediaAttachmentRepository,
            auditLogger,
            EventBus,
            new InMemoryUnitOfWork());

        var postId = dataStore.Posts[0].Id;

        for (var i = 0; i < 3; i += 1)
        {
            var result = await service.ReportPostAsync(
                Guid.NewGuid(),
                postId,
                "SPAM",
                null,
                CancellationToken.None);
            Assert.True(result.created);
        }

        var post = await feedRepository.GetPostAsync(postId, CancellationToken.None);
        Assert.NotNull(post);
        Assert.Equal(PostStatus.Hidden, post!.Status);

        var userId = dataStore.Users[0].Id;
        for (var i = 0; i < 3; i += 1)
        {
            var result = await service.ReportUserAsync(
                Guid.NewGuid(),
                ActiveTerritoryId,
                userId,
                "SPAM",
                null,
                CancellationToken.None);
            Assert.True(result.created);
        }

        Assert.Contains(dataStore.Sanctions, sanction =>
            sanction.TargetId == userId &&
            sanction.Type == SanctionType.PostingRestriction);
    }

    [Fact]
    public async Task FeedService_BlocksPostingWhenSanctioned()
    {
        var dataStore = new InMemoryDataStore();
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var featureFlags = new InMemoryFeatureFlagService();
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var blockRepository = new InMemoryUserBlockRepository(dataStore);
        var mapRepository = new InMemoryMapRepository(dataStore);
        var geoAnchorRepository = new InMemoryPostGeoAnchorRepository(dataStore);
        var postAssetRepository = new InMemoryPostAssetRepository(dataStore);
        var assetRepository = new InMemoryAssetRepository(dataStore);
        var sanctionRepository = new InMemorySanctionRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();

        var restrictedUserId = dataStore.Users[0].Id;
        await sanctionRepository.AddAsync(
            new Sanction(
                Guid.NewGuid(),
                ActiveTerritoryId,
                SanctionScope.Territory,
                SanctionTargetType.User,
                restrictedUserId,
                SanctionType.PostingRestriction,
                "Threshold",
                SanctionStatus.Active,
                DateTime.UtcNow.AddMinutes(-5),
                DateTime.UtcNow.AddDays(1),
                DateTime.UtcNow),
            CancellationToken.None);

        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);

        var result = await service.CreatePostAsync(
            ActiveTerritoryId,
            restrictedUserId,
            "Post bloqueado",
            "Conteudo",
            PostType.General,
            PostVisibility.Public,
            PostStatus.Published,
            null,
            new List<GeoAnchorInput>
            {
                new(-23.0, -45.0, "POST")
            },
            null,
            null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task FeedService_ListForTerritoryPagedAsync_ReturnsPagedResults()
    {
        var dataStore = new InMemoryDataStore();
        var service = FeedServiceTestHelper.CreateFeedService(dataStore, SharedStore, EventBus);
        var userId = dataStore.Users[0].Id;

        // Criar alguns posts
        for (int i = 0; i < 25; i++)
        {
            await service.CreatePostAsync(
                ActiveTerritoryId,
                userId,
                $"Post {i}",
                $"Content {i}",
                PostType.General,
                PostVisibility.Public,
                PostStatus.Published,
                null,
                null,
                null,
                null,
                CancellationToken.None);
        }

        var pagination = new Arah.Application.Common.PaginationParameters(1, 10);
        var page1 = await service.ListForTerritoryPagedAsync(
            ActiveTerritoryId,
            userId,
            null,
            null,
            pagination,
            filterByInterests: false,
            prioritizeConnections: false,
            CancellationToken.None);

        Assert.Equal(10, page1.Items.Count);
        Assert.Equal(1, page1.PageNumber);
        Assert.Equal(10, page1.PageSize);
        Assert.True(page1.TotalCount >= 25);
        Assert.True(page1.HasNextPage);

        var pagination2 = new Arah.Application.Common.PaginationParameters(2, 10);
        var page2 = await service.ListForTerritoryPagedAsync(
            ActiveTerritoryId,
            userId,
            null,
            null,
            pagination2,
            filterByInterests: false,
            prioritizeConnections: false,
            CancellationToken.None);

        Assert.Equal(10, page2.Items.Count);
        Assert.Equal(2, page2.PageNumber);
        Assert.True(page2.HasPreviousPage);
    }

    [Fact]
    public async Task TerritoryService_ListAvailablePagedAsync_ReturnsPagedResults()
    {
        var dataStore = new InMemoryDataStore();
        var repository = new InMemoryTerritoryRepository(SharedStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new TerritoryService(repository, unitOfWork);

        var pagination = new Arah.Application.Common.PaginationParameters(1, 5);
        var result = await service.ListAvailablePagedAsync(pagination, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Items.Count <= 5);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(5, result.PageSize);
        Assert.True(result.TotalCount >= 0);
    }

    [Fact]
    public async Task HealthService_ListAlertsPagedAsync_ReturnsPagedResults()
    {
        var dataStore = new InMemoryDataStore();
        var alertRepository = new InMemoryHealthAlertRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var featureFlags = new InMemoryFeatureFlagService();
        featureFlags.SetEnabledFlags(ActiveTerritoryId, new List<FeatureFlag> { FeatureFlag.AlertPosts });
        var featureFlagCache = new FeatureFlagCacheService(featureFlags, cache);
        var featureGuard = new TerritoryFeatureFlagGuard(featureFlagCache);
        var service = new HealthService(
            alertRepository,
            feedRepository,
            auditLogger,
            unitOfWork,
            featureGuard,
            alertCache: null);

        // Criar múltiplos alerts
        for (int i = 0; i < 8; i++)
        {
            var alert = new HealthAlert(
                Guid.NewGuid(),
                ActiveTerritoryId,
                dataStore.Users[0].Id,
                $"Alert {i}",
                $"Description {i}",
                HealthAlertStatus.Pending,
                DateTime.UtcNow.AddMinutes(-i));
            await alertRepository.AddAsync(alert, CancellationToken.None);
        }

        var pagination = new Arah.Application.Common.PaginationParameters(1, 5);
        var result = await service.ListAlertsPagedAsync(
            ActiveTerritoryId,
            pagination,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Items.Count <= 5);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(5, result.PageSize);
        Assert.True(result.TotalCount >= 8);
    }

    [Fact]
    public async Task PlatformFeeService_ListActivePagedAsync_ReturnsPagedResults()
    {
        var dataStore = new InMemoryDataStore();
        var configRepository = new InMemoryPlatformFeeConfigRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new PlatformFeeService(configRepository, unitOfWork);

        // Criar múltiplas configurações
        for (int i = 0; i < 6; i++)
        {
            var config = new PlatformFeeConfig(
                Guid.NewGuid(),
                ActiveTerritoryId,
                (ItemType)(i % 2),
                PlatformFeeMode.Percentage,
                10m + i,
                "BRL",
                true,
                DateTime.UtcNow,
                DateTime.UtcNow);
            await configRepository.AddAsync(config, CancellationToken.None);
        }

        var pagination = new Arah.Application.Common.PaginationParameters(1, 5);
        var result = await service.ListActivePagedAsync(
            ActiveTerritoryId,
            pagination,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Items.Count <= 5);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(5, result.PageSize);
        Assert.True(result.TotalCount >= 6);
    }

    [Fact]
    public async Task EventsService_GetEventParticipantsAsync_ReturnsParticipants()
    {
        var dataStore = new InMemoryDataStore();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var featureFlags = new InMemoryFeatureFlagService();
        var mediaConfigRepository = new InMemoryTerritoryMediaConfigRepository(dataStore);
        var globalMediaLimits = new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            mediaConfigRepository,
            featureFlags,
            unitOfWork,
            globalMediaLimits);
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        var eventId = Guid.NewGuid();
        var territoryEvent = new TerritoryEvent(
            eventId,
            ActiveTerritoryId,
            "Evento Teste",
            "Detalhes",
            DateTime.UtcNow.AddDays(5),
            null,
            -23.2,
            -45.2,
            null,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            MembershipRole.Resident,
            EventStatus.Scheduled,
            DateTime.UtcNow,
            DateTime.UtcNow);
        await eventRepository.AddAsync(territoryEvent, CancellationToken.None);

        var userId1 = Guid.NewGuid();
        var userId2 = Guid.NewGuid();

        // Criar participações
        await participationRepository.UpsertAsync(
            new EventParticipation(eventId, userId1, EventParticipationStatus.Confirmed, DateTime.UtcNow, DateTime.UtcNow),
            CancellationToken.None);
        await participationRepository.UpsertAsync(
            new EventParticipation(eventId, userId2, EventParticipationStatus.Interested, DateTime.UtcNow, DateTime.UtcNow),
            CancellationToken.None);

        // Act
        var result = await service.GetEventParticipantsAsync(eventId, null, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task EventsService_GetEventParticipantsAsync_WhenEventNotFound_ReturnsFailure()
    {
        var dataStore = new InMemoryDataStore();
        var eventRepository = new InMemoryTerritoryEventRepository(dataStore);
        var participationRepository = new InMemoryEventParticipationRepository(dataStore);
        var feedRepository = new InMemoryFeedRepository(dataStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var membershipRepository = new InMemoryTerritoryMembershipRepository(SharedStore);
        var userRepository = new InMemoryUserRepository(SharedStore);
        var (membershipAccessRules, accessEvaluator) = CreateAccessEvaluator(SharedStore, membershipRepository, userRepository, cache);
        var mediaAssetRepository = new InMemoryMediaAssetRepository(dataStore);
        var mediaAttachmentRepository = new InMemoryMediaAttachmentRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var featureFlags = new InMemoryFeatureFlagService();
        var mediaConfigRepository = new InMemoryTerritoryMediaConfigRepository(dataStore);
        var globalMediaLimits = new Arah.Infrastructure.InMemory.InMemoryGlobalMediaLimits();
        var mediaConfigService = new Arah.Application.Services.Media.TerritoryMediaConfigService(
            mediaConfigRepository,
            featureFlags,
            unitOfWork,
            globalMediaLimits);
        var service = new EventsService(
            eventRepository,
            participationRepository,
            feedRepository,
            mediaAssetRepository,
            mediaAttachmentRepository,
            mediaConfigService,
            accessEvaluator,
            userRepository,
            unitOfWork);

        // Act
        var result = await service.GetEventParticipantsAsync(Guid.NewGuid(), null, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains("not found", result.Error, StringComparison.OrdinalIgnoreCase);
    }
}
