using Arah.Application.Interfaces.Media;
using Arah.Domain.Media;
using Arah.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

/// <summary>
/// Trava a linha do dono (SELECT ... FOR UPDATE) na transação que grava os anexos. Outra troca do mesmo dono e
/// qualquer UPDATE nele (oferta escolhida, compra fechada) esperam o fim desta. Só esta classe sabe em que tabela
/// vive cada dono.
/// </summary>
public sealed class PostgresMediaOwnerLock : IMediaOwnerLock
{
    private readonly ArahDbContext _dbContext;

    public PostgresMediaOwnerLock(ArahDbContext dbContext) => _dbContext = dbContext;

    public async Task<T> WhileLockedAsync<T>(
        MediaOwnerType ownerType,
        Guid ownerId,
        Func<Task<T>> change,
        CancellationToken cancellationToken)
    {
        var retrying = false;
        (long Transaction, T Result)? sent = null;
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            // O que a tentativa anterior marcou para gravar não entra de novo nesta.
            if (retrying) _dbContext.ChangeTracker.Clear();
            retrying = true;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(ct);
            foreach (var row in RowsToLock(ownerType, ownerId))
            {
                await _dbContext.Database.ExecuteSqlInterpolatedAsync(row, ct);
            }

            // A tentativa anterior gravou e só a resposta do COMMIT se perdeu: vale o que ela fez.
            if (sent is { } previous && await WasCommittedAsync(previous.Transaction, ct))
            {
                return previous.Result;
            }

            var result = await change();
            sent = (await CurrentTransactionAsync(ct), result);
            await transaction.CommitAsync(ct);
            return result;
        }, cancellationToken);
    }

    private Task<long> CurrentTransactionAsync(CancellationToken cancellationToken) =>
        _dbContext.Database.SqlQuery<long>($"""SELECT txid_current() AS "Value" """).SingleAsync(cancellationToken);

    private Task<bool> WasCommittedAsync(long transaction, CancellationToken cancellationToken) =>
        _dbContext.Database
            .SqlQuery<bool>($"""SELECT COALESCE(txid_status({transaction}), '') = 'committed' AS "Value" """)
            .SingleAsync(cancellationToken);

    private static FormattableString[] RowsToLock(MediaOwnerType ownerType, Guid id) => ownerType switch
    {
        MediaOwnerType.Demand => [$"""SELECT 1 FROM demands WHERE "Id" = {id} FOR UPDATE"""],
        // A oferta só troca fotos com o pedido aberto, então ele também fica parado. A oferta vem antes do pedido,
        // na mesma ordem de quem escolhe uma oferta: sem impasse.
        MediaOwnerType.DemandOffer =>
        [
            $"""SELECT 1 FROM demand_offers WHERE "Id" = {id} FOR UPDATE""",
            $"""SELECT 1 FROM demands WHERE "Id" = (SELECT "DemandId" FROM demand_offers WHERE "Id" = {id}) FOR SHARE""",
        ],
        MediaOwnerType.StayListing => [$"""SELECT 1 FROM stay_listings WHERE "Id" = {id} FOR UPDATE"""],
        MediaOwnerType.GroupBuy => [$"""SELECT 1 FROM group_buys WHERE "Id" = {id} FOR UPDATE"""],
        MediaOwnerType.WellnessSpace => [$"""SELECT 1 FROM wellness_spaces WHERE "Id" = {id} FOR UPDATE"""],
        MediaOwnerType.WellnessOffering => [$"""SELECT 1 FROM wellness_offerings WHERE "Id" = {id} FOR UPDATE"""],
        // Quem organiza fica noutra tabela, e sair do projeto não muda a linha dele.
        MediaOwnerType.Project =>
        [
            $"""SELECT 1 FROM projects WHERE "Id" = {id} FOR UPDATE""",
            $"""SELECT 1 FROM project_participants WHERE "ProjectId" = {id} AND "Role" = {(short)ProjectRole.Organizer} FOR SHARE""",
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(ownerType), ownerType, "No table is known for this media owner.")
    };
}
