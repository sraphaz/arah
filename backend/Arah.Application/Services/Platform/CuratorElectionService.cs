using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Governance;
using Arah.Domain.Membership;

namespace Arah.Application.Services;

/// <summary>
/// Resultado da eleição de curadoria: as pessoas mais votadas (até o número de vagas configurado,
/// só quem teve voto e ainda mora no território) recebem a curadoria. Num território em fundação, a
/// eleição encerra a fundação: a curadoria provisória da fundadora é revogada se ela não for eleita.
/// Sem nenhum voto, nada muda (ninguém perde a curadoria por falta de votos).
/// </summary>
public sealed class CuratorElectionService
{
    public const string ElectedReasonPrefix = "Eleição de curadoria";

    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IMembershipCapabilityRepository _capabilities;
    private readonly ITerritoryFoundingRepository _foundings;
    private readonly IAuditLogger _auditLogger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TerritoryFoundingOptions _options;
    private readonly CacheInvalidationService? _cacheInvalidation;

    public CuratorElectionService(
        ITerritoryMembershipRepository memberships,
        IMembershipCapabilityRepository capabilities,
        ITerritoryFoundingRepository foundings,
        IAuditLogger auditLogger,
        IUnitOfWork unitOfWork,
        TerritoryFoundingOptions? options = null,
        CacheInvalidationService? cacheInvalidation = null)
    {
        _memberships = memberships;
        _capabilities = capabilities;
        _foundings = foundings;
        _auditLogger = auditLogger;
        _unitOfWork = unitOfWork;
        _options = options ?? new TerritoryFoundingOptions();
        _cacheInvalidation = cacheInvalidation;
    }

    /// <summary>Quem foi eleito (ids das pessoas), na ordem de votos.</summary>
    public async Task<IReadOnlyList<Guid>> ApplyAsync(Voting voting, IReadOnlyDictionary<string, int> votesByOption, CancellationToken ct)
    {
        if (voting.Type != VotingType.CuratorElection) return Array.Empty<Guid>();

        var ranked = voting.Candidates
            .Select(c => (Candidate: c, Votes: votesByOption.GetValueOrDefault(c.Option)))
            .Where(x => x.Votes > 0)
            .OrderByDescending(x => x.Votes)
            .ThenBy(x => x.Candidate.Option, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (ranked.Count == 0) return Array.Empty<Guid>();

        var now = DateTime.UtcNow;
        var elected = new List<Guid>();
        foreach (var (candidate, _) in ranked)
        {
            if (elected.Count >= Math.Max(1, _options.CuratorSeats)) break;
            var membership = await _memberships.GetByUserAndTerritoryAsync(candidate.UserId, voting.TerritoryId, ct);
            if (membership is null || membership.Role != MembershipRole.Resident) continue;

            elected.Add(candidate.UserId);
            if (!await _capabilities.HasCapabilityAsync(membership.Id, MembershipCapabilityType.Curator, ct))
            {
                await _capabilities.AddAsync(
                    new MembershipCapability(Guid.NewGuid(), membership.Id, MembershipCapabilityType.Curator, now,
                        voting.CreatedByUserId, null, $"{ElectedReasonPrefix}: {voting.Title}"),
                    ct);
            }
        }

        // Ninguém elegível (quem teve voto saiu do território): nada muda, e a curadoria provisória
        // segue para que dê para abrir outra eleição.
        if (elected.Count == 0) return Array.Empty<Guid>();

        var founding = await _foundings.GetAsync(voting.TerritoryId, ct);
        if (founding is not null && founding.EstablishedAtUtc is null)
        {
            if (!elected.Contains(founding.FounderUserId))
            {
                var provisional = await _capabilities.GetByIdAsync(founding.FounderCapabilityId, ct);
                if (provisional is not null && provisional.RevokedAtUtc is null)
                {
                    provisional.Revoke(now);
                    await _capabilities.UpdateAsync(provisional, ct);
                }

                _cacheInvalidation?.InvalidateMembershipCache(founding.FounderUserId, voting.TerritoryId);
            }

            await _foundings.MarkEstablishedAsync(voting.TerritoryId, now, ct);
        }

        await _auditLogger.LogAsync(new AuditEntry("curators.elected", voting.CreatedByUserId, voting.TerritoryId, voting.Id, now), ct);
        await _unitOfWork.CommitAsync(ct);
        foreach (var userId in elected)
        {
            _cacheInvalidation?.InvalidateMembershipCache(userId, voting.TerritoryId);
        }

        return elected;
    }
}
