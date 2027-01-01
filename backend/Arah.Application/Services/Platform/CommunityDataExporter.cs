using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Demands;
using Arah.Domain.Stays;

namespace Arah.Application.Services;

/// <summary>
/// Exportação de dados (LGPD) das funções da comunidade: o que a pessoa publicou, ofereceu,
/// pediu e a conta de recebimento completa (é dado dela, então vai sem máscara).
/// </summary>
public sealed class CommunityDataExporter
{
    private const int Batch = 200;

    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IReceivingAccountRepository _receivingAccounts;
    private readonly IDemandRepository _demands;
    private readonly IGroupBuyRepository _groupBuys;
    private readonly IStayRepository _stays;
    private readonly IDeliveryRepository _deliveries;
    private readonly ICommunityWalletRepository? _wallets;
    private readonly IMerchantFiscalProfileRepository? _fiscalProfiles;
    private readonly IWellnessRepository? _wellness;
    private readonly IProjectRepository? _projects;
    private readonly IDemandOfferTermsStore? _offerTerms;
    private readonly IStayFavoriteRepository? _stayFavorites;
    private readonly IStayReviewRepository? _stayReviews;

    public CommunityDataExporter(
        ITerritoryMembershipRepository memberships,
        IReceivingAccountRepository receivingAccounts,
        IDemandRepository demands,
        IGroupBuyRepository groupBuys,
        IStayRepository stays,
        IDeliveryRepository deliveries,
        ICommunityWalletRepository? wallets = null,
        IMerchantFiscalProfileRepository? fiscalProfiles = null,
        IWellnessRepository? wellness = null,
        IProjectRepository? projects = null,
        IDemandOfferTermsStore? offerTerms = null,
        IStayFavoriteRepository? stayFavorites = null,
        IStayReviewRepository? stayReviews = null)
    {
        _stayFavorites = stayFavorites;
        _stayReviews = stayReviews;
        _projects = projects;
        _offerTerms = offerTerms;
        _wellness = wellness;
        _fiscalProfiles = fiscalProfiles;
        _wallets = wallets;
        _memberships = memberships;
        _receivingAccounts = receivingAccounts;
        _demands = demands;
        _groupBuys = groupBuys;
        _stays = stays;
        _deliveries = deliveries;
    }

    public async Task<CommunityExportData> ExportAsync(Guid userId, CancellationToken ct)
    {
        var account = await _receivingAccounts.GetByUserAsync(userId, ct);
        var territories = (await _memberships.ListByUserAsync(userId, ct)).Select(m => m.TerritoryId).Distinct().ToList();

        var demands = new List<DemandExportData>();
        var groupBuys = new List<GroupBuyExportData>();
        var listings = new List<StayListingExportData>();
        var stayRequests = new List<StayRequestExportData>();
        var couriers = new List<CourierExportData>();
        var wellnessSpaces = new List<WellnessSpaceExportData>();
        var wellnessOfferings = new List<WellnessOfferingExportData>();
        var deliveries = new List<DeliveryExportData>();

        foreach (var territoryId in territories)
        {
            foreach (var direction in new[] { DemandDirection.Need, DemandDirection.Offer, DemandDirection.Trade })
            {
                foreach (var d in await AllAsync((skip, take) => _demands.ListByCreatorAsync(territoryId, userId, null, skip, take, ct, direction)))
                {
                    demands.Add(new DemandExportData(d.Id, d.TerritoryId, d.Direction.ToString(), d.Kind.ToString(), d.Title,
                        d.Description, d.Wants, d.BudgetCents, d.Status.ToString(), d.CreatedAtUtc));
                }
            }

            foreach (var g in await AllAsync((skip, take) => _groupBuys.ListMineAsync(territoryId, userId, skip, take, ct)))
            {
                var me = await _groupBuys.GetParticipantAsync(g.Id, userId, ct);
                groupBuys.Add(new GroupBuyExportData(g.Id, g.TerritoryId, g.OrganizerUserId == userId ? "Organizer" : "Participant",
                    g.Title, g.Description, g.Unit, g.GoalQuantity, me?.Quantity, g.Status.ToString(), g.DeadlineUtc, g.CreatedAtUtc, g.Recurrence.ToString(),
                    g.Items, g.NextItemOptions, me?.NextItemVotes ?? Array.Empty<string>(), g.Pickup,
                    g.StoreItemId));
            }

            foreach (var l in await AllAsync((skip, take) => _stays.ListByHostAsync(territoryId, userId, skip, take, ct)))
            {
                var blocks = await _stays.ListBlocksAsync(l.Id, null, ct);
                listings.Add(new StayListingExportData(l.Id, l.TerritoryId, l.Title, l.Description, l.Kind.ToString(),
                    l.NightlyPriceCents, l.HouseRules, l.CheckInInstructions, l.Status.ToString(), l.CreatedAtUtc,
                    blocks.Select(b => new StayBlockExportData(b.From, b.To, b.CreatedAtUtc)).ToList(),
                    l.Location?.Latitude, l.Location?.Longitude, l.Location?.RadiusMeters,
                    l.Location?.RegionLatitude, l.Location?.RegionLongitude,
                    StayAmenityNames.List(l.Amenities), l.LongStayPrices.WeekCents, l.LongStayPrices.MonthCents));
            }

            foreach (var asHost in new[] { false, true })
            {
                foreach (var r in await AllAsync((skip, take) => _stays.ListRequestsAsync(territoryId, userId, asHost, skip, take, ct)))
                {
                    stayRequests.Add(new StayRequestExportData(r.Id, r.ListingId, asHost ? "Host" : "Guest", r.CheckIn, r.CheckOut,
                        r.Guests, r.Message, r.NightlyPriceCents, r.CleaningFeeCents, r.Status.ToString(), r.CreatedAtUtc));
                }
            }

            if (_wellness is not null)
            {
                foreach (var sp in await AllAsync((skip, take) => _wellness.ListSpacesAsync(territoryId, userId, skip, take, ct)))
                {
                    wellnessSpaces.Add(new WellnessSpaceExportData(sp.Id, sp.TerritoryId, sp.Name, sp.Description, sp.Address,
                        sp.Categories, sp.OpenToProviders, sp.Status.ToString(), sp.CreatedAtUtc));
                }

                foreach (var o in await AllAsync((skip, take) => _wellness.ListOfferingsAsync(territoryId, userId, null, null, Array.Empty<Guid>(), skip, take, ct)))
                {
                    wellnessOfferings.Add(new WellnessOfferingExportData(o.Id, o.TerritoryId, o.SpaceId, o.Title, o.Category, o.Description,
                        o.Format.ToString(), o.DurationMinutes, o.Capacity, o.PriceCents, o.PaymentMode.ToString(), o.Audience.ToString(),
                        o.CancellationHours, o.Status.ToString(), o.CreatedAtUtc));
                }
            }

            var courier = await _deliveries.GetCourierAsync(territoryId, userId, ct);
            if (courier is not null)
            {
                couriers.Add(new CourierExportData(territoryId, courier.Vehicle.ToString(), courier.IsAvailable, courier.CreatedAtUtc));
            }

            foreach (var (role, list) in new[]
                     {
                         ("Requester", await AllAsync((skip, take) => _deliveries.ListByRequesterAsync(territoryId, userId, skip, take, ct))),
                         ("Courier", await AllAsync((skip, take) => _deliveries.ListByCourierAsync(territoryId, userId, skip, take, ct)))
                     })
            {
                foreach (var d in list)
                {
                    // Onde a pessoa estava é dado dela: sai para o entregador, não para quem pediu.
                    var last = role == "Courier" && d.IsUnderWay ? await _deliveries.GetOwnCourierLocationAsync(d.Id, userId, ct) : null;
                    deliveries.Add(new DeliveryExportData(d.Id, d.TerritoryId, role, d.Pickup, d.Dropoff,
                        d.Description, d.Size.ToString(), d.FeeCents, d.Status.ToString(), d.CreatedAtUtc,
                        last?.Latitude, last?.Longitude, last?.AtUtc));
                }
            }
        }

        var offers = await AllAsync((skip, take) => _demands.ListOffersByUserAsync(userId, skip, take, ct));
        var walletEntries = _wallets is null
            ? new List<Arah.Domain.Wallets.CommunityLedgerEntry>()
            : await AllAsync((skip, take) => _wallets.ListEntriesByUserAsync(userId, skip, take, ct));

        var wellnessBookings = _wellness is null
            ? new List<Arah.Domain.Wellness.WellnessBooking>()
            : await AllAsync((skip, take) => _wellness.ListAllBookingsByUserAsync(userId, skip, take, ct));
        var wellnessReviews = _wellness is null
            ? new List<Arah.Domain.Wellness.WellnessReview>()
            : await AllAsync((skip, take) => _wellness.ListReviewsByUserAsync(userId, skip, take, ct));

        var fiscalProfiles = _fiscalProfiles is null
            ? Array.Empty<Arah.Domain.Fiscal.MerchantFiscalProfile>()
            : await _fiscalProfiles.ListByOwnerAsync(userId, ct);

        var projects = await ExportProjectsAsync(userId, ct);

        var offerTerms = _offerTerms is null ? Array.Empty<DemandOfferTerms>() : await _offerTerms.ListByOwnerAsync(userId, ct);

        var stayFavorites = _stayFavorites is null
            ? new List<StayFavorite>()
            : await AllAsync((skip, take) => _stayFavorites.ListAllAsync(userId, skip, take, ct));

        var stayReviews = _stayReviews is null
            ? new List<Arah.Domain.Stays.StayReview>()
            : await AllAsync((skip, take) => _stayReviews.ListByAuthorAsync(userId, skip, take, ct));

        return new CommunityExportData
        {
            Projects = projects,
            OfferTerms = offerTerms.Select(t => new OfferTermsExportData(t.DemandId, t.Mode.ToString(), t.Conditions, t.CreatedAtUtc,
                t.WeeklySlots.Select(s => new WeeklySlotExportData(s.Day.ToString(), s.From, s.To)).ToList())).ToList(),
            WellnessSpaces = wellnessSpaces,
            WellnessOfferings = wellnessOfferings,
            WellnessBookings = wellnessBookings.Select(b => new WellnessBookingExportData(b.Id, b.TerritoryId, b.OfferingId, b.SessionId,
                b.PriceCents, b.PaymentMode.ToString(), b.Status.ToString(), b.PaidAtUtc, b.RefundCents, b.RefundStatus.ToString(),
                b.CreatedAtUtc)).ToList(),
            WellnessReviews = wellnessReviews.Select(r => new WellnessReviewExportData(r.Id, r.OfferingId, r.Rating, r.Comment, r.CreatedAtUtc)).ToList(),
            MerchantFiscalProfiles = fiscalProfiles.Select(p => new MerchantFiscalProfileExportData(
                p.StoreId, p.TerritoryId, p.TaxIdType.ToString(), p.TaxId, p.LegalName, p.MunicipalityIbge,
                p.TaxRegime.ToString(), p.Cnae, p.KycStatus.ToString(), p.SubmittedAtUtc)).ToList(),
            ReceivingAccount = account is null
                ? null
                : new ReceivingAccountExportData(account.HolderName, account.DocumentType.ToString(), account.Document,
                    account.PixKeyType.ToString(), account.PixKey, account.Status.ToString(), account.CreatedAtUtc),
            Demands = demands,
            DemandOffers = offers.Select(o => new DemandOfferExportData(o.Id, o.DemandId, o.Message, o.PriceCents,
                o.Availability, o.Status.ToString(), o.CreatedAtUtc)).ToList(),
            GroupBuys = groupBuys,
            StayListings = listings,
            StayRequests = stayRequests,
            StayFavorites = stayFavorites.Select(f => new StayFavoriteExportData(f.ListingId, f.CreatedAtUtc)).ToList(),
            StayReviews = stayReviews.Select(r => new StayReviewExportData(r.RequestId, r.ListingId, r.Rating, r.Comment, r.CreatedAtUtc)).ToList(),
            CourierProfiles = couriers,
            Deliveries = deliveries,
            WalletEntries = walletEntries.Select(e => new WalletEntryExportData(
                e.Id, e.TerritoryId, e.Kind.ToString(), e.Amount, e.CounterpartyUserId, e.Note, e.CreatedAtUtc)).ToList()
        };
    }

    /// <summary>Lê até o fim: a exportação nunca sai cortada.</summary>
    private static async Task<List<T>> AllAsync<T>(Func<int, int, Task<IReadOnlyList<T>>> load)
    {
        var all = new List<T>();
        while (true)
        {
            var batch = await load(all.Count, Batch);
            all.AddRange(batch);
            if (batch.Count < Batch) return all;
        }
    }

    /// <summary>Projetos em que a pessoa aparece (parte da exportação de dados, LGPD).</summary>
    public async Task<IReadOnlyList<ProjectExportData>> ExportProjectsAsync(Guid userId, CancellationToken ct)
    {
        if (_projects is null) return Array.Empty<ProjectExportData>();
        var result = new List<ProjectExportData>();
        foreach (var id in await _projects.ListProjectIdsInvolvingUserAsync(userId, ct))
        {
            var project = await _projects.GetByIdAsync(id, ct);
            if (project is null) continue;
            var me = (await _projects.ListParticipantsAsync(id, ct)).FirstOrDefault(p => p.UserId == userId);
            var commitments = (await _projects.ListCommitmentsAsync(id, ct))
                .Where(c => c.UserId == userId)
                .Select(c => new ProjectCommitmentExportData(c.Id, c.NeedId, c.Quantity, c.Note, c.Status.ToString(), c.CreatedAtUtc))
                .ToList();
            result.Add(new ProjectExportData(
                project.Id, project.TerritoryId, project.Title, project.Goal, project.Status.ToString(),
                project.CreatedByUserId == userId, me?.Role.ToString(),
                await _projects.IsFollowingAsync(id, userId, ct), commitments, project.CreatedAtUtc));
        }

        return result.OrderBy(p => p.CreatedAtUtc).ToList();
    }
}
