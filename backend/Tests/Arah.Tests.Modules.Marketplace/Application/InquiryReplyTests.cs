using Arah.Application.Services;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.Shared.TestHelpers;
using Xunit;

namespace Arah.Tests.Modules.Marketplace.Application;

/// <summary>
/// Dono da loja responde perguntas sobre os itens; ninguém mais responde.
/// </summary>
public sealed class InquiryReplyTests
{
    private sealed record Setup(InquiryService Service, InMemoryDataStore Data, ItemInquiry Inquiry, Guid Owner);

    private static async Task<Setup> CreateAsync()
    {
        var ds = new InMemoryDataStore();
        var flags = new InMemoryFeatureFlagService();
        var guard = new TerritoryFeatureFlagGuard(
            new FeatureFlagCacheService(flags, CacheTestHelper.CreateDistributedCacheService()));
        var inquiries = new InMemoryInquiryRepository(ds);
        var stores = new InMemoryStoreRepository(ds);
        var service = new InquiryService(inquiries, new InMemoryStoreItemRepository(ds), stores, guard, new InMemoryUnitOfWork());

        var owner = Guid.NewGuid();
        var territory = Guid.NewGuid();
        var store = new Store(
            Guid.NewGuid(), territory, owner, "Peixaria", "Peixe fresco", StoreStatus.Active, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow);
        await stores.AddAsync(store, CancellationToken.None);

        var inquiry = new ItemInquiry(
            Guid.NewGuid(), territory, Guid.NewGuid(), store.Id, Guid.NewGuid(),
            "Tem robalo amanhã?", InquiryStatus.Open, null, DateTime.UtcNow);
        await inquiries.AddAsync(inquiry, CancellationToken.None);
        return new Setup(service, ds, inquiry, owner);
    }

    [Fact]
    public async Task Owner_Replies_AndCanCorrectTheReply()
    {
        var s = await CreateAsync();

        var first = await s.Service.ReplyAsync(s.Inquiry.Id, s.Owner, "  Tem sim, chega às 7h.  ", CancellationToken.None);
        Assert.Null(first.Error);
        Assert.Equal("Tem sim, chega às 7h.", first.Inquiry!.ReplyMessage);
        Assert.NotNull(first.Inquiry.RepliedAtUtc);

        var corrected = await s.Service.ReplyAsync(s.Inquiry.Id, s.Owner, "Chega às 8h.", CancellationToken.None);
        Assert.Equal("Chega às 8h.", corrected.Inquiry!.ReplyMessage);
        // Responder não fecha a pergunta.
        Assert.Equal(InquiryStatus.Open, corrected.Inquiry.Status);
    }

    [Fact]
    public async Task SomeoneElse_IsForbidden()
    {
        var s = await CreateAsync();

        var result = await s.Service.ReplyAsync(s.Inquiry.Id, Guid.NewGuid(), "Tem sim", CancellationToken.None);

        Assert.True(result.Forbidden);
        Assert.Null(s.Inquiry.ReplyMessage);
    }

    [Fact]
    public async Task EmptyOrTooLong_IsInvalid_AndUnknownIsNotFound()
    {
        var s = await CreateAsync();

        Assert.NotNull((await s.Service.ReplyAsync(s.Inquiry.Id, s.Owner, "   ", CancellationToken.None)).Error);
        Assert.NotNull((await s.Service.ReplyAsync(s.Inquiry.Id, s.Owner, new string('x', 1001), CancellationToken.None)).Error);
        Assert.True((await s.Service.ReplyAsync(Guid.NewGuid(), s.Owner, "Oi", CancellationToken.None)).NotFound);
    }
}
