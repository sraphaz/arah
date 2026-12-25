using Arah.Application.Interfaces.Media;
using Arah.Domain.Media;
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
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            // O que a tentativa anterior marcou para gravar não entra de novo nesta.
            if (retrying) _dbContext.ChangeTracker.Clear();
            retrying = true;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            foreach (var row in RowsToLock(ownerType, ownerId))
            {
                await _dbContext.Database.ExecuteSqlInterpolatedAsync(row, cancellationToken);
            }

            var result = await change();
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }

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
        MediaOwnerType.Project => [$"""SELECT 1 FROM projects WHERE "Id" = {id} FOR UPDATE"""],
        _ => throw new ArgumentOutOfRangeException(nameof(ownerType), ownerType, "No table is known for this media owner.")
    };
}
