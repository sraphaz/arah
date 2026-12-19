using Arah.Application.Common;
using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Domain.Connections;
using Arah.Domain.Membership;
using Arah.Domain.Users;

namespace Arah.Application.Services.Connections;

/// <summary>
/// Serviço de aplicação para gerenciamento de conexões (círculo de amigos).
/// </summary>
public sealed class ConnectionService
{
    private const int DefaultSearchLimit = 20;
    private const int DefaultSuggestionsLimit = 10;

    private readonly IUserConnectionRepository _connectionRepository;
    private readonly IConnectionPrivacySettingsRepository _privacyRepository;
    private readonly IUserBlockRepository _userBlockRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITerritoryMembershipRepository _membershipRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;

    public ConnectionService(
        IUserConnectionRepository connectionRepository,
        IConnectionPrivacySettingsRepository privacyRepository,
        IUserBlockRepository userBlockRepository,
        IUserRepository userRepository,
        ITerritoryMembershipRepository membershipRepository,
        IUnitOfWork unitOfWork,
        IEventBus eventBus)
    {
        _connectionRepository = connectionRepository;
        _privacyRepository = privacyRepository;
        _userBlockRepository = userBlockRepository;
        _userRepository = userRepository;
        _membershipRepository = membershipRepository;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
    }

    public async Task<Result<UserConnection>> RequestConnectionAsync(
        Guid requesterUserId,
        Guid targetUserId,
        Guid? territoryId,
        CancellationToken cancellationToken)
    {
        if (requesterUserId == targetUserId)
            return Result<UserConnection>.Failure("Não é possível enviar solicitação para si mesmo.");

        // Bloqueio vale nos dois sentidos: quem bloqueou também não pede conexão a quem bloqueou.
        if (await IsBlockedEitherWayAsync(requesterUserId, targetUserId, cancellationToken))
            return Result<UserConnection>.Failure("Não é possível enviar solicitação para este usuário.");

        var between = await _connectionRepository.ListBetweenAsync(requesterUserId, targetUserId, cancellationToken);
        var active = between.FirstOrDefault(c => c.IsActive);
        if (active is not null)
        {
            if (active.Status == ConnectionStatus.Pending && active.RequesterUserId == targetUserId)
                return Result<UserConnection>.Failure("Essa pessoa já te mandou um pedido de conexão. Aceite em Conexões.");
            return Result<UserConnection>.Failure("Já existe uma conexão ou solicitação entre os usuários.");
        }

        var targetPrivacy = await _privacyRepository.GetByUserIdAsync(targetUserId, cancellationToken);
        var settings = targetPrivacy ?? ConnectionPrivacySettings.CreateDefault(targetUserId, DateTime.UtcNow);
        if (settings.WhoCanAddMe == ConnectionRequestPolicy.Disabled)
            return Result<UserConnection>.Failure("Este usuário não aceita novas conexões.");

        if (settings.WhoCanAddMe == ConnectionRequestPolicy.ResidentsOnly
            && !await ShareTerritoryAsync(requesterUserId, targetUserId, cancellationToken))
            return Result<UserConnection>.Failure("Este usuário só aceita solicitações de moradores do mesmo território.");

        // "Só amigos de amigos": quem pede precisa ter ao menos uma conexão aceita em comum com a pessoa.
        // (Antes exigia que a pessoa já tivesse adicionado quem pede, o que nunca acontece: ninguém passava.)
        if (settings.WhoCanAddMe == ConnectionRequestPolicy.ConnectionsOnly
            && !await HaveMutualConnectionAsync(requesterUserId, targetUserId, cancellationToken))
            return Result<UserConnection>.Failure("Este usuário só aceita solicitações de amigos de amigos.");

        var now = DateTime.UtcNow;
        UserConnection connection;
        // Pedido recusado, cancelado ou conexão desfeita não impede um pedido novo. A tabela guarda um
        // registro por par e direção, então reabre o registro antigo em vez de inserir outro.
        var ended = between
            .Where(c => !c.IsActive)
            .OrderByDescending(c => c.RequesterUserId == requesterUserId)
            .ThenByDescending(c => c.UpdatedAtUtc)
            .FirstOrDefault();
        if (ended is not null)
        {
            ended.Reopen(requesterUserId, targetUserId, territoryId, now);
            await _connectionRepository.UpdateAsync(ended, cancellationToken);
            connection = ended;
        }
        else
        {
            connection = UserConnection.CreatePending(Guid.NewGuid(), requesterUserId, targetUserId, territoryId, now);
            await _connectionRepository.AddAsync(connection, cancellationToken);
        }

        // O aviso vai para o outbox, que só é gravado no commit: publicar antes de gravar (no Postgres,
        // publicar depois deixava a mensagem do outbox sem salvar e o aviso nunca chegava).
        await _eventBus.PublishAsync(
            new ConnectionRequestedEvent(
                connection.Id,
                requesterUserId,
                targetUserId,
                territoryId,
                now),
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<UserConnection>.Success(connection);
    }

    public async Task<Result<UserConnection>> AcceptConnectionAsync(
        Guid connectionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var connection = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken);
        if (connection is null)
            return Result<UserConnection>.Failure("Conexão não encontrada.");

        if (connection.TargetUserId != userId)
            return Result<UserConnection>.Failure("Apenas o destinatário pode aceitar a solicitação.");

        if (connection.Status != ConnectionStatus.Pending)
            return Result<UserConnection>.Failure("A solicitação não está pendente.");

        // Um bloqueio feito depois do pedido derruba o pedido; aceitar não pode ressuscitá-lo.
        if (await IsBlockedEitherWayAsync(connection.RequesterUserId, userId, cancellationToken))
            return Result<UserConnection>.Failure("Não é possível aceitar a solicitação deste usuário.");

        connection.Accept(DateTime.UtcNow);
        await _connectionRepository.UpdateAsync(connection, cancellationToken);

        // Pedidos cruzados (A pediu B e B pediu A ao mesmo tempo): o outro pedido perde o sentido.
        var between = await _connectionRepository.ListBetweenAsync(connection.RequesterUserId, userId, cancellationToken);
        foreach (var other in between.Where(c => c.Id != connection.Id && c.IsActive))
        {
            other.End(DateTime.UtcNow);
            await _connectionRepository.UpdateAsync(other, cancellationToken);
        }

        await _eventBus.PublishAsync(
            new ConnectionAcceptedEvent(
                connection.Id,
                connection.RequesterUserId,
                userId,
                DateTime.UtcNow),
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        // Bloqueio gravado enquanto este aceite corria: a checagem lá em cima já passou e o aceite
        // pode ter sobrescrito a limpeza do bloqueio. Confere de novo depois de gravar e desfaz.
        if (await IsBlockedEitherWayAsync(connection.RequesterUserId, userId, cancellationToken))
        {
            await EndAllBetweenAsync(connection.RequesterUserId, userId, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
            return Result<UserConnection>.Failure("Não é possível aceitar a solicitação deste usuário.");
        }

        return Result<UserConnection>.Success(connection);
    }

    public async Task<Result<UserConnection>> RejectConnectionAsync(
        Guid connectionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var connection = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken);
        if (connection is null)
            return Result<UserConnection>.Failure("Conexão não encontrada.");

        if (connection.TargetUserId != userId)
            return Result<UserConnection>.Failure("Apenas o destinatário pode rejeitar a solicitação.");

        if (connection.Status != ConnectionStatus.Pending)
            return Result<UserConnection>.Failure("A solicitação não está pendente.");

        connection.Reject(DateTime.UtcNow);
        await _connectionRepository.UpdateAsync(connection, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<UserConnection>.Success(connection);
    }

    public async Task<OperationResult> RemoveConnectionAsync(
        Guid connectionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var connection = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken);
        if (connection is null)
            return OperationResult.Failure("Conexão não encontrada.");

        if (connection.RequesterUserId != userId && connection.TargetUserId != userId)
            return OperationResult.Failure("Apenas as partes da conexão podem removê-la.");

        if (connection.Status == ConnectionStatus.Pending)
        {
            // Pedido ainda sem resposta: só quem pediu pode desistir (quem recebeu recusa).
            if (connection.RequesterUserId != userId)
                return OperationResult.Failure("Para não aceitar um pedido recebido, use recusar.");
            connection.Cancel(DateTime.UtcNow);
        }
        else if (connection.Status == ConnectionStatus.Accepted)
        {
            connection.Remove(DateTime.UtcNow);
        }
        else
        {
            return OperationResult.Failure("Esta conexão já foi encerrada.");
        }

        await _connectionRepository.UpdateAsync(connection, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }

    /// <summary>
    /// Conexões que estão valendo (pendentes e aceitas). Recusadas, canceladas e desfeitas são histórico
    /// interno: não aparecem na lista (e quem pediu não fica sabendo que foi recusado).
    /// </summary>
    public async Task<IReadOnlyList<UserConnection>> GetConnectionsAsync(
        Guid userId,
        ConnectionStatus? status,
        CancellationToken cancellationToken)
    {
        if (status is not null and not ConnectionStatus.Pending and not ConnectionStatus.Accepted)
            return Array.Empty<UserConnection>();

        var items = await _connectionRepository.GetConnectionsAsync(userId, status, cancellationToken);
        return items.Where(c => c.IsActive).ToList();
    }

    /// <summary>
    /// Encerra tudo o que está valendo entre as duas pessoas (conexão aceita e pedidos pendentes, nos dois
    /// sentidos). Usado quando uma bloqueia a outra. Não grava: quem chama faz o commit.
    /// </summary>
    public async Task<int> EndAllBetweenAsync(Guid userId1, Guid userId2, CancellationToken cancellationToken)
    {
        var between = await _connectionRepository.ListBetweenAsync(userId1, userId2, cancellationToken);
        var ended = 0;
        foreach (var c in between.Where(c => c.IsActive))
        {
            c.End(DateTime.UtcNow);
            await _connectionRepository.UpdateAsync(c, cancellationToken);
            ended++;
        }
        return ended;
    }

    /// <summary>
    /// Quantas conexões a pessoa mostra a quem está vendo o perfil, respeitando "mostrar conexões no perfil"
    /// e "quem pode ver minhas conexões". Null quando não deve aparecer.
    /// </summary>
    public async Task<int?> GetVisibleConnectionCountAsync(
        Guid ownerUserId,
        Guid? viewerUserId,
        CancellationToken cancellationToken)
    {
        var count = await _connectionRepository.GetConnectionCountAsync(ownerUserId, ConnectionStatus.Accepted, cancellationToken);
        if (viewerUserId == ownerUserId)
            return count;

        var privacy = await _privacyRepository.GetByUserIdAsync(ownerUserId, cancellationToken)
            ?? ConnectionPrivacySettings.CreateDefault(ownerUserId, DateTime.UtcNow);
        if (!privacy.ShowConnectionsInProfile || viewerUserId is null)
            return null;

        var viewer = viewerUserId.Value;
        if (await IsBlockedEitherWayAsync(ownerUserId, viewer, cancellationToken))
            return null;

        var allowed = privacy.WhoCanSeeMyConnections switch
        {
            ConnectionVisibility.Everyone => true,
            ConnectionVisibility.TerritoryMembers => await ShareTerritoryAsync(ownerUserId, viewer, cancellationToken),
            ConnectionVisibility.MyConnections => await AreConnectedAsync(ownerUserId, viewer, cancellationToken),
            _ => false,
        };
        return allowed ? count : null;
    }

    /// <summary>Nome de exibição de cada pessoa (para a lista de conexões mostrar quem é quem).</summary>
    public async Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
            return new Dictionary<Guid, string>();
        var users = await _userRepository.ListByIdsAsync(userIds, cancellationToken);
        return users.ToDictionary(u => u.Id, u => u.DisplayName);
    }

    public Task<IReadOnlyList<UserConnection>> GetPendingRequestsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _connectionRepository.GetPendingRequestsAsync(userId, cancellationToken);
    }

    /// <summary>
    /// Busca usuários por nome de exibição, opcionalmente restrita a um território e papel (Resident/Visitor).
    /// Só alcança pessoas de territórios em que quem busca também está (sem território: qualquer um dos seus).
    /// Exclui o próprio usuário, quem já é conexão ou tem pedido pendente, e bloqueios nos dois sentidos.
    /// </summary>
    public async Task<IReadOnlyList<User>> SearchUsersAsync(
        Guid currentUserId,
        string? query,
        Guid? territoryId,
        MembershipRole? role,
        int limit,
        CancellationToken cancellationToken,
        bool excludeConnections = true)
    {
        var effectiveLimit = Math.Clamp(limit, 1, DefaultSearchLimit);

        var reachable = await ReachableUserIdsAsync(currentUserId, territoryId, role, cancellationToken);
        if (reachable.Count == 0)
            return Array.Empty<User>();

        var hidden = await BlockedEitherWayAsync(currentUserId, cancellationToken);

        // Busca de diretório (ex.: candidatos de uma eleição): todo membro do território conta,
        // inclusive a própria pessoa e quem já é conexão; bloqueios continuam de fora.
        if (!excludeConnections && territoryId.HasValue)
        {
            var directory = reachable.Where(id => !hidden.Contains(id)).ToList();
            if (directory.Count == 0) return Array.Empty<User>();
            var found = await _userRepository.SearchByDisplayNameAsync(query, directory, effectiveLimit, cancellationToken);
            return found.Take(effectiveLimit).ToList();
        }

        var excludeIds = await ActiveConnectionUserIdsAsync(currentUserId, cancellationToken);
        excludeIds.Add(currentUserId);
        excludeIds.UnionWith(hidden);

        var candidates = reachable.Where(id => !excludeIds.Contains(id)).ToList();
        if (candidates.Count == 0)
            return Array.Empty<User>();

        var users = await _userRepository.SearchByDisplayNameAsync(query, candidates, effectiveLimit, cancellationToken);
        return users.Take(effectiveLimit).ToList();
    }

    /// <summary>
    /// Sugestões de conexão: pessoas do território (ou dos seus territórios) que ainda não são conexões,
    /// com quem tem mais amigos em comum primeiro.
    /// </summary>
    public async Task<IReadOnlyList<User>> GetSuggestionsAsync(
        Guid currentUserId,
        Guid? territoryId,
        int limit,
        CancellationToken cancellationToken)
    {
        var effectiveLimit = Math.Clamp(limit, 1, DefaultSuggestionsLimit);

        var reachable = await ReachableUserIdsAsync(currentUserId, territoryId, null, cancellationToken);
        if (reachable.Count == 0)
            return Array.Empty<User>();

        var excludeIds = await ActiveConnectionUserIdsAsync(currentUserId, cancellationToken);
        excludeIds.Add(currentUserId);
        excludeIds.UnionWith(await BlockedEitherWayAsync(currentUserId, cancellationToken));

        var candidates = reachable.Where(id => !excludeIds.Contains(id)).ToList();
        if (candidates.Count == 0)
            return Array.Empty<User>();

        // Amigos em comum: conexões aceitas das minhas conexões.
        var mine = await AcceptedUserIdsAsync(currentUserId, cancellationToken);
        var mutualCount = new Dictionary<Guid, int>();
        foreach (var friend in mine.Take(50))
        {
            foreach (var fof in await AcceptedUserIdsAsync(friend, cancellationToken))
                mutualCount[fof] = mutualCount.GetValueOrDefault(fof) + 1;
        }

        var ordered = candidates
            .OrderByDescending(id => mutualCount.GetValueOrDefault(id))
            .Take(effectiveLimit)
            .ToList();
        var users = await _userRepository.ListByIdsAsync(ordered, cancellationToken);
        var byId = users.ToDictionary(u => u.Id);
        return ordered.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
    }

    private async Task<IReadOnlyList<Guid>> ReachableUserIdsAsync(
        Guid currentUserId,
        Guid? territoryId,
        MembershipRole? role,
        CancellationToken cancellationToken)
    {
        var myMemberships = await _membershipRepository.ListByUserAsync(currentUserId, cancellationToken);
        var myTerritories = myMemberships.Select(m => m.TerritoryId).ToHashSet();

        IEnumerable<Guid> territories;
        if (territoryId.HasValue)
        {
            // Não dá para listar gente de um território em que você não está.
            if (!myTerritories.Contains(territoryId.Value))
                return Array.Empty<Guid>();
            territories = new[] { territoryId.Value };
        }
        else
        {
            territories = myTerritories;
        }

        var ids = new HashSet<Guid>();
        foreach (var t in territories)
            ids.UnionWith(await _membershipRepository.ListUserIdsByTerritoryAsync(t, role, cancellationToken));
        return ids.ToList();
    }

    private async Task<HashSet<Guid>> ActiveConnectionUserIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var existing = await _connectionRepository.GetConnectionsAsync(userId, null, cancellationToken);
        return existing.Where(c => c.IsActive).Select(c => c.GetOtherUserId(userId)).ToHashSet();
    }

    private async Task<HashSet<Guid>> AcceptedUserIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var accepted = await _connectionRepository.GetAcceptedConnectionsAsync(userId, cancellationToken);
        return accepted.Select(c => c.GetOtherUserId(userId)).ToHashSet();
    }

    private async Task<HashSet<Guid>> BlockedEitherWayAsync(Guid userId, CancellationToken cancellationToken)
    {
        var ids = (await _userBlockRepository.GetBlockedUserIdsAsync(userId, cancellationToken)).ToHashSet();
        ids.UnionWith(await _userBlockRepository.GetBlockerUserIdsAsync(userId, cancellationToken));
        return ids;
    }

    private async Task<bool> IsBlockedEitherWayAsync(Guid a, Guid b, CancellationToken cancellationToken)
    {
        return await _userBlockRepository.ExistsAsync(a, b, cancellationToken)
            || await _userBlockRepository.ExistsAsync(b, a, cancellationToken);
    }

    private async Task<bool> ShareTerritoryAsync(Guid a, Guid b, CancellationToken cancellationToken)
    {
        var aTerritories = (await _membershipRepository.ListByUserAsync(a, cancellationToken)).Select(m => m.TerritoryId).ToHashSet();
        var bMemberships = await _membershipRepository.ListByUserAsync(b, cancellationToken);
        return bMemberships.Any(m => aTerritories.Contains(m.TerritoryId));
    }

    private async Task<bool> AreConnectedAsync(Guid a, Guid b, CancellationToken cancellationToken)
    {
        var between = await _connectionRepository.ListBetweenAsync(a, b, cancellationToken);
        return between.Any(c => c.Status == ConnectionStatus.Accepted);
    }

    private async Task<bool> HaveMutualConnectionAsync(Guid a, Guid b, CancellationToken cancellationToken)
    {
        var aFriends = await AcceptedUserIdsAsync(a, cancellationToken);
        if (aFriends.Count == 0) return false;
        var bFriends = await AcceptedUserIdsAsync(b, cancellationToken);
        return aFriends.Overlaps(bFriends);
    }
}
