using Arah.Application.Interfaces;
using Arah.Domain.Projects;

namespace Arah.Application.Services.Projects;

/// <summary>Projetos em memória (dev e testes), com a mesma regra de versão do Postgres.</summary>
public sealed class TerritoryProjectMemory : ITerritoryProjectStore
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, string> _documents = new();

    public Task AddAsync(TerritoryProject project, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_documents.TryAdd(project.Id, TerritoryProjectJson.Serialize(project)))
            {
                throw new InvalidOperationException("Territory project already exists.");
            }
        }

        return Task.CompletedTask;
    }

    public Task<TerritoryProject?> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(_documents.TryGetValue(projectId, out var json)
                ? TerritoryProjectJson.Deserialize(json)
                : null);
        }
    }

    public Task<bool> SaveAsync(TerritoryProject project, int expectedVersion, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_documents.TryGetValue(project.Id, out var json) || TerritoryProjectJson.Deserialize(json).Version != expectedVersion)
            {
                return Task.FromResult(false);
            }

            project.Version = expectedVersion + 1;
            _documents[project.Id] = TerritoryProjectJson.Serialize(project);
            return Task.FromResult(true);
        }
    }

    public Task<(IReadOnlyList<TerritoryProject> Items, int Total)> ListAsync(
        Guid territoryId, TerritoryProjectQuery query, CancellationToken cancellationToken)
    {
        List<TerritoryProject> all;
        lock (_gate)
        {
            all = _documents.Values.Select(TerritoryProjectJson.Deserialize).ToList();
        }

        var filtered = all
            .Where(p => p.TerritoryId == territoryId)
            .Where(p => query.Statuses.Count == 0 || query.Statuses.Contains(p.Status))
            .Where(p => query.Category is null || p.Category == query.Category)
            .Where(p => query.IncludeResidentsOnly || p.Visibility == ProjectVisibility.Public)
            .OrderByDescending(p => p.UpdatedAtUtc)
            .ThenBy(p => p.Id)
            .ToList();
        IReadOnlyList<TerritoryProject> page = filtered.Skip(query.Skip).Take(query.Take).ToList();
        return Task.FromResult((page, filtered.Count));
    }

    public Task<IReadOnlyList<TerritoryProject>> ListByParticipantAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            IReadOnlyList<TerritoryProject> mine = _documents.Values
                .Select(TerritoryProjectJson.Deserialize)
                .Where(p => p.TerritoryId == territoryId && p.Participants.Any(x => x.UserId == userId))
                .OrderByDescending(p => p.UpdatedAtUtc)
                .Take(200)
                .ToList();
            return Task.FromResult(mine);
        }
    }

    public Task<IReadOnlyList<TerritoryProject>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            IReadOnlyList<TerritoryProject> involving = _documents.Values
                .Select(TerritoryProjectJson.Deserialize)
                .Where(p => p.CreatedByUserId == userId
                    || p.Participants.Any(x => x.UserId == userId)
                    || p.Contributions.Any(x => x.UserId == userId)
                    || p.Updates.Any(x => x.AuthorUserId == userId))
                .OrderBy(p => p.CreatedAtUtc)
                .ToList();
            return Task.FromResult(involving);
        }
    }
}
