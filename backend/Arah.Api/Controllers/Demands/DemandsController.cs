using Microsoft.AspNetCore.RateLimiting;
﻿using Arah.Api.Contracts.Demands;
using Arah.Api.Contracts.Media;
using Arah.Api.Security;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Application.Services.Cooperation;
using Arah.Application.Services.Media;
using Arah.Domain.Demands;
using Arah.Domain.Media;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using DemandOfferTerms = Arah.Application.Interfaces.DemandOfferTerms;
using IDemandOfferTermsStore = Arah.Application.Interfaces.IDemandOfferTermsStore;
using OfferMode = Arah.Application.Interfaces.OfferMode;

namespace Arah.Api.Controllers;

/// <summary>
/// Demandas e ofertas (FASE19): o morador pede o que precisa e os vizinhos oferecem.
/// Só quem pediu e quem ofereceu veem cada oferta.
/// </summary>
[ApiController]
[Route("api/v1/demands")]
[Produces("application/json")]
[Tags("Demands")]
public sealed class DemandsController : ControllerBase
{
    private readonly DemandService _demandService;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly EntityMediaService _media;
    private readonly IDemandOfferTermsStore _terms;
    private readonly OfferScheduleService _schedule;

    public DemandsController(DemandService demandService, CurrentUserAccessor currentUserAccessor, EntityMediaService media,
        IDemandOfferTermsStore terms, OfferScheduleService schedule)
    {
        _demandService = demandService;
        _currentUserAccessor = currentUserAccessor;
        _media = media;
        _terms = terms;
        _schedule = schedule;
    }

    /// <summary>
    /// Pedidos abertos do território, mais recentes primeiro (<c>scope=mine</c>: os meus, de todo status).
    /// Query: territoryId, scope (open|mine), kind (Item|Service), direction (Need|Offer|Trade: procuro|ofereço|troco; sem direção, pedidos e ofertas),
    /// category (igual, sem diferenciar maiúsculas), neededWithinDays (1 a 365, só prazos ainda não vencidos), minBudgetCents, maxBudgetCents
    /// (pedido sem prazo ou sem valor fica de fora quando o filtro é usado), pageNumber, pageSize (até 50).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ListDemandsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListDemandsResponse>> List(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] string? scope = null,
        [FromQuery] string? kind = null,
        [FromQuery] string? direction = null,
        [FromQuery] string? category = null,
        [FromQuery] int? neededWithinDays = null,
        [FromQuery] long? minBudgetCents = null,
        [FromQuery] long? maxBudgetCents = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });

        DemandKind? kindFilter = null;
        if (!string.IsNullOrWhiteSpace(kind))
        {
            if (!Enum.TryParse<DemandKind>(kind, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                return BadRequest(new { error = "Invalid kind." });
            kindFilter = parsed;
        }

        DemandDirection? directionFilter = null;
        if (!string.IsNullOrWhiteSpace(direction))
        {
            if (!TryDirection(direction, out var parsedDirection))
                return BadRequest(new { error = "Invalid direction." });
            directionFilter = parsedDirection;
        }

        var (search, searchError) = DemandSearch.Create(category, neededWithinDays, minBudgetCents, maxBudgetCents, DateTime.UtcNow);
        if (searchError is not null) return BadRequest(new { error = searchError });

        var mineOnly = string.Equals(scope, "mine", StringComparison.OrdinalIgnoreCase);
        var page = await _demandService.ListAsync(
            userId.Value, territoryId, mineOnly, kindFilter, pageNumber, pageSize, cancellationToken, directionFilter, search);
        var ids = page.Items.Select(i => i.Demand.Id).ToList();
        var media = await _media.ListAsync(MediaOwnerType.Demand, ids, cancellationToken);
        var terms = await _terms.GetManyAsync(ids, cancellationToken);
        return Ok(new ListDemandsResponse(page.Items.Select(i => ToResponse(i, media, terms)).ToList(), page.HasMore));
    }

    /// <summary>Abre um pedido (só moradores).</summary>
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DemandDetailResponse>> Create(
        [FromBody] CreateDemandRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!Enum.TryParse<DemandKind>(request.Kind, ignoreCase: true, out var kind) || !Enum.IsDefined(kind))
            return BadRequest(new { error = "Invalid kind." });
        var postDirection = DemandDirection.Need;
        if (!string.IsNullOrWhiteSpace(request.Direction) && !TryDirection(request.Direction, out postDirection))
            return BadRequest(new { error = "Invalid direction." });
        var visibility = DemandVisibility.Public;
        if (!string.IsNullOrWhiteSpace(request.Visibility) &&
            (!Enum.TryParse(request.Visibility, ignoreCase: true, out visibility) || !Enum.IsDefined(visibility)))
            return BadRequest(new { error = "Invalid visibility." });

        // Onda 3: como a oferta fica disponível. Só vender tem preço; bem comum não se vende.
        OfferMode? offerMode = null;
        if (!string.IsNullOrWhiteSpace(request.OfferMode))
        {
            if (postDirection != DemandDirection.Offer)
                return BadRequest(new { error = "Only offers have an offer mode." });
            var name = Enum.GetNames<OfferMode>().FirstOrDefault(n => string.Equals(n, request.OfferMode.Trim(), StringComparison.OrdinalIgnoreCase));
            if (name is null) return BadRequest(new { error = "Invalid offer mode." });
            offerMode = Enum.Parse<OfferMode>(name);
        }

        var conditions = string.IsNullOrWhiteSpace(request.Conditions) ? null : request.Conditions.Trim();
        if (conditions is not null && postDirection != DemandDirection.Offer)
            return BadRequest(new { error = "Only offers have conditions." });
        if (conditions is { Length: > 500 })
            return BadRequest(new { error = "Conditions must have at most 500 characters." });
        if (offerMode is not null && offerMode != OfferMode.Sell && request.BudgetCents is not null)
            return BadRequest(new { error = "Only sale offers have a price." });
        if (!TrySlots(request.WeeklySlots, out var slots)) return BadRequest(new { error = "Invalid weekly slot." });
        var week = OfferScheduleService.Plan(kind, postDirection, slots);
        if (!week.IsSuccess) return Failure(week.Error!.Value, week.Message);

        var created = await _demandService.CreateAsync(
            userId.Value,
            new CreateDemandInput(request.TerritoryId, kind, request.Title ?? string.Empty, request.Description,
                request.Category, request.BudgetCents, request.NeededByUtc, visibility, postDirection, request.Wants),
            cancellationToken);
        if (!created.IsSuccess) return Failure(created.Error!.Value, created.Message);

        if (offerMode is not null || conditions is not null || week.Value!.Count > 0)
        {
            try
            {
                await _terms.UpsertAsync(new DemandOfferTerms(created.Value!.Id, userId.Value, offerMode ?? OfferMode.Sell, conditions,
                    created.Value.CreatedAtUtc, week.Value!), CancellationToken.None);
            }
            catch
            {
                // Sem as condições, a oferta não pode ficar no ar (empréstimo ou doação apareceria sem o modo):
                // cancela o que acabou de ser criado e devolve o erro; tentar de novo cria a oferta inteira.
                await _demandService.CancelAsync(userId.Value, created.Value!.Id, CancellationToken.None);
                throw;
            }
        }

        var detail = await _demandService.GetAsync(userId.Value, created.Value!.Id, cancellationToken);
        return CreatedAtAction(nameof(Get), new { demandId = created.Value.Id }, await DetailAsync(detail.Value!, cancellationToken));
    }

    /// <summary>Detalhe do pedido: todas as ofertas para quem pediu; a sua para quem ofereceu.</summary>
    [HttpGet("{demandId:guid}")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DemandDetailResponse>> Get(Guid demandId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _demandService.GetAsync(userId.Value, demandId, cancellationToken);
        return result.IsSuccess ? Ok(await DetailAsync(result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Trocas abertas dos vizinhos que combinam com esta troca minha (até 5, as melhores primeiro). Só quem publicou.</summary>
    [HttpGet("{demandId:guid}/matches")]
    [ProducesResponseType(typeof(ListTradeMatchesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ListTradeMatchesResponse>> Matches(Guid demandId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _demandService.ListTradeMatchesAsync(userId.Value, demandId, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        var ids = result.Value!.Select(m => m.Trade.Demand.Id).ToList();
        var media = await _media.ListAsync(MediaOwnerType.Demand, ids, cancellationToken);
        var terms = await _terms.GetManyAsync(ids, cancellationToken);
        return Ok(new ListTradeMatchesResponse(
            result.Value!.Select(m => new TradeMatchResponse(ToResponse(m.Trade, media, terms), m.Fit.ToString())).ToList()));
    }

    /// <summary>Troca os dias e horários de uma oferta de serviço no ar (quem publicou); lista vazia tira todos.</summary>
    [HttpPut("{demandId:guid}/weekly-slots")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DemandDetailResponse>> SetWeeklySlots(
        Guid demandId,
        [FromBody] SetWeeklySlotsRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Slots is null || !TrySlots(request.Slots, out var slots)) return BadRequest(new { error = "Invalid weekly slot." });
        return await RunAsync((userId, ct) => _schedule.SetAsync(userId, demandId, slots, ct), cancellationToken);
    }

    /// <summary>Cancela o pedido (quem pediu). Ofertas em aberto são recusadas.</summary>
    [HttpPost("{demandId:guid}/cancel")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> Cancel(Guid demandId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.CancelAsync(userId, demandId, ct), cancellationToken);

    /// <summary>Confirma que o pedido foi atendido (quem pediu, depois de aceitar uma oferta).</summary>
    [HttpPost("{demandId:guid}/fulfill")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> Fulfill(Guid demandId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.FulfillAsync(userId, demandId, ct), cancellationToken);

    /// <summary>Faz uma oferta (membros do território, menos quem pediu; uma em aberto por pessoa).</summary>
    [HttpPost("{demandId:guid}/offers")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DemandDetailResponse>> Offer(
        Guid demandId,
        [FromBody] CreateDemandOfferRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var offered = await _demandService.OfferAsync(
            userId.Value, demandId, new CreateOfferInput(request.Message ?? string.Empty, request.PriceCents, request.Availability),
            cancellationToken);
        if (!offered.IsSuccess) return Failure(offered.Error!.Value, offered.Message);

        var detail = await _demandService.GetAsync(userId.Value, demandId, cancellationToken);
        return CreatedAtAction(nameof(Get), new { demandId }, await DetailAsync(detail.Value!, cancellationToken));
    }

    /// <summary>Escolhe a oferta (quem pediu). As outras ofertas em aberto são recusadas.</summary>
    [HttpPost("{demandId:guid}/offers/{offerId:guid}/accept")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> Accept(Guid demandId, Guid offerId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.AcceptOfferAsync(userId, demandId, offerId, ct), cancellationToken);

    /// <summary>Recusa uma oferta em aberto (quem pediu).</summary>
    [HttpPost("{demandId:guid}/offers/{offerId:guid}/decline")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> Decline(Guid demandId, Guid offerId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.DeclineOfferAsync(userId, demandId, offerId, ct), cancellationToken);

    /// <summary>Desiste da própria oferta em aberto.</summary>
    [HttpPost("{demandId:guid}/offers/{offerId:guid}/withdraw")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> Withdraw(Guid demandId, Guid offerId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.WithdrawOfferAsync(userId, demandId, offerId, ct), cancellationToken);

    /// <summary>Contraproposta numa oferta em aberto (quem pediu): priceCents (só em pedidos), availability ou os dois. Uma por vez.</summary>
    [HttpPost("{demandId:guid}/offers/{offerId:guid}/counter")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> ProposeCounter(
        Guid demandId,
        Guid offerId,
        [FromBody] CreateCounterProposalRequest request,
        CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.ProposeCounterAsync(
            userId, demandId, offerId, new CounterOfferInput(request.PriceCents, request.Availability), ct), cancellationToken);

    /// <summary>Aceita a contraproposta (quem ofereceu): vale com os novos termos e o pedido fica combinado.</summary>
    [HttpPost("{demandId:guid}/offers/{offerId:guid}/counter/{counterId:guid}/accept")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> AcceptCounter(
        Guid demandId,
        Guid offerId,
        Guid counterId,
        CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.AcceptCounterAsync(userId, demandId, offerId, counterId, ct), cancellationToken);

    /// <summary>Recusa a contraproposta (quem ofereceu); a oferta continua em aberto como estava.</summary>
    [HttpPost("{demandId:guid}/offers/{offerId:guid}/counter/{counterId:guid}/decline")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DemandDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DemandDetailResponse>> DeclineCounter(
        Guid demandId,
        Guid offerId,
        Guid counterId,
        CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _demandService.DeclineCounterAsync(userId, demandId, offerId, counterId, ct), cancellationToken);

    private async Task<ActionResult<DemandDetailResponse>> RunAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<DemandDetail>>> action,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? Ok(await DetailAsync(result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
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

    private async Task<DemandDetailResponse> DetailAsync(DemandDetail detail, CancellationToken cancellationToken)
    {
        var ids = new[] { detail.Summary.Demand.Id };
        var media = await _media.ListAsync(MediaOwnerType.Demand, ids, cancellationToken);
        var terms = await _terms.GetManyAsync(ids, cancellationToken);
        var offerMedia = await _media.ListAsync(
            MediaOwnerType.DemandOffer, detail.Offers.Select(o => o.Offer.Id).ToList(), cancellationToken);
        return ToResponse(detail, media, terms, offerMedia);
    }

    private static DemandResponse ToResponse(
        DemandSummary summary,
        IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>> media,
        IReadOnlyDictionary<Guid, DemandOfferTerms> terms)
    {
        var d = summary.Demand;
        terms.TryGetValue(d.Id, out var offerTerms);
        return new DemandResponse(
            d.Id, d.TerritoryId, d.Kind.ToString(), d.Title, d.Description, d.Category, d.BudgetCents, d.NeededByUtc,
            d.Visibility.ToString(), d.Status.ToString(), d.AcceptedOfferId,
            new DemandPersonResponse(d.CreatedByUserId, summary.CreatorDisplayName),
            summary.OpenOfferCount, summary.IsMine, summary.MyOfferStatus?.ToString(), d.CreatedAtUtc, d.Direction.ToString(),
            MediaItemResponse.For(media, d.Id), d.Wants, offerTerms?.Mode.ToString(), offerTerms?.Conditions,
            offerTerms?.WeeklySlots.Select(s => new WeeklySlotDto(s.Day.ToString(), TimeText(s.From), TimeText(s.To))).ToList());
    }

    /// <summary>Só o nome exato (Need ou Offer), sem números nem combinações.</summary>
    private static bool TryDirection(string text, out DemandDirection direction)
    {
        var name = Enum.GetNames<DemandDirection>().FirstOrDefault(n => string.Equals(n, text.Trim(), StringComparison.OrdinalIgnoreCase));
        direction = name is null ? DemandDirection.Need : Enum.Parse<DemandDirection>(name);
        return name is not null;
    }

    private const string TimeFormat = "HH:mm";

    private static string TimeText(TimeOnly time) => time.ToString(TimeFormat, CultureInfo.InvariantCulture);

    /// <summary>Dia pelo nome exato (Monday a Sunday) e horas em "HH:mm"; sem horários, a lista vem vazia.</summary>
    private static bool TrySlots(IReadOnlyList<WeeklySlotDto>? sent, out List<WeeklySlot> slots)
    {
        slots = [];
        foreach (var slot in sent ?? [])
        {
            var day = Array.IndexOf(Enum.GetNames<DayOfWeek>(), slot?.Day);
            if (day < 0 ||
                !TimeOnly.TryParseExact(slot!.From, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var from) ||
                !TimeOnly.TryParseExact(slot.To, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var to))
                return false;
            slots.Add(new WeeklySlot((DayOfWeek)day, from, to));
        }

        return true;
    }

    private static DemandDetailResponse ToResponse(
        DemandDetail detail,
        IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>> media,
        IReadOnlyDictionary<Guid, DemandOfferTerms> terms,
        IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>> offerMedia) => new(
        ToResponse(detail.Summary, media, terms),
        detail.Offers.Select(v => new DemandOfferResponse(
            v.Offer.Id, v.Offer.DemandId, new DemandPersonResponse(v.Offer.OfferedByUserId, v.OffererDisplayName),
            v.Offer.Message, v.Offer.PriceCents, v.Offer.Availability, v.Offer.Status.ToString(), v.IsMine, v.Offer.CreatedAtUtc,
            v.Offer.OpenCounter is { } c ? new DemandCounterProposalResponse(c.Id, c.PriceCents, c.Availability) : null,
            MediaItemResponse.For(offerMedia, v.Offer.Id)))
            .ToList());
}
