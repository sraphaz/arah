using Arah.Application.Interfaces;
using Arah.Domain.Demands;

namespace Arah.Application.Services.Cooperation;

/// <summary>Os dias e horários de uma oferta de serviço (FASE65): quem publicou diz quando atende, e quem vê a oferta os vê.</summary>
public sealed class OfferScheduleService
{
    private readonly DemandService _demands;
    private readonly IDemandOfferTermsStore _terms;

    public OfferScheduleService(DemandService demands, IDemandOfferTermsStore terms)
    {
        _demands = demands;
        _terms = terms;
    }

    /// <summary>Confere os horários de uma oferta. Só oferta de serviço tem horários.</summary>
    public static CommunityResult<IReadOnlyList<WeeklySlot>> Plan(DemandKind kind, DemandDirection direction, IReadOnlyCollection<WeeklySlot> slots)
    {
        if (slots.Count > 0 && (kind != DemandKind.Service || direction != DemandDirection.Offer))
            return CommunityResult<IReadOnlyList<WeeklySlot>>.Fail(CommunityError.Invalid, "Only service offers have weekly slots.");
        var (week, error) = WeeklySlot.PlanWeek(slots);
        return error is null
            ? CommunityResult<IReadOnlyList<WeeklySlot>>.Ok(week)
            : CommunityResult<IReadOnlyList<WeeklySlot>>.Fail(CommunityError.Invalid, error);
    }

    /// <summary>Troca os horários de uma oferta no ar (só quem publicou); lista vazia tira todos.</summary>
    public async Task<CommunityResult<DemandDetail>> SetAsync(
        Guid userId, Guid demandId, IReadOnlyCollection<WeeklySlot> slots, CancellationToken cancellationToken)
    {
        var found = await _demands.GetAsync(userId, demandId, cancellationToken);
        if (!found.IsSuccess) return found;
        var demand = found.Value!.Summary.Demand;
        if (demand.CreatedByUserId != userId)
            return CommunityResult<DemandDetail>.Fail(CommunityError.Forbidden, "Only who published the offer can change its weekly slots.");
        var plan = Plan(demand.Kind, demand.Direction, slots);
        if (!plan.IsSuccess) return CommunityResult<DemandDetail>.Fail(plan.Error!.Value, plan.Message!);
        if (demand.Status != DemandStatus.Active)
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "Only an open offer can change its weekly slots.");

        await _terms.SetWeeklySlotsAsync(demandId, userId, plan.Value!, demand.CreatedAtUtc, cancellationToken);
        return found;
    }
}
