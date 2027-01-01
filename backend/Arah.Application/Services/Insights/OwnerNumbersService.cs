using Arah.Application.Interfaces;
using Arah.Domain.Stays;
using Arah.Modules.Marketplace.Application.Interfaces;

namespace Arah.Application.Services.Insights;

/// <summary>Um valor do mês em curso e o do mês passado inteiro.</summary>
public sealed record MonthPair<T>(T Current, T Previous);

/// <summary>
/// Vendas pagas dos pedidos feitos num mês. <see cref="SoldAmount"/> é a soma dos produtos; null se houve mais de
/// uma moeda, porque somá-las daria um número falso.
/// </summary>
public sealed record StoreMonth(int Sales, decimal? SoldAmount, string? Currency);

/// <summary>
/// Estadias aceitas de um mês: as que começam nele, com o valor combinado nelas, e as noites ocupadas dentro dele
/// (uma estadia que atravessa o mês conta só as noites de cada lado).
/// </summary>
public sealed record StayMonth(int Stays, int Nights, long AgreedCents);

/// <summary>Os números de quem hospeda e quantos pedidos ainda esperam resposta.</summary>
public sealed record StayNumbers(MonthPair<StayMonth> Months, int WaitingReply);

/// <summary><see cref="Store"/> é null para quem não tem loja no território; <see cref="Stays"/>, para quem não hospeda.</summary>
public sealed record OwnerNumbers(DateOnly Month, MonthPair<StoreMonth>? Store, StayNumbers? Stays);

/// <summary>
/// Números do mês para quem vende ou hospeda (MP-20, FASE67). Saem das vendas e estadias já guardadas, e cada
/// pessoa só recebe os seus.
/// </summary>
public sealed class OwnerNumbersService
{
    private static readonly TimeZoneInfo TimeZone = ResolveTimeZone();

    private readonly IStoreRepository _stores;
    private readonly ICheckoutRepository _checkouts;
    private readonly IStayRepository _stays;

    public OwnerNumbersService(IStoreRepository stores, ICheckoutRepository checkouts, IStayRepository stays)
    {
        _stores = stores;
        _checkouts = checkouts;
        _stays = stays;
    }

    public async Task<OwnerNumbers> GetAsync(Guid userId, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        // O mês vira à meia-noite daqui, e não à de Londres.
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, TimeZone));
        var month = new DateOnly(today.Year, today.Month, 1);
        return new OwnerNumbers(
            month,
            await StoreAsync(userId, territoryId, month, cancellationToken),
            await StaysAsync(userId, territoryId, month, today, cancellationToken));
    }

    private async Task<MonthPair<StoreMonth>?> StoreAsync(Guid userId, Guid territoryId, DateOnly month, CancellationToken cancellationToken)
    {
        var store = await _stores.GetByOwnerAsync(territoryId, userId, cancellationToken);
        if (store is null) return null;

        return new MonthPair<StoreMonth>(
            await StoreMonthAsync(store.Id, month, cancellationToken),
            await StoreMonthAsync(store.Id, month.AddMonths(-1), cancellationToken));
    }

    private async Task<StoreMonth> StoreMonthAsync(Guid storeId, DateOnly month, CancellationToken cancellationToken)
    {
        var sales = await _checkouts.ListPaidByStoreAsync(storeId, StartUtc(month), StartUtc(month.AddMonths(1)), cancellationToken);
        var currencies = sales.Select(s => s.Currency).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return currencies.Count > 1
            ? new StoreMonth(sales.Count, null, null)
            : new StoreMonth(sales.Count, sales.Sum(s => s.ItemsSubtotalAmount ?? 0), currencies.SingleOrDefault());
    }

    private async Task<StayNumbers?> StaysAsync(
        Guid userId, Guid territoryId, DateOnly month, DateOnly today, CancellationToken cancellationToken)
    {
        var listings = await _stays.ListByHostAsync(territoryId, userId, skip: 0, take: 1, cancellationToken);
        if (listings.Count == 0) return null;

        var previous = month.AddMonths(-1);
        var accepted = await _stays.ListHostAcceptedAsync(territoryId, userId, previous, month.AddMonths(1), cancellationToken);
        return new StayNumbers(
            new MonthPair<StayMonth>(StaysOf(accepted, month), StaysOf(accepted, previous)),
            await _stays.CountHostPendingAsync(territoryId, userId, today, cancellationToken));
    }

    private static StayMonth StaysOf(IReadOnlyList<StayRequest> accepted, DateOnly month)
    {
        var end = month.AddMonths(1);
        var starting = accepted.Where(r => r.CheckIn >= month && r.CheckIn < end).ToList();
        return new StayMonth(starting.Count, accepted.Sum(r => NightsWithin(r, month, end)), starting.Sum(r => r.TotalCents));
    }

    private static int NightsWithin(StayRequest stay, DateOnly from, DateOnly to)
    {
        var first = stay.CheckIn > from ? stay.CheckIn : from;
        var last = stay.CheckOut < to ? stay.CheckOut : to;
        return Math.Max(0, last.DayNumber - first.DayNumber);
    }

    private static DateTime StartUtc(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), TimeZone);

    private static TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
