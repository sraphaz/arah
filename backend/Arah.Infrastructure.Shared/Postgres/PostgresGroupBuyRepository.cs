using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.GroupBuys;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Implementação Postgres de IGroupBuyRepository usando SharedDbContext. Entrar, sair e
/// mudar o status são comandos condicionais executados na hora: o banco decide quando
/// duas ações acontecem juntas (ex.: alguém entra no mesmo instante em que a compra fecha).
/// </summary>
public sealed class PostgresGroupBuyRepository : IGroupBuyRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresGroupBuyRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public Task AddAsync(GroupBuy groupBuy, CancellationToken cancellationToken)
    {
        _dbContext.GroupBuys.Add(groupBuy.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<GroupBuy?> GetByIdAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.GroupBuys.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupBuyId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<GroupBuy>> ListOpenByTerritoryAsync(
        Guid territoryId,
        IReadOnlyCollection<Guid> excludedOrganizerIds,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var excluded = excludedOrganizerIds.ToList();
        var records = await _dbContext.GroupBuys
            .AsNoTracking()
            .Where(g => g.TerritoryId == territoryId && g.Status == GroupBuyStatus.Open && !excluded.Contains(g.OrganizerUserId))
            .OrderBy(g => g.DeadlineUtc)
            .ThenBy(g => g.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<GroupBuy>> ListMineAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.GroupBuys
            .AsNoTracking()
            .Where(g => g.TerritoryId == territoryId &&
                        (g.OrganizerUserId == userId ||
                         _dbContext.GroupBuyParticipants.Any(p => p.GroupBuyId == g.Id && p.UserId == userId)))
            .OrderByDescending(g => g.CreatedAtUtc)
            .ThenBy(g => g.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task<GroupBuyClosing> TryCloseAsync(
        Guid groupBuyId,
        GroupBuyStatus to,
        bool requireParticipants,
        DateTime nowUtc,
        Func<GroupBuy, IReadOnlyList<GroupBuyParticipant>, GroupBuyClosingEffects> decideEffects,
        CancellationToken cancellationToken) =>
        // Trava a linha da compra, lê quem entrou, muda o status, abre a próxima rodada e grava o aviso no outbox.
        InTransactionAsync(
            () => CloseInTransactionAsync(groupBuyId, to, requireParticipants, nowUtc, decideEffects, cancellationToken),
            closing => closing.Outcome == GroupBuyCloseOutcome.Closed,
            cancellationToken);

    /// <summary>
    /// Tudo ou nada: usa a transação em andamento ou abre uma própria (com a estratégia de nova tentativa do Npgsql),
    /// confirmada só se <paramref name="succeeded"/>.
    /// </summary>
    private async Task<T> InTransactionAsync<T>(Func<Task<T>> action, Func<T, bool> succeeded, CancellationToken cancellationToken)
    {
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            return await action();
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            var result = await action();
            if (succeeded(result))
            {
                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return result;
        });
    }

    private async Task<GroupBuyClosing> CloseInTransactionAsync(
        Guid groupBuyId,
        GroupBuyStatus to,
        bool requireParticipants,
        DateTime nowUtc,
        Func<GroupBuy, IReadOnlyList<GroupBuyParticipant>, GroupBuyClosingEffects> decideEffects,
        CancellationToken cancellationToken)
    {
        // Quem entra ou sai espera o fechamento terminar e então vê a compra fechada.
        if (await LockAsync(groupBuyId, cancellationToken) != GroupBuyStatus.Open)
        {
            return new GroupBuyClosing(GroupBuyCloseOutcome.NotOpen, Array.Empty<GroupBuyParticipant>(), null);
        }

        var participants = await ListParticipantsAsync(groupBuyId, cancellationToken);
        if (requireParticipants && participants.Count == 0)
        {
            return new GroupBuyClosing(GroupBuyCloseOutcome.NoParticipants, participants, null);
        }

        // Lida com a linha travada: a repetição que vale é a gravada agora.
        var current = await GetByIdAsync(groupBuyId, cancellationToken);
        var effects = decideEffects(current!, participants);
        if (effects.NextRound is { } nextRound)
        {
            await InsertAsync(nextRound, cancellationToken);
        }

        var nextRoundId = effects.NextRound?.Id;
        await _dbContext.GroupBuys
            .Where(g => g.Id == groupBuyId)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(g => g.Status, to)
                    .SetProperty(g => g.UpdatedAtUtc, nowUtc)
                    .SetProperty(g => g.NextRoundId, nextRoundId),
                cancellationToken);

        await InsertNoticeAsync(effects.Notice, cancellationToken);
        return new GroupBuyClosing(GroupBuyCloseOutcome.Closed, participants, null);
    }

    /// <summary>Trava a linha da compra até o fim da transação (FOR UPDATE) e devolve o andamento; null se ela não existe.</summary>
    private async Task<GroupBuyStatus?> LockAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        var locked = await _dbContext.Database
            .SqlQuery<int>($"""SELECT g."Status" AS "Value" FROM group_buys g WHERE g."Id" = {groupBuyId} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        return locked.Count == 0 ? null : (GroupBuyStatus)locked[0];
    }

    private async Task InsertNoticeAsync(OutboxMessage? message, CancellationToken cancellationToken)
    {
        if (message is null)
        {
            return;
        }

        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO outbox_messages ("Id", "Type", "PayloadJson", "OccurredAtUtc", "Attempts")
            VALUES ({message.Id}, {message.Type}, CAST({message.PayloadJson} AS jsonb), {message.OccurredAtUtc}, 0)
            """,
            cancellationToken);
    }

    /// <summary>Grava na hora, por SQL: numa nova tentativa da transação, nada fica pendente no contexto para gravar em dobro.</summary>
    private Task InsertAsync(GroupBuy groupBuy, CancellationToken cancellationToken)
    {
        var r = groupBuy.ToRecord();
        return _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO group_buys ("Id", "TerritoryId", "OrganizerUserId", "Title", "Description", "Unit", "GoalQuantity",
                "TiersJson", "DeadlineUtc", "Status", "Recurrence", "ItemsJson", "NextItemOptionsJson", "Pickup", "StoreItemId", "CreatedAtUtc", "UpdatedAtUtc")
            VALUES ({r.Id}, {r.TerritoryId}, {r.OrganizerUserId}, {r.Title}, {r.Description}, {r.Unit}, {r.GoalQuantity},
                {r.TiersJson}, {r.DeadlineUtc}, {(int)r.Status}, {(int)r.Recurrence}, {r.ItemsJson}, {r.NextItemOptionsJson}, {r.Pickup}, {r.StoreItemId}, {r.CreatedAtUtc}, {r.UpdatedAtUtc})
            """,
            cancellationToken);
    }

    public async Task<bool> TrySetRecurrenceAsync(
        Guid groupBuyId,
        GroupBuyRecurrence recurrence,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        // Um comando só: espera um fechamento em andamento e então vê a compra fechada.
        var updated = await _dbContext.GroupBuys
            .Where(g => g.Id == groupBuyId && g.Status == GroupBuyStatus.Open)
            .ExecuteUpdateAsync(
                set => set.SetProperty(g => g.Recurrence, recurrence).SetProperty(g => g.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return updated == 1;
    }

    public Task<GroupBuyPickupChange> TrySetPickupAsync(
        Guid groupBuyId,
        string? pickup,
        DateTime nowUtc,
        Func<GroupBuy, IReadOnlyList<GroupBuyParticipant>, OutboxMessage?> buildNotice,
        CancellationToken cancellationToken) =>
        InTransactionAsync(
            async () =>
            {
                if (await LockAsync(groupBuyId, cancellationToken) is null or GroupBuyStatus.Cancelled)
                {
                    return new GroupBuyPickupChange(false, null);
                }

                var current = await GetByIdAsync(groupBuyId, cancellationToken);
                var notice = buildNotice(current!, await ListParticipantsAsync(groupBuyId, cancellationToken));
                await _dbContext.GroupBuys
                    .Where(g => g.Id == groupBuyId)
                    .ExecuteUpdateAsync(
                        set => set.SetProperty(g => g.Pickup, pickup).SetProperty(g => g.UpdatedAtUtc, nowUtc),
                        cancellationToken);
                await InsertNoticeAsync(notice, cancellationToken);
                return new GroupBuyPickupChange(true, null);
            },
            change => change.Saved,
            cancellationToken);

    public Task ClearPickupsByOrganizerAsync(Guid organizerUserId, CancellationToken cancellationToken) =>
        _dbContext.GroupBuys
            .Where(g => g.OrganizerUserId == organizerUserId && g.Pickup != null)
            .ExecuteUpdateAsync(set => set.SetProperty(g => g.Pickup, (string?)null), cancellationToken);

    public async Task<bool> TrySetNextItemOptionsAsync(
        Guid groupBuyId,
        IReadOnlyList<string> options,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var (json, clearing) = (JsonSerializer.Serialize(options), options.Count == 0);
        var updated = await _dbContext.GroupBuys
            .Where(g => g.Id == groupBuyId && g.Status == GroupBuyStatus.Open && (clearing || g.Recurrence != GroupBuyRecurrence.None))
            .ExecuteUpdateAsync(
                set => set.SetProperty(g => g.NextItemOptionsJson, json).SetProperty(g => g.UpdatedAtUtc, nowUtc),
                cancellationToken);
        return updated == 1;
    }

    public async Task<bool> TrySetNextItemVotesAsync(
        Guid groupBuyId,
        Guid userId,
        IReadOnlyList<string> options,
        IReadOnlyList<string> votes,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        // Mesma trava da compra: votar, mudar as opções e fechar nunca se cruzam.
        var (optionsJson, votesJson) = (JsonSerializer.Serialize(options), JsonSerializer.Serialize(votes));
        var updated = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            WITH open_buy AS (
                SELECT g."Id" FROM group_buys g
                WHERE g."Id" = {groupBuyId} AND g."Status" = {(int)GroupBuyStatus.Open} AND g."DeadlineUtc" > {nowUtc}
                  AND g."Recurrence" <> {(int)GroupBuyRecurrence.None} AND g."NextItemOptionsJson" = {optionsJson}
                FOR UPDATE)
            UPDATE group_buy_participants p
            SET "NextItemVotesJson" = {votesJson}, "UpdatedAtUtc" = {nowUtc}
            FROM open_buy
            WHERE p."GroupBuyId" = open_buy."Id" AND p."UserId" = {userId}
            """,
            cancellationToken);
        return updated == 1;
    }

    public Task ClearNextItemVotesAsync(Guid userId, CancellationToken cancellationToken) =>
        _dbContext.GroupBuyParticipants
            .Where(p => p.UserId == userId && p.NextItemVotesJson != null)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.NextItemVotesJson, (string?)null), cancellationToken);

    public async Task<bool> TryUpsertParticipantAsync(GroupBuyParticipant participant, DateTime nowUtc, CancellationToken cancellationToken)
    {
        // Só grava se a compra estiver aberta e no prazo, no mesmo comando. A linha da compra fica
        // travada (FOR UPDATE) até o fim do comando, então entrar e fechar nunca se cruzam.
        var written = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            WITH open_buy AS (
                SELECT g."Id" FROM group_buys g
                WHERE g."Id" = {participant.GroupBuyId} AND g."Status" = {(int)GroupBuyStatus.Open} AND g."DeadlineUtc" > {nowUtc}
                FOR UPDATE)
            INSERT INTO group_buy_participants ("GroupBuyId", "UserId", "Quantity", "JoinedAtUtc", "UpdatedAtUtc")
            SELECT open_buy."Id", {participant.UserId}, {participant.Quantity}, {participant.JoinedAtUtc}, {participant.UpdatedAtUtc}
            FROM open_buy
            ON CONFLICT ("GroupBuyId", "UserId") DO UPDATE
            SET "Quantity" = EXCLUDED."Quantity", "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc"
            """,
            cancellationToken);
        return written == 1;
    }

    public async Task<bool> TryRemoveParticipantAsync(
        Guid groupBuyId,
        Guid userId,
        DateTime nowUtc,
        CancellationToken cancellationToken,
        bool ignoreDeadline = false)
    {
        // Mesma trava da compra: sair e fechar nunca se cruzam.
        var removed = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            WITH open_buy AS (
                SELECT g."Id" FROM group_buys g
                WHERE g."Id" = {groupBuyId} AND g."Status" = {(int)GroupBuyStatus.Open}
                  AND ({ignoreDeadline} OR g."DeadlineUtc" > {nowUtc})
                FOR UPDATE)
            DELETE FROM group_buy_participants p
            USING open_buy
            WHERE p."GroupBuyId" = open_buy."Id" AND p."UserId" = {userId}
            """,
            cancellationToken);
        return removed == 1;
    }

    public async Task<GroupBuyParticipant?> GetParticipantAsync(Guid groupBuyId, Guid userId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.GroupBuyParticipants
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.GroupBuyId == groupBuyId && p.UserId == userId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<GroupBuyParticipant>> ListParticipantsAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.GroupBuyParticipants
            .AsNoTracking()
            .Where(p => p.GroupBuyId == groupBuyId)
            .OrderBy(p => p.JoinedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, GroupBuyTotals>> GetTotalsAsync(IReadOnlyCollection<Guid> groupBuyIds, CancellationToken cancellationToken)
    {
        var ids = groupBuyIds.ToList();
        var rows = await _dbContext.GroupBuyParticipants
            .AsNoTracking()
            .Where(p => ids.Contains(p.GroupBuyId))
            .GroupBy(p => p.GroupBuyId)
            .Select(g => new { g.Key, Total = g.Sum(p => p.Quantity), Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.Key, r => new GroupBuyTotals(r.Total, r.Count));
    }
}
