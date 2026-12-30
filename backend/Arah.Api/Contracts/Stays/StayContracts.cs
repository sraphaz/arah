using System.Text.Json.Serialization;
using Arah.Api.Contracts.Media;
using Arah.Domain.Stays;

namespace Arah.Api.Contracts.Stays;

/// <summary>
/// Anunciar ou editar uma hospedagem. <c>Kind</c>: WholeHome, PrivateRoom, SharedRoom ou Camping.
/// <c>Status</c>: Active ou Paused (padrão Active). <c>Amenities</c>: Wifi, Kitchen, PetsAllowed, Parking, WashingMachine,
/// AirConditioning e StepFreeAccess; sem o campo, a edição mantém as que já estavam, e a lista vazia tira todas.
/// <c>WeekNightlyPriceCents</c> e <c>MonthNightlyPriceCents</c>: preço por noite a partir de 7 e de 28 noites, menor que a
/// diária; sem o campo, a edição mantém o que estava, e 0 tira.
/// Com <c>InstantBook</c>, o pedido só entra aceito se cumprir as regras: até <c>InstantMaxNights</c> noites (1 a 60), pelo
/// menos <c>InstantMinNoticeDays</c> dias antes da entrada (1 a 180) e, com <c>InstantVerifiedGuestsOnly</c>, de quem tem a
/// identidade verificada. Os outros esperam resposta. Sem o campo, a edição mantém a regra; 0 ou false tira.
/// </summary>
public sealed record StayListingRequest(
    Guid TerritoryId,
    string? Title,
    string? Description,
    string? Kind,
    int MaxGuests,
    long NightlyPriceCents,
    int MinNights,
    string? HouseRules,
    string? Status,
    long CleaningFeeCents = 0,
    bool InstantBook = false,
    string? CheckInInstructions = null,
    IReadOnlyList<string>? Amenities = null,
    long? WeekNightlyPriceCents = null,
    long? MonthNightlyPriceCents = null,
    int? InstantMaxNights = null,
    int? InstantMinNoticeDays = null,
    bool? InstantVerifiedGuestsOnly = null);

/// <summary>Pausar ou reativar: <c>Active</c> ou <c>Paused</c>.</summary>
public sealed record StayListingStatusRequest(string? Status);

/// <summary>Pedir uma estadia: entrada e saída (datas, AAAA-MM-DD), pessoas e um recado.</summary>
public sealed record CreateStayRequestRequest(DateOnly CheckIn, DateOnly CheckOut, int Guests, string? Message);

/// <summary>Marcar no mapa: o ponto exato e o raio da região que os outros veem (200 a 3000 metros; padrão 500).</summary>
public sealed record StayLocationRequest(
    [property: JsonRequired] double Latitude,
    [property: JsonRequired] double Longitude,
    int RadiusMeters = StayLocation.DefaultRadiusMeters);

/// <summary>
/// Onde fica. Com <c>IsExact</c>, é o ponto. Sem, é o centro de um círculo de <c>RadiusMeters</c> que contém o ponto:
/// o exato só vai para quem hospeda e, no pedido, para o hóspede com estadia aceita.
/// </summary>
public sealed record StayLocationResponse(double Latitude, double Longitude, int RadiusMeters, bool IsExact)
{
    public static StayLocationResponse? For(StayLocation? location, bool exact) => location switch
    {
        null => null,
        _ when exact => new(location.Latitude, location.Longitude, location.RadiusMeters, true),
        _ => new(location.RegionLatitude, location.RegionLongitude, location.RadiusMeters, false)
    };
}

public sealed record StayPersonResponse(Guid UserId, string DisplayName);

public sealed record StayBookedRangeResponse(DateOnly CheckIn, DateOnly CheckOut);

/// <summary>Bloquear um período: da noite de <c>From</c> até <c>To</c>, o primeiro dia livre (datas, AAAA-MM-DD).</summary>
public sealed record BlockStayDatesRequest(DateOnly From, DateOnly To);

/// <summary>Um período bloqueado por quem hospeda; <c>To</c> é o primeiro dia livre.</summary>
public sealed record StayBlockResponse(Guid Id, DateOnly From, DateOnly To);

/// <summary>
/// Uma hospedagem como a pessoa vê. <c>Booked</c> traz só as datas ocupadas, por estadia ou por bloqueio
/// (vazio na lista). <c>Blocks</c> diz quais são os bloqueios e só vem no detalhe, para quem hospeda.
/// <c>IsFavorite</c> diz se quem pede marcou. <c>Rating</c> só vem quando há avaliação.
/// <c>WeekNightlyPriceCents</c> e <c>MonthNightlyPriceCents</c>: preço por noite a partir de 7 e de 28 noites, quando há; na
/// estadia vale o menor preço que se aplica. <c>InstantMaxNights</c>, <c>InstantMinNoticeDays</c> e
/// <c>InstantVerifiedGuestsOnly</c>: as regras da reserva automática; o pedido que não cumpre todas espera resposta.
/// </summary>
public sealed record StayListingResponse(
    Guid Id,
    Guid TerritoryId,
    string Title,
    string Description,
    string Kind,
    int MaxGuests,
    long NightlyPriceCents,
    int MinNights,
    string HouseRules,
    string Status,
    StayPersonResponse Host,
    bool IsHost,
    IReadOnlyList<StayBookedRangeResponse> Booked,
    DateTime CreatedAtUtc,
    long CleaningFeeCents,
    bool InstantBook,
    string? CheckInInstructions,
    IReadOnlyList<MediaItemResponse>? Media = null,
    IReadOnlyList<StayBlockResponse>? Blocks = null,
    StayLocationResponse? Location = null,
    IReadOnlyList<string>? Amenities = null,
    bool IsFavorite = false,
    StayRatingResponse? Rating = null,
    long? WeekNightlyPriceCents = null,
    long? MonthNightlyPriceCents = null,
    int? InstantMaxNights = null,
    int? InstantMinNoticeDays = null,
    bool InstantVerifiedGuestsOnly = false);

/// <summary>A média das notas (1 a 5) e quantas avaliações há, sem as de quem a pessoa bloqueou.</summary>
public sealed record StayRatingResponse(double Average, int Count);

/// <summary>Avaliar uma estadia: nota de 1 a 5 e um comentário opcional (até 1000 caracteres).</summary>
public sealed record StayReviewRequest([property: JsonRequired] int Rating, string? Comment = null);

public sealed record StayReviewResponse(Guid Id, StayPersonResponse Author, int Rating, string? Comment, DateTime CreatedAtUtc);

public sealed record ListStayReviewsResponse(IReadOnlyList<StayReviewResponse> Items, bool HasMore);

public sealed record ListStayListingsResponse(IReadOnlyList<StayListingResponse> Items, bool HasMore);

/// <summary>Um pedido de estadia; <c>TotalCents</c> = noites × preço da noite + taxa de limpeza, como combinados no pedido. <c>CheckInInstructions</c> só aparece para quem hospeda e para o hóspede com a estadia aceita, perto da data. <c>CanReview</c>: quem se hospedou pode avaliar agora.</summary>
public sealed record StayRequestResponse(
    Guid Id,
    Guid ListingId,
    Guid TerritoryId,
    string ListingTitle,
    string ListingKind,
    StayPersonResponse Host,
    StayPersonResponse Guest,
    bool IsHost,
    DateOnly CheckIn,
    DateOnly CheckOut,
    int Nights,
    int Guests,
    string Message,
    long NightlyPriceCents,
    long TotalCents,
    string Status,
    DateTime CreatedAtUtc,
    long CleaningFeeCents,
    DateTime? CheckedInAtUtc,
    DateTime? CheckedOutAtUtc,
    bool CanCheckIn,
    bool CanCheckOut,
    string? CheckInInstructions,
    string? ListingCoverUrl = null,
    StayLocationResponse? Location = null,
    bool CanReview = false);

public sealed record ListStayRequestsResponse(IReadOnlyList<StayRequestResponse> Items, bool HasMore);
