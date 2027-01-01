using Arah.Application.Interfaces;
using Arah.Domain.Configuration;
using Arah.Domain.Demands;
using Arah.Domain.GroupBuys;
using Arah.Domain.Stays;
using Arah.Domain.Governance;
using Arah.Domain.Membership;
using Arah.Domain.Policies;
using Arah.Domain.Projects;
using Arah.Domain.Social.JoinRequests;
using Arah.Domain.Territories;
using Arah.Domain.Users;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>
/// Store em memória com os mesmos agregados que SharedDbContext (fonte da verdade shared em modo InMemory).
/// Usado por repositórios InMemory core em testes e quando Persistence:Provider = InMemory.
/// </summary>
public sealed class InMemorySharedStore
{
    public InMemorySharedStore()
    {
        var territoryA = new Territory(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            null,
            "Sertão do Camburi",
            "Território canônico para comunidade local.",
            TerritoryStatus.Active,
            "Ubatuba",
            "SP",
            -23.3501,
            -44.8912,
            DateTime.UtcNow);

        var territoryB = new Territory(
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            null,
            "Vale do Itamambuca",
            "Território canônico para operações comunitárias.",
            TerritoryStatus.Active,
            "Ubatuba",
            "SP",
            -23.3744,
            -45.0205,
            DateTime.UtcNow);

        var territoryC = new Territory(
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            null,
            "Reserva do Silêncio",
            "Território inativo para testes.",
            TerritoryStatus.Inactive,
            "Paraty",
            "RJ",
            -23.2190,
            -44.7170,
            DateTime.UtcNow);

        Territories = new List<Territory> { territoryA, territoryB, territoryC };

        var residentUser = new User(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            "Morador Teste",
            "morador@Arah.com",
            "123.456.789-00",
            null,
            "(11) 99999-0000",
            "Rua das Flores, 100",
            "google",
            "resident-external",
            false,
            null,
            null,
            null,
            UserIdentityVerificationStatus.Unverified,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

        var curatorUser = new User(
            Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            "Curador",
            "curador@Arah.com",
            null,
            "PASS-987654",
            "(21) 98888-0000",
            "Avenida Central, 200",
            "google",
            "curator-external",
            false,
            null,
            null,
            null,
            UserIdentityVerificationStatus.Unverified,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

        var adminUser = new User(
            Guid.Parse("ffffffff-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            "System Admin",
            "admin@Arah.com",
            null,
            "PASS-ADMIN",
            "(11) 97777-0000",
            "Admin Address",
            "google",
            "admin-external",
            false,
            null,
            null,
            null,
            UserIdentityVerificationStatus.Unverified,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

        Users = new List<User> { residentUser, curatorUser, adminUser };

        var membershipId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Memberships = new List<TerritoryMembership>
        {
            new(
                membershipId,
                residentUser.Id,
                territoryB.Id,
                MembershipRole.Resident,
                ResidencyVerification.GeoVerified,
                DateTime.UtcNow,
                null,
                DateTime.UtcNow)
        };

        MembershipSettings = new List<MembershipSettings>
        {
            new(membershipId, marketplaceOptIn: true, DateTime.UtcNow, DateTime.UtcNow)
        };

        var curatorMembershipIdTerritoryB = Guid.Parse("dddddddd-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Memberships.Add(new TerritoryMembership(
            curatorMembershipIdTerritoryB,
            curatorUser.Id,
            territoryB.Id,
            MembershipRole.Visitor,
            ResidencyVerification.None,
            null,
            null,
            DateTime.UtcNow));

        MembershipSettings.Add(new MembershipSettings(
            curatorMembershipIdTerritoryB,
            marketplaceOptIn: false,
            DateTime.UtcNow,
            DateTime.UtcNow));

        var curatorMembershipIdTerritoryA = Guid.Parse("dddddddd-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Memberships.Add(new TerritoryMembership(
            curatorMembershipIdTerritoryA,
            curatorUser.Id,
            territoryA.Id,
            MembershipRole.Visitor,
            ResidencyVerification.None,
            null,
            null,
            DateTime.UtcNow));

        MembershipSettings.Add(new MembershipSettings(
            curatorMembershipIdTerritoryA,
            marketplaceOptIn: false,
            DateTime.UtcNow,
            DateTime.UtcNow));

        MembershipCapabilities = new List<MembershipCapability>
        {
            new(
                Guid.Parse("eeeeeeee-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                curatorMembershipIdTerritoryB,
                MembershipCapabilityType.Curator,
                DateTime.UtcNow,
                curatorUser.Id,
                curatorMembershipIdTerritoryB,
                "Seeded curator capability for in-memory tests"),
            new(
                Guid.Parse("eeeeeeee-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                curatorMembershipIdTerritoryA,
                MembershipCapabilityType.Curator,
                DateTime.UtcNow,
                curatorUser.Id,
                curatorMembershipIdTerritoryA,
                "Seeded curator capability for in-memory tests")
        };

        SystemPermissions = new List<SystemPermission>
        {
            new(
                Guid.Parse("aaaaaaaa-ffff-ffff-ffff-ffffffffffff"),
                adminUser.Id,
                SystemPermissionType.SystemAdmin,
                DateTime.UtcNow,
                null,
                null,
                null)
        };

        TerritoryJoinRequests = new List<TerritoryJoinRequest>();
        TerritoryJoinRequestRecipients = new List<TerritoryJoinRequestRecipient>();
        UserPreferences = new List<UserPreferences>();
        UserInterests = new List<UserInterest>();
        SavedPosts = new List<SavedPost>();
        Demands = new List<Demand>();
        Projects = new List<Project>();
        ProjectParticipants = new List<ProjectParticipant>();
        ProjectFollowers = new List<ProjectFollower>();
        ProjectNeeds = new List<ProjectNeed>();
        ProjectCommitments = new List<ProjectCommitment>();
        ProjectHistory = new List<ProjectHistoryEntry>();
        DemandOffers = new List<DemandOffer>();
        GroupBuys = new List<GroupBuy>();
        GroupBuyParticipants = new List<GroupBuyParticipant>();
        StayListings = new List<StayListing>();
        StayRequests = new List<StayRequest>();
        StayBlocks = new List<StayBlock>();
        StayFavorites = new List<(Guid UserId, StayFavorite Favorite)>();
        StayReviews = new List<StayReview>();
        ReceivingAccounts = new List<Arah.Domain.Financial.ReceivingAccount>();
        CourierProfiles = new List<Arah.Domain.Deliveries.CourierProfile>();
        DeliveryRequests = new List<Arah.Domain.Deliveries.DeliveryRequest>();
        CommunityLedger = new List<Arah.Domain.Wallets.CommunityLedgerEntry>();
        CommunityWalletSettings = new Dictionary<Guid, Arah.Domain.Wallets.CommunityWalletSettings>();
        TerritoryFoundings = new Dictionary<Guid, Arah.Domain.Territories.TerritoryFounding>();
        MunicipalityTerritories = new Dictionary<int, Guid>();
        NeighborhoodTerritories = new Dictionary<(Guid ParentTerritoryId, string Slug), Guid>();
        NeighborhoodCreations = new List<(Guid UserId, Guid TerritoryId, DateTime AtUtc)>();
        Votings = new List<Voting>();
        Votes = new List<Vote>();
        TerritoryCharacterizations = new List<TerritoryCharacterization>();
        TermsOfServices = new List<TermsOfService>();
        TermsAcceptances = new List<TermsAcceptance>();
        PrivacyPolicies = new List<PrivacyPolicy>();
        PrivacyPolicyAcceptances = new List<PrivacyPolicyAcceptance>();
        SystemConfigs = new List<SystemConfig>();
        UserDevices = new List<UserDevice>();
    }

    public List<Territory> Territories { get; }
    public List<User> Users { get; }
    public List<TerritoryMembership> Memberships { get; }
    public List<MembershipSettings> MembershipSettings { get; }
    public List<MembershipCapability> MembershipCapabilities { get; }
    public List<SystemPermission> SystemPermissions { get; }
    public List<TerritoryJoinRequest> TerritoryJoinRequests { get; }
    public List<TerritoryJoinRequestRecipient> TerritoryJoinRequestRecipients { get; }
    public List<UserPreferences> UserPreferences { get; }
    public List<UserInterest> UserInterests { get; }
    public List<SavedPost> SavedPosts { get; }
    public List<Demand> Demands { get; }

    /// <summary>Projetos do território (FASE63).</summary>
    public List<Project> Projects { get; }
    public List<ProjectParticipant> ProjectParticipants { get; }
    public List<ProjectFollower> ProjectFollowers { get; }
    public List<ProjectNeed> ProjectNeeds { get; }
    public List<ProjectCommitment> ProjectCommitments { get; }
    public List<ProjectHistoryEntry> ProjectHistory { get; }
    public List<DemandOffer> DemandOffers { get; }
    public List<GroupBuy> GroupBuys { get; }
    public List<GroupBuyParticipant> GroupBuyParticipants { get; }
    public List<StayListing> StayListings { get; }
    public List<StayRequest> StayRequests { get; }
    public List<StayBlock> StayBlocks { get; }
    public List<(Guid UserId, StayFavorite Favorite)> StayFavorites { get; }
    public List<StayReview> StayReviews { get; }
    public List<Arah.Domain.Financial.ReceivingAccount> ReceivingAccounts { get; }
    public List<Arah.Domain.Deliveries.CourierProfile> CourierProfiles { get; }
    public List<Arah.Domain.Deliveries.DeliveryRequest> DeliveryRequests { get; }

    /// <summary>Última posição do entregador por corrida; protegido pela trava de <see cref="DeliveryRequests"/>.</summary>
    public Dictionary<Guid, Arah.Domain.Deliveries.CourierLocation> CourierLocations { get; } = new();
    public List<Arah.Domain.Wallets.CommunityLedgerEntry> CommunityLedger { get; }
    public Dictionary<Guid, Arah.Domain.Wallets.CommunityWalletSettings> CommunityWalletSettings { get; }
    public List<Arah.Domain.Wallets.CurrencyRulesRevision> CurrencyRulesRevisions { get; } = new();
    public Dictionary<Guid, Arah.Domain.Territories.TerritoryFounding> TerritoryFoundings { get; }
    public Dictionary<int, Guid> MunicipalityTerritories { get; }

    /// <summary>Bairro (município + nome normalizado) → território.</summary>
    public Dictionary<(Guid ParentTerritoryId, string Slug), Guid> NeighborhoodTerritories { get; }

    /// <summary>Quem fez cada bairro passar a existir, e quando (limite por pessoa).</summary>
    public List<(Guid UserId, Guid TerritoryId, DateTime AtUtc)> NeighborhoodCreations { get; }
    public List<Voting> Votings { get; }
    public List<Vote> Votes { get; }
    public List<TerritoryCharacterization> TerritoryCharacterizations { get; }
    public List<TermsOfService> TermsOfServices { get; }
    public List<TermsAcceptance> TermsAcceptances { get; }
    public List<PrivacyPolicy> PrivacyPolicies { get; }
    public List<PrivacyPolicyAcceptance> PrivacyPolicyAcceptances { get; }
    public List<SystemConfig> SystemConfigs { get; }
    public List<UserDevice> UserDevices { get; }
}
