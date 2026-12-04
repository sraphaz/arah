using Arah.Application.Interfaces;
using Arah.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// O gateway do Mercado Pago ainda não aplica desconto: cupom é recusado em vez de cobrar o preço cheio.
/// </summary>
public sealed class MercadoPagoSubscriptionCouponTests
{
    [Fact]
    public async Task CreateSubscriptionAsync_WithCoupon_IsRejected()
    {
        var plans = new Mock<ISubscriptionPlanRepository>(MockBehavior.Strict);
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var service = new MercadoPagoSubscriptionService(
            new ConfigurationBuilder().Build(),
            NullLogger<MercadoPagoSubscriptionService>.Instance,
            plans.Object,
            users.Object);

        var result = await service.CreateSubscriptionAsync(Guid.NewGuid(), Guid.NewGuid(), "BEMVINDO10", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("Coupons are not supported", result.Error);
    }
}
