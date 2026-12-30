using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.GroupBuys;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Implementação InMemory de IGroupBuyRepository usando InMemorySharedStore (um lock para compras e adesões).</summary>
public sealed class InMemoryGroupBuyRepository : IGroupBuyRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryGroupBuyRepository(InMemorySharedStore store) => _store = store;

    private object Gate => _store.GroupBuys;

    public Task AddAsync(GroupBuy groupBuy, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.GroupBuys.Add(groupBuy);
        }

        return Task.CompletedTask;
    }

    public Task<GroupBuy?> GetByIdAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult(_store.GroupBuys.FirstOrDefault(g => g.Id == groupBuyId));
        }
    }

    public Task<IReadOnlyList<GroupBuy>> ListOpenByTerritoryAsync(
        Guid territoryId,
        IReadOnlyCollection<Guid> excludedOrganizerIds,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<GroupBuy> list = _store.GroupBuys
                .Where(g => g.TerritoryId == territoryId && g.Status == GroupBuyStatus.Open &&
                            !excludedOrganizerIds.Contains(g.OrganizerUserId))
                .OrderBy(g => g.DeadlineUtc)
                .ThenBy(g => g.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<GroupBuy>> ListMineAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var joined = _store.GroupBuyParticipants.Where(p => p.UserId == userId).Select(p => p.GroupBuyId).ToHashSet();
            IReadOnlyList<GroupBuy> list = _store.GroupBuys
                .Where(g => g.TerritoryId == territoryId && (g.OrganizerUserId == userId || joined.Contains(g.Id)))
                .OrderByDescending(g => g.CreatedAtUtc)
                .ThenBy(g => g.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<GroupBuyClosing> TryCloseAsync(
        Guid groupBuyId,
        GroupBuyStatus to,
        bool requireParticipants,
        DateTime nowUtc,
        Func<GroupBuy, IReadOnlyList<GroupBuyParticipant>, GroupBuyClosingEffects> decideEffects,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var groupBuy = _store.GroupBuys.FirstOrDefault(g => g.Id == groupBuyId);
            if (groupBuy is null || groupBuy.Status != GroupBuyStatus.Open)
            {
                return Task.FromResult(new GroupBuyClosing(GroupBuyCloseOutcome.NotOpen, Array.Empty<GroupBuyParticipant>(), null));
            }

            IReadOnlyList<GroupBuyParticipant> participants = _store.GroupBuyParticipants
                .Where(p => p.GroupBuyId == groupBuyId)
                .OrderBy(p => p.JoinedAtUtc)
                .ToList();
            if (requireParticipants && participants.Count == 0)
            {
                return Task.FromResult(new GroupBuyClosing(GroupBuyCloseOutcome.NoParticipants, participants, null));
            }

            var effects = decideEffects(groupBuy, participants);
            groupBuy.TryMove(GroupBuyStatus.Open, to, nowUtc);
            if (effects.NextRound is { } nextRound)
            {
                _store.GroupBuys.Add(nextRound);
                groupBuy.LinkNextRound(nextRound.Id);
            }

            // Sem outbox neste repositório: o serviço enfileira o aviso.
            return Task.FromResult(new GroupBuyClosing(GroupBuyCloseOutcome.Closed, participants, effects.Notice));
        }
    }

    public Task<bool> TrySetRecurrenceAsync(Guid groupBuyId, GroupBuyRecurrence recurrence, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var groupBuy = _store.GroupBuys.FirstOrDefault(g => g.Id == groupBuyId);
            return Task.FromResult(groupBuy is not null && groupBuy.TrySetRecurrence(recurrence, nowUtc));
        }
    }

    public Task<GroupBuyPickupChange> TrySetPickupAsync(
        Guid groupBuyId,
        string? pickup,
        DateTime nowUtc,
        Func<GroupBuy, IReadOnlyList<GroupBuyParticipant>, OutboxMessage?> buildNotice,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var groupBuy = _store.GroupBuys.FirstOrDefault(g => g.Id == groupBuyId);
            if (groupBuy is null || groupBuy.Status == GroupBuyStatus.Cancelled)
            {
                return Task.FromResult(new GroupBuyPickupChange(false, null));
            }

            // Sem outbox neste repositório: o serviço enfileira o aviso.
            var notice = buildNotice(groupBuy, _store.GroupBuyParticipants.Where(p => p.GroupBuyId == groupBuyId).ToList());
            return Task.FromResult(new GroupBuyPickupChange(groupBuy.TrySetPickup(pickup, nowUtc), notice));
        }
    }

    public Task ClearPickupsByOrganizerAsync(Guid organizerUserId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.GroupBuys.Where(g => g.OrganizerUserId == organizerUserId).ToList().ForEach(g => g.ClearPickup());
        }

        return Task.CompletedTask;
    }

    public Task<bool> TrySetNextItemOptionsAsync(
        Guid groupBuyId,
        IReadOnlyList<string> options,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var groupBuy = _store.GroupBuys.FirstOrDefault(g => g.Id == groupBuyId);
            return Task.FromResult(groupBuy is not null && groupBuy.TrySetNextItemOptions(options, nowUtc));
        }
    }

    public Task<bool> TrySetNextItemVotesAsync(
        Guid groupBuyId,
        Guid userId,
        IReadOnlyList<string> options,
        IReadOnlyList<string> votes,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var groupBuy = _store.GroupBuys.FirstOrDefault(g => g.Id == groupBuyId);
            var index = _store.GroupBuyParticipants.FindIndex(p => p.GroupBuyId == groupBuyId && p.UserId == userId);
            if (groupBuy is null || !groupBuy.IsJoinable(nowUtc) || !groupBuy.HasNextItemsVote ||
                !groupBuy.NextItemOptions.SequenceEqual(options) || index < 0)
            {
                return Task.FromResult(false);
            }

            _store.GroupBuyParticipants[index] = _store.GroupBuyParticipants[index] with { NextItemVotes = votes, UpdatedAtUtc = nowUtc };
            return Task.FromResult(true);
        }
    }

    public Task ClearNextItemVotesAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var participants = _store.GroupBuyParticipants;
            for (var i = 0; i < participants.Count; i++)
            {
                if (participants[i].UserId == userId)
                {
                    participants[i] = participants[i] with { NextItemVotes = Array.Empty<string>() };
                }
            }
        }

        return Task.CompletedTask;
    }

    public Task<bool> TryUpsertParticipantAsync(GroupBuyParticipant participant, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var groupBuy = _store.GroupBuys.FirstOrDefault(g => g.Id == participant.GroupBuyId);
            if (groupBuy is null || !groupBuy.IsJoinable(nowUtc))
            {
                return Task.FromResult(false);
            }

            var votes = _store.GroupBuyParticipants
                .FirstOrDefault(p => p.GroupBuyId == participant.GroupBuyId && p.UserId == participant.UserId)?.NextItemVotes;
            _store.GroupBuyParticipants.RemoveAll(p => p.GroupBuyId == participant.GroupBuyId && p.UserId == participant.UserId);
            _store.GroupBuyParticipants.Add(participant with { NextItemVotes = votes ?? participant.NextItemVotes });
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryRemoveParticipantAsync(
        Guid groupBuyId,
        Guid userId,
        DateTime nowUtc,
        CancellationToken cancellationToken,
        bool ignoreDeadline = false)
    {
        lock (Gate)
        {
            var groupBuy = _store.GroupBuys.FirstOrDefault(g => g.Id == groupBuyId);
            var canLeave = groupBuy is not null &&
                           (ignoreDeadline ? groupBuy.Status == GroupBuyStatus.Open : groupBuy.IsJoinable(nowUtc));
            if (!canLeave)
            {
                return Task.FromResult(false);
            }

            return Task.FromResult(_store.GroupBuyParticipants.RemoveAll(p => p.GroupBuyId == groupBuyId && p.UserId == userId) > 0);
        }
    }

    public Task<GroupBuyParticipant?> GetParticipantAsync(Guid groupBuyId, Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult(_store.GroupBuyParticipants.FirstOrDefault(p => p.GroupBuyId == groupBuyId && p.UserId == userId));
        }
    }

    public Task<IReadOnlyList<GroupBuyParticipant>> ListParticipantsAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<GroupBuyParticipant> list = _store.GroupBuyParticipants
                .Where(p => p.GroupBuyId == groupBuyId)
                .OrderBy(p => p.JoinedAtUtc)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyDictionary<Guid, GroupBuyTotals>> GetTotalsAsync(IReadOnlyCollection<Guid> groupBuyIds, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyDictionary<Guid, GroupBuyTotals> totals = _store.GroupBuyParticipants
                .Where(p => groupBuyIds.Contains(p.GroupBuyId))
                .GroupBy(p => p.GroupBuyId)
                .ToDictionary(g => g.Key, g => new GroupBuyTotals(g.Sum(p => p.Quantity), g.Count()));
            return Task.FromResult(totals);
        }
    }
}
