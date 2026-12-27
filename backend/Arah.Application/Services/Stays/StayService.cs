using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Stays;
using Arah.Domain.Users;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>
/// Dados editáveis de uma hospedagem. Sem <c>Amenities</c>, os preços de semana e mês ou as regras da reserva automática
/// (<c>Instant*</c>), a edição mantém o que ela já tinha; 0 tira o preço ou a regra.
/// </summary>
public sealed record StayListingInput(
    string Title,
    string? Description,
    StayKind Kind,
    int MaxGuests,
    long NightlyPriceCents,
    int MinNights,
    string? HouseRules,
    StayListingStatus Status,
    long CleaningFeeCents = 0,
    bool InstantBook = false,
    string? CheckInInstructions = null,
    StayAmenities? Amenities = null,
    long? WeekNightlyPriceCents = null,
    long? MonthNightlyPriceCents = null,
    int? InstantMaxNights = null,
    int? InstantMinNoticeDays = null,
    bool? InstantVerifiedGuestsOnly = null)
{
    internal StayLongStayPrices LongStayPricesFrom(StayLongStayPrices current) =>
        current.With(WeekNightlyPriceCents, MonthNightlyPriceCents, NightlyPriceCents);

    internal StayInstantRules InstantRulesFrom(StayInstantRules current) =>
        current.With(InstantMaxNights, InstantMinNoticeDays, InstantVerifiedGuestsOnly);
}

/// <summary>O ponto no mapa e o raio, em metros, da região que os outros veem.</summary>
public sealed record StayPointInput(double Latitude, double Longitude, int RadiusMeters);

/// <summary>
/// Uma hospedagem como a pessoa vê: com o nome de quem hospeda e as noites ocupadas, por estadia ou por
/// bloqueio, sem distinguir. <c>Blocks</c> diz quais são os bloqueios, só para quem hospeda.
/// </summary>
public sealed record StayListingView(
    StayListing Listing,
    string HostDisplayName,
    bool IsHost,
    IReadOnlyList<StayBookedRange> Booked,
    IReadOnlyList<StayBlock>? Blocks = null);

/// <summary>Um pedido de estadia com os nomes das partes e o título da hospedagem.</summary>
public sealed record StayRequestView(
    StayRequest Request,
    string ListingTitle,
    StayKind ListingKind,
    string HostDisplayName,
    string GuestDisplayName,
    bool IsHost,
    string? CheckInInstructions = null,
    StayLocation? ExactLocation = null);

public sealed record StayListingPage(IReadOnlyList<StayListingView> Items, bool HasMore);

public sealed record StayRequestPage(IReadOnlyList<StayRequestView> Items, bool HasMore);

/// <summary>
/// Hospedagem no território (FASE18), 1ª entrega. Morador verificado anuncia uma acomodação com
/// preço por noite; membros do território pedem uma estadia com datas e número de pessoas; quem
/// hospeda aceita ou recusa; qualquer das partes cancela. Estadias aceitas ocupam as noites na
/// agenda, e quem hospeda também bloqueia períodos. O pagamento é combinado direto com quem hospeda (Pix, dinheiro); a cobrança pela
/// plataforma entra quando o gateway de pagamento estiver ligado.
/// </summary>
public sealed class StayService
{
    public const int MaxPageSize = 50;

    /// <summary>Até quantos dias à frente dá para pedir.</summary>
    public const int MaxDaysAhead = 365;

    /// <summary>Até quantas noites cabem num bloqueio.</summary>
    public const int MaxBlockedNights = 365;

    private const int MaxOffset = 5_000;

    private readonly IStayRepository _stays;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IUserBlockRepository _blocks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IOutbox _outbox;

    public StayService(
        IStayRepository stays,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUserBlockRepository blocks,
        IUnitOfWork unitOfWork,
        IOutbox outbox)
    {
        _stays = stays;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _blocks = blocks;
        _unitOfWork = unitOfWork;
        _outbox = outbox;
    }

    /// <summary>Anuncia uma hospedagem. Só morador verificado hospeda.</summary>
    public async Task<CommunityResult<StayListingView>> CreateListingAsync(
        Guid userId,
        Guid territoryId,
        StayListingInput input,
        CancellationToken cancellationToken)
    {
        if (!await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken))
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.Forbidden, "Only residents can host.");
        }

        StayListing listing;
        try
        {
            var now = DateTime.UtcNow;
            listing = new StayListing(Guid.NewGuid(), territoryId, userId, input.Title, input.Description ?? string.Empty,
                input.Kind, input.MaxGuests, input.NightlyPriceCents, input.MinNights, input.HouseRules ?? string.Empty,
                input.Status, now, now, input.CleaningFeeCents, input.InstantBook, input.CheckInInstructions,
                amenities: input.Amenities ?? StayAmenities.None, longStayPrices: input.LongStayPricesFrom(StayLongStayPrices.None),
                instantRules: input.InstantRulesFrom(StayInstantRules.None));
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _stays.AddListingAsync(listing, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<StayListingView>.Ok(await ViewAsync(userId, listing, cancellationToken));
    }

    /// <summary>Edita, pausa ou reativa. Só quem hospeda; os pedidos já feitos guardam o preço combinado.</summary>
    public async Task<CommunityResult<StayListingView>> UpdateListingAsync(
        Guid userId,
        Guid listingId,
        StayListingInput input,
        CancellationToken cancellationToken)
    {
        var (listing, failure) = await HostListingAsync(userId, listingId, cancellationToken);
        if (listing is null)
        {
            return failure!;
        }

        try
        {
            listing.Update(input.Title, input.Description ?? string.Empty, input.Kind, input.MaxGuests,
                input.NightlyPriceCents, input.MinNights, input.HouseRules ?? string.Empty, input.Status, DateTime.UtcNow,
                input.CleaningFeeCents, input.InstantBook, input.CheckInInstructions, input.Amenities,
                input.LongStayPricesFrom(listing.LongStayPrices), input.InstantRulesFrom(listing.InstantRules));
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _stays.UpdateListingAsync(listing, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<StayListingView>.Ok(await ViewAsync(userId, listing, cancellationToken));
    }

    /// <summary>
    /// Pausa ou reativa (só quem hospeda). Muda apenas o status, para não sobrescrever uma edição
    /// feita em outro aparelho com dados antigos.
    /// </summary>
    public async Task<CommunityResult<StayListingView>> SetListingStatusAsync(
        Guid userId,
        Guid listingId,
        StayListingStatus status,
        CancellationToken cancellationToken)
    {
        var (listing, failure) = await HostListingAsync(userId, listingId, cancellationToken);
        if (listing is null)
        {
            return failure!;
        }

        if (!Enum.IsDefined(status))
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.Invalid, "Unknown status.");
        }

        await _stays.SetListingStatusAsync(listingId, status, DateTime.UtcNow, cancellationToken);
        var fresh = await _stays.GetListingAsync(listingId, cancellationToken);
        return CommunityResult<StayListingView>.Ok(await ViewAsync(userId, fresh!, cancellationToken));
    }

    /// <summary>
    /// Marca, muda ou tira (null) o ponto no mapa. Só quem hospeda. Tem caminho próprio para uma edição do anúncio,
    /// inclusive de um app antigo, não apagar o ponto.
    /// </summary>
    public async Task<CommunityResult<StayListingView>> SetLocationAsync(
        Guid userId,
        Guid listingId,
        StayPointInput? point,
        CancellationToken cancellationToken)
    {
        var (listing, failure) = await HostListingAsync(userId, listingId, cancellationToken);
        if (listing is null)
        {
            return failure!;
        }

        var seen = listing.UpdatedAtUtc;
        StayLocation? location = null;
        try
        {
            if (point is not null)
            {
                location = listing.Location?.Remark(point.Latitude, point.Longitude, point.RadiusMeters)
                    ?? StayLocation.Mark(point.Latitude, point.Longitude, point.RadiusMeters);
            }
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.Invalid, ex.Message);
        }

        var now = DateTime.UtcNow;
        if (!await _stays.TrySetLocationAsync(listingId, location, seen, now, cancellationToken))
        {
            // Mudou desde a leitura. Se foi este mesmo pedido noutra chamada, vale a região que ela sorteou; senão, a
            // pessoa confere e tenta de novo (e quem saiu da conta não ganha o ponto de volta).
            var fresh = await _stays.GetListingAsync(listingId, cancellationToken);
            var same = fresh is not null && (point is null
                ? fresh.Location is null
                : fresh.Location is { } saved && (saved.Latitude, saved.Longitude, saved.RadiusMeters) == (point.Latitude, point.Longitude, point.RadiusMeters));
            return same
                ? CommunityResult<StayListingView>.Ok(await ViewAsync(userId, fresh!, cancellationToken))
                : CommunityResult<StayListingView>.Fail(CommunityError.Conflict, "The stay changed in the meantime. Please try again.");
        }

        listing.SetLocation(location, now);
        return CommunityResult<StayListingView>.Ok(await ViewAsync(userId, listing, cancellationToken));
    }

    /// <summary>
    /// Hospedagens ativas do território (só membros) ou as minhas (as que hospedo). Com <paramref name="search"/>,
    /// só as que servem: região naquele pedaço do mapa, noites livres, lugar para o grupo e as comodidades pedidas. Nas minhas, não filtra.
    /// </summary>
    public async Task<StayListingPage> ListListingsAsync(
        Guid userId,
        Guid territoryId,
        bool mineOnly,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken,
        StaySearch? search = null)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        if (skip is null)
        {
            return new StayListingPage(Array.Empty<StayListingView>(), false);
        }

        IReadOnlyList<StayListing> rows;
        if (mineOnly)
        {
            rows = await _stays.ListByHostAsync(territoryId, userId, skip.Value, size + 1, cancellationToken);
        }
        else
        {
            if (!await IsMemberAsync(userId, territoryId, cancellationToken))
            {
                return new StayListingPage(Array.Empty<StayListingView>(), false);
            }

            // Quem a pessoa bloqueou não aparece para ela (filtrado antes de paginar).
            var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
            rows = await _stays.ListActiveAsync(territoryId, blocked.ToList(), skip.Value, size + 1, cancellationToken, search);
        }

        var page = rows.Take(size).ToList();
        var hosts = await NamesAsync(page.Select(l => l.HostUserId), cancellationToken);
        var views = page
            .Select(l => new StayListingView(l, hosts.GetValueOrDefault(l.HostUserId) ?? string.Empty, l.HostUserId == userId, Array.Empty<StayBookedRange>()))
            .ToList();
        return new StayListingPage(views, rows.Count > size);
    }

    /// <summary>Detalhe com as datas ocupadas (sem dizer quem vem).</summary>
    public async Task<CommunityResult<StayListingView>> GetListingAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await _stays.GetListingAsync(listingId, cancellationToken);
        if (listing is null || !await CanSeeAsync(userId, listing, cancellationToken))
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.NotFound, "Stay not found.");
        }

        return CommunityResult<StayListingView>.Ok(await ViewAsync(userId, listing, cancellationToken));
    }

    /// <summary>
    /// Deixa indisponíveis as noites de <paramref name="from"/> a <paramref name="to"/> (o primeiro dia livre).
    /// Só quem hospeda. Noites com estadia aceita não podem ser bloqueadas; pedidos que esperam resposta
    /// continuam na lista, mas não podem ser aceitos enquanto o período estiver bloqueado.
    /// </summary>
    public async Task<CommunityResult<StayListingView>> BlockDatesAsync(
        Guid userId,
        Guid listingId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var (listing, failure) = await HostListingAsync(userId, listingId, cancellationToken);
        if (listing is null)
        {
            return failure!;
        }

        if (!IsInBookingWindow(from))
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.Invalid, $"The blocked period must start within the next {MaxDaysAhead} days.");
        }

        if (to <= from || to.DayNumber - from.DayNumber > MaxBlockedNights)
        {
            return CommunityResult<StayListingView>.Fail(CommunityError.Invalid, $"A blocked period must have 1 to {MaxBlockedNights} nights.");
        }

        var outcome = await _stays.TryBlockAsync(new StayBlock(Guid.NewGuid(), listingId, from, to, DateTime.UtcNow), cancellationToken);
        return outcome switch
        {
            StayChangeOutcome.Done => CommunityResult<StayListingView>.Ok(await ViewAsync(userId, listing, cancellationToken)),
            StayChangeOutcome.DatesTaken => CommunityResult<StayListingView>.Fail(CommunityError.Conflict, "There is an accepted stay on these dates."),
            _ => CommunityResult<StayListingView>.Fail(CommunityError.NotFound, "Stay not found.")
        };
    }

    /// <summary>Libera um período bloqueado. Só quem hospeda.</summary>
    public async Task<CommunityResult<StayListingView>> UnblockDatesAsync(
        Guid userId,
        Guid listingId,
        Guid blockId,
        CancellationToken cancellationToken)
    {
        var (listing, failure) = await HostListingAsync(userId, listingId, cancellationToken);
        if (listing is null)
        {
            return failure!;
        }

        return await _stays.TryUnblockAsync(listingId, blockId, cancellationToken) == StayChangeOutcome.Done
            ? CommunityResult<StayListingView>.Ok(await ViewAsync(userId, listing, cancellationToken))
            : CommunityResult<StayListingView>.Fail(CommunityError.NotFound, "Blocked period not found.");
    }

    /// <summary>
    /// Pede uma estadia. Precisa ser membro do território, não ser quem hospeda, não ter sido
    /// bloqueado por quem hospeda, respeitar o mínimo de noites e a capacidade, e as datas precisam
    /// estar livres. Quem hospeda é avisado.
    /// </summary>
    public async Task<CommunityResult<StayRequestView>> RequestAsync(
        Guid userId,
        Guid listingId,
        DateOnly checkIn,
        DateOnly checkOut,
        int guests,
        string? message,
        CancellationToken cancellationToken)
    {
        var listing = await _stays.GetListingAsync(listingId, cancellationToken);
        if (listing is null || !await CanSeeAsync(userId, listing, cancellationToken))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.NotFound, "Stay not found.");
        }

        if (listing.HostUserId == userId)
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Invalid, "You cannot request your own stay.");
        }

        if (!await IsMemberAsync(userId, listing.TerritoryId, cancellationToken))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Forbidden, "Join the territory to request a stay.");
        }

        if (await _blocks.ExistsAsync(listing.HostUserId, userId, cancellationToken))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Forbidden, "You cannot request this stay.");
        }

        if (!IsInBookingWindow(checkIn))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Invalid, $"Check-in must be within the next {MaxDaysAhead} days.");
        }

        var nights = checkOut.DayNumber - checkIn.DayNumber;
        if (nights < listing.MinNights)
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Invalid, $"This stay needs at least {listing.MinNights} nights.");
        }

        if (guests > listing.MaxGuests)
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Invalid, $"This stay fits at most {listing.MaxGuests} guests.");
        }

        StayRequest request;
        var now = DateTime.UtcNow;
        // Reserva automática: com as datas livres (conferidas pelo repositório com a hospedagem travada), já entra aceito.
        var instant = await BooksInstantlyAsync(userId, listing, checkIn, nights, cancellationToken);
        try
        {
            request = new StayRequest(Guid.NewGuid(), listing.Id, listing.TerritoryId, listing.HostUserId, userId,
                checkIn, checkOut, guests, message ?? string.Empty, listing.NightlyPriceFor(nights),
                instant ? StayRequestStatus.Accepted : StayRequestStatus.Pending, now, now, listing.CleaningFeeCents);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Invalid, ex.Message);
        }

        var change = await _stays.TryCreateRequestAsync(
            request,
            created => StayNotifications.Build(
                instant ? StayNotificationKind.Booked : StayNotificationKind.Requested, listing.HostUserId, created, listing.Title, now),
            cancellationToken);
        return await FinishAsync(userId, request.Id, change, cancellationToken);
    }

    /// <summary>A hospedagem tem reserva automática e o pedido cumpre as regras de quem hospeda.</summary>
    private async Task<bool> BooksInstantlyAsync(
        Guid guestId, StayListing listing, DateOnly checkIn, int nights, CancellationToken cancellationToken)
    {
        if (!listing.InstantBook) return false;
        var verified = listing.InstantRules.VerifiedGuestsOnly &&
            (await _users.GetByIdAsync(guestId, cancellationToken))?.IdentityVerificationStatus == UserIdentityVerificationStatus.Verified;
        return listing.InstantRules.Allow(nights, checkIn.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow).DayNumber, verified);
    }

    /// <summary>Pedidos que fiz (como hóspede) ou que recebi (como quem hospeda).</summary>
    public async Task<StayRequestPage> ListRequestsAsync(
        Guid userId,
        Guid territoryId,
        bool asHost,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        if (skip is null)
        {
            return new StayRequestPage(Array.Empty<StayRequestView>(), false);
        }

        var rows = await _stays.ListRequestsAsync(territoryId, userId, asHost, skip.Value, size + 1, cancellationToken);
        var page = rows.Take(size).ToList();
        var views = await RequestViewsAsync(userId, page, cancellationToken);
        return new StayRequestPage(views, rows.Count > size);
    }

    /// <summary>Um pedido; só as duas partes veem.</summary>
    public async Task<CommunityResult<StayRequestView>> GetRequestAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _stays.GetRequestAsync(requestId, cancellationToken);
        if (request is null || (request.GuestUserId != userId && request.HostUserId != userId))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.NotFound, "Stay request not found.");
        }

        return CommunityResult<StayRequestView>.Ok(await RequestViewAsync(userId, request, cancellationToken));
    }

    /// <summary>Quem hospeda aceita: as datas precisam continuar livres. Quem pediu é avisado.</summary>
    public Task<CommunityResult<StayRequestView>> AcceptAsync(Guid userId, Guid requestId, CancellationToken cancellationToken) =>
        HostDecisionAsync(userId, requestId, StayRequestStatus.Accepted, StayNotificationKind.Accepted, cancellationToken);

    /// <summary>Quem hospeda recusa. Quem pediu é avisado.</summary>
    public Task<CommunityResult<StayRequestView>> DeclineAsync(Guid userId, Guid requestId, CancellationToken cancellationToken) =>
        HostDecisionAsync(userId, requestId, StayRequestStatus.Declined, StayNotificationKind.Declined, cancellationToken);

    /// <summary>
    /// Qualquer das partes cancela um pedido esperando resposta ou uma estadia aceita que ainda não
    /// começou. A outra parte é avisada.
    /// </summary>
    public async Task<CommunityResult<StayRequestView>> CancelAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _stays.GetRequestAsync(requestId, cancellationToken);
        if (request is null || (request.GuestUserId != userId && request.HostUserId != userId))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.NotFound, "Stay request not found.");
        }

        // Lê o status uma vez: se ele mudar no meio, a troca condicional no repositório recusa.
        var status = request.Status;
        if (status == StayRequestStatus.Accepted &&
            (request.CheckIn <= DateOnly.FromDateTime(DateTime.UtcNow) || request.CheckedInAtUtc is not null))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "The stay has already started; talk to the other person.");
        }

        if (status is not (StayRequestStatus.Pending or StayRequestStatus.Accepted))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "This request can no longer be cancelled.");
        }

        var listing = await _stays.GetListingAsync(request.ListingId, cancellationToken);
        var other = request.GuestUserId == userId ? request.HostUserId : request.GuestUserId;
        var now = DateTime.UtcNow;
        var change = await _stays.TryMoveRequestAsync(
            requestId,
            status,
            StayRequestStatus.Cancelled,
            now,
            moved => StayNotifications.Build(StayNotificationKind.Cancelled, other, moved, listing?.Title ?? string.Empty, now),
            cancellationToken);
        return await FinishAsync(userId, requestId, change, cancellationToken);
    }

    /// <summary>
    /// O hóspede marca a chegada pelo app: estadia aceita, a partir do dia da entrada. Quem hospeda é avisado.
    /// </summary>
    public async Task<CommunityResult<StayRequestView>> CheckInAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _stays.GetRequestAsync(requestId, cancellationToken);
        if (request is null || (request.GuestUserId != userId && request.HostUserId != userId))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.NotFound, "Stay request not found.");
        }

        if (request.GuestUserId != userId)
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Forbidden, "Only the guest checks in.");
        }

        if (!request.CanCheckIn(DateOnly.FromDateTime(DateTime.UtcNow)))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "Check-in is not available for this stay now.");
        }

        var listing = await _stays.GetListingAsync(request.ListingId, cancellationToken);
        var now = DateTime.UtcNow;
        var change = await _stays.TryCheckInAsync(
            requestId, now,
            r => StayNotifications.Build(StayNotificationKind.CheckedIn, r.HostUserId, r, listing?.Title ?? string.Empty, now),
            cancellationToken);
        return await FinishAsync(userId, requestId, change, cancellationToken);
    }

    /// <summary>Marca a saída (hóspede ou quem hospeda), depois do check-in. A outra parte é avisada.</summary>
    public async Task<CommunityResult<StayRequestView>> CheckOutAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _stays.GetRequestAsync(requestId, cancellationToken);
        if (request is null || (request.GuestUserId != userId && request.HostUserId != userId))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.NotFound, "Stay request not found.");
        }

        if (!request.CanCheckOut())
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "Check-out needs a check-in first.");
        }

        var listing = await _stays.GetListingAsync(request.ListingId, cancellationToken);
        var other = request.GuestUserId == userId ? request.HostUserId : request.GuestUserId;
        var now = DateTime.UtcNow;
        var change = await _stays.TryCheckOutAsync(
            requestId, now,
            r => StayNotifications.Build(StayNotificationKind.CheckedOut, other, r, listing?.Title ?? string.Empty, now),
            cancellationToken);
        return await FinishAsync(userId, requestId, change, cancellationToken);
    }

    private async Task<CommunityResult<StayRequestView>> HostDecisionAsync(
        Guid userId,
        Guid requestId,
        StayRequestStatus to,
        StayNotificationKind kind,
        CancellationToken cancellationToken)
    {
        var request = await _stays.GetRequestAsync(requestId, cancellationToken);
        if (request is null || (request.GuestUserId != userId && request.HostUserId != userId))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.NotFound, "Stay request not found.");
        }

        if (request.HostUserId != userId)
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Forbidden, "Only the host can answer.");
        }

        // Estadia que já terminou não pode mais ser aceita (entrar hoje ainda vale).
        if (to == StayRequestStatus.Accepted && request.CheckOut <= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "This stay has already ended.");
        }

        var listing = await _stays.GetListingAsync(request.ListingId, cancellationToken);
        var now = DateTime.UtcNow;
        var change = await _stays.TryMoveRequestAsync(
            requestId,
            StayRequestStatus.Pending,
            to,
            now,
            moved => StayNotifications.Build(kind, moved.GuestUserId, moved, listing?.Title ?? string.Empty, now),
            cancellationToken);
        return await FinishAsync(userId, requestId, change, cancellationToken);
    }

    private async Task<CommunityResult<StayRequestView>> FinishAsync(
        Guid userId,
        Guid requestId,
        StayChange change,
        CancellationToken cancellationToken)
    {
        switch (change.Outcome)
        {
            case StayChangeOutcome.DatesTaken:
                return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "These dates are already taken.");
            case StayChangeOutcome.AlreadyPending:
                return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "You already have a request waiting for an answer here.");
            case StayChangeOutcome.NotAllowed:
                return CommunityResult<StayRequestView>.Fail(CommunityError.Conflict, "This stay or request changed; reload and try again.");
        }

        // Só quando o repositório não grava o aviso junto (InMemory).
        if (change.MessageToEnqueue is not null)
        {
            await _outbox.EnqueueAsync(change.MessageToEnqueue, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        return await GetRequestAsync(userId, requestId, cancellationToken);
    }

    /// <summary>A hospedagem, se quem pede é quem hospeda; senão, a recusa (404 para quem nem a vê).</summary>
    private async Task<(StayListing? Listing, CommunityResult<StayListingView>? Failure)> HostListingAsync(
        Guid userId,
        Guid listingId,
        CancellationToken cancellationToken)
    {
        var listing = await _stays.GetListingAsync(listingId, cancellationToken);
        if (listing is null || !await CanSeeAsync(userId, listing, cancellationToken))
        {
            return (null, CommunityResult<StayListingView>.Fail(CommunityError.NotFound, "Stay not found."));
        }

        return listing.HostUserId == userId
            ? (listing, null)
            : (null, CommunityResult<StayListingView>.Fail(CommunityError.Forbidden, "Only the host can change this stay."));
    }

    /// <summary>Ontem, no UTC: um dia de tolerância para quem está atrás dele (ex.: Brasil à noite).</summary>
    private static DateOnly FirstOpenDay() => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

    private static bool IsInBookingWindow(DateOnly day) => day >= FirstOpenDay() && day <= FirstOpenDay().AddDays(MaxDaysAhead);

    private async Task<StayListingView> ViewAsync(Guid userId, StayListing listing, CancellationToken cancellationToken)
    {
        var host = await _users.GetByIdAsync(listing.HostUserId, cancellationToken);
        var isHost = listing.HostUserId == userId;
        var stays = await _stays.ListBookedAsync(listing.Id, FirstOpenDay(), cancellationToken);
        var blocks = await _stays.ListBlocksAsync(listing.Id, FirstOpenDay(), cancellationToken);
        var booked = stays
            .Concat(blocks.Select(b => new StayBookedRange(b.From, b.To)))
            .OrderBy(r => r.CheckIn)
            .ToList();
        return new StayListingView(listing, host?.DisplayName ?? string.Empty, isHost, booked, isHost ? blocks : null);
    }

    private async Task<StayRequestView> RequestViewAsync(Guid userId, StayRequest request, CancellationToken cancellationToken) =>
        (await RequestViewsAsync(userId, new[] { request }, cancellationToken))[0];

    /// <summary>Monta as views com uma consulta de hospedagens e uma de pessoas para a página toda.</summary>
    private async Task<IReadOnlyList<StayRequestView>> RequestViewsAsync(
        Guid userId,
        IReadOnlyList<StayRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.Count == 0)
        {
            return Array.Empty<StayRequestView>();
        }

        var listings = (await _stays.ListListingsByIdsAsync(requests.Select(r => r.ListingId).Distinct().ToList(), cancellationToken))
            .ToDictionary(l => l.Id);
        var names = await NamesAsync(requests.SelectMany(r => new[] { r.HostUserId, r.GuestUserId }), cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // O que só o hóspede aceito vê exige a estadia ainda valendo depois de ler a hospedagem: cancelada no meio, ele
        // receberia o ponto ou as instruções trocados depois do cancelamento.
        var stillAccepted = new HashSet<Guid>();
        foreach (var r in requests.Where(r => r.HostUserId != userId && r.CanSeeExactLocation(today)))
        {
            if ((await _stays.GetRequestAsync(r.Id, cancellationToken))?.CanSeeExactLocation(today) == true) stillAccepted.Add(r.Id);
        }

        return requests.Select(r =>
        {
            var listing = listings.GetValueOrDefault(r.ListingId);
            return new StayRequestView(
                r,
                listing?.Title ?? string.Empty,
                listing?.Kind ?? StayKind.WholeHome,
                names.GetValueOrDefault(r.HostUserId) ?? string.Empty,
                names.GetValueOrDefault(r.GuestUserId) ?? string.Empty,
                r.HostUserId == userId,
                // Instruções de chegada: quem hospeda sempre; o hóspede só com a estadia aceita, perto da data.
                listing is not null && listing.CheckInInstructions.Length > 0 &&
                (r.HostUserId == userId || (r.CanSeeCheckInInstructions(today) && stillAccepted.Contains(r.Id)))
                    ? listing.CheckInInstructions
                    : null,
                r.HostUserId == userId || stillAccepted.Contains(r.Id) ? listing?.Location : null);
        }).ToList();
    }

    private async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var users = await _users.ListByIdsAsync(ids, cancellationToken);
        return users.ToDictionary(u => u.Id, u => u.DisplayName);
    }

    /// <summary>Membros veem as ativas; quem hospeda sempre vê as suas; bloqueados somem.</summary>
    private async Task<bool> CanSeeAsync(Guid userId, StayListing listing, CancellationToken cancellationToken)
    {
        if (listing.HostUserId == userId)
        {
            return true;
        }

        if (listing.Status != StayListingStatus.Active || !await IsMemberAsync(userId, listing.TerritoryId, cancellationToken))
        {
            return false;
        }

        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        return !blocked.Contains(listing.HostUserId);
    }

    private async Task<bool> IsMemberAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is not null;

    internal static (int? Skip, int Size) Page(int pageNumber, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        return (skip > MaxOffset ? null : (int)skip, size);
    }
}
