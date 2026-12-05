namespace Arah.Application.Services.Wellness;

/// <summary>
/// Regras do bem-estar (seção <c>Wellness</c> da configuração). Nada aqui é fixo no código: o deploy
/// ajusta taxa, prazos, tetos e categorias sugeridas. <see cref="Validate"/> roda na subida da API.
/// </summary>
public sealed class WellnessOptions
{
    public const string SectionName = "Wellness";

    /// <summary>Taxa da plataforma sobre o que é pago pelo app (percentual, 0 a 50).</summary>
    public decimal PlatformFeePercent { get; set; } = 10m;

    /// <summary>Prazo padrão para cancelar com reembolso, sugerido no formulário do serviço.</summary>
    public int DefaultCancellationHours { get; set; } = 24;

    /// <summary>Maior prazo de cancelamento que um serviço pode exigir.</summary>
    public int MaxCancellationHours { get; set; } = 168;

    public int MaxCapacity { get; set; } = 50;
    public int MinDurationMinutes { get; set; } = 15;
    public int MaxDurationMinutes { get; set; } = 480;

    /// <summary>Teto do preço por pessoa (centavos): R$ 2.000,00.</summary>
    public long MaxPriceCents { get; set; } = 200_000;

    /// <summary>Quanto tempo a vaga fica guardada esperando o Pix cair.</summary>
    public int PaymentHoldMinutes { get; set; } = 15;

    /// <summary>Antecedência mínima para agendar (minutos antes do início).</summary>
    public int MinLeadMinutes { get; set; } = 30;

    /// <summary>Até quantos dias à frente dá para abrir horários.</summary>
    public int MaxDaysAhead { get; set; } = 120;

    /// <summary>Horas depois do fim do atendimento em que o valor fica disponível para o profissional.</summary>
    public int PayoutReleaseHours { get; set; } = 24;

    /// <summary>Estorno que falhou no provedor é tentado de novo depois de tantos minutos (worker).</summary>
    public int RefundRetryMinutes { get; set; } = 10;

    /// <summary>Serviço de outro profissional num espaço precisa do "aceito" de quem cuida do espaço.</summary>
    public bool RequireSpaceApproval { get; set; } = true;

    /// <summary>Até quantas semanas um horário pode ser repetido de uma vez.</summary>
    public int MaxRecurringWeeks { get; set; } = 12;

    /// <summary>Até quantos dias depois do atendimento dá para avaliar.</summary>
    public int ReviewWindowDays { get; set; } = 30;

    /// <summary>Se serviços podem ser abertos a visitantes (além de moradores).</summary>
    public bool AllowVisitorAudience { get; set; } = true;

    /// <summary>Cobrar pelo app exige conta de recebimento cadastrada.</summary>
    public bool RequireReceivingAccountForInApp { get; set; } = true;

    /// <summary>Fuso (IANA ou Windows) usado no texto dos avisos; o app mostra no fuso do aparelho.</summary>
    public string NotificationTimeZone { get; set; } = "America/Sao_Paulo";

    /// <summary>O fuso dos avisos; se o sistema não conhecer o nome, UTC.</summary>
    public TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(NotificationTimeZone);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    // Sem valor inicial de propósito: o binder de configuração somaria a lista do deploy à padrão.
    public string[]? Categories { get; set; }

    public static readonly string[] DefaultCategories =
        { "Yoga", "Meditação", "Massagem", "Terapia sonora", "Pilates", "Reiki", "Dança", "Outro" };

    public IReadOnlyList<string> EffectiveCategories => Categories is { Length: > 0 } ? Categories : DefaultCategories;

    /// <summary>Taxa da plataforma de um valor, arredondada para baixo (nunca passa do valor).</summary>
    public long FeeFor(long priceCents) =>
        Math.Clamp((long)Math.Floor(priceCents * PlatformFeePercent / 100m), 0, priceCents);

    /// <summary>Falha na subida com padrões fora de faixa, em vez de falhar a cada pedido.</summary>
    public WellnessOptions Validate()
    {
        void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException($"Invalid Wellness configuration: {what}.");
        }

        Check(PlatformFeePercent is >= 0 and <= 50, "PlatformFeePercent must be between 0 and 50");
        Check(MaxCancellationHours is >= 0 and <= Arah.Domain.Wellness.WellnessLimits.HardMaxCancellationHours, "MaxCancellationHours out of range");
        Check(DefaultCancellationHours >= 0 && DefaultCancellationHours <= MaxCancellationHours, "DefaultCancellationHours must be within MaxCancellationHours");
        Check(MaxCapacity is >= 1 and <= Arah.Domain.Wellness.WellnessLimits.HardMaxCapacity, "MaxCapacity out of range");
        Check(MinDurationMinutes >= 1 && MinDurationMinutes <= MaxDurationMinutes, "MinDurationMinutes must be at most MaxDurationMinutes");
        Check(MaxDurationMinutes <= Arah.Domain.Wellness.WellnessLimits.HardMaxDurationMinutes, "MaxDurationMinutes out of range");
        Check(MaxPriceCents is >= 1 and <= Arah.Domain.Wellness.WellnessLimits.HardMaxPriceCents, "MaxPriceCents out of range");
        Check(PaymentHoldMinutes is >= 1 and <= 24 * 60, "PaymentHoldMinutes out of range");
        Check(MinLeadMinutes is >= 0 and <= 7 * 24 * 60, "MinLeadMinutes out of range");
        Check(MaxDaysAhead is >= 1 and <= 730, "MaxDaysAhead out of range");
        Check(PayoutReleaseHours is >= 0 and <= 24 * 60, "PayoutReleaseHours out of range");
        Check(RefundRetryMinutes is >= 1 and <= 24 * 60, "RefundRetryMinutes out of range");
        Check(MaxRecurringWeeks is >= 1 and <= 52, "MaxRecurringWeeks out of range");
        Check(ReviewWindowDays is >= 1 and <= 365, "ReviewWindowDays out of range");
        Check(EffectiveCategories.Count <= 30 && EffectiveCategories.All(c => !string.IsNullOrWhiteSpace(c) && c.Trim().Length <= Arah.Domain.Wellness.WellnessLimits.MaxCategoryLength),
            "Categories must be non-empty and short");
        return this;
    }
}
