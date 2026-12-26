using Arah.Domain.Stays;

namespace Arah.Application.Models;

/// <summary>O que a pessoa procura: o pedaço do mapa, as datas, quantas pessoas e o que o lugar precisa ter. Tudo opcional.</summary>
public sealed record StaySearch(
    StayArea? Area = null,
    DateOnly? CheckIn = null,
    DateOnly? CheckOut = null,
    int? Guests = null,
    StayAmenities Amenities = StayAmenities.None)
{
    /// <summary>Noites pedidas; 0 sem datas.</summary>
    public int Nights => CheckIn is { } from && CheckOut is { } to ? to.DayNumber - from.DayNumber : 0;

    /// <summary>Confere o que veio do pedido. Entrada e saída vêm juntas, com os limites de uma estadia.
    /// Datas que já passaram são recusadas: a resposta diria quando o lugar esteve ocupado, o que o detalhe não mostra.</summary>
    public static (StaySearch? Search, string? Error) Create(
        StayArea? area, DateOnly? checkIn, DateOnly? checkOut, int? guests, DateOnly today, StayAmenities amenities = StayAmenities.None)
    {
        if (checkIn is null != checkOut is null) return (null, "checkIn and checkOut go together.");
        if (guests is < 1 or > StayListing.MaxGuestsLimit) return (null, $"guests must be 1 to {StayListing.MaxGuestsLimit}.");
        // Um dia de tolerância para quem está atrás do UTC, como na reserva.
        if (checkIn < today.AddDays(-1)) return (null, "checkIn must not be in the past.");
        var search = new StaySearch(area, checkIn, checkOut, guests, amenities);
        return checkIn is not null && search.Nights is < 1 or > StayRequest.MaxNights
            ? (null, $"A stay must have 1 to {StayRequest.MaxNights} nights.")
            : (search, null);
    }

    /// <summary>A hospedagem comporta o grupo, tem todas as comodidades pedidas e aceita essa quantidade de noites (a agenda é conferida à parte).</summary>
    public bool Fits(StayListing listing) =>
        (Guests is null || listing.MaxGuests >= Guests) && listing.Amenities.HasFlag(Amenities) && (CheckIn is null || listing.MinNights <= Nights);
}
