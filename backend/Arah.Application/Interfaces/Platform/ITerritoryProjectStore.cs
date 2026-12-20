using Arah.Domain.Projects;

namespace Arah.Application.Interfaces;

/// <summary>Filtro da lista de projetos de um território.</summary>
public sealed record TerritoryProjectQuery(
    IReadOnlyCollection<ProjectStatus> Statuses,
    ProjectCategory? Category,
    bool IncludeResidentsOnly,
    int Skip,
    int Take);

/// <summary>
/// Guarda o projeto como agregado (ADR-026). <see cref="SaveAsync"/> só grava se a versão guardada ainda for a
/// esperada e então soma 1 na versão: duas edições ao mesmo tempo não se sobrescrevem.
/// </summary>
public interface ITerritoryProjectStore
{
    Task AddAsync(TerritoryProject project, CancellationToken cancellationToken);

    Task<TerritoryProject?> GetAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>Grava se a versão guardada for <paramref name="expectedVersion"/>; falso se outra gravação chegou antes.</summary>
    Task<bool> SaveAsync(TerritoryProject project, int expectedVersion, CancellationToken cancellationToken);

    /// <summary>Projetos do território, atualizados mais recentemente primeiro, e o total do filtro.</summary>
    Task<(IReadOnlyList<TerritoryProject> Items, int Total)> ListAsync(
        Guid territoryId, TerritoryProjectQuery query, CancellationToken cancellationToken);

    /// <summary>Projetos do território em que a pessoa participa (qualquer papel), mais recentes primeiro, até 200.</summary>
    Task<IReadOnlyList<TerritoryProject>> ListByParticipantAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Todos os projetos, em qualquer território, em que a pessoa aparece: criou, participa, ofereceu contribuição ou
    /// escreveu na linha do tempo. Sem limite (exportação e exclusão de conta, LGPD).
    /// </summary>
    Task<IReadOnlyList<TerritoryProject>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken);
}
