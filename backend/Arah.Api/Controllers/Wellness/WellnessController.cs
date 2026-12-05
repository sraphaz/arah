using Arah.Api.Contracts.Media;
using Arah.Api.Contracts.Wellness;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Application.Services.Wellness;
using Arah.Domain.Media;
using Arah.Domain.Wellness;
using Arah.Infrastructure.Payments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Bem-estar no território (FASE51): espaços com agenda, serviços de profissionais, horários e
/// agendamentos — gratuitos, pagos no local ou por Pix pelo app (com repasse ao profissional).
/// </summary>
[ApiController]
[Route("api/v1/wellness")]
[Produces("application/json")]
[Tags("Wellness")]
public sealed class WellnessController : ControllerBase
{
    private readonly WellnessService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly EntityMediaService? _media;

    public WellnessController(WellnessService service, CurrentUserAccessor currentUserAccessor, EntityMediaService? media = null)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
        _media = media;
    }

    /// <summary>Regras em vigor (taxa, prazos, tetos, categorias sugeridas) para os formulários.</summary>
    [HttpGet("settings")]
    [ProducesResponseType(typeof(WellnessSettingsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessSettingsResponse>> Settings(CancellationToken cancellationToken)
    {
        if (await UserIdAsync(cancellationToken) is null) return Unauthorized();
        var s = _service.GetSettings();
        return Ok(new WellnessSettingsResponse(s.PlatformFeePercent, s.DefaultCancellationHours, s.MaxCancellationHours, s.MaxCapacity,
            s.MinDurationMinutes, s.MaxDurationMinutes, s.MaxPriceCents, s.PaymentHoldMinutes, s.MinLeadMinutes, s.MaxDaysAhead,
            s.AllowVisitorAudience, s.RequireReceivingAccountForInApp, s.Categories, s.RequireSpaceApproval, s.MaxRecurringWeeks,
            s.ReviewWindowDays));
    }

    // ---------- Espaços ----------

    /// <summary>Espaços ativos do território ou os meus (<c>scope=mine</c>).</summary>
    [HttpGet("spaces")]
    [ProducesResponseType(typeof(ListWellnessSpacesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ListWellnessSpacesResponse>> ListSpaces(
        [FromQuery] Guid territoryId, CancellationToken cancellationToken,
        [FromQuery] string? scope = null, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var page = await _service.ListSpacesAsync(userId.Value, territoryId, IsMine(scope), pageNumber, pageSize, cancellationToken);
        return Ok(new ListWellnessSpacesResponse(await SpacesAsync(page.Items, cancellationToken), page.HasMore));
    }

    /// <summary>Cadastra um espaço (só moradores verificados).</summary>
    [HttpPost("spaces")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessSpaceResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<WellnessSpaceResponse>> CreateSpace([FromBody] WellnessSpaceRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TrySpaceInput(request, out var input, out var problem)) return BadRequest(new { error = problem });
        var result = await _service.CreateSpaceAsync(userId.Value, request.TerritoryId, input!, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        return CreatedAtAction(nameof(GetSpace), new { spaceId = result.Value!.Space.Id }, (await SpacesAsync(new[] { result.Value! }, cancellationToken))[0]);
    }

    /// <summary>Detalhe do espaço com a agenda dos próximos 30 dias.</summary>
    [HttpGet("spaces/{spaceId:guid}")]
    [ProducesResponseType(typeof(WellnessSpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WellnessSpaceResponse>> GetSpace(Guid spaceId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.GetSpaceAsync(userId.Value, spaceId, cancellationToken);
        return result.IsSuccess ? Ok((await SpacesAsync(new[] { result.Value! }, cancellationToken))[0]) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Edita, pausa ou reativa (quem cadastrou).</summary>
    [HttpPut("spaces/{spaceId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessSpaceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessSpaceResponse>> UpdateSpace(Guid spaceId, [FromBody] WellnessSpaceRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TrySpaceInput(request, out var input, out var problem)) return BadRequest(new { error = problem });
        var result = await _service.UpdateSpaceAsync(userId.Value, spaceId, input!, cancellationToken);
        return result.IsSuccess ? Ok((await SpacesAsync(new[] { result.Value! }, cancellationToken))[0]) : Failure(result.Error!.Value, result.Message);
    }

    // ---------- Serviços ----------

    /// <summary>Serviços ativos do território (filtros: spaceId, category) ou os meus (<c>scope=mine</c>).</summary>
    [HttpGet("offerings")]
    [ProducesResponseType(typeof(ListWellnessOfferingsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ListWellnessOfferingsResponse>> ListOfferings(
        [FromQuery] Guid territoryId, CancellationToken cancellationToken,
        [FromQuery] string? scope = null, [FromQuery] Guid? spaceId = null, [FromQuery] string? category = null,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var page = await _service.ListOfferingsAsync(userId.Value, territoryId, IsMine(scope), spaceId, category, pageNumber, pageSize, cancellationToken);
        return Ok(new ListWellnessOfferingsResponse(await OfferingsAsync(page.Items, cancellationToken), page.HasMore));
    }

    /// <summary>Oferece um serviço (só moradores verificados). Cobrar pelo app exige conta de recebimento.</summary>
    [HttpPost("offerings")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessOfferingResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<WellnessOfferingResponse>> CreateOffering([FromBody] WellnessOfferingRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryOfferingInput(request, out var input, out var problem)) return BadRequest(new { error = problem });
        var result = await _service.CreateOfferingAsync(userId.Value, request.TerritoryId, input!, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        return CreatedAtAction(nameof(GetOffering), new { offeringId = result.Value!.Offering.Id }, (await OfferingsAsync(new[] { result.Value! }, cancellationToken))[0]);
    }

    /// <summary>Detalhe com os próximos horários e as vagas.</summary>
    [HttpGet("offerings/{offeringId:guid}")]
    [ProducesResponseType(typeof(WellnessOfferingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WellnessOfferingResponse>> GetOffering(Guid offeringId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.GetOfferingAsync(userId.Value, offeringId, cancellationToken);
        return result.IsSuccess ? Ok((await OfferingsAsync(new[] { result.Value! }, cancellationToken))[0]) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Edita, pausa ou reativa (o profissional). Agendamentos feitos guardam o combinado.</summary>
    [HttpPut("offerings/{offeringId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessOfferingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessOfferingResponse>> UpdateOffering(Guid offeringId, [FromBody] WellnessOfferingRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryOfferingInput(request, out var input, out var problem)) return BadRequest(new { error = problem });
        var result = await _service.UpdateOfferingAsync(userId.Value, offeringId, input!, cancellationToken);
        return result.IsSuccess ? Ok((await OfferingsAsync(new[] { result.Value! }, cancellationToken))[0]) : Failure(result.Error!.Value, result.Message);
    }

    // ---------- Horários ----------

    /// <summary>Abre um horário (o profissional): startsAtUtc. 409 se cruzar com outro seu.</summary>
    [HttpPost("offerings/{offeringId:guid}/sessions")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessSessionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessSessionResponse>> AddSession(Guid offeringId, [FromBody] WellnessSessionRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var startsAt = request.StartsAtUtc.Kind == DateTimeKind.Local ? request.StartsAtUtc.ToUniversalTime() : request.StartsAtUtc;
        var result = await _service.AddSessionAsync(userId.Value, offeringId, startsAt, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>
    /// Abre um horário e repete toda semana (repeatWeeks, 1 até o teto da configuração). Semanas que cruzam
    /// com outro horário seu, ou passam do limite de dias, ficam de fora e voltam em <c>skipped</c>.
    /// </summary>
    [HttpPost("offerings/{offeringId:guid}/sessions/batch")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessSessionBatchResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessSessionBatchResponse>> AddSessions(Guid offeringId, [FromBody] WellnessSessionRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var startsAt = request.StartsAtUtc.Kind == DateTimeKind.Local ? request.StartsAtUtc.ToUniversalTime() : request.StartsAtUtc;
        var result = await _service.AddSessionsAsync(userId.Value, offeringId, startsAt, request.RepeatWeeks ?? 1, cancellationToken);
        return result.IsSuccess
            ? Ok(new WellnessSessionBatchResponse(result.Value!.Created.Select(ToResponse).ToList(), result.Value.Skipped))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Pedidos de outros profissionais para atender no espaço (só quem cuida do espaço).</summary>
    [HttpGet("spaces/{spaceId:guid}/requests")]
    [ProducesResponseType(typeof(ListWellnessOfferingsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ListWellnessOfferingsResponse>> SpaceRequests(
        Guid spaceId, CancellationToken cancellationToken, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.ListSpaceRequestsAsync(userId.Value, spaceId, pageNumber, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(new ListWellnessOfferingsResponse(await OfferingsAsync(result.Value!.Items, cancellationToken), result.Value.HasMore))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Quem cuida do espaço aceita ou recusa o serviço (approve). O profissional é avisado.</summary>
    [HttpPost("offerings/{offeringId:guid}/space-decision")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessOfferingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessOfferingResponse>> DecideSpaceRequest(Guid offeringId, [FromBody] WellnessSpaceDecisionRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.DecideSpaceRequestAsync(userId.Value, offeringId, request.Approve, cancellationToken);
        return result.IsSuccess ? Ok((await OfferingsAsync(new[] { result.Value! }, cancellationToken))[0]) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Avaliações do serviço, mais recentes primeiro.</summary>
    [HttpGet("offerings/{offeringId:guid}/reviews")]
    [ProducesResponseType(typeof(ListWellnessReviewsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ListWellnessReviewsResponse>> Reviews(
        Guid offeringId, CancellationToken cancellationToken, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.ListReviewsAsync(userId.Value, offeringId, pageNumber, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(new ListWellnessReviewsResponse(result.Value!.Items.Select(ToResponse).ToList(), result.Value.HasMore))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Avalia um agendamento depois do atendimento (rating 1 a 5, comment opcional). Uma vez.</summary>
    [HttpPost("bookings/{bookingId:guid}/review")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessReviewResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessReviewResponse>> Review(Guid bookingId, [FromBody] WellnessReviewRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.ReviewAsync(userId.Value, bookingId, request.Rating, request.Comment, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Minha agenda de profissional (horários que abri, a partir de hoje).</summary>
    [HttpGet("sessions/mine")]
    [ProducesResponseType(typeof(IReadOnlyList<WellnessSessionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WellnessSessionResponse>>> MySessions([FromQuery] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var sessions = await _service.ListProviderAgendaAsync(userId.Value, territoryId, cancellationToken);
        return Ok(sessions.Select(ToResponse).ToList());
    }

    /// <summary>Cancela um horário (o profissional): todas as vagas caem, quem pagou recebe de volta e é avisado.</summary>
    [HttpPost("sessions/{sessionId:guid}/cancel")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessSessionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessSessionResponse>> CancelSession(Guid sessionId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.CancelSessionAsync(userId.Value, sessionId, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Quem agendou o horário (só o profissional).</summary>
    [HttpGet("sessions/{sessionId:guid}/bookings")]
    [ProducesResponseType(typeof(IReadOnlyList<WellnessBookingResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WellnessBookingResponse>>> SessionBookings(Guid sessionId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.ListSessionBookingsAsync(userId.Value, sessionId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value!.Select(ToResponse).ToList()) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Agenda uma vaga. Pago pelo app: volta o Pix e a vaga fica guardada até o pagamento cair.</summary>
    [HttpPost("sessions/{sessionId:guid}/book")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessBookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<WellnessBookingResponse>> Book(Guid sessionId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.BookAsync(userId, sessionId, ct), cancellationToken);

    // ---------- Agendamentos ----------

    /// <summary>Meus agendamentos: <c>when=upcoming</c> (padrão) ou <c>past</c>.</summary>
    [HttpGet("bookings")]
    [ProducesResponseType(typeof(ListWellnessBookingsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ListWellnessBookingsResponse>> MyBookings(
        [FromQuery] Guid territoryId, CancellationToken cancellationToken,
        [FromQuery] string? when = null, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var past = string.Equals(when, "past", StringComparison.OrdinalIgnoreCase);
        var page = await _service.ListMyBookingsAsync(userId.Value, territoryId, past, pageNumber, pageSize, cancellationToken);
        return Ok(new ListWellnessBookingsResponse(page.Items.Select(ToResponse).ToList(), page.HasMore));
    }

    [HttpGet("bookings/{bookingId:guid}")]
    [ProducesResponseType(typeof(WellnessBookingResponse), StatusCodes.Status200OK)]
    public Task<ActionResult<WellnessBookingResponse>> GetBooking(Guid bookingId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.GetBookingAsync(userId, bookingId, ct), cancellationToken);

    /// <summary>Gera de novo o Pix (dentro do prazo da reserva).</summary>
    [HttpPost("bookings/{bookingId:guid}/pay")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessBookingResponse), StatusCodes.Status200OK)]
    public Task<ActionResult<WellnessBookingResponse>> Pay(Guid bookingId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.PayAsync(userId, bookingId, ct), cancellationToken);

    /// <summary>"Já paguei": confere no provedor e confirma a vaga. 409 enquanto o Pix não cair.</summary>
    [HttpPost("bookings/{bookingId:guid}/confirm-payment")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessBookingResponse), StatusCodes.Status200OK)]
    public Task<ActionResult<WellnessBookingResponse>> ConfirmPayment(Guid bookingId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.ConfirmPaymentAsync(userId, bookingId, ct), cancellationToken);

    /// <summary>
    /// Cancela (quem agendou ou o profissional). Reembolso conforme o prazo do serviço. Com
    /// <c>requireRefund=true</c> (o app mostrou que o valor voltaria), devolve 409 em vez de cancelar sem reembolso.
    /// </summary>
    [HttpPost("bookings/{bookingId:guid}/cancel")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WellnessBookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<WellnessBookingResponse>> CancelBooking(
        Guid bookingId, CancellationToken cancellationToken, [FromQuery] bool requireRefund = false) =>
        RunAsync((userId, ct) => _service.CancelBookingAsync(userId, bookingId, ct, requireRefund), cancellationToken);

    /// <summary>Só em desenvolvimento e testes: simula o Pix caindo (pagamento simulado) e confirma a vaga.</summary>
    [HttpPost("bookings/{bookingId:guid}/mock-approve")]
    [ProducesResponseType(typeof(WellnessBookingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessBookingResponse>> MockApprove(
        Guid bookingId,
        [FromServices] IWebHostEnvironment environment,
        [FromServices] IPaymentGateway gateway,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing")) return NotFound();
        if (gateway is not MockPaymentGateway mock) return BadRequest(new { error = "Mock approval requires the mock payment gateway." });
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var booking = await _service.GetBookingAsync(userId.Value, bookingId, cancellationToken);
        if (!booking.IsSuccess) return Failure(booking.Error!.Value, booking.Message);
        if (booking.Value!.Booking.GatewayPaymentId is { } paymentId) mock.SimulatePaymentApproved(paymentId);
        return await RunAsync((uid, ct) => _service.ConfirmPaymentAsync(uid, bookingId, ct), cancellationToken);
    }

    /// <summary>Recebimentos do profissional: agendado, liberado, taxas e a lista.</summary>
    [HttpGet("receivables")]
    [ProducesResponseType(typeof(WellnessReceivablesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WellnessReceivablesResponse>> Receivables(
        [FromQuery] Guid territoryId, CancellationToken cancellationToken, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var r = await _service.GetReceivablesAsync(userId.Value, territoryId, pageNumber, pageSize, cancellationToken);
        return Ok(new WellnessReceivablesResponse(r.ScheduledCents, r.AvailableCents, r.FeesCents, r.HasReceivingAccount,
            r.Items.Select(i => new WellnessReceivableResponse(i.Booking.Id, i.OfferingTitle, i.ParticipantName, i.StartsAtUtc,
                i.Booking.PriceCents, i.Booking.PlatformFeeCents, i.Booking.NetToProviderCents, i.ReleaseAtUtc, i.Available)).ToList(),
            r.HasMore));
    }

    // ---------- Internos ----------

    private async Task<ActionResult<WellnessBookingResponse>> RunAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<WellnessBookingView>>> action, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    private static bool IsMine(string? scope) => string.Equals(scope, "mine", StringComparison.OrdinalIgnoreCase);

    private static bool TrySpaceInput(WellnessSpaceRequest request, out WellnessSpaceInput? input, out string? problem)
    {
        input = null;
        problem = null;
        var status = WellnessListingStatus.Active;
        if (request.Status is not null && !TryName(request.Status, out status))
        {
            problem = "status must be Active or Paused.";
            return false;
        }

        input = new WellnessSpaceInput(request.Name ?? string.Empty, request.Description, request.Address, request.Categories,
            request.OpenToProviders, status);
        return true;
    }

    private static bool TryOfferingInput(WellnessOfferingRequest request, out WellnessOfferingInput? input, out string? problem)
    {
        input = null;
        problem = null;
        if (!TryName<WellnessFormat>(request.Format, out var format))
        {
            problem = "format must be Individual or Group.";
            return false;
        }

        if (!TryName<WellnessPaymentMode>(request.PaymentMode, out var payment))
        {
            problem = "paymentMode must be Free, InApp or Direct.";
            return false;
        }

        if (!TryName<WellnessAudience>(request.Audience, out var audience))
        {
            problem = "audience must be ResidentsOnly or ResidentsAndVisitors.";
            return false;
        }

        var status = WellnessListingStatus.Active;
        if (request.Status is not null && !TryName(request.Status, out status))
        {
            problem = "status must be Active or Paused.";
            return false;
        }

        input = new WellnessOfferingInput(request.SpaceId, request.Title ?? string.Empty, request.Category ?? string.Empty,
            request.Description, format, request.DurationMinutes, request.Capacity, request.PriceCents, payment, audience,
            request.CancellationHours, status);
        return true;
    }

    /// <summary>Só o nome exato de um membro (sem diferenciar maiúsculas): recusa números e combinações.</summary>
    private static bool TryName<TEnum>(string? text, out TEnum value) where TEnum : struct, Enum
    {
        var name = Enum.GetNames<TEnum>().FirstOrDefault(n => string.Equals(n, text?.Trim(), StringComparison.OrdinalIgnoreCase));
        value = name is null ? default : Enum.Parse<TEnum>(name);
        return name is not null;
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return userContext.Status == TokenStatus.Valid && userContext.User is not null ? userContext.User.Id : null;
    }

    private ActionResult Failure(CommunityError error, string? message) => error switch
    {
        CommunityError.NotFound => NotFound(new { error = message }),
        // 403 e não 401: o app trata 401 como sessão expirada.
        CommunityError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = message }),
        CommunityError.Conflict => Conflict(new { error = message }),
        _ => BadRequest(new { error = message })
    };

    private static WellnessSessionResponse ToResponse(WellnessSessionView v) => new(
        v.Session.Id, v.Session.OfferingId, v.OfferingTitle, v.Category, v.Session.ProviderUserId, v.ProviderName, v.Session.SpaceId,
        v.SpaceName, v.Session.StartsAtUtc, v.Session.EndsAtUtc, v.Session.DurationMinutes, v.Session.Capacity, v.SpotsLeft,
        v.PriceCents, v.PaymentMode.ToString(), v.Audience.ToString(), v.Session.Status.ToString(), v.IsProvider, v.CanBook, v.MyBookingStatus);

    /// <summary>Espaços com as fotos (uma consulta de mídia para a página toda).</summary>
    private async Task<List<WellnessSpaceResponse>> SpacesAsync(IReadOnlyList<WellnessSpaceView> views, CancellationToken cancellationToken)
    {
        var media = _media is null
            ? null
            : await _media.ListAsync(MediaOwnerType.WellnessSpace, views.Select(v => v.Space.Id).ToList(), cancellationToken);
        return views.Select(v => new WellnessSpaceResponse(
            v.Space.Id, v.Space.TerritoryId, v.Space.OwnerUserId, v.OwnerName, v.Space.Name, v.Space.Description, v.Space.Address,
            v.Space.Categories, v.Space.OpenToProviders, v.Space.Status.ToString(), v.IsOwner, v.OfferingCount,
            v.Agenda.Select(ToResponse).ToList(), v.PendingRequests, MediaItemResponse.For(media, v.Space.Id))).ToList();
    }

    /// <summary>Serviços com as fotos (uma consulta de mídia para a página toda).</summary>
    private async Task<List<WellnessOfferingResponse>> OfferingsAsync(IReadOnlyList<WellnessOfferingView> views, CancellationToken cancellationToken)
    {
        var media = _media is null
            ? null
            : await _media.ListAsync(MediaOwnerType.WellnessOffering, views.Select(v => v.Offering.Id).ToList(), cancellationToken);
        return views.Select(v => new WellnessOfferingResponse(
            v.Offering.Id, v.Offering.TerritoryId, v.Offering.ProviderUserId, v.ProviderName, v.Offering.SpaceId, v.SpaceName,
            v.Offering.Title, v.Offering.Category, v.Offering.Description, v.Offering.Format.ToString(), v.Offering.DurationMinutes,
            v.Offering.Capacity, v.Offering.PriceCents, v.Offering.PaymentMode.ToString(), v.Offering.Audience.ToString(),
            v.Offering.CancellationHours, v.Offering.Status.ToString(), v.IsProvider, v.Sessions.Select(ToResponse).ToList(),
            v.Offering.SpaceApproval.ToString(), Math.Round(v.RatingAverage, 1), v.RatingCount,
            MediaItemResponse.For(media, v.Offering.Id))).ToList();
    }

    private static WellnessReviewResponse ToResponse(WellnessReviewView v) => new(
        v.Review.Id, v.Review.OfferingId, v.AuthorName, v.Review.Rating, v.Review.Comment, v.Review.CreatedAtUtc);

    private static WellnessBookingResponse ToResponse(WellnessBookingView v) => new(
        v.Booking.Id, v.Booking.SessionId, v.Booking.OfferingId, v.OfferingTitle, v.Booking.ProviderUserId, v.ProviderName,
        v.Booking.UserId, v.ParticipantName, v.SpaceName, v.StartsAtUtc, v.DurationMinutes, v.Booking.PriceCents,
        v.Booking.PlatformFeeCents, v.Booking.NetToProviderCents, v.Booking.PaymentMode.ToString(), v.Booking.Status.ToString(),
        v.Booking.CancellationDeadlineUtc, v.Booking.HoldExpiresAtUtc, v.Booking.PaidAtUtc, v.Booking.RefundStatus.ToString(),
        v.Booking.RefundCents, v.IsProvider, v.CanCancel, v.CancelRefunds, v.PixCopyPasteCode, v.PixQrCodePngBase64, v.CanReview);
}
