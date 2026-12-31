using System.Reflection;
using System.Text.Json;
using Arah.Domain.Configuration;
using Arah.Domain.Demands;
using Arah.Domain.GroupBuys;
using Arah.Domain.Stays;
using Arah.Domain.Governance;
using Arah.Domain.Membership;
using Arah.Domain.Policies;
using Arah.Domain.Social.JoinRequests;
using Arah.Domain.Territories;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres.Entities;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Mapeamento entre entidades (Records) de Shared e agregados de domínio.
/// Fonte da verdade para entidades está em Infrastructure.Shared.
/// </summary>
public static class SharedMappers
{
    public static TerritoryRecord ToRecord(this Territory territory)
    {
        return new TerritoryRecord
        {
            Id = territory.Id,
            ParentTerritoryId = territory.ParentTerritoryId,
            Name = territory.Name,
            Description = territory.Description,
            Status = territory.Status,
            City = territory.City,
            State = territory.State,
            Latitude = territory.Latitude,
            Longitude = territory.Longitude,
            CreatedAtUtc = territory.CreatedAtUtc,
            RadiusKm = territory.RadiusKm,
            BoundaryPolygonJson = territory.BoundaryPolygon is null or { Count: 0 }
                ? null
                : JsonSerializer.Serialize(territory.BoundaryPolygon),
        };
    }

    public static Territory ToDomain(this TerritoryRecord record)
    {
        IReadOnlyList<TerritoryBoundaryPoint>? boundaryPolygon = null;
        if (!string.IsNullOrWhiteSpace(record.BoundaryPolygonJson))
        {
            try
            {
                var list = JsonSerializer.Deserialize<List<TerritoryBoundaryPoint>>(record.BoundaryPolygonJson);
                if (list is { Count: >= 3 })
                    boundaryPolygon = list;
            }
            catch
            {
                // Ignore invalid JSON
            }
        }

        return new Territory(
            record.Id,
            record.ParentTerritoryId,
            record.Name,
            record.Description,
            record.Status,
            record.City,
            record.State,
            record.Latitude,
            record.Longitude,
            record.CreatedAtUtc,
            record.RadiusKm,
            boundaryPolygon);
    }

    public static UserRecord ToRecord(this User user)
    {
        return new UserRecord
        {
            Id = user.Id,
            DisplayName = user.DisplayName,
            Email = user.Email,
            Cpf = user.Cpf,
            ForeignDocument = user.ForeignDocument,
            PhoneNumber = user.PhoneNumber,
            Address = user.Address,
            AuthProvider = user.AuthProvider,
            ExternalId = user.ExternalId,
            TwoFactorEnabled = user.TwoFactorEnabled,
            TwoFactorSecret = user.TwoFactorSecret,
            TwoFactorRecoveryCodesHash = user.TwoFactorRecoveryCodesHash,
            TwoFactorVerifiedAtUtc = user.TwoFactorVerifiedAtUtc,
            IdentityVerificationStatus = user.IdentityVerificationStatus,
            IdentityVerifiedAtUtc = user.IdentityVerifiedAtUtc,
            AvatarMediaAssetId = user.AvatarMediaAssetId,
            Bio = user.Bio,
            PasswordHash = user.PasswordHash,
            CreatedAtUtc = user.CreatedAtUtc
        };
    }

    public static User ToDomain(this UserRecord record)
    {
        return new User(
            record.Id,
            record.DisplayName,
            record.Email,
            record.Cpf,
            record.ForeignDocument,
            record.PhoneNumber,
            record.Address,
            record.AuthProvider,
            record.ExternalId,
            record.TwoFactorEnabled,
            record.TwoFactorSecret,
            record.TwoFactorRecoveryCodesHash,
            record.TwoFactorVerifiedAtUtc,
            record.IdentityVerificationStatus,
            record.IdentityVerifiedAtUtc,
            record.AvatarMediaAssetId,
            record.Bio,
            record.PasswordHash,
            record.CreatedAtUtc);
    }

    public static TerritoryMembershipRecord ToRecord(this TerritoryMembership membership)
    {
        return new TerritoryMembershipRecord
        {
            Id = membership.Id,
            UserId = membership.UserId,
            TerritoryId = membership.TerritoryId,
            Role = membership.Role,
            ResidencyVerification = membership.ResidencyVerification,
            LastGeoVerifiedAtUtc = membership.LastGeoVerifiedAtUtc,
            LastDocumentVerifiedAtUtc = membership.LastDocumentVerifiedAtUtc,
            CreatedAtUtc = membership.CreatedAtUtc,
            // Garante valor não nulo no INSERT; coluna NOT NULL e IsRowVersion() pode fazer o EF omitir no insert.
            RowVersion = new byte[8]
        };
    }

    public static TerritoryMembership ToDomain(this TerritoryMembershipRecord record)
    {
        return new TerritoryMembership(
            record.Id,
            record.UserId,
            record.TerritoryId,
            record.Role,
            record.ResidencyVerification,
            record.LastGeoVerifiedAtUtc,
            record.LastDocumentVerifiedAtUtc,
            record.CreatedAtUtc);
    }

    public static TerritoryJoinRequestRecord ToRecord(this TerritoryJoinRequest request)
    {
        return new TerritoryJoinRequestRecord
        {
            Id = request.Id,
            TerritoryId = request.TerritoryId,
            RequesterUserId = request.RequesterUserId,
            Message = request.Message,
            Status = request.Status,
            CreatedAtUtc = request.CreatedAtUtc,
            ExpiresAtUtc = request.ExpiresAtUtc,
            DecidedAtUtc = request.DecidedAtUtc,
            DecidedByUserId = request.DecidedByUserId
        };
    }

    public static TerritoryJoinRequest ToDomain(this TerritoryJoinRequestRecord record)
    {
        return new TerritoryJoinRequest(
            record.Id,
            record.TerritoryId,
            record.RequesterUserId,
            record.Message,
            record.Status,
            record.CreatedAtUtc,
            record.ExpiresAtUtc,
            record.DecidedAtUtc,
            record.DecidedByUserId);
    }

    public static TerritoryJoinRequestRecipientRecord ToRecord(this TerritoryJoinRequestRecipient recipient)
    {
        return new TerritoryJoinRequestRecipientRecord
        {
            JoinRequestId = recipient.JoinRequestId,
            RecipientUserId = recipient.RecipientUserId,
            CreatedAtUtc = recipient.CreatedAtUtc,
            RespondedAtUtc = recipient.RespondedAtUtc
        };
    }

    public static TerritoryJoinRequestRecipient ToDomain(this TerritoryJoinRequestRecipientRecord record)
    {
        return new TerritoryJoinRequestRecipient(
            record.JoinRequestId,
            record.RecipientUserId,
            record.CreatedAtUtc,
            record.RespondedAtUtc);
    }

    public static UserPreferencesRecord ToRecord(this UserPreferences preferences)
    {
        return new UserPreferencesRecord
        {
            UserId = preferences.UserId,
            ProfileVisibility = preferences.ProfileVisibility,
            ContactVisibility = preferences.ContactVisibility,
            ShareLocation = preferences.ShareLocation,
            ShowMemberships = preferences.ShowMemberships,
            NotificationsPostsEnabled = preferences.NotificationPreferences.PostsEnabled,
            NotificationsCommentsEnabled = preferences.NotificationPreferences.CommentsEnabled,
            NotificationsEventsEnabled = preferences.NotificationPreferences.EventsEnabled,
            NotificationsAlertsEnabled = preferences.NotificationPreferences.AlertsEnabled,
            NotificationsMarketplaceEnabled = preferences.NotificationPreferences.MarketplaceEnabled,
            NotificationsModerationEnabled = preferences.NotificationPreferences.ModerationEnabled,
            NotificationsMembershipRequestsEnabled = preferences.NotificationPreferences.MembershipRequestsEnabled,
            EmailReceiveEmails = preferences.EmailPreferences.ReceiveEmails,
            EmailFrequency = (int)preferences.EmailPreferences.EmailFrequency,
            EmailTypes = (int)preferences.EmailPreferences.EmailTypes,
            CreatedAtUtc = preferences.CreatedAtUtc,
            UpdatedAtUtc = preferences.UpdatedAtUtc
        };
    }

    public static UserPreferences ToDomain(this UserPreferencesRecord record)
    {
        var notificationPreferences = new NotificationPreferences(
            record.NotificationsPostsEnabled,
            record.NotificationsCommentsEnabled,
            record.NotificationsEventsEnabled,
            record.NotificationsAlertsEnabled,
            record.NotificationsMarketplaceEnabled,
            record.NotificationsModerationEnabled,
            record.NotificationsMembershipRequestsEnabled);
        var emailPreferences = new EmailPreferences(
            record.EmailReceiveEmails,
            (EmailFrequency)record.EmailFrequency,
            (EmailTypes)record.EmailTypes);
        return new UserPreferences(
            record.UserId,
            record.ProfileVisibility,
            record.ContactVisibility,
            record.ShareLocation,
            record.ShowMemberships,
            notificationPreferences,
            emailPreferences,
            record.CreatedAtUtc,
            record.UpdatedAtUtc);
    }

    private static readonly JsonSerializerOptions GroupBuyTierJson = new(JsonSerializerDefaults.Web);

    public static GroupBuyRecord ToRecord(this GroupBuy groupBuy) => new()
    {
        Id = groupBuy.Id,
        TerritoryId = groupBuy.TerritoryId,
        OrganizerUserId = groupBuy.OrganizerUserId,
        Title = groupBuy.Title,
        Description = groupBuy.Description,
        Unit = groupBuy.Unit,
        GoalQuantity = groupBuy.GoalQuantity,
        TiersJson = JsonSerializer.Serialize(groupBuy.Tiers, GroupBuyTierJson),
        DeadlineUtc = groupBuy.DeadlineUtc,
        Status = groupBuy.Status,
        Recurrence = groupBuy.Recurrence,
        NextRoundId = groupBuy.NextRoundId,
        ItemsJson = JsonSerializer.Serialize(groupBuy.Items),
        NextItemOptionsJson = JsonSerializer.Serialize(groupBuy.NextItemOptions),
        Pickup = groupBuy.Pickup,
        StoreItemId = groupBuy.StoreItemId,
        CreatedAtUtc = groupBuy.CreatedAtUtc,
        UpdatedAtUtc = groupBuy.UpdatedAtUtc
    };

    public static GroupBuy ToDomain(this GroupBuyRecord record) =>
        new(record.Id, record.TerritoryId, record.OrganizerUserId, record.Title, record.Description, record.Unit,
            record.GoalQuantity,
            JsonSerializer.Deserialize<List<GroupBuyTier>>(record.TiersJson, GroupBuyTierJson) ?? new List<GroupBuyTier>(),
            DateTime.SpecifyKind(record.DeadlineUtc, DateTimeKind.Utc), record.Status, record.CreatedAtUtc, record.UpdatedAtUtc,
            record.Recurrence, record.NextRoundId, Names(record.ItemsJson), Names(record.NextItemOptionsJson), record.Pickup,
            record.StoreItemId);

    public static GroupBuyParticipant ToDomain(this GroupBuyParticipantRecord record) =>
        new(record.GroupBuyId, record.UserId, record.Quantity, record.JoinedAtUtc, record.UpdatedAtUtc)
        {
            NextItemVotes = Names(record.NextItemVotesJson)
        };

    private static IReadOnlyList<string> Names(string? json) =>
        json is null ? Array.Empty<string>() : JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();

    public static DemandRecord ToRecord(this Demand demand) => new()
    {
        Id = demand.Id,
        TerritoryId = demand.TerritoryId,
        CreatedByUserId = demand.CreatedByUserId,
        Kind = demand.Kind,
        Direction = demand.Direction,
        Wants = demand.Wants,
        Title = demand.Title,
        Description = demand.Description,
        Category = demand.Category,
        BudgetCents = demand.BudgetCents,
        NeededByUtc = demand.NeededByUtc,
        Visibility = demand.Visibility,
        Status = demand.Status,
        AcceptedOfferId = demand.AcceptedOfferId,
        CreatedAtUtc = demand.CreatedAtUtc,
        UpdatedAtUtc = demand.UpdatedAtUtc
    };

    public static Demand ToDomain(this DemandRecord record) =>
        new(record.Id, record.TerritoryId, record.CreatedByUserId, record.Kind, record.Title, record.Description,
            record.Category, record.BudgetCents, record.NeededByUtc, record.Visibility, record.Status,
            record.AcceptedOfferId, record.CreatedAtUtc, record.UpdatedAtUtc, record.Direction, record.Wants);

    public static DemandOfferRecord ToRecord(this DemandOffer offer) => new()
    {
        Id = offer.Id,
        DemandId = offer.DemandId,
        OfferedByUserId = offer.OfferedByUserId,
        Message = offer.Message,
        PriceCents = offer.PriceCents,
        Availability = offer.Availability,
        CounterId = offer.OpenCounter?.Id,
        CounterPriceCents = offer.OpenCounter?.PriceCents,
        CounterAvailability = offer.OpenCounter?.Availability,
        Status = offer.Status,
        CreatedAtUtc = offer.CreatedAtUtc,
        UpdatedAtUtc = offer.UpdatedAtUtc
    };

    public static DemandOffer ToDomain(this DemandOfferRecord record) =>
        new(record.Id, record.DemandId, record.OfferedByUserId, record.Message, record.PriceCents,
            record.Availability, record.Status, record.CreatedAtUtc, record.UpdatedAtUtc,
            record.CounterId is { } counterId
                ? new DemandCounterProposal(counterId, record.CounterPriceCents, record.CounterAvailability)
                : null);

    public static SavedPostRecord ToRecord(this SavedPost savedPost) => new()
    {
        UserId = savedPost.UserId,
        PostId = savedPost.PostId,
        TerritoryId = savedPost.TerritoryId,
        SavedAtUtc = savedPost.SavedAtUtc
    };

    public static SavedPost ToDomain(this SavedPostRecord record) =>
        new(record.UserId, record.PostId, record.TerritoryId, record.SavedAtUtc);

    public static UserInterestRecord ToRecord(this UserInterest interest)
    {
        return new UserInterestRecord
        {
            Id = interest.Id,
            UserId = interest.UserId,
            InterestTag = interest.InterestTag,
            CreatedAtUtc = interest.CreatedAtUtc
        };
    }

    public static UserInterest ToDomain(this UserInterestRecord record)
    {
        return new UserInterest(record.Id, record.UserId, record.InterestTag, record.CreatedAtUtc);
    }

    public static TerritoryCharacterizationRecord ToRecord(this TerritoryCharacterization characterization)
    {
        return new TerritoryCharacterizationRecord
        {
            TerritoryId = characterization.TerritoryId,
            TagsJson = JsonSerializer.Serialize(characterization.Tags),
            UpdatedAtUtc = characterization.UpdatedAtUtc
        };
    }

    public static TerritoryCharacterization ToDomain(this TerritoryCharacterizationRecord record)
    {
        var tags = JsonSerializer.Deserialize<List<string>>(record.TagsJson) ?? new List<string>();
        return new TerritoryCharacterization(record.TerritoryId, tags, record.UpdatedAtUtc);
    }

    public static MembershipSettingsRecord ToRecord(this MembershipSettings settings)
    {
        return new MembershipSettingsRecord
        {
            MembershipId = settings.MembershipId,
            MarketplaceOptIn = settings.MarketplaceOptIn,
            CreatedAtUtc = settings.CreatedAtUtc,
            UpdatedAtUtc = settings.UpdatedAtUtc
        };
    }

    public static MembershipSettings ToDomain(this MembershipSettingsRecord record)
    {
        return new MembershipSettings(
            record.MembershipId,
            record.MarketplaceOptIn,
            record.CreatedAtUtc,
            record.UpdatedAtUtc);
    }

    public static MembershipCapabilityRecord ToRecord(this MembershipCapability capability)
    {
        return new MembershipCapabilityRecord
        {
            Id = capability.Id,
            MembershipId = capability.MembershipId,
            CapabilityType = capability.CapabilityType,
            GrantedAtUtc = capability.GrantedAtUtc,
            RevokedAtUtc = capability.RevokedAtUtc,
            GrantedByUserId = capability.GrantedByUserId,
            GrantedByMembershipId = capability.GrantedByMembershipId,
            Reason = capability.Reason
        };
    }

    public static MembershipCapability ToDomain(this MembershipCapabilityRecord record)
    {
        return new MembershipCapability(
            record.Id,
            record.MembershipId,
            record.CapabilityType,
            record.GrantedAtUtc,
            record.GrantedByUserId,
            record.GrantedByMembershipId,
            record.Reason);
    }

    public static VotingRecord ToRecord(this Voting voting)
    {
        return new VotingRecord
        {
            Id = voting.Id,
            TerritoryId = voting.TerritoryId,
            CreatedByUserId = voting.CreatedByUserId,
            Type = voting.Type,
            Title = voting.Title,
            Description = voting.Description,
            OptionsJson = JsonSerializer.Serialize(voting.Options),
            CandidatesJson = voting.Candidates.Count == 0 ? null : JsonSerializer.Serialize(voting.Candidates),
            Visibility = voting.Visibility,
            Status = voting.Status,
            StartsAtUtc = voting.StartsAtUtc,
            EndsAtUtc = voting.EndsAtUtc,
            CreatedAtUtc = voting.CreatedAtUtc,
            UpdatedAtUtc = voting.UpdatedAtUtc
        };
    }

    public static Voting ToDomain(this VotingRecord record)
    {
        var options = JsonSerializer.Deserialize<List<string>>(record.OptionsJson) ?? new List<string>();
        var candidates = string.IsNullOrEmpty(record.CandidatesJson)
            ? null
            : JsonSerializer.Deserialize<List<Arah.Domain.Governance.VotingCandidate>>(record.CandidatesJson);
        return new Voting(
            record.Id,
            record.TerritoryId,
            record.CreatedByUserId,
            record.Type,
            record.Title,
            record.Description,
            options,
            record.Visibility,
            record.Status,
            record.StartsAtUtc,
            record.EndsAtUtc,
            record.CreatedAtUtc,
            record.UpdatedAtUtc,
            candidates);
    }

    public static VoteRecord ToRecord(this Vote vote)
    {
        return new VoteRecord
        {
            Id = vote.Id,
            VotingId = vote.VotingId,
            UserId = vote.UserId,
            SelectedOption = vote.SelectedOption,
            CreatedAtUtc = vote.CreatedAtUtc
        };
    }

    public static Vote ToDomain(this VoteRecord record)
    {
        return new Vote(
            record.Id,
            record.VotingId,
            record.UserId,
            record.SelectedOption,
            record.CreatedAtUtc);
    }

    public static SystemPermissionRecord ToRecord(this SystemPermission permission)
    {
        return new SystemPermissionRecord
        {
            Id = permission.Id,
            UserId = permission.UserId,
            PermissionType = permission.PermissionType,
            GrantedAtUtc = permission.GrantedAtUtc,
            GrantedByUserId = permission.GrantedByUserId,
            RevokedAtUtc = permission.RevokedAtUtc,
            RevokedByUserId = permission.RevokedByUserId
        };
    }

    public static SystemPermission ToDomain(this SystemPermissionRecord record)
    {
        return new SystemPermission(
            record.Id,
            record.UserId,
            record.PermissionType,
            record.GrantedAtUtc,
            record.GrantedByUserId,
            record.RevokedAtUtc,
            record.RevokedByUserId);
    }

    public static SystemConfigRecord ToRecord(this SystemConfig config)
    {
        return new SystemConfigRecord
        {
            Id = config.Id,
            Key = config.Key,
            Value = config.Value,
            Category = config.Category,
            Description = config.Description,
            CreatedAtUtc = config.CreatedAtUtc,
            CreatedByUserId = config.CreatedByUserId,
            UpdatedAtUtc = config.UpdatedAtUtc,
            UpdatedByUserId = config.UpdatedByUserId
        };
    }

    public static SystemConfig ToDomain(this SystemConfigRecord record)
    {
        return new SystemConfig(
            record.Id,
            record.Key,
            record.Value,
            record.Category,
            record.Description,
            record.CreatedAtUtc,
            record.CreatedByUserId,
            record.UpdatedAtUtc,
            record.UpdatedByUserId);
    }

    public static TermsOfServiceRecord ToRecord(this TermsOfService terms)
    {
        return new TermsOfServiceRecord
        {
            Id = terms.Id,
            Version = terms.Version,
            Title = terms.Title,
            Content = terms.Content,
            EffectiveDate = terms.EffectiveDate,
            ExpirationDate = terms.ExpirationDate,
            IsActive = terms.IsActive,
            RequiredRoles = terms.RequiredRoles,
            RequiredCapabilities = terms.RequiredCapabilities,
            RequiredSystemPermissions = terms.RequiredSystemPermissions,
            CreatedAtUtc = terms.CreatedAtUtc,
            UpdatedAtUtc = terms.UpdatedAtUtc
        };
    }

    public static TermsOfService ToDomain(this TermsOfServiceRecord record)
    {
        var terms = new TermsOfService(
            record.Id,
            record.Version,
            record.Title,
            record.Content,
            record.EffectiveDate,
            record.ExpirationDate,
            record.IsActive,
            record.RequiredRoles,
            record.RequiredCapabilities,
            record.RequiredSystemPermissions,
            record.CreatedAtUtc);
        SetProperty(terms, "UpdatedAtUtc", record.UpdatedAtUtc);
        return terms;
    }

    public static TermsAcceptanceRecord ToRecord(this TermsAcceptance acceptance)
    {
        return new TermsAcceptanceRecord
        {
            Id = acceptance.Id,
            UserId = acceptance.UserId,
            TermsOfServiceId = acceptance.TermsOfServiceId,
            AcceptedAtUtc = acceptance.AcceptedAtUtc,
            IpAddress = acceptance.IpAddress,
            UserAgent = acceptance.UserAgent,
            AcceptedVersion = acceptance.AcceptedVersion,
            IsRevoked = acceptance.IsRevoked,
            RevokedAtUtc = acceptance.RevokedAtUtc
        };
    }

    public static TermsAcceptance ToDomain(this TermsAcceptanceRecord record)
    {
        var acceptance = new TermsAcceptance(
            record.Id,
            record.UserId,
            record.TermsOfServiceId,
            record.AcceptedAtUtc,
            record.AcceptedVersion,
            record.IpAddress,
            record.UserAgent);
        if (record.IsRevoked)
        {
            SetProperty(acceptance, "IsRevoked", true);
            if (record.RevokedAtUtc.HasValue)
                SetProperty(acceptance, "RevokedAtUtc", record.RevokedAtUtc.Value);
        }
        return acceptance;
    }

    public static PrivacyPolicyRecord ToRecord(this PrivacyPolicy policy)
    {
        return new PrivacyPolicyRecord
        {
            Id = policy.Id,
            Version = policy.Version,
            Title = policy.Title,
            Content = policy.Content,
            EffectiveDate = policy.EffectiveDate,
            ExpirationDate = policy.ExpirationDate,
            IsActive = policy.IsActive,
            RequiredRoles = policy.RequiredRoles,
            RequiredCapabilities = policy.RequiredCapabilities,
            RequiredSystemPermissions = policy.RequiredSystemPermissions,
            CreatedAtUtc = policy.CreatedAtUtc,
            UpdatedAtUtc = policy.UpdatedAtUtc
        };
    }

    public static PrivacyPolicy ToDomain(this PrivacyPolicyRecord record)
    {
        var policy = new PrivacyPolicy(
            record.Id,
            record.Version,
            record.Title,
            record.Content,
            record.EffectiveDate,
            record.ExpirationDate,
            record.IsActive,
            record.RequiredRoles,
            record.RequiredCapabilities,
            record.RequiredSystemPermissions,
            record.CreatedAtUtc);
        SetProperty(policy, "UpdatedAtUtc", record.UpdatedAtUtc);
        return policy;
    }

    public static PrivacyPolicyAcceptanceRecord ToRecord(this PrivacyPolicyAcceptance acceptance)
    {
        return new PrivacyPolicyAcceptanceRecord
        {
            Id = acceptance.Id,
            UserId = acceptance.UserId,
            PrivacyPolicyId = acceptance.PrivacyPolicyId,
            AcceptedAtUtc = acceptance.AcceptedAtUtc,
            IpAddress = acceptance.IpAddress,
            UserAgent = acceptance.UserAgent,
            AcceptedVersion = acceptance.AcceptedVersion,
            IsRevoked = acceptance.IsRevoked,
            RevokedAtUtc = acceptance.RevokedAtUtc
        };
    }

    public static PrivacyPolicyAcceptance ToDomain(this PrivacyPolicyAcceptanceRecord record)
    {
        var acceptance = new PrivacyPolicyAcceptance(
            record.Id,
            record.UserId,
            record.PrivacyPolicyId,
            record.AcceptedAtUtc,
            record.AcceptedVersion,
            record.IpAddress,
            record.UserAgent);
        if (record.IsRevoked)
        {
            SetProperty(acceptance, "IsRevoked", true);
            if (record.RevokedAtUtc.HasValue)
                SetProperty(acceptance, "RevokedAtUtc", record.RevokedAtUtc.Value);
        }
        return acceptance;
    }

    public static UserDeviceRecord ToRecord(this UserDevice device)
    {
        return new UserDeviceRecord
        {
            Id = device.Id,
            UserId = device.UserId,
            DeviceToken = device.DeviceToken,
            Platform = device.Platform,
            DeviceName = device.DeviceName,
            RegisteredAtUtc = device.RegisteredAtUtc,
            LastUsedAtUtc = device.LastUsedAtUtc,
            IsActive = device.IsActive
        };
    }

    public static UserDevice ToDomain(this UserDeviceRecord record)
    {
        var device = new UserDevice(
            record.Id,
            record.UserId,
            record.DeviceToken,
            record.Platform,
            record.DeviceName,
            record.RegisteredAtUtc);
        if (record.LastUsedAtUtc.HasValue)
            SetProperty(device, "LastUsedAtUtc", record.LastUsedAtUtc.Value);
        if (!record.IsActive)
            device.MarkAsInactive();
        return device;
    }

    private static void SetProperty<T>(T target, string propertyName, object value)
    {
        var prop = typeof(T).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (prop?.SetMethod != null)
            prop.SetValue(target, value);
    }

    public static CourierProfileRecord ToRecord(this Arah.Domain.Deliveries.CourierProfile c) => new()
    {
        Id = c.Id,
        TerritoryId = c.TerritoryId,
        UserId = c.UserId,
        Vehicle = c.Vehicle,
        IsAvailable = c.IsAvailable,
        CreatedAtUtc = c.CreatedAtUtc,
        UpdatedAtUtc = c.UpdatedAtUtc
    };

    public static Arah.Domain.Deliveries.CourierProfile ToDomain(this CourierProfileRecord r) =>
        new(r.Id, r.TerritoryId, r.UserId, r.Vehicle, r.IsAvailable, r.CreatedAtUtc, r.UpdatedAtUtc);

    public static DeliveryRequestRecord ToRecord(this Arah.Domain.Deliveries.DeliveryRequest d) => new()
    {
        Id = d.Id,
        TerritoryId = d.TerritoryId,
        RequesterUserId = d.RequesterUserId,
        CourierUserId = d.CourierUserId,
        Pickup = d.Pickup,
        Dropoff = d.Dropoff,
        Description = d.Description,
        Size = d.Size,
        FeeCents = d.FeeCents,
        Status = d.Status,
        CreatedAtUtc = d.CreatedAtUtc,
        UpdatedAtUtc = d.UpdatedAtUtc,
        AcceptedAtUtc = d.AcceptedAtUtc,
        PickedUpAtUtc = d.PickedUpAtUtc,
        DeliveredAtUtc = d.DeliveredAtUtc
    };

    public static Arah.Domain.Deliveries.DeliveryRequest ToDomain(this DeliveryRequestRecord r) =>
        new(r.Id, r.TerritoryId, r.RequesterUserId, r.Pickup, r.Dropoff, r.Description, r.Size, r.FeeCents, r.Status,
            r.CourierUserId, r.CreatedAtUtc, r.UpdatedAtUtc, r.AcceptedAtUtc, r.PickedUpAtUtc, r.DeliveredAtUtc);

    public static ReceivingAccountRecord ToRecord(this Arah.Domain.Financial.ReceivingAccount account) => new()
    {
        Id = account.Id,
        UserId = account.UserId,
        HolderName = account.HolderName,
        DocumentType = account.DocumentType,
        Document = account.Document,
        PixKeyType = account.PixKeyType,
        PixKey = account.PixKey,
        Status = account.Status,
        ProviderAccountId = account.ProviderAccountId,
        StatusReason = account.StatusReason,
        CreatedAtUtc = account.CreatedAtUtc,
        UpdatedAtUtc = account.UpdatedAtUtc
    };

    public static Arah.Domain.Financial.ReceivingAccount ToDomain(this ReceivingAccountRecord record) =>
        new(record.Id, record.UserId, record.HolderName, record.DocumentType, record.Document, record.PixKeyType, record.PixKey,
            record.Status, record.ProviderAccountId, record.StatusReason, record.CreatedAtUtc, record.UpdatedAtUtc);

    public static StayListingRecord ToRecord(this StayListing listing) => new()
    {
        Id = listing.Id,
        TerritoryId = listing.TerritoryId,
        HostUserId = listing.HostUserId,
        Title = listing.Title,
        Description = listing.Description,
        Kind = listing.Kind,
        MaxGuests = listing.MaxGuests,
        NightlyPriceCents = listing.NightlyPriceCents,
        MinNights = listing.MinNights,
        HouseRules = listing.HouseRules,
        CleaningFeeCents = listing.CleaningFeeCents,
        InstantBook = listing.InstantBook,
        CheckInInstructions = listing.CheckInInstructions,
        Amenities = (int)listing.Amenities,
        WeekNightlyPriceCents = listing.LongStayPrices.WeekCents,
        MonthNightlyPriceCents = listing.LongStayPrices.MonthCents,
        InstantMaxNights = listing.InstantRules.MaxNights,
        InstantMinNoticeDays = listing.InstantRules.MinNoticeDays,
        InstantVerifiedGuestsOnly = listing.InstantRules.VerifiedGuestsOnly,
        Latitude = listing.Location?.Latitude,
        Longitude = listing.Location?.Longitude,
        RegionRadiusMeters = listing.Location?.RadiusMeters,
        RegionLatitude = listing.Location?.RegionLatitude,
        RegionLongitude = listing.Location?.RegionLongitude,
        Status = listing.Status,
        CreatedAtUtc = listing.CreatedAtUtc,
        UpdatedAtUtc = listing.UpdatedAtUtc
    };

    public static StayListing ToDomain(this StayListingRecord record) =>
        new(record.Id, record.TerritoryId, record.HostUserId, record.Title, record.Description, record.Kind, record.MaxGuests,
            record.NightlyPriceCents, record.MinNights, record.HouseRules, record.Status, record.CreatedAtUtc, record.UpdatedAtUtc,
            record.CleaningFeeCents, record.InstantBook, record.CheckInInstructions,
            record is
            {
                Latitude: { } latitude, Longitude: { } longitude, RegionRadiusMeters: { } radius,
                RegionLatitude: { } regionLatitude, RegionLongitude: { } regionLongitude
            }
                ? new StayLocation(latitude, longitude, radius, regionLatitude, regionLongitude)
                : null,
            (StayAmenities)record.Amenities,
            new StayLongStayPrices(record.WeekNightlyPriceCents, record.MonthNightlyPriceCents),
            new StayInstantRules(record.InstantMaxNights, record.InstantMinNoticeDays, record.InstantVerifiedGuestsOnly));

    public static StayRequestRecord ToRecord(this StayRequest request) => new()
    {
        Id = request.Id,
        ListingId = request.ListingId,
        TerritoryId = request.TerritoryId,
        HostUserId = request.HostUserId,
        GuestUserId = request.GuestUserId,
        CheckIn = request.CheckIn,
        CheckOut = request.CheckOut,
        Guests = request.Guests,
        Message = request.Message,
        NightlyPriceCents = request.NightlyPriceCents,
        CleaningFeeCents = request.CleaningFeeCents,
        CheckedInAtUtc = request.CheckedInAtUtc,
        CheckedOutAtUtc = request.CheckedOutAtUtc,
        Status = request.Status,
        CreatedAtUtc = request.CreatedAtUtc,
        UpdatedAtUtc = request.UpdatedAtUtc
    };

    public static StayRequest ToDomain(this StayRequestRecord record) =>
        new(record.Id, record.ListingId, record.TerritoryId, record.HostUserId, record.GuestUserId, record.CheckIn, record.CheckOut,
            record.Guests, record.Message, record.NightlyPriceCents, record.Status, record.CreatedAtUtc, record.UpdatedAtUtc,
            record.CleaningFeeCents, record.CheckedInAtUtc, record.CheckedOutAtUtc);

    public static StayBlock ToDomain(this StayBlockRecord record) =>
        new(record.Id, record.ListingId, record.From, record.To, record.CreatedAtUtc);

    public static CommunityLedgerEntryRecord ToRecord(this Arah.Domain.Wallets.CommunityLedgerEntry e) => new()
    {
        Id = e.Id,
        TerritoryId = e.TerritoryId,
        AccountUserId = e.AccountUserId,
        Amount = e.Amount,
        Kind = e.Kind,
        OperationId = e.OperationId,
        CounterpartyUserId = e.CounterpartyUserId,
        Note = e.Note,
        IdempotencyKey = e.IdempotencyKey,
        CreatedAtUtc = e.CreatedAtUtc
    };

    public static Arah.Domain.Wallets.CommunityLedgerEntry ToDomain(this CommunityLedgerEntryRecord r) =>
        new(r.Id, r.TerritoryId, r.AccountUserId, r.Amount, r.Kind, r.OperationId, r.CounterpartyUserId, r.Note,
            r.IdempotencyKey, DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc));
}
