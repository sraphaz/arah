using Arah.Application.Interfaces;
using Arah.Domain.Projects;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Implementação InMemory de IProjectRepository usando InMemorySharedStore. Um lock único para o agregado.</summary>
public sealed class InMemoryProjectRepository : IProjectRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryProjectRepository(InMemorySharedStore store) => _store = store;

    private object Gate => _store.Projects;

    public Task AddAsync(Project project, CancellationToken cancellationToken)
    {
        lock (Gate) _store.Projects.Add(project);
        return Task.CompletedTask;
    }

    public Task<Project?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken)
    {
        lock (Gate) return Task.FromResult(_store.Projects.FirstOrDefault(p => p.Id == projectId));
    }

    public Task UpdateAsync(Project project, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.Projects.FindIndex(p => p.Id == project.Id);
            if (index >= 0) _store.Projects[index] = project;
        }

        return Task.CompletedTask;
    }

    public Task<bool> TryActivateAsync(Guid projectId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var project = _store.Projects.FirstOrDefault(p => p.Id == projectId);
            return Task.FromResult(project is not null && project.Activate(nowUtc));
        }
    }

    public Task<IReadOnlyList<Project>> ListByTerritoryAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<Project> list = _store.Projects
                .Where(p => p.TerritoryId == territoryId && !p.HiddenByModeration)
                .OrderByDescending(p => p.UpdatedAtUtc)
                .ThenBy(p => p.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyCollection<Guid>> ListProjectIdsInvolvingUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var ids = _store.Projects.Where(p => p.CreatedByUserId == userId).Select(p => p.Id)
                .Concat(_store.ProjectParticipants.Where(x => x.UserId == userId).Select(x => x.ProjectId))
                .Concat(_store.ProjectFollowers.Where(x => x.UserId == userId).Select(x => x.ProjectId))
                .Concat(_store.ProjectCommitments.Where(x => x.UserId == userId).Select(x => x.ProjectId))
                .ToHashSet();
            return Task.FromResult<IReadOnlyCollection<Guid>>(ids);
        }
    }

    public Task<IReadOnlyCollection<Guid>> ListProjectIdsForUserAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var inTerritory = _store.Projects.Where(p => p.TerritoryId == territoryId).Select(p => p.Id).ToHashSet();
            var ids = _store.ProjectParticipants.Where(x => x.UserId == userId).Select(x => x.ProjectId)
                .Concat(_store.ProjectFollowers.Where(x => x.UserId == userId).Select(x => x.ProjectId))
                .Concat(_store.ProjectCommitments.Where(x => x.UserId == userId).Select(x => x.ProjectId))
                .Where(inTerritory.Contains)
                .ToHashSet();
            return Task.FromResult<IReadOnlyCollection<Guid>>(ids);
        }
    }

    public Task<bool> TryAddParticipantAsync(ProjectParticipant participant, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.ProjectParticipants.Any(x => x.ProjectId == participant.ProjectId && x.UserId == participant.UserId))
                return Task.FromResult(false);
            _store.ProjectParticipants.Add(participant);
            return Task.FromResult(true);
        }
    }

    public Task<bool> RemoveParticipantAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult(_store.ProjectParticipants.RemoveAll(x => x.ProjectId == projectId && x.UserId == userId) > 0);
        }
    }

    public Task<bool> PromoteToOrganizerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var i = _store.ProjectParticipants.FindIndex(x => x.ProjectId == projectId && x.UserId == userId);
            if (i < 0 || _store.ProjectParticipants[i].Role == ProjectRole.Organizer) return Task.FromResult(false);
            _store.ProjectParticipants[i] = _store.ProjectParticipants[i] with { Role = ProjectRole.Organizer };
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<ProjectParticipant>> ListParticipantsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<ProjectParticipant> list = _store.ProjectParticipants
                .Where(x => x.ProjectId == projectId)
                .OrderBy(x => x.JoinedAtUtc)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyDictionary<Guid, int>> CountParticipantsAsync(IReadOnlyCollection<Guid> projectIds, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyDictionary<Guid, int> counts = _store.ProjectParticipants
                .Where(x => projectIds.Contains(x.ProjectId))
                .GroupBy(x => x.ProjectId)
                .ToDictionary(g => g.Key, g => g.Count());
            return Task.FromResult(counts);
        }
    }

    public Task<IReadOnlyDictionary<Guid, int>> CountRecentParticipantsAsync(
        IReadOnlyCollection<Guid> projectIds, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyDictionary<Guid, int> counts = _store.ProjectParticipants
                .Where(x => projectIds.Contains(x.ProjectId) && x.JoinedAtUtc >= sinceUtc)
                .GroupBy(x => x.ProjectId)
                .ToDictionary(g => g.Key, g => g.Count());
            return Task.FromResult(counts);
        }
    }

    public Task<bool> TryAddFollowerAsync(ProjectFollower follower, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.ProjectFollowers.Any(x => x.ProjectId == follower.ProjectId && x.UserId == follower.UserId))
                return Task.FromResult(false);
            _store.ProjectFollowers.Add(follower);
            return Task.FromResult(true);
        }
    }

    public Task<bool> RemoveFollowerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult(_store.ProjectFollowers.RemoveAll(x => x.ProjectId == projectId && x.UserId == userId) > 0);
        }
    }

    public Task<bool> IsFollowingAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate) return Task.FromResult(_store.ProjectFollowers.Any(x => x.ProjectId == projectId && x.UserId == userId));
    }

    public Task AddNeedAsync(ProjectNeed need, CancellationToken cancellationToken)
    {
        lock (Gate) _store.ProjectNeeds.Add(need);
        return Task.CompletedTask;
    }

    public Task UpdateNeedAsync(ProjectNeed need, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.ProjectNeeds.FindIndex(n => n.Id == need.Id);
            if (index >= 0) _store.ProjectNeeds[index] = need;
        }

        return Task.CompletedTask;
    }

    public Task<bool> RemoveNeedAsync(Guid needId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.ProjectCommitments.Any(c => c.NeedId == needId && c.IsOpen)) return Task.FromResult(false);
            return Task.FromResult(_store.ProjectNeeds.RemoveAll(n => n.Id == needId) > 0);
        }
    }

    public Task<ProjectNeed?> GetNeedAsync(Guid needId, CancellationToken cancellationToken)
    {
        lock (Gate) return Task.FromResult(_store.ProjectNeeds.FirstOrDefault(n => n.Id == needId));
    }

    public Task<IReadOnlyList<ProjectNeed>> ListNeedsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<ProjectNeed> list = _store.ProjectNeeds
                .Where(n => n.ProjectId == projectId)
                .OrderBy(n => n.Order)
                .ThenBy(n => n.Title)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<bool> TryAddCommitmentAsync(ProjectCommitment commitment, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.ProjectCommitments.Any(c => c.NeedId == commitment.NeedId && c.UserId == commitment.UserId && c.IsOpen))
                return Task.FromResult(false);
            _store.ProjectCommitments.Add(commitment);
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryChangeCommitmentStatusAsync(
        Guid commitmentId,
        IReadOnlyCollection<ProjectCommitmentStatus> from,
        ProjectCommitmentStatus to,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var commitment = _store.ProjectCommitments.FirstOrDefault(c => c.Id == commitmentId);
            return Task.FromResult(commitment is not null && commitment.TryMove(from, to, nowUtc));
        }
    }

    public Task<ProjectCommitment?> GetCommitmentAsync(Guid commitmentId, CancellationToken cancellationToken)
    {
        lock (Gate) return Task.FromResult(_store.ProjectCommitments.FirstOrDefault(c => c.Id == commitmentId));
    }

    public Task<IReadOnlyList<ProjectCommitment>> ListCommitmentsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<ProjectCommitment> list = _store.ProjectCommitments
                .Where(c => c.ProjectId == projectId)
                .OrderBy(c => c.CreatedAtUtc)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task AddHistoryAsync(ProjectHistoryEntry entry, CancellationToken cancellationToken)
    {
        lock (Gate) _store.ProjectHistory.Add(entry);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ProjectHistoryEntry>> ListHistoryAsync(Guid projectId, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<ProjectHistoryEntry> list = _store.ProjectHistory
                .Where(h => h.ProjectId == projectId)
                .OrderByDescending(h => h.AtUtc)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }
}
