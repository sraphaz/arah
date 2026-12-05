namespace Arah.Domain.Wellness;

/// <summary>Quem pode agendar ou participar de um serviço.</summary>
public enum WellnessAudience
{
    /// <summary>Só moradores verificados do território.</summary>
    ResidentsOnly = 1,

    /// <summary>Moradores e visitantes (quem é membro do território).</summary>
    ResidentsAndVisitors = 2
}

/// <summary>Como quem agenda paga.</summary>
public enum WellnessPaymentMode
{
    /// <summary>Gratuito: a vaga já fica confirmada.</summary>
    Free = 1,

    /// <summary>Pix pelo app: a vaga fica guardada até o pagamento cair; o profissional recebe pelo Arah.</summary>
    InApp = 2,

    /// <summary>Pagamento combinado direto com o profissional (no local): a vaga já fica confirmada.</summary>
    Direct = 3
}

/// <summary>Atendimento individual (uma pessoa por horário) ou em grupo (aula, roda, vivência).</summary>
public enum WellnessFormat
{
    Individual = 1,
    Group = 2
}

/// <summary>Se o espaço ou o serviço aparece para o território.</summary>
public enum WellnessListingStatus
{
    Active = 1,

    /// <summary>Pausado por quem publicou: some da lista e não recebe agendamentos.</summary>
    Paused = 2
}

public enum WellnessSessionStatus
{
    Scheduled = 1,

    /// <summary>Cancelado pelo profissional: quem agendou é avisado e reembolsado.</summary>
    Cancelled = 2
}

public enum WellnessBookingStatus
{
    /// <summary>Pix gerado; a vaga fica guardada até <see cref="WellnessBooking.HoldExpiresAtUtc"/>.</summary>
    AwaitingPayment = 1,

    Confirmed = 2,

    Cancelled = 3
}

/// <summary>
/// Se o espaço aceitou receber o serviço (quando o profissional não é quem cuida do espaço). Sem espaço,
/// ou no próprio espaço, fica <see cref="NotNeeded"/>.
/// </summary>
public enum WellnessSpaceApproval
{
    NotNeeded = 0,
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum WellnessRefundStatus
{
    None = 0,

    /// <summary>Estorno pedido ao provedor de pagamento (ou à espera da conciliação).</summary>
    Pending = 1,

    Refunded = 2
}

/// <summary>Tetos que nenhuma configuração passa (proteção do banco e das telas).</summary>
public static class WellnessLimits
{
    public const int MaxNameLength = 120;
    public const int MaxDescriptionLength = 2000;
    public const int MaxAddressLength = 200;
    public const int MaxCategoryLength = 40;
    public const int MaxCategories = 8;
    public const int HardMaxCapacity = 500;
    public const int HardMaxDurationMinutes = 24 * 60;
    public const int HardMaxCancellationHours = 24 * 30;

    /// <summary>R$ 100.000,00.</summary>
    public const long HardMaxPriceCents = 10_000_000;
}

/// <summary>
/// Espaço de bem-estar no território (FASE51): um estúdio, uma casa holística, uma sala. Quem cuida
/// do espaço publica a agenda dele; com <see cref="OpenToProviders"/>, outros profissionais podem
/// marcar seus serviços ali e os horários aparecem na agenda do espaço.
/// </summary>
public sealed class WellnessSpace
{
    public WellnessSpace(
        Guid id,
        Guid territoryId,
        Guid ownerUserId,
        string name,
        string description,
        string address,
        IReadOnlyList<string> categories,
        bool openToProviders,
        WellnessListingStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (ownerUserId == Guid.Empty) throw new ArgumentException("Owner is required.", nameof(ownerUserId));
        Id = id;
        TerritoryId = territoryId;
        OwnerUserId = ownerUserId;
        CreatedAtUtc = createdAtUtc;
        Update(name, description, address, categories, openToProviders, status, updatedAtUtc);
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid OwnerUserId { get; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public IReadOnlyList<string> Categories { get; private set; } = Array.Empty<string>();
    public bool OpenToProviders { get; private set; }
    public WellnessListingStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    public void Update(
        string name,
        string description,
        string address,
        IReadOnlyList<string> categories,
        bool openToProviders,
        WellnessListingStatus status,
        DateTime updatedAtUtc)
    {
        name = name?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        address = address?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > WellnessLimits.MaxNameLength)
            throw new ArgumentException($"Name must have 1 to {WellnessLimits.MaxNameLength} characters.", nameof(name));
        if (description.Length > WellnessLimits.MaxDescriptionLength)
            throw new ArgumentException($"Description must have at most {WellnessLimits.MaxDescriptionLength} characters.", nameof(description));
        if (address.Length > WellnessLimits.MaxAddressLength)
            throw new ArgumentException($"Address must have at most {WellnessLimits.MaxAddressLength} characters.", nameof(address));
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Unknown status.", nameof(status));

        Name = name;
        Description = description;
        Address = address;
        Categories = NormalizeCategories(categories);
        OpenToProviders = openToProviders;
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void SetStatus(WellnessListingStatus status, DateTime updatedAtUtc)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentException("Unknown status.", nameof(status));
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Sem repetidas (ignorando maiúsculas), sem vazias, até <see cref="WellnessLimits.MaxCategories"/>.</summary>
    public static IReadOnlyList<string> NormalizeCategories(IReadOnlyList<string>? categories)
    {
        var list = (categories ?? Array.Empty<string>())
            .Select(c => c?.Trim() ?? string.Empty)
            .Where(c => c.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (list.Count > WellnessLimits.MaxCategories)
            throw new ArgumentException($"At most {WellnessLimits.MaxCategories} categories.", nameof(categories));
        if (list.Any(c => c.Length > WellnessLimits.MaxCategoryLength))
            throw new ArgumentException($"Each category must have at most {WellnessLimits.MaxCategoryLength} characters.", nameof(categories));
        return list;
    }
}

/// <summary>
/// Serviço oferecido por um profissional (FASE51): uma aula de yoga, uma sessão de massagem, uma roda
/// de meditação. Define preço, duração, vagas, quem pode agendar (<see cref="Audience"/>), como paga
/// (<see cref="PaymentMode"/>) e até quantas horas antes dá para cancelar com reembolso.
/// </summary>
public sealed class WellnessOffering
{
    public WellnessOffering(
        Guid id,
        Guid territoryId,
        Guid providerUserId,
        Guid? spaceId,
        string title,
        string category,
        string description,
        WellnessFormat format,
        int durationMinutes,
        int capacity,
        long priceCents,
        WellnessPaymentMode paymentMode,
        WellnessAudience audience,
        int cancellationHours,
        WellnessListingStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        WellnessSpaceApproval spaceApproval = WellnessSpaceApproval.NotNeeded)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (providerUserId == Guid.Empty) throw new ArgumentException("Provider is required.", nameof(providerUserId));
        Id = id;
        TerritoryId = territoryId;
        ProviderUserId = providerUserId;
        CreatedAtUtc = createdAtUtc;
        SpaceApproval = spaceApproval;
        Update(spaceId, title, category, description, format, durationMinutes, capacity, priceCents, paymentMode, audience,
            cancellationHours, status, updatedAtUtc);
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid ProviderUserId { get; }

    /// <summary>Onde acontece; null quando é no local do profissional ou a combinar.</summary>
    public Guid? SpaceId { get; private set; }

    /// <summary>Resposta do espaço a este serviço (só quando o espaço é de outra pessoa).</summary>
    public WellnessSpaceApproval SpaceApproval { get; private set; }

    /// <summary>Pode abrir horários no espaço e aparecer na agenda dele.</summary>
    public bool IsHostedBySpace => SpaceId is not null && SpaceApproval is WellnessSpaceApproval.NotNeeded or WellnessSpaceApproval.Approved;

    /// <summary>Muda o pedido ao espaço (novo pedido, aprovação ou recusa).</summary>
    public void SetSpaceApproval(WellnessSpaceApproval approval, DateTime updatedAtUtc)
    {
        if (!Enum.IsDefined(approval)) throw new ArgumentException("Unknown approval.", nameof(approval));
        SpaceApproval = approval;
        UpdatedAtUtc = updatedAtUtc;
    }

    public string Title { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public WellnessFormat Format { get; private set; }
    public int DurationMinutes { get; private set; }

    /// <summary>Vagas por horário (1 no atendimento individual).</summary>
    public int Capacity { get; private set; }

    /// <summary>Preço por pessoa em centavos (0 quando gratuito).</summary>
    public long PriceCents { get; private set; }

    public WellnessPaymentMode PaymentMode { get; private set; }
    public WellnessAudience Audience { get; private set; }

    /// <summary>Cancelando até tantas horas antes do horário, quem pagou recebe o valor de volta.</summary>
    public int CancellationHours { get; private set; }

    public WellnessListingStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    public void Update(
        Guid? spaceId,
        string title,
        string category,
        string description,
        WellnessFormat format,
        int durationMinutes,
        int capacity,
        long priceCents,
        WellnessPaymentMode paymentMode,
        WellnessAudience audience,
        int cancellationHours,
        WellnessListingStatus status,
        DateTime updatedAtUtc)
    {
        title = title?.Trim() ?? string.Empty;
        category = category?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > WellnessLimits.MaxNameLength)
            throw new ArgumentException($"Title must have 1 to {WellnessLimits.MaxNameLength} characters.", nameof(title));
        if (category.Length == 0 || category.Length > WellnessLimits.MaxCategoryLength)
            throw new ArgumentException($"Category must have 1 to {WellnessLimits.MaxCategoryLength} characters.", nameof(category));
        if (description.Length > WellnessLimits.MaxDescriptionLength)
            throw new ArgumentException($"Description must have at most {WellnessLimits.MaxDescriptionLength} characters.", nameof(description));
        if (!Enum.IsDefined(format)) throw new ArgumentException("Unknown format.", nameof(format));
        if (!Enum.IsDefined(paymentMode)) throw new ArgumentException("Unknown payment mode.", nameof(paymentMode));
        if (!Enum.IsDefined(audience)) throw new ArgumentException("Unknown audience.", nameof(audience));
        if (!Enum.IsDefined(status)) throw new ArgumentException("Unknown status.", nameof(status));
        if (durationMinutes < 1 || durationMinutes > WellnessLimits.HardMaxDurationMinutes)
            throw new ArgumentException("Duration is out of range.", nameof(durationMinutes));
        if (capacity < 1 || capacity > WellnessLimits.HardMaxCapacity)
            throw new ArgumentException("Capacity is out of range.", nameof(capacity));
        if (format == WellnessFormat.Individual && capacity != 1)
            throw new ArgumentException("An individual session has exactly one spot.", nameof(capacity));
        if (priceCents < 0 || priceCents > WellnessLimits.HardMaxPriceCents)
            throw new ArgumentException("Price is out of range.", nameof(priceCents));
        if (paymentMode == WellnessPaymentMode.Free && priceCents != 0)
            throw new ArgumentException("A free service has no price.", nameof(priceCents));
        if (paymentMode != WellnessPaymentMode.Free && priceCents == 0)
            throw new ArgumentException("A paid service needs a price.", nameof(priceCents));
        if (cancellationHours < 0 || cancellationHours > WellnessLimits.HardMaxCancellationHours)
            throw new ArgumentException("Cancellation window is out of range.", nameof(cancellationHours));

        SpaceId = spaceId;
        Title = title;
        Category = category;
        Description = description;
        Format = format;
        DurationMinutes = durationMinutes;
        Capacity = capacity;
        PriceCents = priceCents;
        PaymentMode = paymentMode;
        Audience = audience;
        CancellationHours = cancellationHours;
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void SetStatus(WellnessListingStatus status, DateTime updatedAtUtc)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentException("Unknown status.", nameof(status));
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }
}

/// <summary>
/// Um horário na agenda: o serviço acontece em <see cref="StartsAtUtc"/> com <see cref="Capacity"/>
/// vagas (copiadas do serviço na hora de abrir o horário).
/// </summary>
public sealed class WellnessSession
{
    public WellnessSession(
        Guid id,
        Guid offeringId,
        Guid territoryId,
        Guid providerUserId,
        Guid? spaceId,
        DateTime startsAtUtc,
        int durationMinutes,
        int capacity,
        WellnessSessionStatus status,
        DateTime createdAtUtc,
        DateTime? cancelledAtUtc = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (offeringId == Guid.Empty) throw new ArgumentException("Offering is required.", nameof(offeringId));
        if (durationMinutes < 1 || durationMinutes > WellnessLimits.HardMaxDurationMinutes)
            throw new ArgumentException("Duration is out of range.", nameof(durationMinutes));
        if (capacity < 1 || capacity > WellnessLimits.HardMaxCapacity)
            throw new ArgumentException("Capacity is out of range.", nameof(capacity));
        if (!Enum.IsDefined(status)) throw new ArgumentException("Unknown status.", nameof(status));
        Id = id;
        OfferingId = offeringId;
        TerritoryId = territoryId;
        ProviderUserId = providerUserId;
        SpaceId = spaceId;
        StartsAtUtc = DateTime.SpecifyKind(startsAtUtc, DateTimeKind.Utc);
        DurationMinutes = durationMinutes;
        Capacity = capacity;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        CancelledAtUtc = cancelledAtUtc;
    }

    public Guid Id { get; }
    public Guid OfferingId { get; }
    public Guid TerritoryId { get; }
    public Guid ProviderUserId { get; }
    public Guid? SpaceId { get; }
    public DateTime StartsAtUtc { get; }
    public int DurationMinutes { get; }
    public DateTime EndsAtUtc => StartsAtUtc.AddMinutes(DurationMinutes);
    public int Capacity { get; }
    public WellnessSessionStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime? CancelledAtUtc { get; private set; }

    /// <summary>Cruza com outro horário [início, fim).</summary>
    public bool Overlaps(DateTime startsAtUtc, DateTime endsAtUtc) => StartsAtUtc < endsAtUtc && startsAtUtc < EndsAtUtc;

    public void Cancel(DateTime nowUtc)
    {
        Status = WellnessSessionStatus.Cancelled;
        CancelledAtUtc = nowUtc;
    }
}

/// <summary>
/// Um agendamento (uma vaga). Preço, taxa da plataforma e prazo de cancelamento ficam gravados na hora
/// do agendamento: mudar o serviço depois não altera o combinado.
/// </summary>
public sealed class WellnessBooking
{
    public WellnessBooking(
        Guid id,
        Guid sessionId,
        Guid offeringId,
        Guid territoryId,
        Guid providerUserId,
        Guid userId,
        long priceCents,
        long platformFeeCents,
        WellnessPaymentMode paymentMode,
        WellnessBookingStatus status,
        DateTime cancellationDeadlineUtc,
        DateTime? holdExpiresAtUtc,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        string? gatewayPaymentId = null,
        DateTime? paidAtUtc = null,
        WellnessRefundStatus refundStatus = WellnessRefundStatus.None,
        long refundCents = 0,
        DateTime? cancelledAtUtc = null,
        Guid? cancelledByUserId = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (sessionId == Guid.Empty) throw new ArgumentException("Session is required.", nameof(sessionId));
        if (userId == Guid.Empty) throw new ArgumentException("User is required.", nameof(userId));
        if (userId == providerUserId) throw new ArgumentException("The provider cannot book their own service.", nameof(userId));
        if (priceCents < 0 || platformFeeCents < 0 || platformFeeCents > priceCents)
            throw new ArgumentException("Amounts are out of range.", nameof(platformFeeCents));
        Id = id;
        SessionId = sessionId;
        OfferingId = offeringId;
        TerritoryId = territoryId;
        ProviderUserId = providerUserId;
        UserId = userId;
        PriceCents = priceCents;
        PlatformFeeCents = platformFeeCents;
        PaymentMode = paymentMode;
        Status = status;
        CancellationDeadlineUtc = cancellationDeadlineUtc;
        HoldExpiresAtUtc = holdExpiresAtUtc;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        GatewayPaymentId = gatewayPaymentId;
        PaidAtUtc = paidAtUtc;
        RefundStatus = refundStatus;
        RefundCents = refundCents;
        CancelledAtUtc = cancelledAtUtc;
        CancelledByUserId = cancelledByUserId;
    }

    public Guid Id { get; }
    public Guid SessionId { get; }
    public Guid OfferingId { get; }
    public Guid TerritoryId { get; }
    public Guid ProviderUserId { get; }
    public Guid UserId { get; }
    public long PriceCents { get; }
    public long PlatformFeeCents { get; }

    /// <summary>O que o profissional recebe (preço menos a taxa da plataforma).</summary>
    public long NetToProviderCents => PriceCents - PlatformFeeCents;

    public WellnessPaymentMode PaymentMode { get; }
    public WellnessBookingStatus Status { get; private set; }
    public DateTime CancellationDeadlineUtc { get; }
    public DateTime? HoldExpiresAtUtc { get; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }
    public string? GatewayPaymentId { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }
    public WellnessRefundStatus RefundStatus { get; private set; }
    public long RefundCents { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public Guid? CancelledByUserId { get; private set; }

    /// <summary>Ocupa vaga: confirmado, ou esperando o Pix dentro do prazo da reserva.</summary>
    public bool HoldsSpot(DateTime nowUtc) =>
        Status == WellnessBookingStatus.Confirmed ||
        (Status == WellnessBookingStatus.AwaitingPayment && HoldExpiresAtUtc is { } hold && hold > nowUtc);

    public void AttachPayment(string gatewayPaymentId, DateTime nowUtc)
    {
        GatewayPaymentId = gatewayPaymentId;
        UpdatedAtUtc = nowUtc;
    }

    public void Confirm(DateTime paidAtUtc, DateTime nowUtc)
    {
        Status = WellnessBookingStatus.Confirmed;
        PaidAtUtc = PaymentMode == WellnessPaymentMode.InApp ? paidAtUtc : null;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Cancela; <paramref name="refundCents"/> &gt; 0 abre um estorno.</summary>
    public void Cancel(Guid? byUserId, long refundCents, DateTime nowUtc)
    {
        if (refundCents < 0 || refundCents > PriceCents) throw new ArgumentException("Refund is out of range.", nameof(refundCents));
        Status = WellnessBookingStatus.Cancelled;
        CancelledAtUtc = nowUtc;
        CancelledByUserId = byUserId;
        RefundCents = refundCents;
        RefundStatus = refundCents > 0 ? WellnessRefundStatus.Pending : WellnessRefundStatus.None;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkRefunded(DateTime nowUtc)
    {
        if (RefundStatus == WellnessRefundStatus.Pending)
        {
            RefundStatus = WellnessRefundStatus.Refunded;
            UpdatedAtUtc = nowUtc;
        }
    }
}

/// <summary>
/// Avaliação de quem participou (nota de 1 a 5 e comentário opcional). Uma por agendamento, depois que o
/// atendimento terminou.
/// </summary>
public sealed class WellnessReview
{
    public const int MaxCommentLength = 1000;

    public WellnessReview(
        Guid id,
        Guid bookingId,
        Guid offeringId,
        Guid territoryId,
        Guid providerUserId,
        Guid userId,
        int rating,
        string? comment,
        DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (bookingId == Guid.Empty) throw new ArgumentException("Booking is required.", nameof(bookingId));
        if (rating is < 1 or > 5) throw new ArgumentException("Rating must be between 1 and 5.", nameof(rating));
        comment = comment?.Trim();
        if (comment is { Length: > MaxCommentLength })
            throw new ArgumentException($"Comment must have at most {MaxCommentLength} characters.", nameof(comment));
        Id = id;
        BookingId = bookingId;
        OfferingId = offeringId;
        TerritoryId = territoryId;
        ProviderUserId = providerUserId;
        UserId = userId;
        Rating = rating;
        Comment = string.IsNullOrEmpty(comment) ? null : comment;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }
    public Guid BookingId { get; }
    public Guid OfferingId { get; }
    public Guid TerritoryId { get; }
    public Guid ProviderUserId { get; }
    public Guid UserId { get; }
    public int Rating { get; }
    public string? Comment { get; }
    public DateTime CreatedAtUtc { get; }
}
