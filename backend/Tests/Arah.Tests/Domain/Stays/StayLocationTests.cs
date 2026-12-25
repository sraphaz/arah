using Arah.Application.Common;
using Arah.Application.Models;
using Arah.Domain.Stays;
using Xunit;

namespace Arah.Tests.Domain.Stays;

/// <summary>AC-F18-14 e AC-F18-15: a região que esconde o ponto exato e a área do mapa.</summary>
public sealed class StayLocationTests
{
    [Fact]
    public void Region_AlwaysContainsThePoint_AndIsSpreadAroundIt()
    {
        var distances = Enumerable.Range(0, 500)
            .Select(_ => StayLocation.Mark(-23.7628, -45.6369, 500))
            .Select(l => 1_000 * GeographyHelper.DistanceKm(l.Latitude, l.Longitude, l.RegionLatitude, l.RegionLongitude))
            .ToList();

        // 1% de folga: a conta em graus é aproximada.
        Assert.All(distances, d => Assert.True(d <= 505, $"{d} m"));
        // Por igual no círculo, três de cada quatro centros ficam a mais de metade do raio.
        Assert.True(distances.Count(d => d > 250) > 300, "os centros se juntam perto do ponto");
    }

    [Theory]
    [InlineData(180)]
    [InlineData(-180)]
    public void Region_NextToTheAntimeridian_StaysInTheValidRange(double longitude)
    {
        var regions = Enumerable.Range(0, 200).Select(_ => StayLocation.Mark(-17, longitude, 500).RegionLongitude).ToList();

        Assert.All(regions, r => Assert.InRange(r, -180, 180));
        // Dos dois lados do meridiano: a região atravessa, não fica presa na borda.
        Assert.Contains(regions, r => r > 0);
        Assert.Contains(regions, r => r < 0);
    }

    [Fact]
    public void Area_NeedsTheFourSides_InOrder()
    {
        Assert.Equal(((StayArea?)null, (string?)null), StayArea.Create(null, null, null, null));
        Assert.Null(StayArea.Create(-24, -46, -23, -45).Error);
        Assert.NotNull(StayArea.Create(-24, -46, -23, null).Error);
        Assert.NotNull(StayArea.Create(-23, -46, -24, -45).Error);
        Assert.NotNull(StayArea.Create(-24, -45, -23, -46).Error);
        Assert.NotNull(StayArea.Create(double.NaN, -46, -23, -45).Error);
    }
}
