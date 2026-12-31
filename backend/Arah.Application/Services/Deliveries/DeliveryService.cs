using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Domain.Deliveries;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Dados para pedir uma entrega.</summary>
public sealed record CreateDeliveryInput(
    Guid TerritoryId,
    string Pickup,
    string Dropoff,
    string Description,
    DeliverySize Size,
    long? FeeCents);

/// <summary>Quais pedidos listar: os que fiz, os abertos (para entregar) ou os que aceitei.</summary>
public enum DeliveryScope
{
    Mine,
    Open,
    Courier
}

/// <summary>Um pedido de entrega com os nomes e o que a pessoa que olha pode fazer.</summary>
public sealed record DeliveryView(
    DeliveryRequest Request,
    string RequesterName,
    string? CourierName,
    bool IsRequester,
    bool IsCourier,
    CourierVehicle? CourierVehicle);

public sealed record DeliveryPage(IReadOnlyList<DeliveryView> Items, bool HasMore);

/// <summary>
/// Entregas entre vizinhos (FASE21, 1ª entrega). Moradores se cadastram como entregadores; qualquer
/// membro pede uma entrega (de onde, para onde, o quê, quanto paga). Um entregador disponível aceita,
/// retira e entrega; quem pediu acompanha e pode cancelar até a retirada. O pagamento ainda é combinado
/// entre os dois (o valor fica registrado). Durante a corrida, o entregador pode mostrar onde está a quem
/// pediu. Rotas otimizadas e pagamento pelo app ficam para depois.
/// </summary>
public sealed class DeliveryService
{
    public const int MaxPageSize = 50;

    /// <summary>Quantos entregadores, no máximo, são avisados de um pedido novo.</summary>
    public const int MaxNotifiedCouriers = 50;

    private const int ScanBatchSize = 100;
    private const int MaxOffset = 5_000;

    private readonly IDeliveryRepository _deliveries;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IUserBlockRepository _blocks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;

    public DeliveryService(
        IDeliveryRepository deliveries,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUserBlockRepository blocks,
        IUnitOfWork unitOfWork,
        IEventBus eventBus)
    {
        _deliveries = deliveries;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _blocks = blocks;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
    }

    public Task<CourierProfile?> GetCourierAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        _deliveries.GetCourierAsync(territoryId, userId, cancellationToken);

    /// <summary>Cadastra ou atualiza como entregador (só moradores).</summary>
    public async Task<CommunityResult<CourierProfile>> SetCourierAsync(
        Guid userId,
        Guid territoryId,
        CourierVehicle vehicle,
        bool isAvailable,
        CancellationToken cancellationToken)
    {
        if (!await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken))
            return CommunityResult<CourierProfile>.Fail(CommunityError.Forbidden, "Only residents can deliver.");
        if (!Enum.IsDefined(vehicle))
            return CommunityResult<CourierProfile>.Fail(CommunityError.Invalid, "Invalid vehicle.");

        var now = DateTime.UtcNow;
        var courier = await _deliveries.GetCourierAsync(territoryId, userId, cancellationToken);
        if (courier is null)
        {
            courier = new CourierProfile(Guid.NewGuid(), territoryId, userId, vehicle, isAvailable, now, now);
            await _deliveries.AddCourierAsync(courier, cancellationToken);
        }
        else
        {
            courier.Update(vehicle, isAvailable, now);
            await _deliveries.UpdateCourierAsync(courier, cancellationToken);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<CourierProfile>.Ok(courier);
    }

    /// <summary>Pede uma entrega (membros do território). Os entregadores disponíveis são avisados.</summary>
    public async Task<CommunityResult<DeliveryView>> CreateAsync(Guid userId, CreateDeliveryInput input, CancellationToken cancellationToken)
    {
        if (await _memberships.GetByUserAndTerritoryAsync(userId, input.TerritoryId, cancellationToken) is null)
            return CommunityResult<DeliveryView>.Fail(CommunityError.Forbidden, "Join the territory to request a delivery.");

        DeliveryRequest request;
        try
        {
            var now = DateTime.UtcNow;
            request = new DeliveryRequest(
                Guid.NewGuid(), input.TerritoryId, userId, input.Pickup, input.Dropoff, input.Description, input.Size,
                input.FeeCents, DeliveryStatus.Open, null, now, now);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<DeliveryView>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _deliveries.AddRequestAsync(request, cancellationToken);

        // Avisa quem está disponível e consegue levar (coisa grande só de carro), menos quem pediu
        // e quem foi bloqueado por quem pediu.
        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        var couriers = await _deliveries.ListAvailableCouriersAsync(input.TerritoryId, MaxNotifiedCouriers, cancellationToken);
        foreach (var courier in couriers.Where(c => c.UserId != userId && !blocked.Contains(c.UserId) && c.CanCarry(request.Size)))
        {
            if (await _accessEvaluator.IsResidentAsync(courier.UserId, input.TerritoryId, cancellationToken))
                await NotifyAsync(courier.UserId, DeliveryNotificationKind.NewRequest, request, cancellationToken);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<DeliveryView>.Ok(await ViewAsync(userId, request, cancellationToken));
    }

    public async Task<DeliveryPage> ListAsync(
        Guid userId,
        Guid territoryId,
        DeliveryScope scope,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is null)
            return new DeliveryPage(Array.Empty<DeliveryView>(), false);

        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = (Math.Clamp(pageNumber, 1, 1_000) - 1) * size;
        if (skip > MaxOffset)
            return new DeliveryPage(Array.Empty<DeliveryView>(), false);
        var items = scope switch
        {
            DeliveryScope.Mine => await _deliveries.ListByRequesterAsync(territoryId, userId, skip, size + 1, cancellationToken),
            DeliveryScope.Courier => await _deliveries.ListByCourierAsync(territoryId, userId, skip, size + 1, cancellationToken),
            _ => await OpenForAsync(userId, territoryId, skip, size + 1, cancellationToken)
        };

        var page = items.Take(size).ToList();
        return new DeliveryPage(await ViewsAsync(userId, page, cancellationToken), items.Count > size);
    }

    /// <summary>
    /// Abertos que a pessoa pode pegar: sem os dela e sem os de quem a bloqueou. O bloqueio é filtrado
    /// antes de paginar (lendo em lotes), para que um pedido escondido não ocupe lugar na página nem
    /// esconda a próxima.
    /// </summary>
    private async Task<IReadOnlyList<DeliveryRequest>> OpenForAsync(Guid userId, Guid territoryId, int skip, int take, CancellationToken cancellationToken)
    {
        var needed = skip + take;
        var visible = new List<DeliveryRequest>();
        var hidden = new Dictionary<Guid, bool>();
        var rawOffset = 0;
        while (visible.Count < needed && rawOffset <= MaxOffset)
        {
            var batch = await _deliveries.ListOpenAsync(territoryId, userId, rawOffset, ScanBatchSize, cancellationToken);
            rawOffset += batch.Count;
            foreach (var request in batch)
            {
                if (!hidden.TryGetValue(request.RequesterUserId, out var blocked))
                {
                    blocked = await _blocks.ExistsAsync(request.RequesterUserId, userId, cancellationToken);
                    hidden[request.RequesterUserId] = blocked;
                }

                if (!blocked) visible.Add(request);
            }

            if (batch.Count < ScanBatchSize) break;
        }

        return visible.Skip(skip).Take(take).ToList();
    }

    /// <summary>Quem pediu e o entregador veem sempre; os outros membros, só enquanto está aberto.</summary>
    public async Task<CommunityResult<DeliveryView>> GetAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _deliveries.GetRequestAsync(requestId, cancellationToken);
        if (request is null || !await CanSeeAsync(userId, request, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.NotFound, "Delivery not found.");
        return CommunityResult<DeliveryView>.Ok(await ViewAsync(userId, request, cancellationToken));
    }

    /// <summary>Um entregador disponível aceita; de dois ao mesmo tempo, um perde com 409.</summary>
    public async Task<CommunityResult<DeliveryView>> AcceptAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _deliveries.GetRequestAsync(requestId, cancellationToken);
        if (request is null || !await CanSeeAsync(userId, request, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.NotFound, "Delivery not found.");
        if (request.RequesterUserId == userId)
            return CommunityResult<DeliveryView>.Fail(CommunityError.Forbidden, "You cannot deliver your own request.");

        var courier = await _deliveries.GetCourierAsync(request.TerritoryId, userId, cancellationToken);
        if (courier is null || !courier.IsAvailable)
            return CommunityResult<DeliveryView>.Fail(CommunityError.Forbidden, "Sign up as an available courier first.");
        // A residência é conferida agora, não só no cadastro: quem mudou de território deixa de entregar aqui.
        if (!await _accessEvaluator.IsResidentAsync(userId, request.TerritoryId, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.Forbidden, "Only residents can deliver.");
        if (!courier.CanCarry(request.Size))
            return CommunityResult<DeliveryView>.Fail(CommunityError.Invalid, "Large deliveries need a car.");
        if (await _blocks.ExistsAsync(request.RequesterUserId, userId, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.NotFound, "Delivery not found.");

        if (!await _deliveries.TryAcceptAsync(requestId, userId, DateTime.UtcNow, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.Conflict, "Someone else took this delivery, or it was cancelled.");

        return await AfterAsync(userId, requestId, request.RequesterUserId, DeliveryNotificationKind.Accepted, cancellationToken);
    }

    /// <summary>O entregador retirou.</summary>
    public Task<CommunityResult<DeliveryView>> PickUpAsync(Guid userId, Guid requestId, CancellationToken cancellationToken) =>
        CourierMoveAsync(userId, requestId, DeliveryStatus.Accepted, DeliveryStatus.PickedUp, DeliveryNotificationKind.PickedUp, cancellationToken);

    /// <summary>O entregador entregou.</summary>
    public Task<CommunityResult<DeliveryView>> DeliverAsync(Guid userId, Guid requestId, CancellationToken cancellationToken) =>
        CourierMoveAsync(userId, requestId, DeliveryStatus.PickedUp, DeliveryStatus.Delivered, DeliveryNotificationKind.Delivered, cancellationToken);

    /// <summary>O entregador desiste antes de retirar: o pedido volta a ficar aberto.</summary>
    public Task<CommunityResult<DeliveryView>> ReleaseAsync(Guid userId, Guid requestId, CancellationToken cancellationToken) =>
        CourierMoveAsync(userId, requestId, DeliveryStatus.Accepted, DeliveryStatus.Open, DeliveryNotificationKind.Released, cancellationToken);

    /// <summary>Quem pediu cancela antes da retirada; o entregador (se havia) é avisado.</summary>
    public async Task<CommunityResult<DeliveryView>> CancelAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _deliveries.GetRequestAsync(requestId, cancellationToken);
        if (request is null || !await CanSeeAsync(userId, request, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.NotFound, "Delivery not found.");
        if (request.RequesterUserId != userId)
            return CommunityResult<DeliveryView>.Fail(CommunityError.Forbidden, "Only who requested can cancel.");

        if (!await _deliveries.TryMoveAsync(
                requestId, new[] { DeliveryStatus.Open, DeliveryStatus.Accepted }, DeliveryStatus.Cancelled, null, DateTime.UtcNow, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.Conflict, "After pickup the delivery can no longer be cancelled.");

        var current = await _deliveries.GetRequestAsync(requestId, cancellationToken);
        if (current?.CourierUserId is { } courierId)
            await NotifyAsync(courierId, DeliveryNotificationKind.Cancelled, current, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<DeliveryView>.Ok(await ViewAsync(userId, current!, cancellationToken));
    }

    /// <summary>
    /// O entregador mostra onde está. Só durante a corrida, e só a última posição fica guardada. Não avisa ninguém.
    /// </summary>
    public async Task<CommunityResult<CourierLocation?>> ShareLocationAsync(
        Guid userId,
        Guid requestId,
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        CourierLocation location;
        try
        {
            location = new CourierLocation(latitude, longitude, DateTime.UtcNow);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<CourierLocation?>.Fail(CommunityError.Invalid, ex.Message);
        }

        return await SetLocationAsync(userId, requestId, location, cancellationToken);
    }

    /// <summary>O entregador para de mostrar onde está: a última posição é apagada na hora.</summary>
    public Task<CommunityResult<CourierLocation?>> StopSharingLocationAsync(Guid userId, Guid requestId, CancellationToken cancellationToken) =>
        SetLocationAsync(userId, requestId, null, cancellationToken);

    /// <summary>
    /// Onde o entregador estava por último, ou null se ele não mostra. Só para quem pediu, e só durante a corrida.
    /// </summary>
    public async Task<CommunityResult<CourierLocation?>> GetCourierLocationAsync(Guid userId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _deliveries.GetRequestAsync(requestId, cancellationToken);
        if (request is null || request.RequesterUserId != userId)
            return CommunityResult<CourierLocation?>.Fail(CommunityError.NotFound, "Delivery not found.");
        return CommunityResult<CourierLocation?>.Ok(
            request.IsUnderWay ? await _deliveries.GetCourierLocationAsync(requestId, cancellationToken) : null);
    }

    private async Task<CommunityResult<CourierLocation?>> SetLocationAsync(
        Guid userId,
        Guid requestId,
        CourierLocation? location,
        CancellationToken cancellationToken)
    {
        var request = await _deliveries.GetRequestAsync(requestId, cancellationToken);
        if (request is null || request.CourierUserId != userId)
            return CommunityResult<CourierLocation?>.Fail(CommunityError.NotFound, "Delivery not found.");
        return await _deliveries.TrySetCourierLocationAsync(requestId, userId, location, cancellationToken)
            ? CommunityResult<CourierLocation?>.Ok(location)
            : CommunityResult<CourierLocation?>.Fail(CommunityError.Conflict, "The delivery is not under way anymore.");
    }

    private async Task<CommunityResult<DeliveryView>> CourierMoveAsync(
        Guid userId,
        Guid requestId,
        DeliveryStatus from,
        DeliveryStatus to,
        DeliveryNotificationKind notice,
        CancellationToken cancellationToken)
    {
        var request = await _deliveries.GetRequestAsync(requestId, cancellationToken);
        if (request is null || !await CanSeeAsync(userId, request, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.NotFound, "Delivery not found.");
        if (request.CourierUserId != userId)
            return CommunityResult<DeliveryView>.Fail(CommunityError.Forbidden, "Only the courier can do this.");
        if (!await _deliveries.TryMoveAsync(requestId, new[] { from }, to, userId, DateTime.UtcNow, cancellationToken))
            return CommunityResult<DeliveryView>.Fail(CommunityError.Conflict, "The delivery is not at this step anymore.");

        return await AfterAsync(userId, requestId, request.RequesterUserId, notice, cancellationToken);
    }

    private async Task<CommunityResult<DeliveryView>> AfterAsync(
        Guid userId,
        Guid requestId,
        Guid recipient,
        DeliveryNotificationKind notice,
        CancellationToken cancellationToken)
    {
        var current = (await _deliveries.GetRequestAsync(requestId, cancellationToken))!;
        await NotifyAsync(recipient, notice, current, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<DeliveryView>.Ok(await ViewAsync(userId, current, cancellationToken));
    }

    private async Task<bool> CanSeeAsync(Guid userId, DeliveryRequest request, CancellationToken cancellationToken)
    {
        if (request.RequesterUserId == userId || request.CourierUserId == userId) return true;
        return request.Status == DeliveryStatus.Open &&
               await _memberships.GetByUserAndTerritoryAsync(userId, request.TerritoryId, cancellationToken) is not null &&
               !await _blocks.ExistsAsync(request.RequesterUserId, userId, cancellationToken);
    }

    private async Task<DeliveryView> ViewAsync(Guid userId, DeliveryRequest request, CancellationToken cancellationToken) =>
        (await ViewsAsync(userId, new[] { request }, cancellationToken))[0];

    private async Task<IReadOnlyList<DeliveryView>> ViewsAsync(Guid userId, IReadOnlyList<DeliveryRequest> requests, CancellationToken cancellationToken)
    {
        if (requests.Count == 0) return Array.Empty<DeliveryView>();
        var ids = requests.Select(r => r.RequesterUserId)
            .Concat(requests.Where(r => r.CourierUserId.HasValue).Select(r => r.CourierUserId!.Value))
            .Distinct()
            .ToList();
        var names = (await _users.ListByIdsAsync(ids, cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
        var views = new List<DeliveryView>(requests.Count);
        foreach (var r in requests)
        {
            CourierVehicle? vehicle = null;
            if (r.CourierUserId is { } courierId)
                vehicle = (await _deliveries.GetCourierAsync(r.TerritoryId, courierId, cancellationToken))?.Vehicle;
            views.Add(new DeliveryView(
                r,
                names.GetValueOrDefault(r.RequesterUserId) ?? string.Empty,
                r.CourierUserId is { } c ? names.GetValueOrDefault(c) : null,
                r.RequesterUserId == userId,
                r.CourierUserId == userId,
                vehicle));
        }

        return views;
    }

    private Task NotifyAsync(Guid recipient, DeliveryNotificationKind kind, DeliveryRequest request, CancellationToken cancellationToken) =>
        _eventBus.PublishAsync(
            new DeliveryNotificationEvent(recipient, kind, request.Id, request.TerritoryId, request.Pickup, request.Dropoff, DateTime.UtcNow),
            cancellationToken);
}
