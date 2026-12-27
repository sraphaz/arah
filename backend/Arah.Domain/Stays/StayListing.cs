namespace Arah.Domain.Stays;

/// <summary>Tipo de acomodação.</summary>
public enum StayKind
{
    /// <summary>Casa inteira só para quem se hospeda.</summary>
    WholeHome = 1,

    /// <summary>Quarto privativo na casa de quem hospeda.</summary>
    PrivateRoom = 2,

    /// <summary>Cama em quarto compartilhado.</summary>
    SharedRoom = 3,

    /// <summary>Área de camping.</summary>
    Camping = 4
}

/// <summary>Se a hospedagem aparece para o território e recebe pedidos.</summary>
public enum StayListingStatus
{
    Active = 1,

    /// <summary>Pausada por quem hospeda: some da lista e não recebe pedidos.</summary>
    Paused = 2
}

/// <summary>
/// Hospedagem no território (FASE18): um morador verificado oferece uma acomodação por noite.
/// Quem é membro do território vê e pede uma estadia; quem hospeda aprova ou recusa. Nesta
/// entrega o pagamento é combinado direto com quem hospeda; a cobrança pela plataforma entra
/// quando o gateway de pagamento estiver ligado.
/// </summary>
public sealed class StayListing
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 2000;
    public const int MaxHouseRulesLength = 2000;
    public const int MaxGuestsLimit = 30;
    public const int MaxMinNights = 30;

    /// <summary>Teto do preço por noite: R$ 100.000,00.</summary>
    public const long MaxNightlyPriceCents = 10_000_000;

    public StayListing(
        Guid id,
        Guid territoryId,
        Guid hostUserId,
        string title,
        string description,
        StayKind kind,
        int maxGuests,
        long nightlyPriceCents,
        int minNights,
        string houseRules,
        StayListingStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        long cleaningFeeCents = 0,
        bool instantBook = false,
        string? checkInInstructions = null,
        StayLocation? location = null,
        StayAmenities amenities = StayAmenities.None,
        StayLongStayPrices? longStayPrices = null,
        StayInstantRules? instantRules = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (hostUserId == Guid.Empty) throw new ArgumentException("Host is required.", nameof(hostUserId));

        Id = id;
        TerritoryId = territoryId;
        HostUserId = hostUserId;
        CreatedAtUtc = createdAtUtc;
        Location = location;
        Update(title, description, kind, maxGuests, nightlyPriceCents, minNights, houseRules, status, updatedAtUtc,
            cleaningFeeCents, instantBook, checkInInstructions, amenities, longStayPrices, instantRules);
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid HostUserId { get; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public StayKind Kind { get; private set; }

    /// <summary>Quantas pessoas cabem.</summary>
    public int MaxGuests { get; private set; }

    /// <summary>Preço por noite em centavos de real.</summary>
    public long NightlyPriceCents { get; private set; }

    /// <summary>Preços por noite para quem fica uma semana ou um mês.</summary>
    public StayLongStayPrices LongStayPrices { get; private set; } = StayLongStayPrices.None;

    /// <summary>Mínimo de noites por estadia.</summary>
    public int MinNights { get; private set; }

    public string HouseRules { get; private set; } = string.Empty;

    /// <summary>Taxa de limpeza por estadia (uma vez, não por noite), em centavos.</summary>
    public long CleaningFeeCents { get; private set; }

    /// <summary>Reserva automática: com as datas livres, o pedido já entra aceito, sem esperar quem hospeda.</summary>
    public bool InstantBook { get; private set; }

    /// <summary>Quando a reserva automática vale. Guardadas mesmo com ela desligada.</summary>
    public StayInstantRules InstantRules { get; private set; } = StayInstantRules.None;

    /// <summary>
    /// Instruções de chegada (código da fechadura, Wi-Fi, onde pegar a chave). Privadas: só quem hospeda
    /// e o hóspede com estadia aceita, perto da data, veem.
    /// </summary>
    public string CheckInInstructions { get; private set; } = string.Empty;

    /// <summary>O que o lugar tem (Wi-Fi, cozinha, aceita animais...).</summary>
    public StayAmenities Amenities { get; private set; }

    /// <summary>Onde fica, quando quem hospeda marcou no mapa. Tem gravação própria: editar o resto não mexe nele.</summary>
    public StayLocation? Location { get; private set; }

    public StayListingStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Marca, muda ou tira o ponto no mapa.</summary>
    public void SetLocation(StayLocation? location, DateTime updatedAtUtc)
    {
        Location = location;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>O preço da noite numa estadia de <paramref name="nights"/> noites.</summary>
    public long NightlyPriceFor(int nights) => LongStayPrices.NightlyFor(nights, NightlyPriceCents);

    /// <summary>Pausa ou reativa sem mexer no resto.</summary>
    public void SetStatus(StayListingStatus status, DateTime updatedAtUtc)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Unknown status.", nameof(status));
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>
    /// Troca os dados da hospedagem (validando tudo de novo). Sem <paramref name="amenities"/>,
    /// <paramref name="longStayPrices"/> ou <paramref name="instantRules"/>, fica o que já estava: um app antigo, que não os
    /// conhece, edita o resto sem apagá-los.
    /// </summary>
    public void Update(
        string title,
        string description,
        StayKind kind,
        int maxGuests,
        long nightlyPriceCents,
        int minNights,
        string houseRules,
        StayListingStatus status,
        DateTime updatedAtUtc,
        long cleaningFeeCents = 0,
        bool instantBook = false,
        string? checkInInstructions = null,
        StayAmenities? amenities = null,
        StayLongStayPrices? longStayPrices = null,
        StayInstantRules? instantRules = null)
    {
        title = title?.Trim() ?? string.Empty;
        checkInInstructions = checkInInstructions?.Trim() ?? string.Empty;
        if (cleaningFeeCents < 0 || cleaningFeeCents > MaxNightlyPriceCents)
            throw new ArgumentException("Cleaning fee is out of range.", nameof(cleaningFeeCents));
        if (checkInInstructions.Length > MaxHouseRulesLength)
            throw new ArgumentException($"Check-in instructions must have at most {MaxHouseRulesLength} characters.", nameof(checkInInstructions));
        description = description?.Trim() ?? string.Empty;
        houseRules = houseRules?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > MaxTitleLength)
            throw new ArgumentException($"Title must have 1 to {MaxTitleLength} characters.", nameof(title));
        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException($"Description must have at most {MaxDescriptionLength} characters.", nameof(description));
        if (houseRules.Length > MaxHouseRulesLength)
            throw new ArgumentException($"House rules must have at most {MaxHouseRulesLength} characters.", nameof(houseRules));
        if (!Enum.IsDefined(kind))
            throw new ArgumentException("Unknown kind.", nameof(kind));
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Unknown status.", nameof(status));
        if (maxGuests < 1 || maxGuests > MaxGuestsLimit)
            throw new ArgumentException($"Guests must be between 1 and {MaxGuestsLimit}.", nameof(maxGuests));
        if (nightlyPriceCents < 0 || nightlyPriceCents > MaxNightlyPriceCents)
            throw new ArgumentException("Nightly price is out of range.", nameof(nightlyPriceCents));
        if (minNights < 1 || minNights > MaxMinNights)
            throw new ArgumentException($"Minimum nights must be between 1 and {MaxMinNights}.", nameof(minNights));
        if (amenities is { } chosen && (chosen & ~StayAmenityNames.Every) != StayAmenities.None)
            throw new ArgumentException("Unknown amenity.", nameof(amenities));

        Title = title;
        Description = description;
        Kind = kind;
        MaxGuests = maxGuests;
        NightlyPriceCents = nightlyPriceCents;
        MinNights = minNights;
        HouseRules = houseRules;
        CleaningFeeCents = cleaningFeeCents;
        InstantBook = instantBook;
        CheckInInstructions = checkInInstructions;
        Amenities = amenities ?? Amenities;
        LongStayPrices = longStayPrices ?? LongStayPrices;
        InstantRules = instantRules ?? InstantRules;
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }
}

/// <summary>Andamento de um pedido de estadia.</summary>
public enum StayRequestStatus
{
    /// <summary>Esperando quem hospeda responder.</summary>
    Pending = 1,

    /// <summary>Quem hospeda aceitou: as datas ficam ocupadas.</summary>
    Accepted = 2,

    /// <summary>Quem hospeda recusou.</summary>
    Declined = 3,

    /// <summary>Uma das partes cancelou.</summary>
    Cancelled = 4
}

/// <summary>
/// Pedido de estadia: de <see cref="CheckIn"/> (inclusive) a <see cref="CheckOut"/> (dia da saída).
/// O preço por noite fica gravado no pedido, para que uma mudança de preço depois não altere o combinado.
/// </summary>
public sealed class StayRequest
{
    public const int MaxMessageLength = 500;
    public const int MaxNights = 60;

    /// <summary>Até quantos dias depois da saída dá para avaliar.</summary>
    public const int ReviewWindowDays = 30;

    public StayRequest(
        Guid id,
        Guid listingId,
        Guid territoryId,
        Guid hostUserId,
        Guid guestUserId,
        DateOnly checkIn,
        DateOnly checkOut,
        int guests,
        string message,
        long nightlyPriceCents,
        StayRequestStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        long cleaningFeeCents = 0,
        DateTime? checkedInAtUtc = null,
        DateTime? checkedOutAtUtc = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (cleaningFeeCents < 0) throw new ArgumentException("Cleaning fee is out of range.", nameof(cleaningFeeCents));
        if (listingId == Guid.Empty) throw new ArgumentException("Listing is required.", nameof(listingId));
        if (guestUserId == Guid.Empty) throw new ArgumentException("Guest is required.", nameof(guestUserId));
        if (guestUserId == hostUserId) throw new ArgumentException("The host cannot request their own stay.", nameof(guestUserId));
        var nights = checkOut.DayNumber - checkIn.DayNumber;
        if (nights < 1 || nights > MaxNights)
            throw new ArgumentException($"A stay must have 1 to {MaxNights} nights.", nameof(checkOut));
        if (guests < 1 || guests > StayListing.MaxGuestsLimit)
            throw new ArgumentException("Guests out of range.", nameof(guests));
        message = message?.Trim() ?? string.Empty;
        if (message.Length > MaxMessageLength)
            throw new ArgumentException($"Message must have at most {MaxMessageLength} characters.", nameof(message));

        Id = id;
        ListingId = listingId;
        TerritoryId = territoryId;
        HostUserId = hostUserId;
        GuestUserId = guestUserId;
        CheckIn = checkIn;
        CheckOut = checkOut;
        Guests = guests;
        Message = message;
        NightlyPriceCents = nightlyPriceCents;
        CleaningFeeCents = cleaningFeeCents;
        CheckedInAtUtc = checkedInAtUtc;
        CheckedOutAtUtc = checkedOutAtUtc;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; }
    public Guid ListingId { get; }
    public Guid TerritoryId { get; }
    public Guid HostUserId { get; }
    public Guid GuestUserId { get; }
    public DateOnly CheckIn { get; }
    public DateOnly CheckOut { get; }
    public int Guests { get; }
    public string Message { get; }
    public long NightlyPriceCents { get; }

    /// <summary>Taxa de limpeza combinada no pedido (gravada como estava na hora do pedido).</summary>
    public long CleaningFeeCents { get; }

    /// <summary>Quando o hóspede marcou a chegada pelo app.</summary>
    public DateTime? CheckedInAtUtc { get; private set; }

    /// <summary>Quando a saída foi marcada (pelo hóspede ou por quem hospeda).</summary>
    public DateTime? CheckedOutAtUtc { get; private set; }

    public StayRequestStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;
    public long TotalCents => Nights * NightlyPriceCents + CleaningFeeCents;

    /// <summary>O mesmo pedido, já aceito (reserva automática). Uma cópia: gravar de novo decide de novo.</summary>
    public StayRequest AsAccepted() =>
        new(Id, ListingId, TerritoryId, HostUserId, GuestUserId, CheckIn, CheckOut, Guests, Message, NightlyPriceCents,
            StayRequestStatus.Accepted, CreatedAtUtc, UpdatedAtUtc, CleaningFeeCents);

    /// <summary>
    /// Instruções de chegada liberadas para o hóspede: estadia aceita, a partir de 2 dias antes da
    /// entrada e até a saída.
    /// </summary>
    public bool CanSeeCheckInInstructions(DateOnly today) =>
        Status == StayRequestStatus.Accepted && CheckedOutAtUtc is null && today >= CheckIn.AddDays(-2) && today <= CheckOut;

    /// <summary>O ponto exato no mapa: estadia aceita, até a saída. Antes disso o hóspede vê só a região.</summary>
    public bool CanSeeExactLocation(DateOnly today) =>
        Status == StayRequestStatus.Accepted && CheckedOutAtUtc is null && today <= CheckOut;

    /// <summary>Check-in pelo app: aceita, a partir do dia da entrada (com um dia de folga de fuso), antes da saída.</summary>
    public bool CanCheckIn(DateOnly today) =>
        Status == StayRequestStatus.Accepted && CheckedInAtUtc is null && today >= CheckIn.AddDays(-1) && today <= CheckOut;

    /// <summary>Check-out: depois do check-in.</summary>
    public bool CanCheckOut() => Status == StayRequestStatus.Accepted && CheckedInAtUtc is not null && CheckedOutAtUtc is null;

    /// <summary>
    /// O hóspede já pode avaliar, e ainda pode: estadia aceita, com a saída marcada ou o dia dela já passado, até
    /// <see cref="ReviewWindowDays"/> dias depois. Não exige o check-in pelo app, que nem todo mundo marca.
    /// </summary>
    public bool CanReview(DateOnly today)
    {
        if (Status != StayRequestStatus.Accepted) return false;
        // Saída marcada antes do combinado termina a estadia ali; marcada depois, não estica o prazo.
        var left = CheckedOutAtUtc is { } at && DateOnly.FromDateTime(at) < CheckOut ? DateOnly.FromDateTime(at) : CheckOut;
        var ended = CheckedOutAtUtc is not null || today > CheckOut;
        return ended && today <= left.AddDays(ReviewWindowDays);
    }

    public bool TryCheckIn(DateTime nowUtc)
    {
        if (CheckedInAtUtc is not null || Status != StayRequestStatus.Accepted) return false;
        CheckedInAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    public bool TryCheckOut(DateTime nowUtc)
    {
        if (!CanCheckOut()) return false;
        CheckedOutAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>As datas se cruzam com [<paramref name="checkIn"/>, <paramref name="checkOut"/>).</summary>
    public bool Overlaps(DateOnly checkIn, DateOnly checkOut) => CheckIn < checkOut && checkIn < CheckOut;

    public bool TryMove(StayRequestStatus from, StayRequestStatus to, DateTime nowUtc)
    {
        if (Status != from)
        {
            return false;
        }

        Status = to;
        UpdatedAtUtc = nowUtc;
        return true;
    }
}
