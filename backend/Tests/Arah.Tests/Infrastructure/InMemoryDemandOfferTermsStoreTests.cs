using Arah.Domain.Demands;
using Arah.Infrastructure.Shared.InMemory;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>O armazenamento em memória segue a regra do Postgres (AC-F65-6): horário só entra em oferta aberta.</summary>
public sealed class InMemoryDemandOfferTermsStoreTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly WeeklySlot Monday = new(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0));

    [Fact]
    public async Task SlotsArrivingAfterTheAccountIsRetired_LeaveNothingBehind()
    {
        var shared = new InMemorySharedStore();
        var (demands, terms) = (new InMemoryDemandRepository(shared), new InMemoryDemandOfferTermsStore(shared));
        var offer = new Demand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DemandKind.Service, "Aula de violão", "", null, null, null,
            DemandVisibility.Public, DemandStatus.Active, null, Now, Now, DemandDirection.Offer);
        await demands.AddAsync(offer, Ct);

        Assert.False(await terms.TrySetWeeklySlotsAsync(offer.Id, Guid.NewGuid(), [Monday], Now, Ct));
        Assert.True(await terms.TrySetWeeklySlotsAsync(offer.Id, offer.CreatedByUserId, [Monday], Now, Ct));
        // A exclusão da conta: cancela o que está aberto e depois apaga as condições.
        Assert.True(await demands.TryChangeStatusAsync(offer.Id, [DemandStatus.Active], DemandStatus.Cancelled, null, Now, Ct));
        await terms.DeleteByOwnerAsync(offer.CreatedByUserId, Ct);

        Assert.False(await terms.TrySetWeeklySlotsAsync(offer.Id, offer.CreatedByUserId, [Monday], Now, Ct));
        Assert.Empty(await terms.ListByOwnerAsync(offer.CreatedByUserId, Ct));
    }
}
