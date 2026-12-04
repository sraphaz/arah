using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.InMemory;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>O adaptador liga o checkout que já existe a qualquer provedor, sem nada específico de um deles.</summary>
public sealed class ProviderPaymentGatewayTests
{
    private sealed class FakeProvider : IPaymentProvider
    {
        public ChargeRequest? LastRequest { get; private set; }
        public ChargeStatus Status { get; set; } = ChargeStatus.Pending;

        public string Name => "fake";

        public Task<OperationResult<ProviderCharge>> CreateChargeAsync(ChargeRequest request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(OperationResult<ProviderCharge>.Success(
                new ProviderCharge("ch_1", request.Reference, ChargeStatus.Pending, request.AmountCents, "pix-code", "png", null, null, null)));
        }

        public Task<OperationResult<ProviderCharge>> GetChargeAsync(string providerChargeId, CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<ProviderCharge>.Success(
                new ProviderCharge(providerChargeId, Guid.Empty, Status, 100, null, null, null, Status == ChargeStatus.Paid ? DateTime.UtcNow : null, null)));

        public Task<OperationResult<ProviderCharge>> RefundAsync(string providerChargeId, long? amountCents, string? reason, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public PaymentWebhookEvent ParseWebhook(IReadOnlyDictionary<string, string> headers, string body) => PaymentWebhookEvent.Rejected;
    }

    private static async Task<(ProviderPaymentGateway Gateway, FakeProvider Provider, Guid WithCpf, Guid WithoutCpf)> CreateAsync()
    {
        var store = new InMemorySharedStore();
        var users = new InMemoryUserRepository(store);
        var withCpf = new User(Guid.NewGuid(), "Ana Ribeiro", "ana@example.com", "12345678909", null, null, null, "google", "ana", DateTime.UtcNow);
        var withoutCpf = new User(Guid.NewGuid(), "Bia", "bia@example.com", null, "X1234567", null, null, "google", "bia", DateTime.UtcNow);
        await users.AddAsync(withCpf, CancellationToken.None);
        await users.AddAsync(withoutCpf, CancellationToken.None);
        var provider = new FakeProvider();
        return (new ProviderPaymentGateway(provider, users), provider, withCpf.Id, withoutCpf.Id);
    }

    private static Dictionary<string, string> Payer(Guid id) => new()
    {
        [PaymentMetadata.PayerUserId] = id.ToString(),
        [PaymentMetadata.Description] = "Pedido no Arah"
    };

    [Fact]
    public async Task CreatesThePixCharge_WithThePayerFromTheProfile()
    {
        var (gateway, provider, ana, _) = await CreateAsync();
        var checkout = Guid.NewGuid();

        var result = await gateway.CreatePaymentIntentAsync(checkout, 5_400, "BRL", PaymentMethod.Pix, Payer(ana), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal("ch_1", result.Value!.GatewayPaymentId);
        Assert.Equal("pix-code", result.Value.PixCopyPasteCode);
        Assert.Equal("png", result.Value.PixQrCodePngBase64);
        Assert.Equal(checkout, provider.LastRequest!.Reference);
        Assert.Equal(ChargeMethod.Pix, provider.LastRequest.Method);
        Assert.Equal("12345678909", provider.LastRequest.Payer.CpfCnpj);
        Assert.Equal("Pedido no Arah", provider.LastRequest.Description);
    }

    [Fact]
    public async Task RefusesWithoutCpf_Payer_OrBrl()
    {
        var (gateway, _, ana, bia) = await CreateAsync();
        Assert.Equal("Add your CPF to your profile to pay.",
            (await gateway.CreatePaymentIntentAsync(Guid.NewGuid(), 100, "BRL", PaymentMethod.Pix, Payer(bia), CancellationToken.None)).Error);
        Assert.Equal("Payer is required.",
            (await gateway.CreatePaymentIntentAsync(Guid.NewGuid(), 100, "BRL", PaymentMethod.Pix, null, CancellationToken.None)).Error);
        Assert.Equal("Only BRL is supported.",
            (await gateway.CreatePaymentIntentAsync(Guid.NewGuid(), 100, "USD", PaymentMethod.Pix, Payer(ana), CancellationToken.None)).Error);
    }

    [Theory]
    [InlineData(ChargeStatus.Paid, PaymentIntentStatus.Approved)]
    [InlineData(ChargeStatus.Pending, PaymentIntentStatus.Pending)]
    [InlineData(ChargeStatus.Refunded, PaymentIntentStatus.Canceled)]
    [InlineData(ChargeStatus.Disputed, PaymentIntentStatus.Rejected)]
    public async Task Status_ComesFromTheProvider(ChargeStatus status, PaymentIntentStatus expected)
    {
        var (gateway, provider, _, _) = await CreateAsync();
        provider.Status = status;
        Assert.Equal(expected, (await gateway.GetPaymentStatusAsync("ch_1", CancellationToken.None)).Value!.Status);
    }
}
