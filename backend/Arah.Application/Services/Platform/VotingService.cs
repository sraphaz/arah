using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Domain.Governance;
using Arah.Domain.Membership;

namespace Arah.Application.Services;

/// <summary>
/// Serviço para gerenciar votações comunitárias.
/// </summary>
public sealed class VotingService
{
    private readonly IVotingRepository _votingRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly ITerritoryMembershipRepository _membershipRepository;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TerritoryCharacterizationService? _characterizationService;
    private readonly TerritoryModerationService? _moderationService;
    private readonly CuratorElectionService? _curatorElection;

    public VotingService(
        IVotingRepository votingRepository,
        IVoteRepository voteRepository,
        ITerritoryMembershipRepository membershipRepository,
        AccessEvaluator accessEvaluator,
        IUnitOfWork unitOfWork,
        TerritoryCharacterizationService? characterizationService = null,
        TerritoryModerationService? moderationService = null,
        CuratorElectionService? curatorElection = null)
    {
        _curatorElection = curatorElection;
        _votingRepository = votingRepository;
        _voteRepository = voteRepository;
        _membershipRepository = membershipRepository;
        _accessEvaluator = accessEvaluator;
        _unitOfWork = unitOfWork;
        _characterizationService = characterizationService;
        _moderationService = moderationService;
    }

    /// <summary>
    /// Cria uma nova votação.
    /// </summary>
    public async Task<Result<Voting>> CreateVotingAsync(
        Guid territoryId,
        Guid userId,
        VotingType type,
        string title,
        string description,
        IReadOnlyList<string> options,
        VotingVisibility visibility,
        DateTime? startsAtUtc,
        DateTime? endsAtUtc,
        CancellationToken cancellationToken,
        IReadOnlyList<VotingCandidate>? candidates = null)
    {
        candidates ??= Array.Empty<VotingCandidate>();
        if (type.IsElection())
        {
            // Na eleição, as opções são os candidatos (o nome na cédula).
            if (candidates.Count < 2)
            {
                return Result<Voting>.Failure("An election needs at least 2 candidates.");
            }

            options = candidates.Select(c => c.Option?.Trim() ?? string.Empty).ToList();
            candidates = candidates
                .Select(c => c with { Option = c.Option?.Trim() ?? string.Empty, Pitch = string.IsNullOrWhiteSpace(c.Pitch) ? null : c.Pitch.Trim() })
                .ToList();
            if (candidates.Any(c => c.Option.Length == 0))
            {
                return Result<Voting>.Failure("Candidate name is required.");
            }

            if (candidates.Any(c => c.Pitch is { Length: > VotingCandidate.MaxPitchLength }))
            {
                return Result<Voting>.Failure($"Candidate pitch must have at most {VotingCandidate.MaxPitchLength} characters.");
            }

            if (candidates.Select(c => c.UserId).Distinct().Count() != candidates.Count ||
                candidates.Select(c => c.Option).Distinct(StringComparer.OrdinalIgnoreCase).Count() != candidates.Count)
            {
                return Result<Voting>.Failure("Candidates must be different people with different names.");
            }
        }
        else if (candidates.Count > 0)
        {
            return Result<Voting>.Failure("Only elections have candidates.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Voting>.Failure("Title is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return Result<Voting>.Failure("Description is required.");
        }

        if (options is null || options.Count < 2)
        {
            return Result<Voting>.Failure("At least 2 options are required.");
        }

        // Verificar permissões para criar votação
        var canCreate = await CanCreateVotingAsync(userId, territoryId, type, cancellationToken);
        if (!canCreate)
        {
            return Result<Voting>.Failure("User does not have permission to create this type of voting.");
        }

        // Só concorre quem mora no território.
        foreach (var candidate in candidates)
        {
            var membership = await _membershipRepository.GetByUserAndTerritoryAsync(candidate.UserId, territoryId, cancellationToken);
            if (membership is null || membership.Role != MembershipRole.Resident)
            {
                return Result<Voting>.Failure("Candidates must be residents of the territory.");
            }
        }

        var voting = new Voting(
            Guid.NewGuid(),
            territoryId,
            userId,
            type,
            title,
            description,
            options,
            visibility,
            VotingStatus.Draft,
            startsAtUtc,
            endsAtUtc,
            DateTime.UtcNow,
            DateTime.UtcNow,
            candidates);

        // Não havia como abrir uma votação pela API: ela nascia em rascunho e ninguém conseguia votar.
        // Sem início marcado (ou com início já passado), a votação abre ao ser criada; com início no
        // futuro, abre no primeiro voto a partir dessa hora.
        if (IsDueToOpen(voting, DateTime.UtcNow))
        {
            voting.Open();
        }

        await _votingRepository.AddAsync(voting, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<Voting>.Success(voting);
    }

    /// <summary>
    /// Lista votações de um território.
    /// </summary>
    public async Task<IReadOnlyList<Voting>> ListVotingsAsync(
        Guid territoryId,
        VotingStatus? status,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        // Rascunhos cujo início chegou abrem antes de listar: o app só deixa votar em votação aberta.
        var drafts = await _votingRepository.ListByTerritoryAsync(territoryId, VotingStatus.Draft, userId, cancellationToken);
        var opened = false;
        foreach (var draft in drafts)
        {
            opened |= await OpenIfDueAsync(draft, cancellationToken);
        }

        if (opened)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        return await _votingRepository.ListByTerritoryAsync(territoryId, status, userId, cancellationToken);
    }

    /// <summary>
    /// Obtém uma votação pelo ID.
    /// </summary>
    public async Task<Result<Voting>> GetVotingAsync(
        Guid votingId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        var voting = await _votingRepository.GetByIdAsync(votingId, cancellationToken);
        if (voting is not null && await OpenIfDueAsync(voting, cancellationToken))
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        if (voting is null)
        {
            return Result<Voting>.Failure("Voting not found.");
        }

        return Result<Voting>.Success(voting);
    }

    /// <summary>
    /// Registra um voto em uma votação.
    /// </summary>
    public async Task<OperationResult> VoteAsync(
        Guid votingId,
        Guid userId,
        string selectedOption,
        CancellationToken cancellationToken)
    {
        var voting = await _votingRepository.GetByIdAsync(votingId, cancellationToken);
        if (voting is null)
        {
            return OperationResult.Failure("Voting not found.");
        }

        var now = DateTime.UtcNow;
        await OpenIfDueAsync(voting, cancellationToken);

        // O prazo vale para todo voto, mesmo sem ninguém ter fechado a votação.
        if (voting.Status != VotingStatus.Open || (voting.EndsAtUtc is not null && voting.EndsAtUtc <= now))
        {
            return OperationResult.Failure("Voting is not open for votes.");
        }

        // Verificar se já votou
        var hasVoted = await _voteRepository.HasVotedAsync(votingId, userId, cancellationToken);
        if (hasVoted)
        {
            return OperationResult.Failure("User has already voted in this voting.");
        }

        // Verificar permissão para votar
        var canVote = await CanVoteAsync(userId, voting.TerritoryId, voting.Visibility, cancellationToken);
        if (!canVote)
        {
            return OperationResult.Failure("User does not have permission to vote in this voting.");
        }

        // Verificar se a opção é válida
        if (!voting.Options.Contains(selectedOption))
        {
            return OperationResult.Failure("Selected option is not valid for this voting.");
        }

        var vote = new Vote(
            Guid.NewGuid(),
            votingId,
            userId,
            selectedOption,
            DateTime.UtcNow);

        await _voteRepository.AddAsync(vote, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }

    /// <summary>Abre o rascunho cujo início chegou e grava (o commit fica com quem chamou).</summary>
    private async Task<bool> OpenIfDueAsync(Voting voting, CancellationToken cancellationToken)
    {
        if (!IsDueToOpen(voting, DateTime.UtcNow))
        {
            return false;
        }

        voting.Open();
        await _votingRepository.UpdateAsync(voting, cancellationToken);
        return true;
    }

    /// <summary>Rascunho cujo início chegou (ou não tem início) e que ainda não terminou.</summary>
    private static bool IsDueToOpen(Voting voting, DateTime nowUtc) =>
        voting.Status == VotingStatus.Draft
        && (voting.StartsAtUtc is null || voting.StartsAtUtc <= nowUtc)
        && (voting.EndsAtUtc is null || voting.EndsAtUtc > nowUtc);

    /// <summary>
    /// Fecha uma votação (apenas criador ou curador).
    /// </summary>
    public async Task<OperationResult> CloseVotingAsync(
        Guid votingId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var voting = await _votingRepository.GetByIdAsync(votingId, cancellationToken);
        if (voting is null)
        {
            return OperationResult.Failure("Voting not found.");
        }

        if (voting.Status != VotingStatus.Open)
        {
            return OperationResult.Failure("Only open votings can be closed.");
        }

        // Verificar permissão (criador ou curador)
        var isCreator = voting.CreatedByUserId == userId;
        var isCurator = await _accessEvaluator.HasCapabilityAsync(
            userId,
            voting.TerritoryId,
            MembershipCapabilityType.Curator,
            cancellationToken);

        if (!isCreator && !isCurator)
        {
            return OperationResult.Failure("Only the creator or a curator can close a voting.");
        }

        voting.Close();
        await _votingRepository.UpdateAsync(voting, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        // Aplicar resultados se necessário
        await ApplyVotingResultsAsync(voting, cancellationToken);

        return OperationResult.Success();
    }

    /// <summary>
    /// Aplica os resultados de uma votação fechada.
    /// </summary>
    private async Task ApplyVotingResultsAsync(
        Voting voting,
        CancellationToken cancellationToken)
    {
        if (voting.Status != VotingStatus.Closed)
        {
            return;
        }

        var results = await _voteRepository.CountByOptionAsync(voting.Id, cancellationToken);
        if (voting.Type == VotingType.CuratorElection)
        {
            // Os mais votados viram curadores; trata a fundação, se houver.
            if (_curatorElection is not null)
            {
                await _curatorElection.ApplyAsync(voting, results, cancellationToken);
            }

            return;
        }

        if (results.Count == 0)
        {
            return;
        }

        // Encontrar opção vencedora
        var winningOption = results.OrderByDescending(r => r.Value).First().Key;

        // Aplicar resultado baseado no tipo de votação
        switch (voting.Type)
        {
            case VotingType.TerritoryCharacterization:
                if (_characterizationService is not null)
                {
                    // Adicionar tag vencedora à caracterização
                    var current = await _characterizationService.GetCharacterizationAsync(
                        voting.TerritoryId, cancellationToken);
                    var tags = current?.Tags.ToList() ?? new List<string>();
                    if (!tags.Contains(winningOption, StringComparer.OrdinalIgnoreCase))
                    {
                        tags.Add(winningOption);
                        var updateResult = await _characterizationService.UpdateCharacterizationAsync(
                            voting.TerritoryId, tags, cancellationToken);
                        // Ignorar erro se houver (não crítico para o fechamento da votação)
                    }
                }
                break;

            case VotingType.ModerationRule:
                // Criar regra de moderação baseada no resultado
                // (implementação simplificada - pode ser expandida)
                break;

            // Outros tipos podem ser implementados conforme necessário
        }
    }

    /// <summary>
    /// Obtém os resultados de uma votação.
    /// </summary>
    public async Task<Result<Dictionary<string, int>>> GetResultsAsync(
        Guid votingId,
        CancellationToken cancellationToken)
    {
        var voting = await _votingRepository.GetByIdAsync(votingId, cancellationToken);
        if (voting is null)
        {
            return Result<Dictionary<string, int>>.Failure("Voting not found.");
        }

        var results = await _voteRepository.CountByOptionAsync(votingId, cancellationToken);
        return Result<Dictionary<string, int>>.Success(results);
    }

    private async Task<bool> CanCreateVotingAsync(
        Guid userId,
        Guid territoryId,
        VotingType type,
        CancellationToken cancellationToken)
    {
        try
        {
            // Verificar se é membro do território
            var membership = await _membershipRepository.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken);
            if (membership is null)
            {
                return false;
            }

            // Dependendo do tipo, requer diferentes permissões
            return type switch
            {
                VotingType.ThemePrioritization => membership.Role == MembershipRole.Resident,
                VotingType.ModerationRule => _accessEvaluator is not null && await _accessEvaluator.HasCapabilityAsync(
                    userId, territoryId, MembershipCapabilityType.Curator, cancellationToken),
                VotingType.TerritoryCharacterization => membership.Role == MembershipRole.Resident,
                VotingType.FeatureFlag => _accessEvaluator is not null && await _accessEvaluator.HasCapabilityAsync(
                    userId, territoryId, MembershipCapabilityType.Curator, cancellationToken),
                VotingType.CommunityPolicy => membership.Role == MembershipRole.Resident,
                VotingType.Election or VotingType.CuratorElection => _accessEvaluator is not null && await _accessEvaluator.HasCapabilityAsync(
                    userId, territoryId, MembershipCapabilityType.Curator, cancellationToken),
                _ => false
            };
        }
        catch
        {
            // Em caso de erro, retornar false (mais seguro)
            return false;
        }
    }

    private async Task<bool> CanVoteAsync(
        Guid userId,
        Guid territoryId,
        VotingVisibility visibility,
        CancellationToken cancellationToken)
    {
        var membership = await _membershipRepository.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken);
        if (membership is null)
        {
            return false;
        }

        return visibility switch
        {
            VotingVisibility.AllMembers => true,
            VotingVisibility.ResidentsOnly => membership.Role == MembershipRole.Resident,
            VotingVisibility.CuratorsOnly => _accessEvaluator is not null && await _accessEvaluator.HasCapabilityAsync(
                userId, territoryId, MembershipCapabilityType.Curator, cancellationToken),
            _ => false
        };
    }
}
