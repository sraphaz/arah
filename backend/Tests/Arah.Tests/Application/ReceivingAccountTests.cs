using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Application.Services.Payments;
using Arah.Domain.Financial;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Payments;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Domain;
using Moq;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// "Receber pelo Arah" (FASE7): CPF/CNPJ e chave Pix validados, conta aberta no provedor (simulado),
/// provedor fora do ar não perde os dados e os repasses só saem para conta ativa.
/// </summary>
public sealed class ReceivingAccountTests
{
    private const string Cpf = "52998224725";
    private const string Cnpj = "11222333000181";

    [Theory]
    [InlineData("529.982.247-25", true)]
    [InlineData("52998224724", false)]
    [InlineData("11111111111", false)]
    [InlineData("123", false)]
    public void Cpf_CheckDigits(string text, bool valid) =>
        Assert.Equal(valid, BrazilianDocument.IsValidCpf(BrazilianDocument.Digits(text)));

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("11222333000182", false)]
    [InlineData("00000000000000", false)]
    public void Cnpj_CheckDigits(string text, bool valid) =>
        Assert.Equal(valid, BrazilianDocument.IsValidCnpj(BrazilianDocument.Digits(text)));

    [Theory]
    [InlineData(PixKeyType.Email, " Ana@Exemplo.COM ", "ana@exemplo.com")]
    [InlineData(PixKeyType.Phone, "(11) 98765-4321", "+5511987654321")]
    [InlineData(PixKeyType.Phone, "+55 11 98765-4321", "+5511987654321")]
    [InlineData(PixKeyType.Cpf, "529.982.247-25", Cpf)]
    [InlineData(PixKeyType.Random, "1F0E2C3A-1B2C-4D5E-8F90-123456789ABC", "1f0e2c3a-1b2c-4d5e-8f90-123456789abc")]
    [InlineData(PixKeyType.Email, "sem-arroba", null)]
    [InlineData(PixKeyType.Phone, "1234", null)]
    [InlineData(PixKeyType.Cnpj, Cpf, null)]
    [InlineData(PixKeyType.Random, "não-é-uuid", null)]
    public void PixKey_IsNormalized_OrRejected(PixKeyType type, string key, string? expected) =>
        Assert.Equal(expected, ReceivingAccount.NormalizePixKey(type, key));

    private sealed class FlakyProvider : IReceivingAccountProvider
    {
        public int Calls { get; private set; }
        public bool Fail { get; set; }

        public Task<ReceivingAccountProviderResult> RegisterAsync(ReceivingAccountRegistration registration, CancellationToken cancellationToken)
        {
            Calls++;
            if (Fail) throw new HttpRequestException("down");
            return Task.FromResult(new ReceivingAccountProviderResult(
                registration.ExistingProviderAccountId ?? $"acc_{Calls}", ReceivingAccountStatus.Active, null));
        }
    }

    private static async Task<(ReceivingAccountService Service, FlakyProvider Provider, InMemoryReceivingAccountRepository Repo, Guid UserId)> CreateAsync()
    {
        var shared = new InMemorySharedStore();
        var users = new InMemoryUserRepository(shared);
        var userId = Guid.NewGuid();
        await users.AddAsync(new User(userId, "Dona Marta", "marta@exemplo.com", Cpf, null, null, null, "google", "ext-1", DateTime.UtcNow), CancellationToken.None);
        var repo = new InMemoryReceivingAccountRepository(shared);
        var provider = new FlakyProvider();
        return (new ReceivingAccountService(repo, provider, users, new InMemoryUnitOfWork()), provider, repo, userId);
    }

    [Fact]
    public async Task Save_ValidatesThenOpensTheAccount_AndOnlyCallsTheProviderWhenSomethingChanges()
    {
        var (service, provider, _, userId) = await CreateAsync();

        var invalid = await service.SaveAsync(userId,
            new ReceivingAccountInput("Dona Marta", ReceivingDocumentType.Cpf, "529.982.247-24", PixKeyType.Email, "marta@exemplo.com"),
            CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, invalid.Error);
        Assert.Equal(0, provider.Calls);

        var saved = await service.SaveAsync(userId,
            new ReceivingAccountInput("Dona Marta", ReceivingDocumentType.Cpf, "529.982.247-25", PixKeyType.Phone, "(11) 98765-4321"),
            CancellationToken.None);
        Assert.True(saved.IsSuccess, saved.Message);
        Assert.True(saved.Value!.IsActive);
        Assert.Equal("acc_1", saved.Value.ProviderAccountId);
        Assert.Equal("+5511987654321", saved.Value.PixKey);

        // Mesmos dados: nada a pedir ao provedor.
        await service.SaveAsync(userId,
            new ReceivingAccountInput("Dona Marta", ReceivingDocumentType.Cpf, Cpf, PixKeyType.Phone, "11987654321"),
            CancellationToken.None);
        Assert.Equal(1, provider.Calls);

        // Outra chave Pix, mesmo documento: mesma conta no provedor, atualizada.
        var newKey = await service.SaveAsync(userId,
            new ReceivingAccountInput("Dona Marta", ReceivingDocumentType.Cpf, Cpf, PixKeyType.Email, "marta@exemplo.com"),
            CancellationToken.None);
        Assert.Equal(2, provider.Calls);
        Assert.Equal("acc_1", newKey.Value!.ProviderAccountId);

        // Passou a receber como empresa: outro documento, outra conta.
        var company = await service.SaveAsync(userId,
            new ReceivingAccountInput("Pousada da Marta", ReceivingDocumentType.Cnpj, Cnpj, PixKeyType.Cnpj, Cnpj),
            CancellationToken.None);
        Assert.Equal("acc_3", company.Value!.ProviderAccountId);
    }

    [Fact]
    public async Task ProviderDown_KeepsTheData_InReview_AndTheNextSaveRetries()
    {
        var (service, provider, repo, userId) = await CreateAsync();
        provider.Fail = true;

        var saved = await service.SaveAsync(userId,
            new ReceivingAccountInput("Dona Marta", ReceivingDocumentType.Cpf, Cpf, PixKeyType.Cpf, Cpf),
            CancellationToken.None);
        Assert.True(saved.IsSuccess);
        Assert.Equal(ReceivingAccountStatus.Pending, saved.Value!.Status);
        Assert.False(saved.Value.IsActive);
        Assert.NotNull(await repo.GetByUserAsync(userId, CancellationToken.None));

        provider.Fail = false;
        var retried = await service.SaveAsync(userId,
            new ReceivingAccountInput("Dona Marta", ReceivingDocumentType.Cpf, Cpf, PixKeyType.Cpf, Cpf),
            CancellationToken.None);
        Assert.True(retried.Value!.IsActive);
    }

    [Fact]
    public async Task PendingProvider_NeverPretendsTheAccountReceives()
    {
        var result = await new PendingReceivingAccountProvider().RegisterAsync(
            new ReceivingAccountRegistration(Guid.NewGuid(), "Dona Marta", ReceivingDocumentType.Cpf, Cpf, PixKeyType.Cpf, Cpf, null, null),
            CancellationToken.None);
        Assert.Equal(ReceivingAccountStatus.Pending, result.Status);
        Assert.Null(result.ProviderAccountId);
    }

    [Fact]
    public async Task Payout_WaitsWithoutAnActiveAccount_AndGoesToTheProviderAccountWhenThereIsOne()
    {
        var data = new InMemoryDataStore();
        var shared = new InMemorySharedStore();
        var accounts = new InMemoryReceivingAccountRepository(shared);
        var gateway = new Mock<IPayoutGateway>();
        gateway.Setup(g => g.CreatePayoutAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<PayoutResult>.Failure("stop here"));
        var payoutConfigs = new InMemoryTerritoryPayoutConfigRepository(data);
        var transactions = new InMemorySellerTransactionRepository(data);
        var service = new SellerPayoutService(
            new InMemoryCheckoutRepository(data), new InMemoryStoreRepository(data), transactions,
            new InMemorySellerBalanceRepository(data), new InMemoryFinancialTransactionRepository(data),
            new InMemoryTransactionStatusHistoryRepository(data), new InMemoryPlatformRevenueTransactionRepository(data),
            new InMemoryPlatformFinancialBalanceRepository(data), new InMemoryPlatformExpenseTransactionRepository(data),
            payoutConfigs, gateway.Object, new InMemoryAuditLogger(data), new InMemoryUnitOfWork(), accounts);

        var territoryId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        await payoutConfigs.AddAsync(
            new TerritoryPayoutConfig(Guid.NewGuid(), territoryId, 0, 100, null, PayoutFrequency.Daily, true, false, "BRL"),
            CancellationToken.None);
        var transaction = new SellerTransaction(Guid.NewGuid(), territoryId, Guid.NewGuid(), Guid.NewGuid(), sellerId, 10000, 500, "BRL");
        transaction.MarkAsReadyForPayout();
        await transactions.AddAsync(transaction, CancellationToken.None);

        var withoutAccount = await service.ProcessPendingPayoutsAsync(territoryId, Guid.NewGuid(), CancellationToken.None);
        Assert.Equal(0, withoutAccount.Value);
        gateway.Verify(g => g.CreatePayoutAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<Dictionary<string, string>?>(), It.IsAny<CancellationToken>()), Times.Never);

        var now = DateTime.UtcNow;
        await accounts.AddAsync(new ReceivingAccount(Guid.NewGuid(), sellerId, "Dona Marta", ReceivingDocumentType.Cpf, Cpf,
            PixKeyType.Cpf, Cpf, ReceivingAccountStatus.Active, "acc_marta", null, now, now), CancellationToken.None);

        await service.ProcessPendingPayoutsAsync(territoryId, Guid.NewGuid(), CancellationToken.None);
        gateway.Verify(g => g.CreatePayoutAsync(9500, "BRL", "acc_marta", It.IsAny<string>(),
            It.IsAny<Dictionary<string, string>?>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
