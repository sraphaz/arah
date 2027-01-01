using Microsoft.AspNetCore.RateLimiting;
using Arah.Api.Contracts.Deliveries;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Domain.Deliveries;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Entregas entre vizinhos (FASE21): moradores se cadastram como entregadores, membros pedem entregas,
/// um entregador aceita, retira e entrega. O pagamento ainda é combinado entre os dois.
/// </summary>
[ApiController]
[Route("api/v1/deliveries")]
[Produces("application/json")]
[Tags("Deliveries")]
public sealed class DeliveriesController : ControllerBase
{
    private readonly DeliveryService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public DeliveriesController(DeliveryService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>
    /// Pedidos do território. Query: territoryId, scope (mine: os que pedi | open: abertos para entregar |
    /// courier: os que aceitei), pageNumber, pageSize (até 50).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ListDeliveriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListDeliveriesResponse>> List(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] string? scope = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var parsedScope = DeliveryScope.Mine;
        if (!string.IsNullOrWhiteSpace(scope) && !TryName(scope, out parsedScope))
            return BadRequest(new { error = "scope must be mine, open or courier." });

        var page = await _service.ListAsync(userId.Value, territoryId, parsedScope, pageNumber, pageSize, cancellationToken);
        return Ok(new ListDeliveriesResponse(page.Items.Select(ToResponse).ToList(), page.HasMore));
    }

    /// <summary>Pede uma entrega (membros do território). Os entregadores disponíveis são avisados.</summary>
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(DeliveryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DeliveryResponse>> Create([FromBody] CreateDeliveryRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var size = DeliverySize.Small;
        if (!string.IsNullOrWhiteSpace(request.Size) && !TryName(request.Size, out size))
            return BadRequest(new { error = "size must be Small, Medium or Large." });

        var result = await _service.CreateAsync(
            userId.Value,
            new CreateDeliveryInput(request.TerritoryId, request.Pickup ?? string.Empty, request.Dropoff ?? string.Empty,
                request.Description ?? string.Empty, size, request.FeeCents),
            cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        return CreatedAtAction(nameof(Get), new { deliveryId = result.Value!.Request.Id }, ToResponse(result.Value));
    }

    /// <summary>Minha situação como entregador no território (204 se não sou).</summary>
    [HttpGet("courier")]
    [ProducesResponseType(typeof(CourierResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetCourier([FromQuery] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var courier = await _service.GetCourierAsync(userId.Value, territoryId, cancellationToken);
        return courier is null ? NoContent() : Ok(new CourierResponse(courier.TerritoryId, courier.Vehicle.ToString(), courier.IsAvailable));
    }

    /// <summary>Cadastra ou muda como entregador: veículo e se está disponível (só moradores).</summary>
    [HttpPut("courier")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(CourierResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CourierResponse>> SetCourier([FromBody] CourierRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryName<CourierVehicle>(request.Vehicle, out var vehicle))
            return BadRequest(new { error = "vehicle must be OnFoot, Bicycle, Motorcycle or Car." });
        var result = await _service.SetCourierAsync(userId.Value, request.TerritoryId, vehicle, request.IsAvailable, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        var c = result.Value!;
        return Ok(new CourierResponse(c.TerritoryId, c.Vehicle.ToString(), c.IsAvailable));
    }

    /// <summary>Detalhe: quem pediu e o entregador sempre; outros membros, só enquanto está aberto.</summary>
    [HttpGet("{deliveryId:guid}")]
    [ProducesResponseType(typeof(DeliveryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<DeliveryResponse>> Get(Guid deliveryId, CancellationToken cancellationToken) =>
        RunAsync((u, ct) => _service.GetAsync(u, deliveryId, ct), cancellationToken);

    /// <summary>Aceita (entregador disponível; 409 se outro aceitou antes).</summary>
    [HttpPost("{deliveryId:guid}/accept")]
    [EnableRateLimiting("write")]
    public Task<ActionResult<DeliveryResponse>> Accept(Guid deliveryId, CancellationToken cancellationToken) =>
        RunAsync((u, ct) => _service.AcceptAsync(u, deliveryId, ct), cancellationToken);

    /// <summary>Retirei (o entregador).</summary>
    [HttpPost("{deliveryId:guid}/pickup")]
    [EnableRateLimiting("write")]
    public Task<ActionResult<DeliveryResponse>> PickUp(Guid deliveryId, CancellationToken cancellationToken) =>
        RunAsync((u, ct) => _service.PickUpAsync(u, deliveryId, ct), cancellationToken);

    /// <summary>Entreguei (o entregador).</summary>
    [HttpPost("{deliveryId:guid}/deliver")]
    [EnableRateLimiting("write")]
    public Task<ActionResult<DeliveryResponse>> Deliver(Guid deliveryId, CancellationToken cancellationToken) =>
        RunAsync((u, ct) => _service.DeliverAsync(u, deliveryId, ct), cancellationToken);

    /// <summary>Não vou poder ir (o entregador, antes de retirar): volta a ficar aberto.</summary>
    [HttpPost("{deliveryId:guid}/release")]
    [EnableRateLimiting("write")]
    public Task<ActionResult<DeliveryResponse>> Release(Guid deliveryId, CancellationToken cancellationToken) =>
        RunAsync((u, ct) => _service.ReleaseAsync(u, deliveryId, ct), cancellationToken);

    /// <summary>Cancela (quem pediu, antes da retirada).</summary>
    [HttpPost("{deliveryId:guid}/cancel")]
    [EnableRateLimiting("write")]
    public Task<ActionResult<DeliveryResponse>> Cancel(Guid deliveryId, CancellationToken cancellationToken) =>
        RunAsync((u, ct) => _service.CancelAsync(u, deliveryId, ct), cancellationToken);

    /// <summary>Onde o entregador estava por último: só quem pediu vê, e só durante a corrida (204 se ele não mostra).</summary>
    [HttpGet("{deliveryId:guid}/courier-location")]
    [EnableRateLimiting("read")]
    [ProducesResponseType(typeof(CourierLocationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetCourierLocation(Guid deliveryId, CancellationToken cancellationToken) =>
        LocationAsync((u, ct) => _service.GetCourierLocationAsync(u, deliveryId, ct),
            location => location is null ? NoContent() : Ok(new CourierLocationResponse(location.Latitude, location.Longitude, location.AtUtc)),
            cancellationToken);

    /// <summary>O entregador mostra onde está, durante a corrida. Só a última posição é guardada; entregar ou cancelar a apaga.</summary>
    [HttpPut("{deliveryId:guid}/courier-location")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> ShareCourierLocation(
        Guid deliveryId,
        [FromBody] ShareCourierLocationRequest request,
        CancellationToken cancellationToken) =>
        // Sem um dos valores, NaN: é recusado como posição inválida em vez de virar o ponto (0, 0).
        LocationAsync((u, ct) => _service.ShareLocationAsync(u, deliveryId, request.Latitude ?? double.NaN, request.Longitude ?? double.NaN, ct),
            _ => NoContent(), cancellationToken);

    /// <summary>O entregador para de mostrar onde está: a posição é apagada na hora.</summary>
    [HttpDelete("{deliveryId:guid}/courier-location")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> StopSharingCourierLocation(Guid deliveryId, CancellationToken cancellationToken) =>
        LocationAsync((u, ct) => _service.StopSharingLocationAsync(u, deliveryId, ct), _ => NoContent(), cancellationToken);

    private async Task<IActionResult> LocationAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<CourierLocation?>>> action,
        Func<CourierLocation?, IActionResult> answer,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? answer(result.Value) : Failure(result.Error!.Value, result.Message);
    }

    private async Task<ActionResult<DeliveryResponse>> RunAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<DeliveryView>>> action,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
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

    /// <summary>Só o nome exato do enum, sem números nem combinações.</summary>
    private static bool TryName<TEnum>(string? text, out TEnum value) where TEnum : struct, Enum
    {
        var name = Enum.GetNames<TEnum>().FirstOrDefault(n => string.Equals(n, text?.Trim(), StringComparison.OrdinalIgnoreCase));
        value = name is null ? default : Enum.Parse<TEnum>(name);
        return name is not null;
    }

    private static DeliveryResponse ToResponse(DeliveryView v)
    {
        var r = v.Request;
        return new DeliveryResponse(
            r.Id, r.TerritoryId, r.Pickup, r.Dropoff, r.Description, r.Size.ToString(), r.FeeCents, r.Status.ToString(),
            new DeliveryPersonResponse(r.RequesterUserId, v.RequesterName),
            r.CourierUserId is { } c ? new DeliveryPersonResponse(c, v.CourierName ?? string.Empty) : null,
            v.CourierVehicle?.ToString(), v.IsRequester, v.IsCourier, r.CreatedAtUtc, r.AcceptedAtUtc, r.PickedUpAtUtc, r.DeliveredAtUtc);
    }
}
