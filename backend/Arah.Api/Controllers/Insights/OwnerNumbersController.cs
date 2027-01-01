using Arah.Api.Contracts.Insights;
using Arah.Api.Security;
using Arah.Application.Services.Insights;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>Números do mês para quem vende ou hospeda no território. Cada pessoa só recebe os seus.</summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/my-numbers")]
[Produces("application/json")]
[Tags("Owner Numbers")]
public sealed class OwnerNumbersController : ControllerBase
{
    private readonly OwnerNumbersService _numbers;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public OwnerNumbersController(OwnerNumbersService numbers, CurrentUserAccessor currentUserAccessor)
    {
        _numbers = numbers;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>O mês em curso e o mês passado inteiro: vendas da minha loja e estadias nas minhas hospedagens.</summary>
    [HttpGet]
    [EnableRateLimiting("read")]
    [ProducesResponseType(typeof(OwnerNumbersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<OwnerNumbersResponse>> Get([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();

        var numbers = await _numbers.GetAsync(userContext.User.Id, territoryId, DateTime.UtcNow, cancellationToken);
        return Ok(new OwnerNumbersResponse(numbers.Month, ToResponse(numbers.Store), ToResponse(numbers.Stays)));
    }

    private static StoreNumbersResponse? ToResponse(MonthPair<StoreMonth>? store) =>
        store is null ? null : new StoreNumbersResponse(ToResponse(store.Current), ToResponse(store.Previous));

    private static StoreMonthResponse ToResponse(StoreMonth month) => new(month.Sales, month.SoldAmount, month.Currency);

    private static StayNumbersResponse? ToResponse(StayNumbers? stays) =>
        stays is null ? null : new StayNumbersResponse(ToResponse(stays.Months.Current), ToResponse(stays.Months.Previous), stays.WaitingReply);

    private static StayMonthResponse ToResponse(StayMonth month) => new(month.Stays, month.Nights, month.AgreedCents);
}
