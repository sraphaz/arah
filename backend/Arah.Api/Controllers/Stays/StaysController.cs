using Microsoft.AspNetCore.RateLimiting;
using Arah.Api.Contracts.Media;
using Arah.Api.Contracts.Stays;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Media;
using Arah.Domain.Stays;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Hospedagem no território (FASE18): moradores anunciam acomodações; membros pedem estadias;
/// quem hospeda aceita ou recusa. O pagamento é combinado direto com quem hospeda.
/// </summary>
[ApiController]
[Route("api/v1/stays")]
[Produces("application/json")]
[Tags("Stays")]
public sealed class StaysController : ControllerBase
{
    private static readonly string UnknownAmenity = $"amenities must be among {string.Join(", ", StayAmenityNames.List(StayAmenityNames.Every))}.";

    private readonly StayService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly EntityMediaService _media;
    private readonly StayFavoriteService _favorites;
    private readonly StayReviewService _reviews;

    public StaysController(
        StayService service, StayFavoriteService favorites, StayReviewService reviews, CurrentUserAccessor currentUserAccessor, EntityMediaService media)
    {
        _service = service;
        _favorites = favorites;
        _reviews = reviews;
        _currentUserAccessor = currentUserAccessor;
        _media = media;
    }

    /// <summary>Hospedagens ativas do território, as minhas (<c>scope=mine</c>) ou as que marquei como favoritas (<c>scope=favorites</c>). Query: territoryId, scope, pageNumber, pageSize (até 50) e, para buscar num pedaço do mapa, south, west, north e east (juntos). Com checkIn e checkOut (AAAA-MM-DD, juntos) e guests, só as livres nessas noites e que comportam o grupo. Com amenities (nomes separados por vírgula, como Wifi,Kitchen), só as que têm todas. A busca só vale para as do território, não para as minhas nem as favoritas.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ListStayListingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListStayListingsResponse>> List(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] string? scope = null,
        [FromQuery] double? south = null,
        [FromQuery] double? west = null,
        [FromQuery] double? north = null,
        [FromQuery] double? east = null,
        [FromQuery] DateOnly? checkIn = null,
        [FromQuery] DateOnly? checkOut = null,
        [FromQuery] int? guests = null,
        [FromQuery] string? amenities = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var (area, areaError) = StayArea.Create(south, west, north, east);
        if (areaError is not null) return BadRequest(new { error = areaError });
        if (!StayAmenityNames.TryCombine((amenities ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries), out var wanted))
            return BadRequest(new { error = UnknownAmenity });
        var (search, searchError) = StaySearch.Create(area, checkIn, checkOut, guests, DateOnly.FromDateTime(DateTime.UtcNow), wanted);
        if (searchError is not null) return BadRequest(new { error = searchError });
        var page = string.Equals(scope, "favorites", StringComparison.OrdinalIgnoreCase)
            ? await _favorites.ListAsync(userId.Value, territoryId, pageNumber, pageSize, cancellationToken)
            : await _service.ListListingsAsync(
                userId.Value, territoryId, string.Equals(scope, "mine", StringComparison.OrdinalIgnoreCase), pageNumber, pageSize, cancellationToken, search);
        return Ok(new ListStayListingsResponse(await ListingResponsesAsync(userId.Value, page.Items, cancellationToken), page.HasMore));
    }

    /// <summary>Marca a hospedagem como favorita (marcar de novo não duplica). Só a própria pessoa vê.</summary>
    [HttpPut("{listingId:guid}/favorite")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddFavorite(Guid listingId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _favorites.AddAsync(userId.Value, listingId, cancellationToken);
        return result.IsSuccess ? NoContent() : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Tira das favoritas.</summary>
    [HttpDelete("{listingId:guid}/favorite")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RemoveFavorite(Guid listingId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        await _favorites.RemoveAsync(userId.Value, listingId, cancellationToken);
        return NoContent();
    }

    /// <summary>Avaliações de quem se hospedou, mais recentes primeiro, sem as de quem a pessoa bloqueou.</summary>
    [HttpGet("{listingId:guid}/reviews")]
    [ProducesResponseType(typeof(ListStayReviewsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ListStayReviewsResponse>> Reviews(
        Guid listingId, CancellationToken cancellationToken, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _reviews.ListAsync(userId.Value, listingId, pageNumber, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(new ListStayReviewsResponse(result.Value!.Items.Select(ToResponse).ToList(), result.Value.HasMore))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>O hóspede avalia a estadia, uma vez, da saída até 30 dias depois. 409 fora do prazo ou se já avaliou.</summary>
    [HttpPost("requests/{requestId:guid}/review")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StayReviewResponse>> Review(
        Guid requestId, [FromBody] StayReviewRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _reviews.AddAsync(userId.Value, requestId, request.Rating, request.Comment, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Anuncia uma hospedagem (só moradores verificados).</summary>
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<StayListingResponse>> Create([FromBody] StayListingRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryInput(request, out var input, out var problem)) return BadRequest(new { error = problem });
        var result = await _service.CreateListingAsync(userId.Value, request.TerritoryId, input!, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        return CreatedAtAction(nameof(Get), new { listingId = result.Value!.Listing.Id }, await ListingResponseAsync(userId.Value, result.Value!, cancellationToken));
    }

    /// <summary>Detalhe com as datas ocupadas.</summary>
    [HttpGet("{listingId:guid}")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StayListingResponse>> Get(Guid listingId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.GetListingAsync(userId.Value, listingId, cancellationToken);
        return result.IsSuccess ? Ok(await ListingResponseAsync(userId.Value, result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Edita, pausa ou reativa (só quem hospeda).</summary>
    [HttpPut("{listingId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StayListingResponse>> Update(Guid listingId, [FromBody] StayListingRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryInput(request, out var input, out var problem)) return BadRequest(new { error = problem });
        var result = await _service.UpdateListingAsync(userId.Value, listingId, input!, cancellationToken);
        return result.IsSuccess ? Ok(await ListingResponseAsync(userId.Value, result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Pausa ou reativa (só quem hospeda). Muda só o status. Body: <c>{ "status": "Active" | "Paused" }</c>.</summary>
    [HttpPut("{listingId:guid}/status")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StayListingResponse>> SetStatus(
        Guid listingId,
        [FromBody] StayListingStatusRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryName<StayListingStatus>(request.Status, out var status)) return BadRequest(new { error = "status must be Active or Paused." });
        var result = await _service.SetListingStatusAsync(userId.Value, listingId, status, cancellationToken);
        return result.IsSuccess ? Ok(await ListingResponseAsync(userId.Value, result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Marca ou muda o ponto no mapa e o tamanho da região que os outros veem (só quem hospeda).</summary>
    [HttpPut("{listingId:guid}/location")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<StayListingResponse>> SetLocation(
        Guid listingId, [FromBody] StayLocationRequest request, CancellationToken cancellationToken) =>
        SetLocationAsync(listingId, new StayPointInput(request.Latitude, request.Longitude, request.RadiusMeters), cancellationToken);

    /// <summary>Tira a hospedagem do mapa (só quem hospeda). Ela continua na lista.</summary>
    [HttpDelete("{listingId:guid}/location")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<StayListingResponse>> RemoveLocation(Guid listingId, CancellationToken cancellationToken) =>
        SetLocationAsync(listingId, null, cancellationToken);

    /// <summary>
    /// Bloqueia um período na agenda (só quem hospeda): as noites aparecem ocupadas e não recebem pedidos. Períodos
    /// que se cruzam viram um só. 409 se há estadia aceita nas datas.
    /// </summary>
    [HttpPost("{listingId:guid}/blocks")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StayListingResponse>> BlockDates(
        Guid listingId,
        [FromBody] BlockStayDatesRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.BlockDatesAsync(userId.Value, listingId, request.From, request.To, cancellationToken);
        return result.IsSuccess ? Ok(await ListingResponseAsync(userId.Value, result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Libera um período bloqueado (só quem hospeda).</summary>
    [HttpDelete("{listingId:guid}/blocks/{blockId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StayListingResponse>> UnblockDates(Guid listingId, Guid blockId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.UnblockDatesAsync(userId.Value, listingId, blockId, cancellationToken);
        return result.IsSuccess ? Ok(await ListingResponseAsync(userId.Value, result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Pede uma estadia. Quem hospeda é avisado; 409 se as datas já estão ocupadas ou já há um pedido seu esperando.</summary>
    [HttpPost("{listingId:guid}/requests")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayRequestResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StayRequestResponse>> RequestStay(
        Guid listingId,
        [FromBody] CreateStayRequestRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.RequestAsync(
            userId.Value, listingId, request.CheckIn, request.CheckOut, request.Guests, request.Message, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        return CreatedAtAction(nameof(GetRequest), new { requestId = result.Value!.Request.Id }, await RequestResponseAsync(userId.Value, result.Value!, cancellationToken));
    }

    /// <summary>Pedidos que fiz (<c>role=guest</c>, padrão) ou que recebi (<c>role=host</c>).</summary>
    [HttpGet("requests")]
    [ProducesResponseType(typeof(ListStayRequestsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ListStayRequestsResponse>> ListRequests(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] string? role = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var page = await _service.ListRequestsAsync(
            userId.Value, territoryId, string.Equals(role, "host", StringComparison.OrdinalIgnoreCase), pageNumber, pageSize, cancellationToken);
        return Ok(new ListStayRequestsResponse(await RequestResponsesAsync(userId.Value, page.Items, cancellationToken), page.HasMore));
    }

    /// <summary>Um pedido (só as duas partes veem).</summary>
    [HttpGet("requests/{requestId:guid}")]
    [ProducesResponseType(typeof(StayRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<StayRequestResponse>> GetRequest(Guid requestId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.GetRequestAsync(userId, requestId, ct), cancellationToken);

    /// <summary>Aceita (quem hospeda). 409 se as datas foram ocupadas por outra estadia.</summary>
    [HttpPost("requests/{requestId:guid}/accept")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<StayRequestResponse>> Accept(Guid requestId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.AcceptAsync(userId, requestId, ct), cancellationToken);

    /// <summary>Recusa (quem hospeda).</summary>
    [HttpPost("requests/{requestId:guid}/decline")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<StayRequestResponse>> Decline(Guid requestId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.DeclineAsync(userId, requestId, ct), cancellationToken);

    /// <summary>Check-in pelo app (o hóspede, a partir do dia da entrada). Quem hospeda é avisado.</summary>
    [HttpPost("requests/{requestId:guid}/check-in")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<StayRequestResponse>> CheckIn(Guid requestId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.CheckInAsync(userId, requestId, ct), cancellationToken);

    /// <summary>Check-out (hóspede ou quem hospeda, depois do check-in). A outra parte é avisada.</summary>
    [HttpPost("requests/{requestId:guid}/check-out")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<StayRequestResponse>> CheckOut(Guid requestId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.CheckOutAsync(userId, requestId, ct), cancellationToken);

    /// <summary>Cancela (qualquer das partes, antes da entrada).</summary>
    [HttpPost("requests/{requestId:guid}/cancel")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(StayRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<StayRequestResponse>> Cancel(Guid requestId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.CancelAsync(userId, requestId, ct), cancellationToken);

    private async Task<ActionResult<StayRequestResponse>> RunAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<StayRequestView>>> action,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? Ok(await RequestResponseAsync(userId.Value, result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    private async Task<ActionResult<StayListingResponse>> SetLocationAsync(
        Guid listingId, StayPointInput? point, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.SetLocationAsync(userId.Value, listingId, point, cancellationToken);
        return result.IsSuccess ? Ok(await ListingResponseAsync(userId.Value, result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    private static bool TryInput(StayListingRequest request, out StayListingInput? input, out string? problem)
    {
        input = null;
        problem = null;
        if (!TryName<StayKind>(request.Kind, out var kind))
        {
            problem = "kind must be WholeHome, PrivateRoom, SharedRoom or Camping.";
            return false;
        }

        var status = StayListingStatus.Active;
        if (request.Status is not null && !TryName(request.Status, out status))
        {
            problem = "status must be Active or Paused.";
            return false;
        }

        StayAmenities? amenities = null;
        if (request.Amenities is not null)
        {
            if (!StayAmenityNames.TryCombine(request.Amenities, out var chosen))
            {
                problem = UnknownAmenity;
                return false;
            }

            amenities = chosen;
        }

        input = new StayListingInput(
            request.Title ?? string.Empty, request.Description, kind, request.MaxGuests, request.NightlyPriceCents,
            request.MinNights, request.HouseRules, status, request.CleaningFeeCents, request.InstantBook, request.CheckInInstructions,
            amenities, request.WeekNightlyPriceCents, request.MonthNightlyPriceCents,
            request.InstantMaxNights, request.InstantMinNoticeDays, request.InstantVerifiedGuestsOnly);
        return true;
    }

    /// <summary>
    /// Aceita só o nome exato de um membro (sem diferenciar maiúsculas): recusa números e combinações
    /// como "WholeHome, PrivateRoom", que o Enum.TryParse juntaria num terceiro valor.
    /// </summary>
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

    private async Task<StayListingResponse> ListingResponseAsync(Guid userId, StayListingView view, CancellationToken cancellationToken) =>
        (await ListingResponsesAsync(userId, new[] { view }, cancellationToken))[0];

    /// <summary>Junta as fotos, o que a pessoa marcou e as notas, com uma consulta de cada para a página toda.</summary>
    private async Task<IReadOnlyList<StayListingResponse>> ListingResponsesAsync(
        Guid userId, IReadOnlyList<StayListingView> views, CancellationToken cancellationToken)
    {
        var ids = views.Select(v => v.Listing.Id).ToList();
        var media = await _media.ListAsync(MediaOwnerType.StayListing, ids, cancellationToken);
        var favorites = await _favorites.MarkedAsync(userId, ids, cancellationToken);
        var ratings = await _reviews.RatingsAsync(userId, ids, cancellationToken);
        return views.Select(v => ToResponse(v, media, favorites.Contains(v.Listing.Id), ratings.GetValueOrDefault(v.Listing.Id))).ToList();
    }

    private async Task<StayRequestResponse> RequestResponseAsync(Guid userId, StayRequestView view, CancellationToken cancellationToken) =>
        (await RequestResponsesAsync(userId, new[] { view }, cancellationToken))[0];

    /// <summary>Junta as fotos e o que dá para avaliar, com uma consulta de cada para a página toda.</summary>
    private async Task<IReadOnlyList<StayRequestResponse>> RequestResponsesAsync(
        Guid userId, IReadOnlyList<StayRequestView> views, CancellationToken cancellationToken)
    {
        var media = await _media.ListAsync(MediaOwnerType.StayListing, views.Select(v => v.Request.ListingId).ToList(), cancellationToken);
        var reviewable = await _reviews.ReviewableAsync(userId, views.Select(v => v.Request), cancellationToken);
        return views.Select(v => ToResponse(v, media, reviewable.Contains(v.Request.Id))).ToList();
    }

    private static StayReviewResponse ToResponse(StayReviewView v) => new(
        v.Review.Id, new StayPersonResponse(v.Review.AuthorUserId, v.AuthorDisplayName), v.Review.Rating, v.Review.Comment, v.Review.CreatedAtUtc);

    private static StayListingResponse ToResponse(
        StayListingView v, IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>> media, bool isFavorite, StayRating? rating)
    {
        var l = v.Listing;
        return new StayListingResponse(
            l.Id, l.TerritoryId, l.Title, l.Description, l.Kind.ToString(), l.MaxGuests, l.NightlyPriceCents, l.MinNights,
            l.HouseRules, l.Status.ToString(), new StayPersonResponse(l.HostUserId, v.HostDisplayName), v.IsHost,
            v.Booked.Select(b => new StayBookedRangeResponse(b.CheckIn, b.CheckOut)).ToList(), l.CreatedAtUtc,
            l.CleaningFeeCents, l.InstantBook,
            // Instruções de chegada são privadas: no anúncio, só quem hospeda vê.
            v.IsHost ? l.CheckInInstructions : null,
            MediaItemResponse.For(media, l.Id),
            v.Blocks?.Select(b => new StayBlockResponse(b.Id, b.From, b.To)).ToList(),
            StayLocationResponse.For(l.Location, exact: v.IsHost),
            StayAmenityNames.List(l.Amenities),
            isFavorite,
            rating is null ? null : new StayRatingResponse(rating.Average, rating.Count),
            l.LongStayPrices.WeekCents,
            l.LongStayPrices.MonthCents,
            l.InstantRules.MaxNights,
            l.InstantRules.MinNoticeDays,
            l.InstantRules.VerifiedGuestsOnly);
    }

    private static StayRequestResponse ToResponse(
        StayRequestView v, IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>> media, bool canReview)
    {
        var r = v.Request;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new StayRequestResponse(
            r.Id, r.ListingId, r.TerritoryId, v.ListingTitle, v.ListingKind.ToString(),
            new StayPersonResponse(r.HostUserId, v.HostDisplayName), new StayPersonResponse(r.GuestUserId, v.GuestDisplayName),
            v.IsHost, r.CheckIn, r.CheckOut, r.Nights, r.Guests, r.Message, r.NightlyPriceCents, r.TotalCents,
            r.Status.ToString(), r.CreatedAtUtc, r.CleaningFeeCents, r.CheckedInAtUtc, r.CheckedOutAtUtc,
            !v.IsHost && r.CanCheckIn(today), r.CanCheckOut(), v.CheckInInstructions,
            // A capa do anúncio, para o cartão da viagem.
            MediaItemResponse.For(media, r.ListingId).FirstOrDefault(m => m.Type == nameof(MediaType.Image))?.Url,
            StayLocationResponse.For(v.ExactLocation, exact: true),
            canReview);
    }
}
