using Arah.Domain.Geo;

namespace Arah.Domain.Stays;

/// <summary>
/// Onde fica a hospedagem. O ponto exato só é mostrado a quem hospeda e a quem tem estadia aceita; os outros veem a
/// região: um círculo de <see cref="RadiusMeters"/> que contém o ponto, com o centro sorteado. O centro é sorteado uma
/// vez e guardado, porque sortear a cada consulta deixaria achar o ponto pela média.
/// </summary>
public sealed record StayLocation(double Latitude, double Longitude, int RadiusMeters, double RegionLatitude, double RegionLongitude)
{
    public const int MinRadiusMeters = 200;
    public const int MaxRadiusMeters = 3_000;
    public const int DefaultRadiusMeters = 500;

    private const double MetersPerDegree = 111_320;

    /// <summary>Além disso um grau de longitude é curto demais para sortear a região (e ninguém hospeda lá).</summary>
    private const double MaxLatitude = 85;

    /// <summary>Marca o ponto e sorteia a região em volta dele.</summary>
    public static StayLocation Mark(double latitude, double longitude, int radiusMeters)
    {
        if (!GeoCoordinate.IsValid(latitude, longitude) || Math.Abs(latitude) > MaxLatitude)
            throw new ArgumentException("Invalid coordinates.", nameof(latitude));
        if (radiusMeters is < MinRadiusMeters or > MaxRadiusMeters)
            throw new ArgumentException($"The region must have a radius of {MinRadiusMeters} to {MaxRadiusMeters} meters.", nameof(radiusMeters));

        // Raiz quadrada: espalha por igual no círculo, sem juntar os centros perto do ponto.
        var distance = radiusMeters * Math.Sqrt(Random.Shared.NextDouble());
        var bearing = 2 * Math.PI * Random.Shared.NextDouble();
        var regionLatitude = latitude + distance * Math.Cos(bearing) / MetersPerDegree;
        var regionLongitude = longitude + distance * Math.Sin(bearing) / (MetersPerDegree * Math.Cos(latitude * Math.PI / 180));
        // Do outro lado do meridiano 180 a longitude recomeça em -180: fora da faixa, nenhuma busca por área a acharia.
        return new StayLocation(latitude, longitude, radiusMeters, regionLatitude, Math.IEEERemainder(regionLongitude, 360));
    }

    /// <summary>Marca de novo. O mesmo ponto com o mesmo raio mantém a região: salvar outra vez não dá outra pista.</summary>
    public StayLocation Remark(double latitude, double longitude, int radiusMeters) =>
        (latitude, longitude, radiusMeters) == (Latitude, Longitude, RadiusMeters) ? this : Mark(latitude, longitude, radiusMeters);
}
