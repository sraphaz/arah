using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Financial;
using Arah.Domain.Wellness;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services.Wellness;

public sealed record WellnessSpaceInput(
    string Name,
    string? Description,
    string? Address,
    IReadOnlyList<string>? Categories,
    bool OpenToProviders,
    WellnessListingStatus Status);

public sealed record WellnessOfferingInput(
    Guid? SpaceId,
    string Title,
    string Category,
    string? Description,
    WellnessFormat Format,
    int DurationMinutes,
    int Capacity,
    long PriceCents,
    WellnessPaymentMode PaymentMode,
    WellnessAudience Audience,
    int? CancellationHours,
    WellnessListingStatus Status);

/// <summary>Um horário como aparece na agenda: com o serviço, as vagas que sobram e se é meu.</summary>
public sealed record WellnessSessionView(
    WellnessSession Session,
    string OfferingTitle,
    string Category,
    string ProviderName,
    string? SpaceName,
    long PriceCents,
    WellnessPaymentMode PaymentMode,
    WellnessAudience Audience,
    int SpotsLeft,
    bool IsProvider,
    bool CanBook,
    string? MyBookingStatus);

public sealed record WellnessSpaceView(
    WellnessSpace Space,
    string OwnerName,
    bool IsOwner,
    int OfferingCount,
    IReadOnlyList<WellnessSessionView> Agenda);

public sealed record WellnessOfferingView(
    WellnessOffering Offering,
    string ProviderName,
    string? SpaceName,
    bool IsProvider,
    IReadOnlyList<WellnessSessionView> Sessions);

public sealed record WellnessBookingView(
    WellnessBooking Booking,
    string OfferingTitle,
    string ProviderName,
    string ParticipantName,
    string? SpaceName,
    DateTime StartsAtUtc,
    int DurationMinutes,
    bool IsProvider,
    bool CanCancel,
    bool CancelRefunds,
    string? PixCopyPasteCode = null,
    string? PixQrCodePngBase64 = null);

/// <summary>Um recebimento: o que o profissional ganha num agendamento pago pelo app.</summary>
public sealed record WellnessReceivable(
    WellnessBooking Booking,
    string OfferingTitle,
    string ParticipantName,
    DateTime StartsAtUtc,
    DateTime ReleaseAtUtc,
    bool Available);

public sealed record WellnessReceivables(
    long ScheduledCents,
    long AvailableCents,
    long FeesCents,
    bool HasReceivingAccount,
    IReadOnlyList<WellnessReceivable> Items,
    bool HasMore);

/// <summary>As regras em vigor, para os formulários do app mostrarem limites e padrões.</summary>
public sealed record WellnessSettingsView(
    decimal PlatformFeePercent,
    int DefaultCancellationHours,
    int MaxCancellationHours,
    int MaxCapacity,
    int MinDurationMinutes,
    int MaxDurationMinutes,
    long MaxPriceCents,
    int PaymentHoldMinutes,
    int MinLeadMinutes,
    int MaxDaysAhead,
    bool AllowVisitorAudience,
    bool RequireReceivingAccountForInApp,
    IReadOnlyList<string> Categories);

public sealed record WellnessPage<T>(IReadOnlyList<T> Items, bool HasMore);

/// <summary>
/// Bem-estar no território (FASE51), 1ª entrega. Moradores verificados cadastram espaços (com agenda) e
/// serviços (aula, sessão, vivência) com preço, vagas, público e forma de pagamento. O profissional abre
/// horários; moradores — e visitantes, quando o serviço é aberto a eles — agendam. Pago pelo app, a vaga
/// fica guardada até o Pix cair; o profissional recebe o valor menos a taxa da plataforma depois do
/// atendimento. Cancelar dentro do prazo do serviço devolve o valor; o profissional cancelando sempre devolve.
/// </summary>
public sealed class WellnessService
{
    public const int MaxPageSize = 50;
    private const int MaxOffset = 5_000;
    private const int AgendaDays = 30;
    private const int AgendaTake = 100;

    private readonly IWellnessRepository _repo;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _access;
    private readonly IUserRepository _users;
    private readonly IUserBlockRepository _blocks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentGateway _gateway;
    private readonly IReceivingAccountRepository? _receivingAccounts;
    private readonly IPaymentProvider? _paymentProvider;
    private readonly WellnessOptions _options;
    private readonly TimeZoneInfo _timeZone;

    public WellnessService(
        IWellnessRepository repo,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator access,
        IUserRepository users,
        IUserBlockRepository blocks,
        IUnitOfWork unitOfWork,
        IPaymentGateway gateway,
        IReceivingAccountRepository? receivingAccounts = null,
        IPaymentProvider? paymentProvider = null,
        WellnessOptions? options = null)
    {
        _repo = repo;
        _memberships = memberships;
        _access = access;
        _users = users;
        _blocks = blocks;
        _unitOfWork = unitOfWork;
        _gateway = gateway;
        _receivingAccounts = receivingAccounts;
        _paymentProvider = paymentProvider;
        _options = options ?? new WellnessOptions();
        _timeZone = _options.ResolveTimeZone();
    }

    public WellnessSettingsView GetSettings() => new(
        _options.PlatformFeePercent, _options.DefaultCancellationHours, _options.MaxCancellationHours, _options.MaxCapacity,
        _options.MinDurationMinutes, _options.MaxDurationMinutes, _options.MaxPriceCents, _options.PaymentHoldMinutes,
        _options.MinLeadMinutes, _options.MaxDaysAhead, _options.AllowVisitorAudience, _options.RequireReceivingAccountForInApp,
        _options.EffectiveCategories);

    // ---------- Espaços ----------

    public async Task<CommunityResult<WellnessSpaceView>> CreateSpaceAsync(Guid userId, Guid territoryId, WellnessSpaceInput input, CancellationToken ct)
    {
        if (!await _access.IsResidentAsync(userId, territoryId, ct))
            return CommunityResult<WellnessSpaceView>.Fail(CommunityError.Forbidden, "Only residents can register a space.");

        WellnessSpace space;
        try
        {
            var now = DateTime.UtcNow;
            space = new WellnessSpace(Guid.NewGuid(), territoryId, userId, input.Name, input.Description ?? string.Empty,
                input.Address ?? string.Empty, input.Categories ?? Array.Empty<string>(), input.OpenToProviders, input.Status, now, now);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<WellnessSpaceView>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _repo.AddSpaceAsync(space, ct);
        await _unitOfWork.CommitAsync(ct);
        return CommunityResult<WellnessSpaceView>.Ok(await SpaceViewAsync(userId, space, ct));
    }

    public async Task<CommunityResult<WellnessSpaceView>> UpdateSpaceAsync(Guid userId, Guid spaceId, WellnessSpaceInput input, CancellationToken ct)
    {
        var space = await _repo.GetSpaceAsync(spaceId, ct);
        if (space is null || !await CanSeeAsync(userId, space.TerritoryId, space.OwnerUserId, space.Status, ct))
            return CommunityResult<WellnessSpaceView>.Fail(CommunityError.NotFound, "Space not found.");
        if (space.OwnerUserId != userId)
            return CommunityResult<WellnessSpaceView>.Fail(CommunityError.Forbidden, "Only who registered the space can edit it.");
        try
        {
            space.Update(input.Name, input.Description ?? string.Empty, input.Address ?? string.Empty,
                input.Categories ?? Array.Empty<string>(), input.OpenToProviders, input.Status, DateTime.UtcNow);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<WellnessSpaceView>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _repo.UpdateSpaceAsync(space, ct);
        await _unitOfWork.CommitAsync(ct);
        return CommunityResult<WellnessSpaceView>.Ok(await SpaceViewAsync(userId, space, ct));
    }

    /// <summary>Espaços ativos do território (membros) ou os meus.</summary>
    public async Task<WellnessPage<WellnessSpaceView>> ListSpacesAsync(Guid userId, Guid territoryId, bool mineOnly, int pageNumber, int pageSize, CancellationToken ct)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        if (skip is null || (!mineOnly && !await IsMemberAsync(userId, territoryId, ct)))
            return new WellnessPage<WellnessSpaceView>(Array.Empty<WellnessSpaceView>(), false);

        var rows = await _repo.ListSpacesAsync(territoryId, mineOnly ? userId : null, skip.Value, size + 1, ct);
        var blocked = mineOnly ? new HashSet<Guid>() : (await _blocks.GetBlockedUserIdsAsync(userId, ct)).ToHashSet();
        var page = rows.Take(size).Where(s => !blocked.Contains(s.OwnerUserId)).ToList();
        var names = await NamesAsync(page.Select(s => s.OwnerUserId), ct);
        var views = page.Select(s => new WellnessSpaceView(s, names.GetValueOrDefault(s.OwnerUserId) ?? string.Empty, s.OwnerUserId == userId, 0,
            Array.Empty<WellnessSessionView>())).ToList();
        return new WellnessPage<WellnessSpaceView>(views, rows.Count > size);
    }

    /// <summary>Detalhe do espaço com a agenda dos próximos dias (horários de todos os serviços marcados ali).</summary>
    public async Task<CommunityResult<WellnessSpaceView>> GetSpaceAsync(Guid userId, Guid spaceId, CancellationToken ct)
    {
        var space = await _repo.GetSpaceAsync(spaceId, ct);
        if (space is null || !await CanSeeAsync(userId, space.TerritoryId, space.OwnerUserId, space.Status, ct))
            return CommunityResult<WellnessSpaceView>.Fail(CommunityError.NotFound, "Space not found.");
        return CommunityResult<WellnessSpaceView>.Ok(await SpaceViewAsync(userId, space, ct, withAgenda: true));
    }

    // ---------- Serviços ----------

    public async Task<CommunityResult<WellnessOfferingView>> CreateOfferingAsync(Guid userId, Guid territoryId, WellnessOfferingInput input, CancellationToken ct)
    {
        if (!await _access.IsResidentAsync(userId, territoryId, ct))
            return CommunityResult<WellnessOfferingView>.Fail(CommunityError.Forbidden, "Only residents can offer services.");

        var problem = await CheckOfferingAsync(userId, territoryId, input, ct);
        if (problem is not null) return CommunityResult<WellnessOfferingView>.Fail(problem.Value.Error, problem.Value.Message);

        WellnessOffering offering;
        try
        {
            var now = DateTime.UtcNow;
            offering = new WellnessOffering(Guid.NewGuid(), territoryId, userId, input.SpaceId, input.Title, input.Category,
                input.Description ?? string.Empty, input.Format, input.DurationMinutes, input.Capacity, input.PriceCents,
                input.PaymentMode, input.Audience, input.CancellationHours ?? _options.DefaultCancellationHours, input.Status, now, now);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<WellnessOfferingView>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _repo.AddOfferingAsync(offering, ct);
        await _unitOfWork.CommitAsync(ct);
        return CommunityResult<WellnessOfferingView>.Ok(await OfferingViewAsync(userId, offering, ct));
    }

    /// <summary>
    /// Edita (só o profissional). Agendamentos já feitos guardam preço e prazo combinados; horários já
    /// abertos mantêm as vagas que tinham.
    /// </summary>
    public async Task<CommunityResult<WellnessOfferingView>> UpdateOfferingAsync(Guid userId, Guid offeringId, WellnessOfferingInput input, CancellationToken ct)
    {
        var offering = await _repo.GetOfferingAsync(offeringId, ct);
        if (offering is null || !await CanSeeAsync(userId, offering.TerritoryId, offering.ProviderUserId, offering.Status, ct))
            return CommunityResult<WellnessOfferingView>.Fail(CommunityError.NotFound, "Service not found.");
        if (offering.ProviderUserId != userId)
            return CommunityResult<WellnessOfferingView>.Fail(CommunityError.Forbidden, "Only the provider can edit.");

        var problem = await CheckOfferingAsync(userId, offering.TerritoryId, input, ct, offering.SpaceId);
        if (problem is not null) return CommunityResult<WellnessOfferingView>.Fail(problem.Value.Error, problem.Value.Message);
        try
        {
            offering.Update(input.SpaceId, input.Title, input.Category, input.Description ?? string.Empty, input.Format,
                input.DurationMinutes, input.Capacity, input.PriceCents, input.PaymentMode, input.Audience,
                input.CancellationHours ?? offering.CancellationHours, input.Status, DateTime.UtcNow);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<WellnessOfferingView>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _repo.UpdateOfferingAsync(offering, ct);
        await _unitOfWork.CommitAsync(ct);
        return CommunityResult<WellnessOfferingView>.Ok(await OfferingViewAsync(userId, offering, ct));
    }

    /// <summary>Serviços ativos do território (membros), de um espaço, de uma categoria, ou os meus.</summary>
    public async Task<WellnessPage<WellnessOfferingView>> ListOfferingsAsync(
        Guid userId, Guid territoryId, bool mineOnly, Guid? spaceId, string? category, int pageNumber, int pageSize, CancellationToken ct)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        if (skip is null || (!mineOnly && !await IsMemberAsync(userId, territoryId, ct)))
            return new WellnessPage<WellnessOfferingView>(Array.Empty<WellnessOfferingView>(), false);

        var blocked = mineOnly ? (IReadOnlyCollection<Guid>)Array.Empty<Guid>() : (await _blocks.GetBlockedUserIdsAsync(userId, ct)).ToList();
        var rows = await _repo.ListOfferingsAsync(territoryId, mineOnly ? userId : null, spaceId, NullIfBlank(category), blocked, skip.Value, size + 1, ct);
        var page = rows.Take(size).ToList();
        var names = await NamesAsync(page.Select(o => o.ProviderUserId), ct);
        var spaces = await SpaceNamesAsync(page.Select(o => o.SpaceId), ct);
        var views = page.Select(o => new WellnessOfferingView(o, names.GetValueOrDefault(o.ProviderUserId) ?? string.Empty,
            o.SpaceId is { } s ? spaces.GetValueOrDefault(s) : null, o.ProviderUserId == userId, Array.Empty<WellnessSessionView>())).ToList();
        return new WellnessPage<WellnessOfferingView>(views, rows.Count > size);
    }

    /// <summary>Detalhe com os próximos horários e as vagas de cada um.</summary>
    public async Task<CommunityResult<WellnessOfferingView>> GetOfferingAsync(Guid userId, Guid offeringId, CancellationToken ct)
    {
        var offering = await _repo.GetOfferingAsync(offeringId, ct);
        if (offering is null || !await CanSeeAsync(userId, offering.TerritoryId, offering.ProviderUserId, offering.Status, ct))
            return CommunityResult<WellnessOfferingView>.Fail(CommunityError.NotFound, "Service not found.");
        return CommunityResult<WellnessOfferingView>.Ok(await OfferingViewAsync(userId, offering, ct));
    }

    // ---------- Horários ----------

    /// <summary>O profissional abre um horário: no futuro, até <see cref="WellnessOptions.MaxDaysAhead"/>, sem cruzar com outro seu.</summary>
    public async Task<CommunityResult<WellnessSessionView>> AddSessionAsync(Guid userId, Guid offeringId, DateTime startsAtUtc, CancellationToken ct)
    {
        var offering = await _repo.GetOfferingAsync(offeringId, ct);
        if (offering is null || !await CanSeeAsync(userId, offering.TerritoryId, offering.ProviderUserId, offering.Status, ct))
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.NotFound, "Service not found.");
        if (offering.ProviderUserId != userId)
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.Forbidden, "Only the provider opens times.");
        if (offering.Status != WellnessListingStatus.Active)
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.Conflict, "Reactivate the service to open times.");

        var now = DateTime.UtcNow;
        startsAtUtc = DateTime.SpecifyKind(startsAtUtc, DateTimeKind.Utc);
        if (startsAtUtc <= now.AddMinutes(_options.MinLeadMinutes) || startsAtUtc > now.AddDays(_options.MaxDaysAhead))
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.Invalid,
                $"The time must be between {_options.MinLeadMinutes} minutes and {_options.MaxDaysAhead} days from now.");

        // O espaço pode ter fechado para outros profissionais (ou pausado) depois que o serviço foi marcado ali.
        if (offering.SpaceId is { } spaceId)
        {
            var space = await _repo.GetSpaceAsync(spaceId, ct);
            if (space is null || space.Status != WellnessListingStatus.Active || (space.OwnerUserId != userId && !space.OpenToProviders))
                return CommunityResult<WellnessSessionView>.Fail(CommunityError.Conflict, "This space no longer takes your times; choose another place for the service.");
        }

        var session = new WellnessSession(Guid.NewGuid(), offering.Id, offering.TerritoryId, userId, offering.SpaceId,
            startsAtUtc, offering.DurationMinutes, offering.Capacity, WellnessSessionStatus.Scheduled, now);
        if (!await _repo.TryAddSessionAsync(session, ct))
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.Conflict, "You already have a time that overlaps.");
        return CommunityResult<WellnessSessionView>.Ok((await SessionViewsAsync(userId, new[] { session }, ct))[0]);
    }

    /// <summary>
    /// O profissional cancela um horário que ainda não começou: todas as vagas são canceladas, quem pagou
    /// recebe o valor de volta e todos são avisados.
    /// </summary>
    public async Task<CommunityResult<WellnessSessionView>> CancelSessionAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var session = await _repo.GetSessionAsync(sessionId, ct);
        if (session is null || (session.ProviderUserId != userId && !await IsMemberAsync(userId, session.TerritoryId, ct)))
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.NotFound, "Time not found.");
        if (session.ProviderUserId != userId)
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.Forbidden, "Only the provider cancels a time.");
        if (session.Status != WellnessSessionStatus.Scheduled || session.StartsAtUtc <= DateTime.UtcNow)
            return CommunityResult<WellnessSessionView>.Fail(CommunityError.Conflict, "This time can no longer be cancelled.");

        var offering = await _repo.GetOfferingAsync(session.OfferingId, ct);
        // Lê as vagas e cancela com o horário travado; se alguma mudou no meio (um Pix confirmou, alguém
        // agendou), lê de novo para calcular o reembolso com o estado certo.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var now = DateTime.UtcNow;
            var cancellations = new List<WellnessCancellation>();
            var messages = new List<OutboxMessage>();
            foreach (var booking in await _repo.ListBookingsBySessionAsync(sessionId, ct))
            {
                if (booking.Status is not (WellnessBookingStatus.Confirmed or WellnessBookingStatus.AwaitingPayment)) continue;
                var expected = booking.Status;
                booking.Cancel(userId, PaidAmount(booking), now);
                cancellations.Add(new WellnessCancellation(booking, expected));
                if (expected == WellnessBookingStatus.Confirmed)
                    messages.Add(WellnessNotifications.Build(WellnessNotificationKind.CancelledByProvider, booking.UserId, booking,
                        offering?.Title ?? string.Empty, session.StartsAtUtc, now, _timeZone));
            }

            var cancelledSession = new WellnessSession(session.Id, session.OfferingId, session.TerritoryId, session.ProviderUserId,
                session.SpaceId, session.StartsAtUtc, session.DurationMinutes, session.Capacity, WellnessSessionStatus.Scheduled, session.CreatedAtUtc);
            cancelledSession.Cancel(now);
            if (!await _repo.TryCancelSessionAsync(cancelledSession, cancellations, messages, ct))
            {
                var fresh = await _repo.GetSessionAsync(sessionId, ct);
                if (fresh is null || fresh.Status != WellnessSessionStatus.Scheduled)
                    return CommunityResult<WellnessSessionView>.Fail(CommunityError.Conflict, "This time can no longer be cancelled.");
                continue;
            }

            foreach (var c in cancellations) await RefundAsync(c.Cancelled, ct);
            return CommunityResult<WellnessSessionView>.Ok((await SessionViewsAsync(userId, new[] { cancelledSession }, ct))[0]);
        }

        return CommunityResult<WellnessSessionView>.Fail(CommunityError.Conflict, "This time changed; reload and try again.");
    }

    /// <summary>Quem agendou um horário (só o profissional vê).</summary>
    public async Task<CommunityResult<IReadOnlyList<WellnessBookingView>>> ListSessionBookingsAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var session = await _repo.GetSessionAsync(sessionId, ct);
        if (session is null || session.ProviderUserId != userId)
            return CommunityResult<IReadOnlyList<WellnessBookingView>>.Fail(CommunityError.NotFound, "Time not found.");
        var now = DateTime.UtcNow;
        var rows = (await _repo.ListBookingsBySessionAsync(sessionId, ct)).Where(b => b.HoldsSpot(now) || b.Status == WellnessBookingStatus.Cancelled).ToList();
        return CommunityResult<IReadOnlyList<WellnessBookingView>>.Ok(await BookingViewsAsync(userId, rows, ct));
    }

    // ---------- Agendamentos ----------

    /// <summary>
    /// Agenda uma vaga. Precisa ser do público do serviço (moradores, ou também visitantes), não ser o
    /// profissional nem bloqueado por ele, e respeitar a antecedência mínima. Gratuito ou pago no local:
    /// a vaga já fica confirmada. Pago pelo app: a vaga fica guardada e volta o Pix para pagar.
    /// </summary>
    public async Task<CommunityResult<WellnessBookingView>> BookAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var session = await _repo.GetSessionAsync(sessionId, ct);
        if (session is null || !await IsMemberAsync(userId, session.TerritoryId, ct))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.NotFound, "Time not found.");
        var offering = await _repo.GetOfferingAsync(session.OfferingId, ct);
        if (offering is null || offering.Status != WellnessListingStatus.Active || session.Status != WellnessSessionStatus.Scheduled)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "This time is not open for booking.");
        if (offering.ProviderUserId == userId)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Invalid, "You cannot book your own service.");
        if (await _blocks.ExistsAsync(offering.ProviderUserId, userId, ct) || await _blocks.ExistsAsync(userId, offering.ProviderUserId, ct))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Forbidden, "You cannot book this service.");
        if (!await InAudienceAsync(userId, offering, ct))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Forbidden, "This service is for residents only.");

        var now = DateTime.UtcNow;
        if (session.StartsAtUtc <= now.AddMinutes(_options.MinLeadMinutes))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "It is too late to book this time.");

        var inApp = offering.PaymentMode == WellnessPaymentMode.InApp;
        var payoutAccount = inApp ? await PayoutAccountAsync(offering.ProviderUserId, ct) : null;
        // Com um provedor de pagamento de verdade, a parte do profissional vai direto para a conta dele
        // (divisão da cobrança). Sem conta ligada ao provedor, não cobra: o dinheiro não teria para onde ir.
        if (inApp && _paymentProvider is not null && payoutAccount is null)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "This professional cannot receive payments right now.");

        var booking = new WellnessBooking(
            Guid.NewGuid(), session.Id, offering.Id, session.TerritoryId, offering.ProviderUserId, userId,
            offering.PriceCents, inApp ? _options.FeeFor(offering.PriceCents) : 0, offering.PaymentMode,
            inApp ? WellnessBookingStatus.AwaitingPayment : WellnessBookingStatus.Confirmed,
            session.StartsAtUtc.AddHours(-offering.CancellationHours),
            inApp ? now.AddMinutes(_options.PaymentHoldMinutes) : null,
            now, now);

        var notification = inApp
            ? null
            : WellnessNotifications.Build(WellnessNotificationKind.Booked, offering.ProviderUserId, booking, offering.Title, session.StartsAtUtc, now, _timeZone);
        var outcome = await _repo.TryReserveAsync(booking, session.Capacity, now, notification, ct);
        if (outcome != WellnessSpotOutcome.Done) return SpotFailure<WellnessBookingView>(outcome);

        if (!inApp)
            return CommunityResult<WellnessBookingView>.Ok((await BookingViewsAsync(userId, new[] { booking }, ct))[0]);

        return await ChargeAsync(userId, booking, offering, payoutAccount, ct);
    }

    /// <summary>Gera de novo o Pix de uma vaga guardada (dentro do prazo da reserva).</summary>
    public async Task<CommunityResult<WellnessBookingView>> PayAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await _repo.GetBookingAsync(bookingId, ct);
        if (booking is null || booking.UserId != userId)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.NotFound, "Booking not found.");
        if (booking.Status != WellnessBookingStatus.AwaitingPayment || !booking.HoldsSpot(DateTime.UtcNow))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "This booking is no longer waiting for payment; book again.");
        var offering = await _repo.GetOfferingAsync(booking.OfferingId, ct);
        var payoutAccount = await PayoutAccountAsync(booking.ProviderUserId, ct);
        if (_paymentProvider is not null && payoutAccount is null)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "This professional cannot receive payments right now.");
        return await ChargeAsync(userId, booking, offering, payoutAccount, ct);
    }

    /// <summary>
    /// "Já paguei": confere a cobrança no provedor e confirma a vaga. Idempotente. Se as vagas acabaram
    /// enquanto o Pix não caía, a vaga é cancelada e o valor estornado.
    /// </summary>
    public async Task<CommunityResult<WellnessBookingView>> ConfirmPaymentAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await _repo.GetBookingAsync(bookingId, ct);
        if (booking is null || booking.UserId != userId)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.NotFound, "Booking not found.");
        var result = await ApplyPaymentAsync(booking, booking.GatewayPaymentId, ct);
        if (result is { } failure) return CommunityResult<WellnessBookingView>.Fail(failure.Error, failure.Message);
        var fresh = await _repo.GetBookingAsync(bookingId, ct);
        return CommunityResult<WellnessBookingView>.Ok((await BookingViewsAsync(userId, new[] { fresh! }, ct))[0]);
    }

    /// <summary>
    /// Aviso do provedor de pagamento: <paramref name="reference"/> é o id do agendamento. Devolve false
    /// quando a referência não é de um agendamento do bem-estar.
    /// </summary>
    public async Task<(bool Found, string? Error)> ConfirmFromProviderAsync(Guid reference, string providerChargeId, CancellationToken ct)
    {
        var booking = await _repo.GetBookingAsync(reference, ct);
        if (booking is null) return (false, null);
        var result = await ApplyPaymentAsync(booking, providerChargeId, ct);
        return (true, result?.Message);
    }

    /// <summary>
    /// Cancela uma vaga. Quem agendou: até o prazo do serviço recebe o valor de volta; depois do prazo
    /// cancela sem reembolso. O profissional cancelando uma vaga sempre devolve. Depois do início, não dá.
    /// </summary>
    public async Task<CommunityResult<WellnessBookingView>> CancelBookingAsync(Guid userId, Guid bookingId, CancellationToken ct, bool requireRefund = false)
    {
        var booking = await _repo.GetBookingAsync(bookingId, ct);
        if (booking is null || (booking.UserId != userId && booking.ProviderUserId != userId))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.NotFound, "Booking not found.");
        var session = await _repo.GetSessionAsync(booking.SessionId, ct);
        var now = DateTime.UtcNow;
        var expected = booking.Status;
        if (expected is not (WellnessBookingStatus.Confirmed or WellnessBookingStatus.AwaitingPayment) || session is null || session.StartsAtUtc <= now)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "This booking can no longer be cancelled.");

        var byProvider = booking.ProviderUserId == userId;
        var refund = byProvider || now <= booking.CancellationDeadlineUtc ? PaidAmount(booking) : 0;
        // O app mostrou que o valor voltaria; se o prazo passou enquanto a pessoa decidia, não cancela calado.
        if (requireRefund && refund == 0 && PaidAmount(booking) > 0)
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "The refund window has passed.");
        var offering = await _repo.GetOfferingAsync(booking.OfferingId, ct);
        var wasConfirmed = expected == WellnessBookingStatus.Confirmed;
        booking.Cancel(userId, refund, now);
        var messages = new List<OutboxMessage>();
        if (wasConfirmed)
        {
            messages.Add(byProvider
                ? WellnessNotifications.Build(WellnessNotificationKind.CancelledByProvider, booking.UserId, booking, offering?.Title ?? string.Empty, session.StartsAtUtc, now, _timeZone)
                : WellnessNotifications.Build(WellnessNotificationKind.CancelledByParticipant, booking.ProviderUserId, booking, offering?.Title ?? string.Empty, session.StartsAtUtc, now, _timeZone));
        }

        if (!await _repo.TryCancelBookingAsync(booking, expected, messages, ct))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, "This booking changed; reload and try again.");

        await RefundAsync(booking, ct);
        var fresh = await _repo.GetBookingAsync(bookingId, ct);
        return CommunityResult<WellnessBookingView>.Ok((await BookingViewsAsync(userId, new[] { fresh! }, ct))[0]);
    }

    public async Task<CommunityResult<WellnessBookingView>> GetBookingAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await _repo.GetBookingAsync(bookingId, ct);
        if (booking is null || (booking.UserId != userId && booking.ProviderUserId != userId))
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.NotFound, "Booking not found.");
        return CommunityResult<WellnessBookingView>.Ok((await BookingViewsAsync(userId, new[] { booking }, ct))[0]);
    }

    /// <summary>Meus agendamentos (próximos ou passados).</summary>
    public async Task<WellnessPage<WellnessBookingView>> ListMyBookingsAsync(Guid userId, Guid territoryId, bool past, int pageNumber, int pageSize, CancellationToken ct)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        if (skip is null) return new WellnessPage<WellnessBookingView>(Array.Empty<WellnessBookingView>(), false);
        var now = DateTime.UtcNow;
        var rows = await _repo.ListBookingsByUserAsync(territoryId, userId, past, now, skip.Value, size + 1, ct);
        // Pix vencido sem pagamento não é um agendamento: some da lista.
        var page = rows.Take(size)
            .Where(b => b.Status != WellnessBookingStatus.AwaitingPayment || b.HoldsSpot(now))
            .ToList();
        return new WellnessPage<WellnessBookingView>(await BookingViewsAsync(userId, page, ct), rows.Count > size);
    }

    /// <summary>
    /// Recebimentos do profissional: o que entrou pelo app (valor menos a taxa), o que já está liberado
    /// (passadas <see cref="WellnessOptions.PayoutReleaseHours"/> do fim do atendimento) e o que está agendado.
    /// Cancelamento com reembolso não entra; cancelamento fora do prazo (sem reembolso) entra.
    /// </summary>
    public async Task<WellnessReceivables> GetReceivablesAsync(Guid userId, Guid territoryId, int pageNumber, int pageSize, CancellationToken ct)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        var hasAccount = _receivingAccounts is not null && await _receivingAccounts.GetByUserAsync(userId, ct) is { Status: not ReceivingAccountStatus.Rejected };
        if (skip is null) return new WellnessReceivables(0, 0, 0, hasAccount, Array.Empty<WellnessReceivable>(), false);

        // Totais agregados sobre tudo no repositório; só a lista é paginada.
        var now = DateTime.UtcNow;
        var (available, scheduled, fees) = await _repo.SumEarningsAsync(territoryId, userId, now.AddHours(-_options.PayoutReleaseHours), ct);
        var pageRows = await _repo.ListEarningsAsync(territoryId, userId, skip.Value, size + 1, ct);
        var page = pageRows.Take(size).ToList();
        var sessions = (await _repo.ListSessionsByIdsAsync(page.Select(b => b.SessionId).Distinct().ToList(), ct)).ToDictionary(s => s.Id);
        DateTime ReleaseAt(WellnessBooking b) =>
            (sessions.TryGetValue(b.SessionId, out var s) ? s.EndsAtUtc : b.CreatedAtUtc).AddHours(_options.PayoutReleaseHours);

        var titles = (await _repo.ListOfferingsByIdsAsync(page.Select(b => b.OfferingId).Distinct().ToList(), ct)).ToDictionary(o => o.Id, o => o.Title);
        var names = await NamesAsync(page.Select(b => b.UserId), ct);
        var items = page.Select(b => new WellnessReceivable(
            b,
            titles.GetValueOrDefault(b.OfferingId) ?? string.Empty,
            names.GetValueOrDefault(b.UserId) ?? string.Empty,
            sessions.TryGetValue(b.SessionId, out var s) ? s.StartsAtUtc : b.CreatedAtUtc,
            ReleaseAt(b),
            ReleaseAt(b) <= now)).ToList();
        return new WellnessReceivables(scheduled, available, fees, hasAccount, items, pageRows.Count > size);
    }

    /// <summary>Minha agenda como profissional: os horários que abri, a partir de hoje.</summary>
    public async Task<IReadOnlyList<WellnessSessionView>> ListProviderAgendaAsync(Guid userId, Guid territoryId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var sessions = await _repo.ListSessionsAsync(new WellnessSessionQuery(territoryId, null, null, userId, now.AddHours(-12),
            now.AddDays(_options.MaxDaysAhead), false, AgendaTake), ct);
        return await SessionViewsAsync(userId, sessions, ct);
    }

    // ---------- Internos ----------

    private async Task<CommunityResult<WellnessBookingView>> ChargeAsync(
        Guid userId, WellnessBooking booking, WellnessOffering? offering, string? payoutAccountId, CancellationToken ct)
    {
        var metadata = new Dictionary<string, string>
        {
            ["wellnessBookingId"] = booking.Id.ToString(),
            [PaymentMetadata.PayerUserId] = userId.ToString(),
            [PaymentMetadata.Description] = $"{offering?.Title ?? "Bem-estar"} no Arah"
        };
        // Repasse: o valor menos a taxa vai direto para a conta do profissional no provedor; a taxa fica com a plataforma.
        if (payoutAccountId is not null && booking.NetToProviderCents > 0)
        {
            metadata[PaymentMetadata.SplitRecipientAccountId] = payoutAccountId;
            metadata[PaymentMetadata.SplitFixedCents] = booking.NetToProviderCents.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var intent = await _gateway.CreatePaymentIntentAsync(booking.Id, booking.PriceCents, "BRL", PaymentMethod.Pix, metadata, ct);

        if (intent.IsFailure)
        {
            // Sem cobrança, a vaga não fica presa: libera para outra pessoa.
            var now = DateTime.UtcNow;
            booking.Cancel(userId, 0, now);
            await _repo.TryCancelBookingAsync(booking, WellnessBookingStatus.AwaitingPayment, Array.Empty<OutboxMessage>(), ct);
            return CommunityResult<WellnessBookingView>.Fail(CommunityError.Conflict, intent.Error ?? "Payment is unavailable right now. Try again.");
        }

        var payment = intent.Value!;
        await _repo.AttachPaymentAsync(booking.Id, payment.GatewayPaymentId, DateTime.UtcNow, ct);
        booking.AttachPayment(payment.GatewayPaymentId, DateTime.UtcNow);
        var view = (await BookingViewsAsync(userId, new[] { booking }, ct))[0];
        return CommunityResult<WellnessBookingView>.Ok(view with
        {
            PixCopyPasteCode = payment.PixCopyPasteCode,
            PixQrCodePngBase64 = payment.PixQrCodePngBase64
        });
    }

    private async Task<(CommunityError Error, string Message)?> ApplyPaymentAsync(WellnessBooking booking, string? gatewayPaymentId, CancellationToken ct)
    {
        if (booking.Status == WellnessBookingStatus.Confirmed)
        {
            // Outra cobrança da mesma vaga (Pix gerado de novo) também paga: devolve a que sobrou.
            if (!string.IsNullOrWhiteSpace(gatewayPaymentId) && booking.GatewayPaymentId is { } kept && kept != gatewayPaymentId)
                await RefundDuplicateAsync(booking, gatewayPaymentId, ct);
            return null;
        }

        if (string.IsNullOrWhiteSpace(gatewayPaymentId) ||
            (booking.Status != WellnessBookingStatus.AwaitingPayment &&
             !(booking.Status == WellnessBookingStatus.Cancelled && booking.PaymentMode == WellnessPaymentMode.InApp && booking.PaidAtUtc is null)))
            return (CommunityError.Conflict, "This booking is not waiting for payment.");

        var status = await _gateway.GetPaymentStatusAsync(gatewayPaymentId, ct);
        if (status.IsFailure) return (CommunityError.Conflict, status.Error ?? "Payment status unavailable.");
        // Uma cobrança de outra coisa não confirma esta vaga.
        if (status.Value!.CheckoutId is { } reference && reference != booking.Id)
            return (CommunityError.Conflict, "Payment does not belong to this booking.");
        if (status.Value.Status != PaymentIntentStatus.Approved)
            return (CommunityError.Conflict, "Payment not approved yet.");

        if (booking.Status == WellnessBookingStatus.Cancelled)
        {
            // Pix que caiu depois do cancelamento (desistência, Pix vencido, horário cancelado): devolve tudo.
            if (await _repo.TryRecordLatePaymentAsync(booking.Id, gatewayPaymentId, status.Value.ApprovedAtUtc ?? DateTime.UtcNow, DateTime.UtcNow, ct) &&
                await _repo.GetBookingAsync(booking.Id, ct) is { } late)
                await RefundAsync(late, ct);
            return (CommunityError.Conflict, "This booking was cancelled; the payment will be refunded.");
        }

        var session = await _repo.GetSessionAsync(booking.SessionId, ct);
        var offering = await _repo.GetOfferingAsync(booking.OfferingId, ct);
        var now = DateTime.UtcNow;
        var paidAt = status.Value.ApprovedAtUtc ?? now;
        var title = offering?.Title ?? string.Empty;
        var startsAt = session?.StartsAtUtc ?? now;

        if (booking.GatewayPaymentId is null)
            await _repo.AttachPaymentAsync(booking.Id, gatewayPaymentId, now, ct);
        var outcome = session is null || session.Status != WellnessSessionStatus.Scheduled
            ? WellnessSpotOutcome.Full
            : await _repo.TryConfirmAsync(booking.Id, session.Capacity, paidAt, now,
                WellnessNotifications.Build(WellnessNotificationKind.Booked, booking.ProviderUserId, booking, title, startsAt, now, _timeZone), ct);

        if (outcome == WellnessSpotOutcome.Done) return null;
        if (outcome != WellnessSpotOutcome.Full)
        {
            // Mudou no meio (outro aviso já confirmou, ou foi cancelado): confere de novo.
            var fresh = await _repo.GetBookingAsync(booking.Id, ct);
            return fresh?.Status == WellnessBookingStatus.Confirmed ? null : (CommunityError.Conflict, "This booking changed; reload and try again.");
        }

        // Pagou, mas as vagas acabaram (ou o horário foi cancelado): cancela e devolve o valor.
        var paid = await _repo.GetBookingAsync(booking.Id, ct) ?? booking;
        paid.Confirm(paidAt, now);
        paid.Cancel(null, paid.PriceCents, now);
        var notice = WellnessNotifications.Build(WellnessNotificationKind.PaidButFull, paid.UserId, paid, title, startsAt, now, _timeZone);
        if (await _repo.TryCancelBookingAsync(paid, WellnessBookingStatus.AwaitingPayment, new[] { notice }, ct))
            await RefundAsync(paid, ct);
        return (CommunityError.Conflict, "The spots ran out before the payment arrived; the amount will be refunded.");
    }

    /// <summary>Quanto foi pago pelo app (o que dá para estornar).</summary>
    private static long PaidAmount(WellnessBooking booking) =>
        booking.PaymentMode == WellnessPaymentMode.InApp && booking.PaidAtUtc is not null ? booking.PriceCents : 0;

    /// <summary>
    /// Pede o estorno ao provedor. Sem provedor configurado (pagamento simulado), marca como feito. Se o
    /// provedor falhar, fica pendente e <see cref="RetryPendingRefundsAsync"/> tenta de novo depois.
    /// </summary>
    private async Task RefundAsync(WellnessBooking booking, CancellationToken ct)
    {
        if (booking.RefundStatus != WellnessRefundStatus.Pending) return;
        if (_paymentProvider is not null && booking.GatewayPaymentId is { } chargeId)
        {
            // Já estornado no provedor (tentativa anterior que caiu antes de anotar): só anota.
            var charge = await _paymentProvider.GetChargeAsync(chargeId, ct);
            if (charge.IsFailure) return;
            if (charge.Value!.Status != ChargeStatus.Refunded)
            {
                var refund = await _paymentProvider.RefundAsync(chargeId, booking.RefundCents, "Cancelamento de agendamento (bem-estar)", ct);
                if (refund.IsFailure) return;
            }
        }

        await _repo.MarkRefundedAsync(booking.Id, DateTime.UtcNow, ct);
    }

    /// <summary>
    /// Estorna inteira uma segunda cobrança paga da mesma vaga. O provedor costuma devolver a mesma cobrança
    /// em aberto para a mesma referência (então isso é raro); com o pagamento simulado não há o que estornar.
    /// </summary>
    private async Task RefundDuplicateAsync(WellnessBooking booking, string duplicateChargeId, CancellationToken ct)
    {
        if (_paymentProvider is null) return;
        var charge = await _paymentProvider.GetChargeAsync(duplicateChargeId, ct);
        if (charge.IsFailure || charge.Value!.Reference != booking.Id || charge.Value.Status != ChargeStatus.Paid) return;
        await _paymentProvider.RefundAsync(duplicateChargeId, null, "Cobrança repetida (bem-estar)", ct);
    }

    /// <summary>
    /// Tenta de novo os estornos pendentes há mais de <see cref="WellnessOptions.RefundRetryMinutes"/>
    /// (chamado pelo worker). Devolve quantos foram concluídos.
    /// </summary>
    public async Task<int> RetryPendingRefundsAsync(int take, CancellationToken ct, DateTime? asOfUtc = null)
    {
        var done = 0;
        var pending = await _repo.ListPendingRefundsAsync((asOfUtc ?? DateTime.UtcNow).AddMinutes(-_options.RefundRetryMinutes), take, ct);
        foreach (var booking in pending)
        {
            await RefundAsync(booking, ct);
            if ((await _repo.GetBookingAsync(booking.Id, ct))?.RefundStatus == WellnessRefundStatus.Refunded) done++;
        }

        return done;
    }

    /// <summary>Id da conta do profissional no provedor (para a divisão da cobrança), se estiver pronta.</summary>
    private async Task<string?> PayoutAccountAsync(Guid providerUserId, CancellationToken ct) =>
        _receivingAccounts is not null && await _receivingAccounts.GetByUserAsync(providerUserId, ct) is
            { Status: ReceivingAccountStatus.Active, ProviderAccountId: { Length: > 0 } accountId }
            ? accountId
            : null;

    private async Task<(CommunityError Error, string Message)?> CheckOfferingAsync(
        Guid userId, Guid territoryId, WellnessOfferingInput input, CancellationToken ct, Guid? currentSpaceId = null)
    {
        if (input.Capacity > _options.MaxCapacity)
            return (CommunityError.Invalid, $"At most {_options.MaxCapacity} spots per time.");
        if (input.DurationMinutes < _options.MinDurationMinutes || input.DurationMinutes > _options.MaxDurationMinutes)
            return (CommunityError.Invalid, $"Duration must be between {_options.MinDurationMinutes} and {_options.MaxDurationMinutes} minutes.");
        if (input.PriceCents > _options.MaxPriceCents)
            return (CommunityError.Invalid, "Price is above the allowed limit.");
        if (input.CancellationHours is { } hours && (hours < 0 || hours > _options.MaxCancellationHours))
            return (CommunityError.Invalid, $"Cancellation window must be between 0 and {_options.MaxCancellationHours} hours.");
        if (input.Audience == WellnessAudience.ResidentsAndVisitors && !_options.AllowVisitorAudience)
            return (CommunityError.Invalid, "Services open to visitors are not enabled here.");

        if (input.PaymentMode == WellnessPaymentMode.InApp && _options.RequireReceivingAccountForInApp &&
            (_receivingAccounts is null || await _receivingAccounts.GetByUserAsync(userId, ct) is not { Status: not ReceivingAccountStatus.Rejected }))
            return (CommunityError.Conflict, "Register where to receive (receiving account) to charge through the app.");

        if (input.SpaceId is { } spaceId && spaceId != currentSpaceId)
        {
            var space = await _repo.GetSpaceAsync(spaceId, ct);
            if (space is null || space.TerritoryId != territoryId || space.Status != WellnessListingStatus.Active)
                return (CommunityError.Invalid, "Space not found.");
            if (space.OwnerUserId != userId && !space.OpenToProviders)
                return (CommunityError.Forbidden, "This space does not take other providers.");
        }

        return null;
    }

    private async Task<bool> InAudienceAsync(Guid userId, WellnessOffering offering, CancellationToken ct) =>
        offering.Audience == WellnessAudience.ResidentsAndVisitors
            ? await IsMemberAsync(userId, offering.TerritoryId, ct)
            : await _access.IsResidentAsync(userId, offering.TerritoryId, ct);

    private async Task<WellnessSpaceView> SpaceViewAsync(Guid userId, WellnessSpace space, CancellationToken ct, bool withAgenda = false)
    {
        var owner = await _users.GetByIdAsync(space.OwnerUserId, ct);
        IReadOnlyList<WellnessSessionView> agenda = Array.Empty<WellnessSessionView>();
        var offeringCount = 0;
        if (withAgenda)
        {
            var now = DateTime.UtcNow;
            var sessions = await _repo.ListSessionsAsync(new WellnessSessionQuery(space.TerritoryId, null, space.Id, null, now,
                now.AddDays(AgendaDays), false, AgendaTake), ct);
            // Mesmas regras da lista de serviços: quem a pessoa bloqueou some, e serviço pausado só o profissional vê.
            var blocked = (await _blocks.GetBlockedUserIdsAsync(userId, ct)).ToHashSet();
            var offerings = (await _repo.ListOfferingsByIdsAsync(sessions.Select(x => x.OfferingId).Distinct().ToList(), ct)).ToDictionary(o => o.Id);
            var visible = sessions.Where(x =>
                x.ProviderUserId == userId ||
                (!blocked.Contains(x.ProviderUserId) && offerings.TryGetValue(x.OfferingId, out var o) && o.Status == WellnessListingStatus.Active)).ToList();
            agenda = await SessionViewsAsync(userId, visible, ct);
            offeringCount = (await _repo.ListOfferingsAsync(space.TerritoryId, null, space.Id, null, blocked, 0, MaxPageSize, ct)).Count;
        }

        return new WellnessSpaceView(space, owner?.DisplayName ?? string.Empty, space.OwnerUserId == userId, offeringCount, agenda);
    }

    private async Task<WellnessOfferingView> OfferingViewAsync(Guid userId, WellnessOffering offering, CancellationToken ct)
    {
        var provider = await _users.GetByIdAsync(offering.ProviderUserId, ct);
        var spaceName = offering.SpaceId is { } spaceId ? (await _repo.GetSpaceAsync(spaceId, ct))?.Name : null;
        var now = DateTime.UtcNow;
        var sessions = await _repo.ListSessionsAsync(new WellnessSessionQuery(offering.TerritoryId, offering.Id, null, null, now,
            now.AddDays(_options.MaxDaysAhead), offering.ProviderUserId == userId, AgendaTake), ct);
        return new WellnessOfferingView(offering, provider?.DisplayName ?? string.Empty, spaceName, offering.ProviderUserId == userId,
            await SessionViewsAsync(userId, sessions, ct));
    }

    /// <summary>Monta horários com uma consulta de serviços, de espaços, de pessoas, de vagas e dos meus agendamentos.</summary>
    private async Task<IReadOnlyList<WellnessSessionView>> SessionViewsAsync(Guid userId, IReadOnlyList<WellnessSession> sessions, CancellationToken ct)
    {
        if (sessions.Count == 0) return Array.Empty<WellnessSessionView>();
        var now = DateTime.UtcNow;
        var offerings = (await _repo.ListOfferingsByIdsAsync(sessions.Select(s => s.OfferingId).Distinct().ToList(), ct)).ToDictionary(o => o.Id);
        var spaces = await SpaceNamesAsync(sessions.Select(s => s.SpaceId), ct);
        var names = await NamesAsync(sessions.Select(s => s.ProviderUserId), ct);
        var taken = await _repo.CountTakenAsync(sessions.Select(s => s.Id).ToList(), now, ct);
        var mine = (await _repo.ListBookingsByUserAsync(sessions[0].TerritoryId, userId, false, now.AddDays(-1), 0, MaxOffset, ct))
            .Where(b => b.HoldsSpot(now))
            .GroupBy(b => b.SessionId)
            .ToDictionary(g => g.Key, g => g.First().Status);
        var isResident = await _access.IsResidentAsync(userId, sessions[0].TerritoryId, ct);

        return sessions.Select(s =>
        {
            var offering = offerings.GetValueOrDefault(s.OfferingId);
            var left = Math.Max(0, s.Capacity - taken.GetValueOrDefault(s.Id));
            var audienceOk = offering?.Audience == WellnessAudience.ResidentsAndVisitors || isResident;
            var canBook = offering is { Status: WellnessListingStatus.Active } && s.Status == WellnessSessionStatus.Scheduled &&
                          s.ProviderUserId != userId && left > 0 && audienceOk && !mine.ContainsKey(s.Id) &&
                          s.StartsAtUtc > now.AddMinutes(_options.MinLeadMinutes);
            return new WellnessSessionView(
                s,
                offering?.Title ?? string.Empty,
                offering?.Category ?? string.Empty,
                names.GetValueOrDefault(s.ProviderUserId) ?? string.Empty,
                s.SpaceId is { } sp ? spaces.GetValueOrDefault(sp) : null,
                offering?.PriceCents ?? 0,
                offering?.PaymentMode ?? WellnessPaymentMode.Free,
                offering?.Audience ?? WellnessAudience.ResidentsOnly,
                left,
                s.ProviderUserId == userId,
                canBook,
                mine.TryGetValue(s.Id, out var status) ? status.ToString() : null);
        }).ToList();
    }

    private async Task<IReadOnlyList<WellnessBookingView>> BookingViewsAsync(Guid userId, IReadOnlyList<WellnessBooking> bookings, CancellationToken ct)
    {
        if (bookings.Count == 0) return Array.Empty<WellnessBookingView>();
        var now = DateTime.UtcNow;
        var sessions = (await _repo.ListSessionsByIdsAsync(bookings.Select(b => b.SessionId).Distinct().ToList(), ct)).ToDictionary(s => s.Id);
        var offerings = (await _repo.ListOfferingsByIdsAsync(bookings.Select(b => b.OfferingId).Distinct().ToList(), ct)).ToDictionary(o => o.Id);
        var spaces = await SpaceNamesAsync(sessions.Values.Select(s => s.SpaceId), ct);
        var names = await NamesAsync(bookings.SelectMany(b => new[] { b.UserId, b.ProviderUserId }), ct);
        return bookings.Select(b =>
        {
            var session = sessions.GetValueOrDefault(b.SessionId);
            var startsAt = session?.StartsAtUtc ?? b.CreatedAtUtc;
            var open = b.Status is WellnessBookingStatus.Confirmed or WellnessBookingStatus.AwaitingPayment && startsAt > now;
            return new WellnessBookingView(
                b,
                offerings.GetValueOrDefault(b.OfferingId)?.Title ?? string.Empty,
                names.GetValueOrDefault(b.ProviderUserId) ?? string.Empty,
                names.GetValueOrDefault(b.UserId) ?? string.Empty,
                session?.SpaceId is { } sp ? spaces.GetValueOrDefault(sp) : null,
                startsAt,
                session?.DurationMinutes ?? 0,
                b.ProviderUserId == userId,
                open,
                open && PaidAmount(b) > 0 && (b.ProviderUserId == userId || now <= b.CancellationDeadlineUtc));
        }).ToList();
    }

    private async Task<IReadOnlyDictionary<Guid, string>> SpaceNamesAsync(IEnumerable<Guid?> spaceIds, CancellationToken ct)
    {
        var ids = spaceIds.Where(id => id is not null).Select(id => id!.Value).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        return (await _repo.ListSpacesByIdsAsync(ids, ct)).ToDictionary(s => s.Id, s => s.Name);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IEnumerable<Guid> userIds, CancellationToken ct)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        return (await _users.ListByIdsAsync(ids, ct)).ToDictionary(u => u.Id, u => u.DisplayName);
    }

    /// <summary>Membros veem o que está ativo; quem publicou sempre vê o seu; bloqueados somem.</summary>
    private async Task<bool> CanSeeAsync(Guid userId, Guid territoryId, Guid ownerId, WellnessListingStatus status, CancellationToken ct)
    {
        if (ownerId == userId) return true;
        if (status != WellnessListingStatus.Active || !await IsMemberAsync(userId, territoryId, ct)) return false;
        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, ct);
        return !blocked.Contains(ownerId);
    }

    private async Task<bool> IsMemberAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, ct) is not null;

    private static CommunityResult<T> SpotFailure<T>(WellnessSpotOutcome outcome) => outcome switch
    {
        WellnessSpotOutcome.Full => CommunityResult<T>.Fail(CommunityError.Conflict, "No spots left for this time."),
        WellnessSpotOutcome.AlreadyBooked => CommunityResult<T>.Fail(CommunityError.Conflict, "You already have a spot at this time."),
        _ => CommunityResult<T>.Fail(CommunityError.Conflict, "This time changed; reload and try again.")
    };

    private static string? NullIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static (int? Skip, int Size) Page(int pageNumber, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        return (skip > MaxOffset ? null : (int)skip, size);
    }
}
