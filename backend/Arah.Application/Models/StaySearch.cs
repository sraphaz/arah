using Arah.Domain.Stays;

namespace Arah.Application.Models;

/// <summary>O que a pessoa procura: o pedaço do mapa, as datas e quantas pessoas. Tudo opcional.</summary>
public sealed record StaySearch(StayArea? Area = null, DateOnly? CheckIn = null, DateOnly? CheckOut = null, int? Guests = null)
{
    /// <summary>Noites pedidas; 0 sem datas.</summary>
    public int Nights => CheckIn is { } from && CheckOut is { } to ? to.DayNumber - from.DayNumber : 0;

    /// <summary>Confere o que veio do pedido. Entrada e saída vêm juntas, com os limites de uma estadia.</summary>
    public static (StaySearch? Search, string? Error) Create(StayArea? area, DateOnly? checkIn, DateOnly? checkOut, int? guests)
    {
        if (checkIn is null != checkOut is null) return (null, "checkIn and checkOut go together.");
        if (guests is < 1 or > StayListing.MaxGuestsLimit) return (null, $"guests must be 1 to {StayListing.MaxGuestsLimit}.");
        var search = new StaySearch(area, checkIn, checkOut, guests);
        return checkIn is not null && search.Nights is < 1 or > StayRequest.MaxNights
            ? (null, $"A stay must have 1 to {StayRequest.MaxNights} nights.")
            : (search, null);
    }

    /// <summary>A hospedagem comporta o grupo e aceita essa quantidade de noites (a agenda é conferida à parte).</summary>
    public bool Fits(StayListing listing) =>
        (Guests is null || listing.MaxGuests >= Guests) && (CheckIn is null || listing.MinNights <= Nights);
}
