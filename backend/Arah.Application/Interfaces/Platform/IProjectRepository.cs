using Arah.Domain.Projects;

namespace Arah.Application.Interfaces;

/// <summary>
/// Projetos do território (FASE63), participantes, seguidores, necessidades e compromissos.
/// Mudanças de estado de compromisso são condicionais (só acontecem se o estado ainda for o esperado).
/// </summary>
public interface IProjectRepository
{
    Task AddAsync(Project project, CancellationToken cancellationToken);
    Task<Project?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>Grava título, objetivo, área, status, etapas e moderação.</summary>
    Task UpdateAsync(Project project, CancellationToken cancellationToken);

    /// <summary>Formação → ativo numa escrita condicional: entre entradas simultâneas, só uma ativa.</summary>
    Task<bool> TryActivateAsync(Guid projectId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Projetos visíveis do território (não ocultos), atualizados mais recentemente primeiro.</summary>
    Task<IReadOnlyList<Project>> ListByTerritoryAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Ids dos projetos do território em que a pessoa participa, que segue ou em que ofereceu ajuda.</summary>
    Task<IReadOnlyCollection<Guid>> ListProjectIdsForUserAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Ids dos projetos, em qualquer território, que a pessoa criou, em que participa, que segue ou em que
    /// ofereceu ajuda (exportação e exclusão de conta, LGPD).
    /// </summary>
    Task<IReadOnlyCollection<Guid>> ListProjectIdsInvolvingUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Grava a participação se ainda não existir. Devolve se gravou.</summary>
    Task<bool> TryAddParticipantAsync(ProjectParticipant participant, CancellationToken cancellationToken);
    Task<bool> RemoveParticipantAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Passa uma participação a organizar (numa escrita só, sem remover). Devolve se mudou.</summary>
    Task<bool> PromoteToOrganizerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProjectParticipant>> ListParticipantsAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>Participantes por projeto.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountParticipantsAsync(IReadOnlyCollection<Guid> projectIds, CancellationToken cancellationToken);

    /// <summary>Participações que entraram desde <paramref name="sinceUtc"/>, por projeto (destaques).</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountRecentParticipantsAsync(IReadOnlyCollection<Guid> projectIds, DateTime sinceUtc, CancellationToken cancellationToken);

    Task<bool> TryAddFollowerAsync(ProjectFollower follower, CancellationToken cancellationToken);
    Task<bool> RemoveFollowerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);
    Task<bool> IsFollowingAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);

    Task AddNeedAsync(ProjectNeed need, CancellationToken cancellationToken);
    Task UpdateNeedAsync(ProjectNeed need, CancellationToken cancellationToken);
    /// <summary>Remove a necessidade só se não houver compromisso em aberto (Offered/Confirmed); devolve se removeu.</summary>
    Task<bool> RemoveNeedAsync(Guid needId, CancellationToken cancellationToken);
    Task<ProjectNeed?> GetNeedAsync(Guid needId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProjectNeed>> ListNeedsAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>
    /// Grava o compromisso se a pessoa não tiver outro em aberto (oferecido ou confirmado) na
    /// mesma necessidade. No banco, um índice único parcial garante isso. Devolve se gravou.
    /// </summary>
    Task<bool> TryAddCommitmentAsync(ProjectCommitment commitment, CancellationToken cancellationToken);

    Task<bool> TryChangeCommitmentStatusAsync(
        Guid commitmentId,
        IReadOnlyCollection<ProjectCommitmentStatus> from,
        ProjectCommitmentStatus to,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    Task<ProjectCommitment?> GetCommitmentAsync(Guid commitmentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProjectCommitment>> ListCommitmentsAsync(Guid projectId, CancellationToken cancellationToken);

    Task AddHistoryAsync(ProjectHistoryEntry entry, CancellationToken cancellationToken);

    /// <summary>Últimas alterações, mais recentes primeiro.</summary>
    Task<IReadOnlyList<ProjectHistoryEntry>> ListHistoryAsync(Guid projectId, int take, CancellationToken cancellationToken);
}
