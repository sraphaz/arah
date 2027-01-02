using Arah.Api.Security;
using Arah.Api.Services.Journeys;
using Arah.Api.Services.Journeys.Backend;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Connections;
using Arah.Application.Interfaces.Geo;
using Arah.Modules.Assets.Application.Interfaces;
using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Application.Interfaces.Media;
using Arah.Application.Interfaces.Users;
using Arah.Application.Services.Connections;
using Arah.Domain.Connections;
using Arah.Application.Services;
using Arah.Application.Services.Fiscal;
using Arah.Application.Events;
using Arah.Infrastructure;
using Arah.Infrastructure.Eventing;
using Arah.Infrastructure.Email;
using Arah.Infrastructure.FileStorage;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Media;
using Arah.Infrastructure.Outbox;
using Arah.Infrastructure.Postgres;
using Arah.Infrastructure.Geo;
using Arah.Infrastructure.DataSources;
using Arah.Infrastructure.Intelligence;
using Arah.Infrastructure.Security;
using Arah.Infrastructure.Shared.Postgres;
using Arah.Application;
using Arah.Infrastructure.Shared;
using Arah.Modules.Feed;
using Arah.Modules.Marketplace;
using Arah.Modules.Events;
using Arah.Modules.Map;
using Arah.Modules.Chat;
using Arah.Modules.Subscriptions;
using Arah.Modules.Moderation;
using Arah.Modules.Notifications;
using Arah.Modules.Alerts;
using Arah.Modules.Assets;
using Arah.Modules.Admin;
using Arah.Modules.Connections;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arah.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddPlatformServices();
        services.AddFeedServices();
        services.AddConnectionServices();
        services.AddCoreApplicationServices();
        services.AddSubscriptionServices();
        services.AddSupportingServices();
        services.AddJourneyServices();
        services.AddPolicyServices();
        services.AddAccessAndSecurityServices();

        return services;
    }

    private static IServiceCollection AddPlatformServices(this IServiceCollection services)
    {
        // Platform services (cross-cutting)
        services.AddScoped<MembershipAccessRules>();
        // AccessEvaluator será registrado depois para permitir injeção dos serviços de políticas
        services.AddScoped<CurrentUserAccessor>();

        // Cache services
        services.AddScoped<TerritoryCacheService>();
        services.AddScoped<FeatureFlagCacheService>();
        services.AddScoped<UserBlockCacheService>();
        services.AddScoped<MapEntityCacheService>();
        services.AddScoped<EventCacheService>();
        services.AddScoped<AlertCacheService>();
        services.AddScoped<CacheInvalidationService>();

        // Feature flags guards (territory-scoped)
        services.AddScoped<TerritoryFeatureFlagGuard>();
        services.AddScoped<IGeoConvergenceBypassService, GeoConvergenceBypassService>();

        return services;
    }

    private static IServiceCollection AddFeedServices(this IServiceCollection services)
    {
        // Feed services (refactored)
        services.AddScoped<PostCreationService>();
        services.AddScoped<PostEditService>();
        services.AddScoped<PostInteractionService>();
        services.AddScoped<PostFilterService>();
        services.AddScoped<FeedService>();

        return services;
    }

    private static IServiceCollection AddConnectionServices(this IServiceCollection services)
    {
        // Connections (Círculo de Amigos)
        services.AddScoped<ConnectionService>();
        services.AddScoped<ConnectionPrivacyService>();

        return services;
    }

    private static IServiceCollection AddCoreApplicationServices(this IServiceCollection services)
    {
        // Other services
        services.AddScoped<TerritoryService>();
        services.AddScoped<IMunicipalityTerritoryProvisioningService, MunicipalityTerritoryProvisioningService>();
        services.AddScoped<TerritoryEntryService>();
        services.AddScoped<ITerritoryProposalService, TerritoryProposalService>();
        services.AddScoped<AuthService>();
        services.AddScoped<PasswordResetService>();
        services.AddScoped<EmailConfirmationService>();
        services.AddScoped<MembershipService>();
        services.AddScoped<TerritoryFoundingService>();
        services.AddScoped<CuratorElectionService>();
        services.AddScoped<ResidencyRequestService>();
        services.AddScoped<JoinRequestService>();
        services.AddScoped<EventsService>();
        services.AddScoped<MapService>();
        services.AddScoped<MapPinsService>();
        // Fontes de dados abertos por território (semeadura do mapa); opções e gravação em AddDataSourceServices.
        services.AddScoped<Arah.Application.Services.DataSources.TerritoryDataSourceService>();
        services.AddScoped<ActiveTerritoryService>();
        services.AddScoped<HealthService>();
        services.AddScoped<TerritoryAssetService>();
        services.AddScoped<NaturalAssetService>();
        services.AddScoped<ReportableContentService>();
        services.AddScoped<ReportService>();
        services.AddScoped<UserBlockService>();
        services.AddScoped<FeatureFlagService>();
        services.AddScoped<StoreService>();
        services.AddScoped<ProducerCatalogService>();
        services.AddScoped<TransactionQuoteService>();
        services.AddScoped<RefundService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<PayoutConsolidationService>();
        services.AddScoped<TerritoryFinanceService>();
        services.AddScoped<WalletQueryService>();
        services.AddScoped<MerchantCommercialService>();
        services.AddScoped<TerritoryFiscalPackService>();
        services.AddScoped<MerchantFiscalGate>();
        services.AddScoped<MerchantFiscalProfileService>();
        services.AddScoped<TerritoryPaymentMethodsService>();
        services.AddSingleton<IFiscalPackCatalog, InMemoryFiscalPackCatalog>();
        services.AddScoped<StoreItemService>();
        services.AddScoped<InquiryService>();
        services.AddScoped<PlatformFeeService>();
        services.AddScoped<MarketFeeTransparencyService>();
        services.AddScoped<MarketDemoScenarioService>();
        services.AddScoped<FeeSplitConfigService>();
        services.AddScoped<CartService>();
        services.AddScoped<UserPreferencesService>();
        services.AddScoped<UserProfileService>();
        services.AddScoped<UserProfileStatsService>();

        return services;
    }

    private static IServiceCollection AddSubscriptionServices(this IServiceCollection services)
    {
        // Subscription services
        services.AddScoped<SubscriptionService>();
        services.AddScoped<CouponService>();
        services.AddScoped<SubscriptionPlanAdminService>();
        services.AddScoped<SubscriptionCapabilityService>();
        services.AddScoped<SubscriptionPlanSeedService>();
        services.AddScoped<SubscriptionTrialService>();
        services.AddScoped<SubscriptionRenewalService>();
        services.AddScoped<SubscriptionAnalyticsService>();
        services.AddScoped<StripeWebhookService>();
        services.AddScoped<MercadoPagoWebhookService>();
        services.AddScoped<Arah.Application.Interfaces.ISubscriptionGatewayFactory, Arah.Infrastructure.Payments.SubscriptionGatewayFactory>();

        // Subscription gateways (registrar ambos como ISubscriptionGateway)
        services.AddScoped<Arah.Application.Interfaces.ISubscriptionGateway, Arah.Infrastructure.Payments.StripeSubscriptionService>();
        services.AddScoped<Arah.Application.Interfaces.ISubscriptionGateway, Arah.Infrastructure.Payments.MercadoPagoSubscriptionService>();

        // Manter compatibilidade com IStripeSubscriptionService
        services.AddScoped<Arah.Application.Interfaces.IStripeSubscriptionService, Arah.Infrastructure.Payments.StripeSubscriptionService>();

        return services;
    }

    private static IServiceCollection AddSupportingServices(this IServiceCollection services)
    {
        services.AddScoped<UserInterestService>();
        services.AddScoped<VotingService>();
        services.AddScoped<TerritoryModerationService>();
        services.AddScoped<InterestFilterService>();
        services.AddScoped<TerritoryCharacterizationService>();
        services.AddScoped<CommunityDataExporter>();
        services.AddScoped<PlatformDataExporter>();
        services.AddScoped<DataExportService>();
        services.AddScoped<AccountContentRetirement>();
        services.AddScoped<AccountDeletionService>();
        services.AddScoped<AnalyticsService>();
        services.AddScoped<PushNotificationService>();
        services.AddScoped<SavedPostService>();
        services.AddScoped<Arah.Application.Services.Users.SavedStoreItemService>();
        services.AddScoped<PlaceClaimService>();
        services.AddScoped<DemandService>();
        services.AddScoped<Arah.Application.Services.Cooperation.OfferScheduleService>();
        services.AddScoped<Arah.Application.Services.Cooperation.ProjectOfferMatcher>();
        services.AddScoped<ProjectService>();
        services.AddScoped<Arah.Application.Services.Insights.TerritoryInsightsService>();
        services.AddScoped<Arah.Application.Services.Insights.OwnerNumbersService>();
        services.AddScoped<GroupBuyService>();
        services.AddScoped<StayService>();
        services.AddScoped<StayFavoriteService>();
        services.AddScoped<StayReviewService>();
        services.AddScoped<DeliveryService>();
        services.AddScoped<CommunityWalletService>();
        services.AddScoped<CommunityFundService>();
        services.AddScoped<Arah.Application.Services.Wellness.WellnessService>();
        // FASE10: fotos e vídeos de pedidos, ofertas, hospedagens e compras coletivas.
        services.AddScoped<Arah.Application.Services.Media.IMediaOwnerResolver, Arah.Application.Services.Media.DemandMediaOwnerResolver>();
        services.AddScoped<Arah.Application.Services.Media.IMediaOwnerResolver, Arah.Application.Services.Media.DemandOfferMediaOwnerResolver>();
        services.AddScoped<Arah.Application.Services.Media.IMediaOwnerResolver, Arah.Application.Services.Media.StayListingMediaOwnerResolver>();
        services.AddScoped<Arah.Application.Services.Media.IMediaOwnerResolver, Arah.Application.Services.Media.GroupBuyMediaOwnerResolver>();
        services.AddScoped<Arah.Application.Services.Media.IMediaOwnerResolver, Arah.Application.Services.Media.WellnessSpaceMediaOwnerResolver>();
        services.AddScoped<Arah.Application.Services.Media.IMediaOwnerResolver, Arah.Application.Services.Media.WellnessOfferingMediaOwnerResolver>();
        services.AddScoped<Arah.Application.Services.Media.IMediaOwnerResolver, Arah.Application.Services.Media.ProjectMediaOwnerResolver>();
        services.AddScoped<Arah.Application.Services.Media.EntityMediaService>();
        services.AddScoped<Arah.Application.Services.Notifications.NotificationConfigService>();
        services.AddScoped<SystemPermissionService>();
        services.AddScoped<MembershipCapabilityService>();
        services.AddScoped<SystemConfigCacheService>();
        services.AddScoped<SystemConfigService>();
        services.AddScoped<WorkQueueService>();
        services.AddScoped<VerificationQueueService>();
        services.AddScoped<DocumentEvidenceService>();
        services.AddScoped<ModerationCaseService>();
        services.AddScoped<ChatService>();
        services.AddScoped<InputSanitizationService>();
        services.AddScoped<SellerPayoutService>();
        services.AddScoped<Arah.Application.Services.Payments.ReceivingAccountService>();
        services.AddScoped<TerritoryPayoutConfigService>();
        services.AddScoped<MediaService>();
        services.AddScoped<MediaAccessService>();
        services.AddScoped<RatingService>();
        services.AddScoped<MarketplaceSearchService>();
        services.AddScoped<UserActivityService>();
        services.AddScoped<Arah.Application.Interfaces.Media.IGlobalMediaLimits, Arah.Api.Services.GlobalMediaLimitsService>();
        services.AddScoped<Arah.Application.Services.Media.TerritoryMediaConfigService>();
        services.AddScoped<Arah.Application.Services.Users.UserMediaPreferencesService>();
        services.AddScoped<Arah.Application.Services.Media.MediaStorageConfigService>();
        services.AddScoped<Arah.Application.Interfaces.IEmailTemplateService>(sp =>
        {
            var env = sp.GetRequiredService<IWebHostEnvironment>();
            var templatesPath = Path.Combine(env.ContentRootPath, "Templates", "Email");
            var logger = sp.GetRequiredService<ILogger<Arah.Application.Services.EmailTemplateService>>();
            return new Arah.Application.Services.EmailTemplateService(logger, templatesPath);
        });
        services.AddScoped<Arah.Application.Services.EmailQueueService>();

        return services;
    }

    private static IServiceCollection AddJourneyServices(this IServiceCollection services)
    {
        // BFF Backends (usados pela API que ainda expõe /api/v2/journeys; o BFF é app separada que faz proxy para estes endpoints)
        services.AddScoped<IFeedJourneyBackend, InProcessFeedJourneyBackend>();
        services.AddScoped<IOnboardingJourneyBackend, InProcessOnboardingJourneyBackend>();
        services.AddScoped<IEventsJourneyBackend, InProcessEventsJourneyBackend>();
        // BFF Journey services (v2 - expostos pela API; o app BFF encaminha para aqui)
        services.AddScoped<IFeedJourneyService, FeedJourneyService>();
        services.AddScoped<IOnboardingJourneyService, OnboardingJourneyService>();
        services.AddScoped<IEventJourneyService, EventJourneyService>();

        return services;
    }

    private static IServiceCollection AddPolicyServices(this IServiceCollection services)
    {
        // Policies services
        services.AddScoped<TermsOfServiceService>();
        services.AddScoped<TermsAcceptanceService>();
        services.AddScoped<PrivacyPolicyService>();
        services.AddScoped<PrivacyPolicyAcceptanceService>();
        services.AddScoped<PolicyRequirementService>();

        return services;
    }

    private static IServiceCollection AddAccessAndSecurityServices(this IServiceCollection services)
    {
        // AccessEvaluator (registrado depois para permitir injeção dos serviços de políticas)
        services.AddScoped<AccessEvaluator>(sp =>
        {
            return new AccessEvaluator(
                sp.GetRequiredService<ITerritoryMembershipRepository>(),
                sp.GetRequiredService<IMembershipCapabilityRepository>(),
                sp.GetRequiredService<ISystemPermissionRepository>(),
                sp.GetRequiredService<MembershipAccessRules>(),
                sp.GetRequiredService<IDistributedCacheService>(),
                sp.GetService<CacheMetricsService>(),
                sp.GetService<PolicyRequirementService>(),
                sp.GetService<TermsAcceptanceService>(),
                sp.GetService<PrivacyPolicyAcceptanceService>(),
                // Curadoria provisória da fundação: sem os poderes sobre outras pessoas até a eleição.
                sp.GetService<ITerritoryFoundingRepository>());
        });

        // Payout Gateway
        services.AddScoped<IPayoutGateway, Arah.Infrastructure.Payments.MockPayoutGateway>();
        // IPaymentGateway é registrado por ambiente em Program.cs (mock apenas fora de produção).

        // Email Configuration (aplicável a ambos InMemory e Postgres)
        // Deve ser registrado aqui, não em AddPostgresRepositories, pois precisa estar disponível em testes
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }

    public static IServiceCollection AddEventHandlers(this IServiceCollection services)
    {
        services.AddScoped<IEventBus, InMemoryEventBus>();
        services.AddScoped<IEventHandler<PostCreatedEvent>, PostCreatedNotificationHandler>();
        services.AddScoped<IEventHandler<ReportCreatedEvent>, ReportCreatedNotificationHandler>();
        services.AddScoped<IEventHandler<ReportCreatedEvent>, ReportCreatedWorkItemHandler>();
        services.AddScoped<IEventHandler<SystemPermissionRevokedEvent>, SystemPermissionRevokedCacheHandler>();
        services.AddScoped<IEventHandler<MembershipCapabilityRevokedEvent>, MembershipCapabilityRevokedCacheHandler>();
        services.AddScoped<IEventHandler<TermsOfServicePublishedEvent>, TermsOfServicePublishedNotificationHandler>();
        services.AddScoped<IEventHandler<PrivacyPolicyPublishedEvent>, PrivacyPolicyPublishedNotificationHandler>();
        services.AddScoped<IEventHandler<ConnectionRequestedEvent>, ConnectionRequestedNotificationHandler>();
        services.AddScoped<IEventHandler<DemandNotificationEvent>, DemandNotificationHandler>();
        services.AddScoped<IEventHandler<ProjectNotificationEvent>, ProjectNotificationHandler>();
        services.AddScoped<IEventHandler<DeliveryNotificationEvent>, DeliveryNotificationHandler>();
        services.AddScoped<IEventHandler<WalletNotificationEvent>, WalletNotificationHandler>();
        services.AddScoped<IEventHandler<GroupBuyNotificationEvent>, GroupBuyNotificationHandler>();
        services.AddScoped<IEventHandler<ConnectionAcceptedEvent>, ConnectionAcceptedNotificationHandler>();

        return services;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var persistenceProvider = configuration.GetValue<string>("Persistence:Provider") ?? "InMemory";
        var isPostgres = string.Equals(persistenceProvider, "Postgres", StringComparison.OrdinalIgnoreCase);

        // Registrar repositórios de mídia logo no início quando Postgres (usados por TerritoryMediaConfigService e vários serviços).
        // Assim garantimos registro antes de módulos/DbContext que possam falhar.
        if (isPostgres)
        {
            services.AddScoped<ITerritoryMediaConfigRepository, PostgresTerritoryMediaConfigRepository>();
            services.AddScoped<IUserMediaPreferencesRepository, PostgresUserMediaPreferencesRepository>();
            services.AddScoped<IMediaStorageConfigRepository, PostgresMediaStorageConfigRepository>();
        }

        if (isPostgres)
        {
            services.AddPostgresInfrastructure(configuration);
        }
        else
        {
            services.AddInMemoryInfrastructure();
        }

        // Fallback: garantir repositórios de mídia quando Postgres (evita falha de DI se o bloco inicial não tiver sido executado)
        var persistenceAgain = configuration.GetValue<string>("Persistence:Provider") ?? "InMemory";
        if (string.Equals(persistenceAgain, "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            services.TryAddScoped<ITerritoryMediaConfigRepository, PostgresTerritoryMediaConfigRepository>();
            services.TryAddScoped<IUserMediaPreferencesRepository, PostgresUserMediaPreferencesRepository>();
            services.TryAddScoped<IMediaStorageConfigRepository, PostgresMediaStorageConfigRepository>();
        }

        services.AddCrossCuttingInfrastructure(configuration);
        // Executor das tarefas periódicas (sem tarefas em InMemory; o endpoint responde lista vazia).
        services.AddSingleton<Arah.Infrastructure.Background.RecurringJobRunner>();
        services.AddStorageInfrastructure(configuration);
        services.AddDistributedCacheInfrastructure(configuration);

        return services;
    }

    /// <summary>
    /// Registra uma tarefa periódica: sempre como <see cref="Arah.Infrastructure.Background.IRecurringJob"/>
    /// (executável pelo agendador) e, no modo InProcess, também como hosted service.
    /// </summary>
    public static IServiceCollection AddRecurringJob<TJob>(
        this IServiceCollection services,
        Arah.Infrastructure.Background.BackgroundJobsOptions options)
        where TJob : class, IHostedService, Arah.Infrastructure.Background.IRecurringJob
    {
        services.AddSingleton<TJob>();
        services.AddSingleton<Arah.Infrastructure.Background.IRecurringJob>(sp => sp.GetRequiredService<TJob>());
        if (!options.IsScheduled)
        {
            services.AddHostedService(sp => sp.GetRequiredService<TJob>());
        }

        return services;
    }

    private static IServiceCollection AddPostgresInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Registrar infraestrutura compartilhada primeiro (SharedDbContext e repositórios compartilhados)
        services.AddSharedInfrastructure(configuration);
        services.AddSharedCrossCuttingServices(configuration);

        // Registrar módulos (que registram suas próprias infraestruturas)
        var modules = new IModule[]
        {
            new FeedModule(),
            new MarketplaceModule(),
            new EventsModule(),
            new MapModule(),
            new ChatModule(),
            new SubscriptionsModule(),
            new ModerationModule(),
            new NotificationsModule(),
            new AlertsModule(),
            new AssetsModule(),
            new AdminModule(),
            new ConnectionsModule()
        };

        // Criar logger temporário para ModuleRegistry
        using var loggerFactory = LoggerFactory.Create(b => b.AddConsole().SetMinimumLevel(LogLevel.Information));
        var moduleRegistryLogger = loggerFactory.CreateLogger<ModuleRegistry>();
        var moduleRegistry = new ModuleRegistry(modules, moduleRegistryLogger);
        moduleRegistry.Apply(services, configuration);
        services.AddSingleton<IModuleRegistry>(moduleRegistry);

        // Registrar repositórios compartilhados adicionais (que não estão em módulos nem em Shared)
        // Nota: A maioria dos repositórios ainda está em Arah.Infrastructure.Postgres
        // e será migrada gradualmente para os módulos apropriados
        services.AddPostgresRepositories(configuration);

        // Connection Pool Metrics Service (usa IServiceScopeFactory para resolver DbContext por chamada; evita Singleton+Scoped)
        services.AddSingleton<ConnectionPoolMetricsService>(sp =>
        {
            var scopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
            var logger = sp.GetRequiredService<ILogger<ConnectionPoolMetricsService>>();
            return new ConnectionPoolMetricsService(scopeFactory, logger);
        });

        // Workers e serviços de background (TE-25.4). Cada um é uma tarefa periódica:
        // BackgroundJobs:Mode=InProcess (padrão) roda em laço na API; Scheduled deixa o agendador
        // externo chamar POST /api/v1/internal/jobs/run (plataformas que escalam a zero).
        var backgroundJobs = Arah.Infrastructure.Background.BackgroundJobsOptions.From(configuration);
        services.AddRecurringJob<OutboxDispatcherWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Background.PayoutProcessingWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Background.WellnessRefundWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Background.SubscriptionRenewalWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Email.EmailQueueWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Email.EventReminderWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Background.DataSourceSyncWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Background.IntelligenceIngestionWorker>(backgroundJobs);
        services.AddRecurringJob<Arah.Infrastructure.Background.InsightSnapshotWorker>(backgroundJobs);

        // Manter ArahDbContext temporariamente para compatibilidade (será removido na Fase 6)
        services.AddDbContext<ArahDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres"), npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
                npgsqlOptions.CommandTimeout(30);
            }));

        // Participantes do UoW composto: contexto principal e shared (módulos registram os deles no próprio Apply)
        services.AddScoped<IUnitOfWorkParticipant>(sp => new DbContextUnitOfWorkParticipant(sp.GetRequiredService<ArahDbContext>()));
        services.AddScoped<IUnitOfWorkParticipant>(sp => new DbContextUnitOfWorkParticipant(sp.GetRequiredService<SharedDbContext>()));

        services.AddScoped<DbContextTransactionScopeAdapter>();
        // IUnitOfWork = CompositeUnitOfWork: CommitAsync persiste todos os participantes; transação explícita delega ao adapter do contexto principal (ADR-017).
        services.AddScoped<IUnitOfWork>(sp =>
        {
            var participants = sp.GetServices<IUnitOfWorkParticipant>().ToList();
            var transactionScope = sp.GetRequiredService<DbContextTransactionScopeAdapter>();
            return new CompositeUnitOfWork(participants, transactionScope);
        });

        if (configuration.GetValue<bool>("Pilot:BootstrapAdminEnabled"))
        {
            services.AddHostedService<Arah.Infrastructure.Hosting.PilotAdminBootstrapHostedService>();
        }

        services.AddScoped<IFeeSplitRuleRepository, PostgresFeeSplitRuleRepository>();
        services.AddScoped<ITerritoryFiscalPackBindingRepository, PostgresTerritoryFiscalPackBindingRepository>();
        services.AddScoped<ITerritoryPaymentMethodsConfigRepository, PostgresTerritoryPaymentMethodsConfigRepository>();
        services.AddScoped<IMerchantFiscalProfileRepository, PostgresMerchantFiscalProfileRepository>();
        services.AddScoped<IWellnessRepository, PostgresWellnessRepository>();
        // Trava por cobrança/pedido entre instâncias (estornos e repasses).
        services.AddSingleton<IResourceLock>(new Arah.Infrastructure.Locks.PostgresResourceLock(configuration.GetConnectionString("Postgres")!));
        services.AddHostedService<Arah.Infrastructure.Hosting.FeeSplitRuleBootstrapHostedService>();

        return services;
    }

    private static IServiceCollection AddInMemoryInfrastructure(this IServiceCollection services)
    {
        // Shared InMemory (core: Territory, User, Membership, JoinRequest, UserPreferences, etc.)
        services.AddSharedInMemoryRepositories();
        services.AddSingleton<InMemoryDataStore>();
        services.AddSingleton<IUnitOfWork, InMemoryUnitOfWork>();
        services.AddSingleton<IResourceLock, Arah.Infrastructure.Locks.InMemoryResourceLock>();
        services.AddInMemoryRepositories();
        services.AddHostedService<Arah.Infrastructure.Hosting.FeeSplitRuleBootstrapHostedService>();
        services.AddSingleton<IEmailQueueRepository>(sp =>
            new InMemoryEmailQueueRepository(sp.GetRequiredService<InMemoryDataStore>()));

        return services;
    }

    private static IServiceCollection AddCrossCuttingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Email Configuration (aplicável a ambos InMemory e Postgres)
        services.Configure<EmailConfiguration>(configuration.GetSection("Email"));

        // Endereço público do app nos links de e-mail e avisos (BaseUrl no deploy) e regras do mercado.
        services.AddSingleton(new Arah.Application.Common.PublicLinks(configuration[Arah.Application.Common.PublicLinks.ConfigurationKey]));
        services.AddSingleton((configuration.GetSection(Arah.Application.Services.MarketplaceOptions.SectionName)
            .Get<Arah.Application.Services.MarketplaceOptions>() ?? new Arah.Application.Services.MarketplaceOptions()).Validate());

        // Push: Firebase Cloud Messaging (API HTTP v1) quando a conta de serviço está no deploy
        // (Firebase__ServiceAccountJson ou Firebase__ServiceAccountJsonBase64); sem ela, no-op.
        var firebase = configuration.GetSection(Arah.Infrastructure.Notifications.FirebasePushOptions.SectionName)
            .Get<Arah.Infrastructure.Notifications.FirebasePushOptions>() ?? new Arah.Infrastructure.Notifications.FirebasePushOptions();
        if (firebase.ReadServiceAccount() is not null)
        {
            services.AddSingleton(firebase);
            services.AddHttpClient<IPushNotificationProvider, Arah.Infrastructure.Notifications.FcmPushNotificationProvider>(client =>
                client.Timeout = TimeSpan.FromSeconds(Math.Max(1, firebase.TimeoutSeconds)));
        }
        else
        {
            services.AddScoped<IPushNotificationProvider, Arah.Infrastructure.Notifications.NoOpPushNotificationProvider>();
        }

        services.AddSingleton<Arah.Application.Interfaces.IObservabilityLogger, InMemoryObservabilityLogger>();
        services.AddGeoIntegrationServices(configuration);
        services.AddDataSourceServices(configuration);
        // Inteligência territorial (TI-1): desligada por padrão; World Monitor pelas respostas gravadas.
        services.AddIntelligenceServices(configuration);
        services.AddSingleton<ITokenService, JwtTokenService>();
        // Login social: confere o ID token do Firebase Authentication (Auth:Firebase:ProjectId).
        services.Configure<FirebaseAuthOptions>(configuration.GetSection(FirebaseAuthOptions.SectionName));
        services.AddHttpClient<FirebaseIdTokenVerifier>(client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddSingleton<IExternalIdentityVerifier>(sp => sp.GetRequiredService<FirebaseIdTokenVerifier>());
        services.Configure<Arah.Infrastructure.InMemory.RefreshTokenOptions>(configuration.GetSection("RefreshToken"));
        // Com Postgres, as sessões ficam no banco (sobrevivem a reinícios e valem entre instâncias).
        if (string.Equals(configuration.GetValue<string>("Persistence:Provider"), "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<Arah.Application.Interfaces.IRefreshTokenStore>(sp => new Arah.Infrastructure.Postgres.PostgresRefreshTokenStore(
                configuration.GetConnectionString("Postgres")!,
                sp.GetService<Microsoft.Extensions.Options.IOptions<Arah.Infrastructure.InMemory.RefreshTokenOptions>>()));
            // Desafios de 2FA no banco: valem entre instâncias e contam tentativas.
            services.AddSingleton<Arah.Application.Interfaces.ITwoFactorChallengeStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresTwoFactorChallengeStore(configuration.GetConnectionString("Postgres")!));
            // E-mail confirmado e revogação de tokens por pessoa.
            services.AddSingleton<Arah.Application.Interfaces.IUserSecurityStateStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresUserSecurityStateStore(configuration.GetConnectionString("Postgres")!));
            // Tentativas de senha por conta, contadas no banco (atômico entre instâncias).
            services.AddSingleton<Arah.Application.Interfaces.ILoginAttemptStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresLoginAttemptStore(configuration.GetConnectionString("Postgres")!));
            // Salvos do Mercado (aba Mercado de Salvos).
            services.AddSingleton<Arah.Application.Interfaces.ISavedStoreItemStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresSavedStoreItemStore(configuration.GetConnectionString("Postgres")!));
            // "Esta loja é minha": pedidos de lugar do mapa para a curadoria confirmar.
            services.AddSingleton<Arah.Application.Interfaces.IPlaceClaimStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresPlaceClaimStore(configuration.GetConnectionString("Postgres")!));
            // Projetos do território (FASE63).
            services.AddSingleton<IProjectRepository>(_ =>
                new Arah.Infrastructure.Postgres.PostgresProjectRepository(configuration.GetConnectionString("Postgres")!));
            // Insights do Território (FASE64): sugestões dispensadas e regras desligadas.
            services.AddSingleton<Arah.Application.Interfaces.IInsightPreferenceStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresInsightPreferenceStore(configuration.GetConnectionString("Postgres")!));
            services.AddSingleton<Arah.Application.Interfaces.ITerritoryInsightSnapshotStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresTerritoryInsightSnapshotStore(configuration.GetConnectionString("Postgres")!));
            // Cooperação (FASE65): modo e condições das ofertas.
            services.AddSingleton<Arah.Application.Interfaces.IDemandOfferTermsStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresDemandOfferTermsStore(configuration.GetConnectionString("Postgres")!));
            // Camada da plataforma (FASE66).
            services.AddSingleton<Arah.Application.Interfaces.IPlatformLayerRateStore>(_ =>
                new Arah.Infrastructure.Postgres.PostgresPlatformLayerRateStore(configuration.GetConnectionString("Postgres")!));
        }
        else
        {
            services.AddSingleton<Arah.Application.Interfaces.IRefreshTokenStore, Arah.Infrastructure.InMemory.InMemoryRefreshTokenStore>();
            services.AddSingleton<Arah.Application.Interfaces.ITwoFactorChallengeStore, TwoFactorChallengeMemory>();
            services.AddSingleton<Arah.Application.Interfaces.IUserSecurityStateStore, UserSecurityStateMemory>();
            services.AddSingleton<Arah.Application.Interfaces.ILoginAttemptStore, LoginAttemptMemory>();
            services.AddSingleton<Arah.Application.Interfaces.ISavedStoreItemStore, Arah.Application.Services.Users.SavedStoreItemMemory>();
            services.AddSingleton<Arah.Application.Interfaces.IPlaceClaimStore, PlaceClaimMemory>();
            services.AddSingleton<IProjectRepository, Arah.Infrastructure.Shared.InMemory.InMemoryProjectRepository>();
            services.AddSingleton<Arah.Application.Interfaces.IInsightPreferenceStore, Arah.Application.Services.Insights.InsightPreferenceMemory>();
            services.AddSingleton<Arah.Application.Interfaces.ITerritoryInsightSnapshotStore, Arah.Application.Services.Insights.InsightSnapshotMemory>();
            services.AddSingleton<Arah.Application.Interfaces.IDemandOfferTermsStore, Arah.Infrastructure.Shared.InMemory.InMemoryDemandOfferTermsStore>();
            // Em memória, o modelo de duas camadas vale desde a subida (como a migração no banco).
            var feeLayersStartUtc = DateTimeOffset.UtcNow;
            services.AddSingleton<Arah.Application.Interfaces.IPlatformLayerRateStore>(sp =>
                new PlatformLayerRateMemory(sp.GetRequiredService<MarketFeeLayersOptions>(), feeLayersStartUtc));
        }
        services.AddSingleton<Arah.Infrastructure.Security.ISecretsService, Arah.Infrastructure.Security.EnvironmentSecretsService>();

        return services;
    }

    private static IServiceCollection AddStorageInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var storageProvider = configuration.GetValue<string>("Storage:Provider") ?? "Local";
        if (string.Equals(storageProvider, "S3", StringComparison.OrdinalIgnoreCase))
        {
            var options = configuration.GetSection("Storage:S3").Get<S3StorageOptions>() ?? new S3StorageOptions();
            services.AddSingleton<IFileStorage>(_ => new S3FileStorage(options));
        }
        else
        {
            services.AddSingleton<IFileStorage>(_ => new LocalFileStorage(Path.Combine(AppContext.BaseDirectory, "app_data", "uploads")));
        }

        // Media Storage Configuration
        services.Configure<MediaStorageOptions>(configuration.GetSection("MediaStorage"));
        var walletOptions = configuration.GetSection(CommunityWalletOptions.SectionName).Get<CommunityWalletOptions>() ?? new CommunityWalletOptions();
        _ = walletOptions.Defaults(Guid.Empty); // padrões inválidos no deploy falham na subida, não a cada pedido
        services.AddSingleton(walletOptions);
        // Bem-estar (FASE51): padrões inválidos no deploy falham na subida.
        services.AddSingleton((configuration.GetSection(Arah.Application.Services.Wellness.WellnessOptions.SectionName).Get<Arah.Application.Services.Wellness.WellnessOptions>() ?? new Arah.Application.Services.Wellness.WellnessOptions()).Validate());
        services.AddSingleton(configuration.GetSection(TerritoryFoundingOptions.SectionName).Get<TerritoryFoundingOptions>() ?? new TerritoryFoundingOptions());
        services.AddSingleton(sp => sp.GetRequiredService<IConfiguration>().GetSection(EmailConfirmationOptions.SectionName).Get<EmailConfirmationOptions>() ?? new EmailConfirmationOptions());
        services.AddSingleton(configuration.GetSection(TerritoryEntryOptions.SectionName).Get<TerritoryEntryOptions>() ?? new TerritoryEntryOptions());
        var territoryFinance = configuration.GetSection(TerritoryFinanceOptions.SectionName).Get<TerritoryFinanceOptions>() ?? new TerritoryFinanceOptions();
        territoryFinance.Validate();
        services.AddSingleton(territoryFinance);
        var feeSplit = configuration.GetSection(FeeSplitOptions.SectionName).Get<FeeSplitOptions>() ?? new FeeSplitOptions();
        if (feeSplit.MinPlatformSharePercent is < 0 or > 100)
        {
            throw new InvalidOperationException("FeeSplit:MinPlatformSharePercent must be between 0 and 100.");
        }
        services.AddSingleton(feeSplit);
        // Taxa do Mercado em duas camadas (FASE66, ADR-027).
        var marketFeeLayers = configuration.GetSection(MarketFeeLayersOptions.SectionName).Get<MarketFeeLayersOptions>() ?? new MarketFeeLayersOptions();
        if (marketFeeLayers.TerritoryDefaultPercent < 0 || marketFeeLayers.TerritoryDefaultPercent > marketFeeLayers.TerritoryMaxPercent ||
            marketFeeLayers.PlatformDefaultPercent <= 0 || marketFeeLayers.PlatformDefaultPercent > marketFeeLayers.PlatformMaxPercent)
        {
            throw new InvalidOperationException("MarketFees: default percentages must be within their limits.");
        }
        services.AddSingleton(marketFeeLayers);
        services.AddSingleton(sp => new MarketFeeLayers(sp.GetRequiredService<Arah.Application.Interfaces.IPlatformLayerRateStore>(), marketFeeLayers));
        services.AddSingleton(configuration.GetSection(ResidencyGeoOptions.SectionName).Get<ResidencyGeoOptions>() ?? new ResidencyGeoOptions());

        // Media Storage Factory
        services.AddSingleton<MediaStorageFactory>();

        // Media Storage Service (criado via factory para suportar cache)
        services.AddScoped<IMediaStorageService>(sp =>
        {
            var factory = sp.GetRequiredService<MediaStorageFactory>();
            return factory.CreateStorageService();
        });

        // Media Processing Service
        services.AddScoped<IMediaProcessingService, LocalMediaProcessingService>();
        services.AddScoped<IMediaValidator, MediaValidator>();

        // Async Media Processing Background Service (opcional)
        var mediaStorageOptions = configuration.GetSection("MediaStorage").Get<MediaStorageOptions>() ?? new MediaStorageOptions();
        if (mediaStorageOptions.EnableAsyncProcessing)
        {
            services.AddSingleton<AsyncMediaProcessingBackgroundService>();
            services.AddHostedService(sp => sp.GetRequiredService<AsyncMediaProcessingBackgroundService>());
            services.AddSingleton<IAsyncMediaProcessor>(sp => sp.GetRequiredService<AsyncMediaProcessingBackgroundService>());
        }
        else
        {
            // NoOp se desabilitado
            services.AddSingleton<IAsyncMediaProcessor, NoOpAsyncMediaProcessor>();
        }

        return services;
    }

    private static IServiceCollection AddDistributedCacheInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Distributed Cache para URLs de mídia (se Redis estiver configurado)
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "Arah:";
            });
        }
        else
        {
            // Usar cache em memória se Redis não estiver disponível
            services.AddMemoryCache();
            services.AddSingleton<IDistributedCache, MemoryDistributedCache>();
        }

        return services;
    }

    private static IServiceCollection AddPostgresRepositories(this IServiceCollection services, IConfiguration configuration)
    {
        // Media (necessário para TerritoryMediaConfigService -> EventJourneyService e outros)
        services.AddScoped<ITerritoryMediaConfigRepository, PostgresTerritoryMediaConfigRepository>();
        services.AddScoped<IUserMediaPreferencesRepository, PostgresUserMediaPreferencesRepository>();
        services.AddScoped<IMediaStorageConfigRepository, PostgresMediaStorageConfigRepository>();

        // Repositórios core (Territory, User, Membership, JoinRequest, UserPreferences, UserInterest, Voting, Vote,
        // TerritoryCharacterization, MembershipSettings, MembershipCapability, SystemPermission, SystemConfig,
        // TermsOfService, TermsAcceptance, PrivacyPolicy, PrivacyPolicyAcceptance, UserDevice): AddSharedCrossCuttingServices (Shared)
        // IFeedRepository, IPostGeoAnchorRepository, IPostAssetRepository: registrados em Arah.Modules.Feed.Infrastructure.FeedModule
        // Events: registrado em Arah.Modules.Events.Infrastructure.EventsModule
        // Map: registrado em Arah.Modules.Map.Infrastructure.MapModule
        // Assets: registrado em Arah.Modules.Assets.Infrastructure.AssetsModule
        services.AddScoped<IActiveTerritoryStore, PostgresActiveTerritoryStore>();
        // Alerts: registrado em Arah.Modules.Alerts.Infrastructure.AlertsModule
        services.AddScoped<IFeatureFlagService, PostgresFeatureFlagService>();
        services.AddScoped<IAuditLogger, PostgresAuditLogger>();
        // IReportRepository, ISanctionRepository registrados em Arah.Modules.Moderation.Infrastructure.ModerationModule
        services.AddScoped<IUserBlockRepository, PostgresUserBlockRepository>();
        services.AddScoped<IOutbox, PostgresOutbox>();
        // INotificationInboxRepository registrado em Arah.Modules.Notifications.Infrastructure.NotificationsModule
        // Marketplace (Store, StoreItem, Inquiry, Ratings, Cart, Checkout, PlatformFee, TerritoryPayout): registrado em Arah.Modules.Marketplace.Infrastructure.MarketplaceModule

        // Financial
        services.AddScoped<IFinancialTransactionRepository, PostgresFinancialTransactionRepository>();
        services.AddScoped<ITransactionStatusHistoryRepository, PostgresTransactionStatusHistoryRepository>();
        services.AddScoped<ISellerBalanceRepository, PostgresSellerBalanceRepository>();
        services.AddScoped<ISellerTransactionRepository, PostgresSellerTransactionRepository>();
        services.AddScoped<IPlatformFinancialBalanceRepository, PostgresPlatformFinancialBalanceRepository>();
        services.AddScoped<IPlatformRevenueTransactionRepository, PostgresPlatformRevenueTransactionRepository>();
        services.AddScoped<IPlatformExpenseTransactionRepository, PostgresPlatformExpenseTransactionRepository>();
        services.AddScoped<IReconciliationRecordRepository, PostgresReconciliationRecordRepository>();
        // FASE55 v0 — carteira/consumo InMemory até migração Postgres dedicada
        services.AddSingleton<IWalletRepository, InMemoryWalletRepository>();
        services.AddSingleton<IConsumptionMeterRepository, InMemoryConsumptionMeterRepository>();

        // Chat: registrado em Arah.Modules.Chat.Infrastructure.ChatModule

        // Media (ITerritoryMediaConfigRepository e IUserMediaPreferencesRepository já registrados no início do método)
        services.AddScoped<IMediaAssetRepository, PostgresMediaAssetRepository>();
        services.AddScoped<IMediaAttachmentRepository, PostgresMediaAttachmentRepository>();
        services.AddScoped<IMediaOwnerLock, PostgresMediaOwnerLock>();

        // Subscriptions: registrado em Arah.Modules.Subscriptions.Infrastructure.SubscriptionsModule

        // Connections (Círculo de Amigos): repositórios registrados em Arah.Modules.Connections.Infrastructure.ConnectionsModule
        services.AddScoped<IAcceptedConnectionsProvider, AcceptedConnectionsProvider>();

        // Email Queue
        var emailPersistenceProvider = configuration.GetValue<string>("Persistence:Provider") ?? "InMemory";
        if (string.Equals(emailPersistenceProvider, "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IEmailQueueRepository, PostgresEmailQueueRepository>();
        }
        else
        {
            services.AddSingleton<IEmailQueueRepository>(sp =>
                new InMemoryEmailQueueRepository(sp.GetRequiredService<InMemoryDataStore>()));
        }

        return services;
    }

    private static IServiceCollection AddInMemoryRepositories(this IServiceCollection services)
    {
        // Media (necessário para TerritoryMediaConfigService -> EventJourneyService e outros)
        services.AddSingleton<ITerritoryMediaConfigRepository, InMemoryTerritoryMediaConfigRepository>();
        services.AddSingleton<IUserMediaPreferencesRepository, InMemoryUserMediaPreferencesRepository>();

        // Shared/platform repos (Territory, User, Membership, JoinRequest, UserPreferences, UserInterest, Voting, Vote,
        // TerritoryCharacterization, MembershipSettings, MembershipCapability, SystemPermission, SystemConfig,
        // TermsOfService, TermsAcceptance, PrivacyPolicy, PrivacyPolicyAcceptance, UserDevice): AddSharedInMemoryRepositories
        services.AddSingleton<IFeedRepository, InMemoryFeedRepository>();
        services.AddSingleton<ITerritoryEventRepository, InMemoryTerritoryEventRepository>();
        services.AddSingleton<IEventParticipationRepository, InMemoryEventParticipationRepository>();
        services.AddSingleton<IMapRepository, InMemoryMapRepository>();
        services.AddSingleton<IMapEntityRelationRepository, InMemoryMapEntityRelationRepository>();
        services.AddSingleton<IPostGeoAnchorRepository, InMemoryPostGeoAnchorRepository>();
        services.AddSingleton<ITerritoryAssetRepository, InMemoryAssetRepository>();
        services.AddSingleton<IAssetGeoAnchorRepository, InMemoryAssetGeoAnchorRepository>();
        services.AddSingleton<IAssetValidationRepository, InMemoryAssetValidationRepository>();
        services.AddSingleton<INaturalAssetRepository, InMemoryNaturalAssetRepository>();
        services.AddSingleton<IPostAssetRepository, InMemoryPostAssetRepository>();
        services.AddSingleton<IActiveTerritoryStore, InMemoryActiveTerritoryStore>();
        services.AddSingleton<IHealthAlertRepository, InMemoryHealthAlertRepository>();
        services.AddSingleton<IFeatureFlagService, InMemoryFeatureFlagService>();
        services.AddSingleton<IAuditLogger, InMemoryAuditLogger>();
        services.AddSingleton<IReportRepository, InMemoryReportRepository>();
        services.AddSingleton<IUserBlockRepository, InMemoryUserBlockRepository>();
        services.AddSingleton<IUserConnectionRepository, InMemoryUserConnectionRepository>();
        services.AddSingleton<IConnectionPrivacySettingsRepository, InMemoryConnectionPrivacySettingsRepository>();
        services.AddSingleton<IAcceptedConnectionsProvider, AcceptedConnectionsProvider>();
        services.AddSingleton<ISanctionRepository, InMemorySanctionRepository>();
        services.AddSingleton<IOutbox, InMemoryOutbox>();
        services.AddSingleton<INotificationInboxRepository, InMemoryNotificationInboxRepository>();
        services.AddSingleton<IStoreRepository, InMemoryStoreRepository>();
        services.AddSingleton<IStoreItemRepository, InMemoryStoreItemRepository>();
        services.AddSingleton<IInquiryRepository, InMemoryInquiryRepository>();
        services.AddSingleton<IStoreRatingRepository, InMemoryStoreRatingRepository>();
        services.AddSingleton<IStoreItemRatingRepository, InMemoryStoreItemRatingRepository>();
        services.AddSingleton<Arah.Modules.Marketplace.Application.Interfaces.IStoreRatingResponseRepository, InMemoryStoreRatingResponseRepository>();
        services.AddSingleton<ICartRepository, InMemoryCartRepository>();
        services.AddSingleton<ICartItemRepository, InMemoryCartItemRepository>();
        services.AddSingleton<ICheckoutRepository, InMemoryCheckoutRepository>();
        services.AddSingleton<ICheckoutItemRepository, InMemoryCheckoutItemRepository>();
        services.AddSingleton<IPlatformFeeConfigRepository, InMemoryPlatformFeeConfigRepository>();
        services.AddSingleton<ITerritoryPayoutConfigRepository, InMemoryTerritoryPayoutConfigRepository>();

        // Financial
        services.AddSingleton<IFinancialTransactionRepository, InMemoryFinancialTransactionRepository>();
        services.AddSingleton<ITransactionStatusHistoryRepository, InMemoryTransactionStatusHistoryRepository>();
        services.AddSingleton<ISellerBalanceRepository, InMemorySellerBalanceRepository>();
        services.AddSingleton<ISellerTransactionRepository, InMemorySellerTransactionRepository>();
        services.AddSingleton<IPlatformFinancialBalanceRepository, InMemoryPlatformFinancialBalanceRepository>();
        services.AddSingleton<IPlatformRevenueTransactionRepository, InMemoryPlatformRevenueTransactionRepository>();
        services.AddSingleton<IPlatformExpenseTransactionRepository, InMemoryPlatformExpenseTransactionRepository>();
        services.AddSingleton<IReconciliationRecordRepository, InMemoryReconciliationRecordRepository>();
        services.AddSingleton<IFeeSplitRuleRepository, InMemoryFeeSplitRuleRepository>();
        services.AddSingleton<ITerritoryFiscalPackBindingRepository, InMemoryTerritoryFiscalPackBindingRepository>();
        services.AddSingleton<ITerritoryPaymentMethodsConfigRepository, InMemoryTerritoryPaymentMethodsConfigRepository>();
        services.AddSingleton<IMerchantFiscalProfileRepository, InMemoryMerchantFiscalProfileRepository>();
        services.AddSingleton<IWellnessRepository, InMemoryWellnessRepository>();
        services.AddSingleton<IWalletRepository, InMemoryWalletRepository>();
        services.AddSingleton<IConsumptionMeterRepository, InMemoryConsumptionMeterRepository>();

        // Subscriptions
        services.AddSingleton<ISubscriptionPlanRepository, InMemorySubscriptionPlanRepository>();
        services.AddSingleton<ISubscriptionRepository, InMemorySubscriptionRepository>();
        services.AddSingleton<ISubscriptionPaymentRepository, InMemorySubscriptionPaymentRepository>();
        services.AddSingleton<ICouponRepository, InMemoryCouponRepository>();
        services.AddSingleton<ISubscriptionCouponRepository, InMemorySubscriptionCouponRepository>();
        services.AddSingleton<ISubscriptionPlanHistoryRepository, InMemorySubscriptionPlanHistoryRepository>();
        services.AddSingleton<ITerritoryModerationRuleRepository, InMemoryTerritoryModerationRuleRepository>();
        services.AddSingleton<Arah.Application.Interfaces.Notifications.INotificationConfigRepository, InMemoryNotificationConfigRepository>();
        services.AddSingleton<IWorkItemRepository, InMemoryWorkItemRepository>();
        services.AddSingleton<IDocumentEvidenceRepository, InMemoryDocumentEvidenceRepository>();

        // Chat
        services.AddSingleton<IChatConversationRepository, InMemoryChatConversationRepository>();
        services.AddSingleton<IChatConversationParticipantRepository, InMemoryChatConversationParticipantRepository>();
        services.AddSingleton<IChatMessageRepository, InMemoryChatMessageRepository>();
        services.AddSingleton<IChatConversationStatsRepository, InMemoryChatConversationStatsRepository>();

        // Media (ITerritoryMediaConfigRepository e IUserMediaPreferencesRepository já registrados no início do método)
        services.AddSingleton<IMediaAssetRepository, InMemoryMediaAssetRepository>();
        services.AddSingleton<IMediaAttachmentRepository, InMemoryMediaAttachmentRepository>();
        services.AddSingleton<IMediaOwnerLock, InMemoryMediaOwnerLock>();
        services.AddSingleton<IMediaStorageConfigRepository, InMemoryMediaStorageConfigRepository>();

        return services;
    }
}
