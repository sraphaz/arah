using System.Data.Common;
using Arah.Application.Interfaces.Media;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Demands;
using Arah.Domain.Media;
using Arah.Domain.Projects;
using Arah.Infrastructure;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Postgres;
using Arah.Infrastructure.Shared;
using Arah.Infrastructure.Shared.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// AC-F10M-5 num Postgres de verdade, com as fotos de uma oferta (AC-F19-14): duas trocas ao mesmo tempo não se
/// somam, e a troca e a escolha da oferta esperam uma pela outra.
/// </summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresMediaOwnerLockTests
{
    /// <summary>
    /// Segura uma troca logo depois de ela conferir a permissão, com o dono travado. Nada espera para sempre: uma
    /// falha no meio aparece no teste, em vez de pendurar o CI.
    /// </summary>
    private sealed class Pause
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _resumed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Espera <paramref name="change"/> chegar à pausa, ou mostra por que ela falhou antes.</summary>
        public async Task ReachedByAsync(Task change) => await await Task.WhenAny(_reached.Task, change).WaitAsync(Limit);

        public void Resume() => _resumed.SetResult();

        public Task HoldAsync()
        {
            _reached.SetResult();
            return _resumed.Task.WaitAsync(Limit);
        }
    }

    private sealed class PausingResolver(IMediaOwnerResolver inner, Pause? pause) : IMediaOwnerResolver
    {
        public MediaOwnerType OwnerType => inner.OwnerType;

        public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
        {
            var access = await inner.ResolveAsync(ownerId, userId, cancellationToken);
            if (pause is not null) await pause.HoldAsync();
            return access;
        }
    }

    /// <summary>A gravação dos anexos falha uma vez, como numa queda de conexão: a estratégia de repetição tenta de novo.</summary>
    private sealed class FirstInsertFails : DbCommandInterceptor
    {
        public int Attempts { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO media_attachments", StringComparison.Ordinal) && ++Attempts == 1)
            {
                throw new TimeoutException("falha provocada pelo teste");
            }

            return ValueTask.FromResult(result);
        }
    }

    private static async Task<(Demand Demand, DemandOffer Offer, Guid[] Photos, Guid[] OtherPhotos)> ArrangeAsync()
    {
        var (demand, offer, _) = await PostgresDatabase.AddDemandWithTwoOffersAsync();
        await using var context = PostgresDatabase.CreateArahContext();
        var assets = new PostgresMediaAssetRepository(context);
        var photos = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var id in photos)
        {
            await assets.AddAsync(new MediaAsset(
                id, offer.OfferedByUserId, MediaType.Image, "image/jpeg", $"k/{id}", 1024, null, null, "sum", DateTime.UtcNow, null, null));
        }

        await context.SaveChangesAsync();
        return (demand, offer, photos[..3], photos[3..]);
    }

    /// <summary>Quem ofereceu troca as fotos, como na API: contextos próprios, com repetição.</summary>
    private static async Task<CommunityResult<IReadOnlyList<EntityMediaItem>>> ReplaceAsync(
        DemandOffer offer,
        Guid[] photos,
        Pause? pause = null,
        params IInterceptor[] interceptors)
    {
        await using var context = PostgresDatabase.CreateArahContext(interceptors);
        await using var shared = PostgresDatabase.CreateSharedContext();
        var unitOfWork = new CompositeUnitOfWork(new[] { new DbContextUnitOfWorkParticipant(context) });
        var storage = new Mock<IMediaStorageService>();
        storage.Setup(s => s.GetUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>())).ReturnsAsync("/media/foto");
        var service = new EntityMediaService(
            new PostgresMediaAssetRepository(context),
            new PostgresMediaAttachmentRepository(context),
            storage.Object,
            new TerritoryMediaConfigService(
                new InMemoryTerritoryMediaConfigRepository(new InMemoryDataStore()), new InMemoryFeatureFlagService(), unitOfWork, new InMemoryGlobalMediaLimits()),
            unitOfWork,
            new PostgresMediaOwnerLock(context),
            new[] { new PausingResolver(new DemandOfferMediaOwnerResolver(new PostgresDemandRepository(shared)), pause) });
        return await service.ReplaceAsync(MediaOwnerType.DemandOffer, offer.Id, offer.OfferedByUserId, photos, CancellationToken.None);
    }

    private static async Task<bool> SelectAsync(Demand demand, DemandOffer offer)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        return await new PostgresDemandRepository(context).TrySelectOfferAsync(demand.Id, offer.Id, null, DateTime.UtcNow, CancellationToken.None);
    }

    private static async Task<IEnumerable<Guid>> SavedPhotosAsync(DemandOffer offer)
    {
        await using var context = PostgresDatabase.CreateArahContext();
        var saved = await new PostgresMediaAttachmentRepository(context).ListByOwnerAsync(MediaOwnerType.DemandOffer, offer.Id);
        return saved.Select(a => a.MediaAssetId);
    }

    private static async Task AssertWaitsAsync(Task task) =>
        Assert.NotSame(task, await Task.WhenAny(task, Task.Delay(TimeSpan.FromMilliseconds(500))));

    [SkippableFact]
    public async Task TwoChangesAtOnce_NeverAddUp_EvenWithoutPhotosBefore()
    {
        var (_, offer, photos, otherPhotos) = await ArrangeAsync();
        var pause = new Pause();

        var first = ReplaceAsync(offer, photos, pause);
        await pause.ReachedByAsync(first);
        var second = ReplaceAsync(offer, otherPhotos);
        await AssertWaitsAsync(second);
        pause.Resume();

        Assert.Equal(photos, (await first).Value!.Select(m => m.Id));
        Assert.Equal(otherPhotos, (await second).Value!.Select(m => m.Id));
        Assert.Equal(otherPhotos, await SavedPhotosAsync(offer));
    }

    [SkippableFact]
    public async Task ChoosingTheOffer_WaitsForTheChange_AndThenThePhotosStay()
    {
        var (demand, offer, photos, otherPhotos) = await ArrangeAsync();
        var pause = new Pause();

        var change = ReplaceAsync(offer, photos, pause);
        await pause.ReachedByAsync(change);
        var choice = SelectAsync(demand, offer);
        await AssertWaitsAsync(choice);
        pause.Resume();

        Assert.True((await change).IsSuccess);
        Assert.True(await choice);
        Assert.Equal(CommunityError.Forbidden, (await ReplaceAsync(offer, otherPhotos)).Error);
        Assert.Equal(photos, await SavedPhotosAsync(offer));
    }

    [SkippableFact]
    public async Task ChangeThatArrivesWhileTheDemandCloses_IsRefused()
    {
        var (demand, offer, photos, _) = await ArrangeAsync();
        // Sem repetição, para manter a transação aberta entre um passo e outro.
        await using var closing = new SharedDbContext(
            new DbContextOptionsBuilder<SharedDbContext>().UseNpgsql(PostgresDatabase.ConnectionString).Options);
        await using var transaction = await closing.Database.BeginTransactionAsync();
        Assert.True(await new PostgresDemandRepository(closing).TryChangeStatusAsync(
            demand.Id, new[] { DemandStatus.Active }, DemandStatus.Cancelled, null, DateTime.UtcNow, CancellationToken.None));

        var change = ReplaceAsync(offer, photos);
        await AssertWaitsAsync(change);
        await transaction.CommitAsync();

        Assert.Equal(CommunityError.Forbidden, (await change).Error);
        Assert.Empty(await SavedPhotosAsync(offer));
    }

    [SkippableFact]
    public async Task FailedAttempt_IsRepeated_WithoutDuplicatingPhotos()
    {
        var (_, offer, photos, _) = await ArrangeAsync();
        var failure = new FirstInsertFails();

        Assert.True((await ReplaceAsync(offer, photos, null, failure)).IsSuccess);

        Assert.Equal(2, failure.Attempts);
        Assert.Equal(photos, await SavedPhotosAsync(offer));
    }

    [SkippableFact]
    public async Task LostCommitReply_CountsAsSaved_EvenIfTheOfferIsChosenMeanwhile()
    {
        var (demand, offer, photos, _) = await ArrangeAsync();
        var lost = new PostgresDatabase.CommitReplyLostOnce(meanwhile: () => SelectAsync(demand, offer));

        var change = await ReplaceAsync(offer, photos, null, lost);

        Assert.Equal(photos, change.Value!.Select(m => m.Id));
        Assert.Equal(1, lost.Commits);
        Assert.Equal(photos, await SavedPhotosAsync(offer));
    }

    [SkippableFact]
    public async Task LeavingTheProject_WaitsForTheChange()
    {
        PostgresDatabase.SkipIfMissing();
        var (organizer, now) = (Guid.NewGuid(), DateTime.UtcNow);
        var projects = new PostgresProjectRepository(PostgresDatabase.ConnectionString!);
        var project = new Project(Guid.NewGuid(), Guid.NewGuid(), organizer, "Mata ciliar", "Replantar a margem",
            ProjectArea.Regeneration, ProjectStatus.Active, null, false, now, now);
        await projects.AddAsync(project, CancellationToken.None);
        await projects.TryAddParticipantAsync(new ProjectParticipant(project.Id, organizer, ProjectRole.Organizer, now), CancellationToken.None);
        await using var context = PostgresDatabase.CreateArahContext();
        var pause = new Pause();

        var change = new PostgresMediaOwnerLock(context).WhileLockedAsync(MediaOwnerType.Project, project.Id, async () =>
        {
            await pause.HoldAsync();
            return true;
        }, CancellationToken.None);
        await pause.ReachedByAsync(change);
        var leaving = projects.RemoveParticipantAsync(project.Id, organizer, CancellationToken.None);
        await AssertWaitsAsync(leaving);
        pause.Resume();

        Assert.True(await change);
        Assert.True(await leaving);
    }

    /// <summary>Um tipo de dono novo, cuja tabela a trava não conhece, falha aqui.</summary>
    [SkippableFact]
    public async Task EveryOwnerWithPhotos_CanBeLocked()
    {
        PostgresDatabase.SkipIfMissing();
        await using var context = PostgresDatabase.CreateArahContext();
        var ownerLock = new PostgresMediaOwnerLock(context);
        var owners = typeof(IMediaOwnerResolver).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IMediaOwnerResolver)))
            .Select(type => ((IMediaOwnerResolver)Activator.CreateInstance(type, new object?[] { null })!).OwnerType)
            .ToList();

        Assert.NotEmpty(owners);
        foreach (var owner in owners)
        {
            Assert.True(await ownerLock.WhileLockedAsync(owner, Guid.NewGuid(), () => Task.FromResult(true), CancellationToken.None));
        }
    }
}
