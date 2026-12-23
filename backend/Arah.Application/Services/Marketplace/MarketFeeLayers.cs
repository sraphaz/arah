using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

/// <summary>Padrões do modelo de duas camadas (ADR-027). Percentuais em pontos (4 = 4%).</summary>
public sealed class MarketFeeLayersOptions
{
    public const string SectionName = "MarketFees";

    /// <summary>Camada da plataforma quando ainda não há valor gravado (o banco já nasce com 4%).</summary>
    public decimal PlatformDefaultPercent { get; set; } = 4m;

    /// <summary>Camada do território quando a curadoria não configurou nada.</summary>
    public decimal TerritoryDefaultPercent { get; set; } = 3m;

    /// <summary>Teto da camada do território.</summary>
    public decimal TerritoryMaxPercent { get; set; } = 10m;

    /// <summary>Parte da camada do território que vai ao parceiro local que trouxe a loja (onda 2).</summary>
    public decimal PartnerShareOfTerritoryPercent { get; set; } = 50m;

    /// <summary>Teto da camada da plataforma.</summary>
    public decimal PlatformMaxPercent { get; set; } = 10m;

    /// <summary>Aviso público mínimo para mudar a camada da plataforma.</summary>
    public int PlatformChangeNoticeDays { get; set; } = 60;
}

public enum PlatformLayerScheduleOutcome
{
    Scheduled,
    OutOfRange,
    NoticeTooShort,
    ChangeAlreadyPending
}

/// <summary>
/// Taxa do Mercado em duas camadas (ADR-027, FASE66): plataforma (global, só a administração muda, com aviso de
/// 60 dias) + território (0 a 10%, padrão 3%, curadoria eleita). A camada do território vai ao fundo (e, na onda 2,
/// metade ao parceiro local). Pedidos criados antes do modelo continuam com a divisão antiga.
/// </summary>
public sealed class MarketFeeLayers
{
    private readonly IPlatformLayerRateStore _store;
    private readonly Func<DateTimeOffset> _clock;

    public MarketFeeLayers(IPlatformLayerRateStore store, MarketFeeLayersOptions? options = null, Func<DateTimeOffset>? clock = null)
    {
        _store = store;
        Options = options ?? new MarketFeeLayersOptions();
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public MarketFeeLayersOptions Options { get; }

    /// <summary>Camada da plataforma em vigor em <paramref name="atUtc"/>; nulo se o modelo ainda não valia.</summary>
    public async Task<PlatformLayerRate?> PlatformRateAtAsync(DateTimeOffset atUtc, CancellationToken cancellationToken)
    {
        var rates = await _store.ListAsync(cancellationToken);
        return rates
            .Where(r => r.EffectiveFromUtc <= atUtc)
            .OrderByDescending(r => r.EffectiveFromUtc)
            .ThenByDescending(r => r.CreatedAtUtc)
            .FirstOrDefault();
    }

    public async Task<decimal?> PlatformPercentAtAsync(DateTimeOffset atUtc, CancellationToken cancellationToken) =>
        (await PlatformRateAtAsync(atUtc, cancellationToken))?.Percent;

    /// <summary>Próxima mudança agendada da camada da plataforma, se houver.</summary>
    public async Task<PlatformLayerRate?> ScheduledAsync(CancellationToken cancellationToken)
    {
        var now = _clock();
        var rates = await _store.ListAsync(cancellationToken);
        return rates.Where(r => r.EffectiveFromUtc > now).OrderBy(r => r.EffectiveFromUtc).FirstOrDefault();
    }

    /// <summary>Camada do território, em pontos, para uma configuração percentual (nula = padrão).</summary>
    public decimal TerritoryPercentFor(PlatformFeeConfig? config) =>
        config is { FeeMode: PlatformFeeMode.Percentage } ? config.FeeValue * 100m : Options.TerritoryDefaultPercent;

    /// <summary>
    /// Taxa de uma linha do pedido: plataforma sobre o valor + camada do território (percentual, fixa por unidade
    /// ou o padrão quando não há configuração).
    /// </summary>
    public decimal LineFee(decimal platformPercent, PlatformFeeConfig? territoryConfig, decimal lineSubtotal, int quantity)
    {
        var platform = lineSubtotal * platformPercent / 100m;
        var territory = territoryConfig switch
        {
            { FeeMode: PlatformFeeMode.Fixed } fixedConfig => fixedConfig.FeeValue * quantity,
            { FeeMode: PlatformFeeMode.Percentage } percentConfig => lineSubtotal * percentConfig.FeeValue,
            _ => lineSubtotal * Options.TerritoryDefaultPercent / 100m
        };

        return platform + territory;
    }

    /// <summary>Agenda uma nova camada da plataforma (só a administração chama; o controller confere).</summary>
    public async Task<(PlatformLayerScheduleOutcome Outcome, PlatformLayerRate? Rate)> ScheduleAsync(
        Guid adminUserId,
        decimal percent,
        DateTimeOffset effectiveFromUtc,
        CancellationToken cancellationToken)
    {
        // A plataforma nunca fica em zero (com o território em 0%, a venda sairia sem taxa nenhuma).
        if (percent <= 0 || percent > Options.PlatformMaxPercent || decimal.Round(percent, 2) != percent)
        {
            return (PlatformLayerScheduleOutcome.OutOfRange, null);
        }

        var now = _clock();
        if (effectiveFromUtc < now.AddDays(Options.PlatformChangeNoticeDays))
        {
            return (PlatformLayerScheduleOutcome.NoticeTooShort, null);
        }

        // Uma mudança anunciada por vez: a próxima só depois que a anterior valer (o aviso público fica completo).
        var rate = new PlatformLayerRate(Guid.NewGuid(), percent, effectiveFromUtc.ToUniversalTime(), now, adminUserId);
        return await _store.TryAddWhenNonePendingAsync(rate, now, cancellationToken)
            ? (PlatformLayerScheduleOutcome.Scheduled, rate)
            : (PlatformLayerScheduleOutcome.ChangeAlreadyPending, null);
    }
}

/// <summary>
/// Camada da plataforma em memória (modo sem banco e testes). Nasce com o padrão em vigor a partir de
/// <paramref name="effectiveFromUtc"/> (sem data: desde sempre), como a migração faz no banco.
/// </summary>
public sealed class PlatformLayerRateMemory : IPlatformLayerRateStore
{
    private readonly object _gate = new();
    private readonly List<PlatformLayerRate> _rates = new();

    public PlatformLayerRateMemory(MarketFeeLayersOptions? options = null, DateTimeOffset? effectiveFromUtc = null, bool seedDefault = true)
    {
        if (seedDefault)
        {
            var from = effectiveFromUtc ?? DateTimeOffset.MinValue;
            _rates.Add(new PlatformLayerRate(Guid.Empty, (options ?? new MarketFeeLayersOptions()).PlatformDefaultPercent,
                from, from, null));
        }
    }

    public Task<IReadOnlyList<PlatformLayerRate>> ListAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<PlatformLayerRate>>(_rates.ToList());
        }
    }

    public Task AddAsync(PlatformLayerRate rate, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _rates.Add(rate);
        }

        return Task.CompletedTask;
    }

    public Task<bool> TryAddWhenNonePendingAsync(PlatformLayerRate rate, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_rates.Any(r => r.EffectiveFromUtc > nowUtc))
            {
                return Task.FromResult(false);
            }

            _rates.Add(rate);
            return Task.FromResult(true);
        }
    }
}
