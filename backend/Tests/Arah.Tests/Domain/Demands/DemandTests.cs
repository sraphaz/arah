using Arah.Domain.Demands;
using Xunit;

namespace Arah.Tests.Domain.Demands;

public sealed class DemandTests
{
    [Fact] // AC-F19-4
    public void OnlyWhoAskedAndWhoOffered_SeeAnOffer()
    {
        var (creator, offerer) = (Guid.NewGuid(), Guid.NewGuid());
        var demand = DemandFrom(creator);
        var offer = OfferTo(demand, offerer);

        Assert.True(demand.IsOfferVisibleTo(offer, creator));
        Assert.True(demand.IsOfferVisibleTo(offer, offerer));
        Assert.False(demand.IsOfferVisibleTo(offer, Guid.NewGuid()));

        // Oferta de outro pedido: nem para quem fez este.
        Assert.False(demand.IsOfferVisibleTo(OfferTo(DemandFrom(Guid.NewGuid()), offerer), creator));
    }

    private static Demand DemandFrom(Guid creator) => new(
        Guid.NewGuid(), Guid.NewGuid(), creator, DemandKind.Item, "Escada", "", null, null, null,
        DemandVisibility.Public, DemandStatus.Active, null, DateTime.UtcNow, DateTime.UtcNow);

    private static DemandOffer OfferTo(Demand demand, Guid offerer) => new(
        Guid.NewGuid(), demand.Id, offerer, "Empresto a minha", null, null, DemandOfferStatus.Pending, DateTime.UtcNow, DateTime.UtcNow);
}
