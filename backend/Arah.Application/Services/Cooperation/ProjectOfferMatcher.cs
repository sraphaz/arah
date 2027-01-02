using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Domain.Projects;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services.Cooperation;

/// <summary>
/// Um projeto precisa de algo que alguém do território já oferece (FASE65): a pessoa é avisada e decide se contribui.
/// Compara as palavras dos títulos, sem nota nem IA.
/// </summary>
public sealed class ProjectOfferMatcher
{
    /// <summary>Quantas ofertas abertas, das mais recentes, são comparadas.</summary>
    private const int OffersToCompare = 200;

    /// <summary>Quantas pessoas uma necessidade avisa.</summary>
    private const int MaxRecipients = 20;

    private readonly IDemandRepository _demands;
    private readonly IProjectRepository _projects;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IUserBlockRepository _blocks;
    private readonly IEventBus _eventBus;

    public ProjectOfferMatcher(
        IDemandRepository demands,
        IProjectRepository projects,
        ITerritoryMembershipRepository memberships,
        IUserBlockRepository blocks,
        IEventBus eventBus)
    {
        _demands = demands;
        _projects = projects;
        _memberships = memberships;
        _blocks = blocks;
        _eventBus = eventBus;
    }

    /// <summary>
    /// Avisa quem oferece algo parecido com a necessidade nova, uma vez cada. Ficam de fora a organização, quem já
    /// ajuda no projeto, quem saiu do território e quem bloqueou (ou foi bloqueado por) alguém da organização.
    /// </summary>
    public async Task NotifyAsync(Project project, ProjectNeed need, CancellationToken cancellationToken)
    {
        if (!project.IsOpen) return;

        var offers = await _demands.ListByTerritoryAsync(
            project.TerritoryId, new[] { DemandStatus.Active }, 0, OffersToCompare, cancellationToken, null, DemandDirection.Offer);
        var people = offers
            .Where(o => TradeMatching.Answers(o.Title, need.Title))
            .Select(o => o.CreatedByUserId)
            .Distinct()
            .ToList();
        if (people.Count == 0) return;

        var organizers = (await _projects.ListParticipantsAsync(project.Id, cancellationToken))
            .Where(p => p.Role == ProjectRole.Organizer)
            .Select(p => p.UserId)
            .ToList();
        var leftOut = (await _projects.ListCommitmentsAsync(project.Id, cancellationToken))
            .Where(c => c.Counts)
            .Select(c => c.UserId)
            .Concat(organizers)
            .ToHashSet();
        foreach (var organizer in organizers)
            leftOut.UnionWith(await _blocks.GetBlockedUserIdsAsync(organizer, cancellationToken));

        var notified = 0;
        foreach (var person in people.Where(p => !leftOut.Contains(p)))
        {
            if (notified == MaxRecipients) return;
            if (await _memberships.GetByUserAndTerritoryAsync(person, project.TerritoryId, cancellationToken) is null) continue;
            if ((await _blocks.GetBlockedUserIdsAsync(person, cancellationToken)).Intersect(organizers).Any()) continue;
            await _eventBus.PublishAsync(
                new ProjectNotificationEvent(
                    person, ProjectNotificationKind.NeedMatchesOffer, project.Id, project.TerritoryId, project.Title, need.Title, DateTime.UtcNow),
                cancellationToken);
            notified++;
        }
    }
}
