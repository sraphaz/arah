using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Events;
using Arah.Domain.Membership;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Feira de trocas (FASE20): o que cada pessoa vai levar e as próximas feiras do território.</summary>
public sealed class TradeFairServiceTests
{
    private static readonly Guid TerritoryId = Guid.NewGuid();

    private sealed record Fixture(EventsService Service, InMemoryTerritoryEventRepository Events, DetachedParticipations Participations);

    /// <summary>
    /// Como o banco: o que se lê é uma cópia, e só <see cref="UpsertAsync"/> grava. O repositório em memória devolve o
    /// próprio objeto guardado, e uma mudança sem gravar passaria despercebida.
    /// </summary>
    private sealed class DetachedParticipations(InMemoryEventParticipationRepository inner) : IEventParticipationRepository
    {
        public async Task<EventParticipation?> GetAsync(Guid eventId, Guid userId, CancellationToken cancellationToken) =>
            await inner.GetAsync(eventId, userId, cancellationToken) is { } p
                ? new EventParticipation(p.EventId, p.UserId, p.Status, p.CreatedAtUtc, p.UpdatedAtUtc, p.Bringing)
                : null;

        public Task UpsertAsync(EventParticipation participation, CancellationToken cancellationToken, bool bringingChanged = true) =>
            inner.UpsertAsync(participation, cancellationToken, bringingChanged);

        public Task<bool> DeleteAsync(Guid eventId, Guid userId, CancellationToken cancellationToken) =>
            inner.DeleteAsync(eventId, userId, cancellationToken);

        public Task ClearBringingByUserAsync(Guid userId, CancellationToken cancellationToken) =>
            inner.ClearBringingByUserAsync(userId, cancellationToken);

        public Task<IReadOnlyList<EventParticipationCounts>> GetCountsAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken cancellationToken) =>
            inner.GetCountsAsync(eventIds, cancellationToken);

        public Task<IReadOnlyList<EventParticipation>> ListByEventIdAsync(
            Guid eventId, EventParticipationStatus? status, CancellationToken cancellationToken) =>
            inner.ListByEventIdAsync(eventId, status, cancellationToken);

        public Task<IReadOnlyList<EventParticipation>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
            inner.GetByUserIdAsync(userId, cancellationToken);
    }

    private static Fixture Create()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var flags = new InMemoryFeatureFlagService();
        var unitOfWork = new InMemoryUnitOfWork();
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, flags),
            CacheTestHelper.CreateDistributedCacheService());
        var events = new InMemoryTerritoryEventRepository(data);
        var participations = new DetachedParticipations(new InMemoryEventParticipationRepository(data));
        var service = new EventsService(
            events,
            participations,
            new InMemoryFeedRepository(data),
            new InMemoryMediaAssetRepository(data),
            new InMemoryMediaAttachmentRepository(data),
            new TerritoryMediaConfigService(new InMemoryTerritoryMediaConfigRepository(data), flags, unitOfWork, new InMemoryGlobalMediaLimits()),
            access,
            users,
            unitOfWork);
        return new Fixture(service, events, participations);
    }

    private static async Task<Guid> EventAsync(
        Fixture f,
        double startsInHours = 48,
        double lastsHours = 3,
        EventKind kind = EventKind.TradeFair,
        EventStatus status = EventStatus.Scheduled,
        Guid? territoryId = null)
    {
        var now = DateTime.UtcNow;
        var start = now.AddHours(startsInHours);
        var evt = new TerritoryEvent(Guid.NewGuid(), territoryId ?? TerritoryId, "Feira de trocas da praça", null, start, start.AddHours(lastsHours),
            -23.7, -45.6, "Praça", Guid.NewGuid(), MembershipRole.Resident, status, now, now, kind);
        await f.Events.AddAsync(evt, CancellationToken.None);
        return evt.Id;
    }

    // AC-F20-8
    [Fact]
    public async Task Bringing_IsKept_Changed_AndErased()
    {
        var f = Create();
        var fair = await EventAsync(f);
        var ana = Guid.NewGuid();
        async Task<string?> SayAsync(EventParticipationStatus status, string? bringing)
        {
            var result = await f.Service.SetParticipationAsync(fair, ana, status, CancellationToken.None, bringing);
            Assert.True(result.IsSuccess, result.Error);
            return Assert.Single((await f.Service.GetEventParticipantsAsync(fair, null, CancellationToken.None)).Value!).Bringing;
        }

        Assert.Equal("Mudas de pitanga", await SayAsync(EventParticipationStatus.Interested, "  Mudas de pitanga "));
        // Quem confirma por um app antigo não manda o campo, e o que já disse fica.
        Assert.Equal("Mudas de pitanga", await SayAsync(EventParticipationStatus.Confirmed, null));
        Assert.Equal("Livros", await SayAsync(EventParticipationStatus.Confirmed, "Livros"));
        Assert.Null(await SayAsync(EventParticipationStatus.Confirmed, ""));
    }

    // AC-F20-8
    [Fact]
    public async Task Bringing_IsRefused_OutsideATradeFair_OrWhenTooLong()
    {
        var f = Create();
        var fair = await EventAsync(f);
        var gathering = await EventAsync(f, kind: EventKind.General);
        var ana = Guid.NewGuid();
        Task<Arah.Application.Common.OperationResult> SayAsync(Guid eventId, string? bringing) =>
            f.Service.SetParticipationAsync(eventId, ana, EventParticipationStatus.Confirmed, CancellationToken.None, bringing);

        Assert.False((await SayAsync(gathering, "Livros")).IsSuccess);
        Assert.False((await SayAsync(fair, new string('a', EventParticipation.MaxBringingLength + 1))).IsSuccess);
        Assert.Null(await f.Participations.GetAsync(fair, ana, CancellationToken.None));

        Assert.True((await SayAsync(fair, new string('a', EventParticipation.MaxBringingLength))).IsSuccess);
        Assert.False((await SayAsync(gathering, "")).IsSuccess);
        Assert.True((await SayAsync(gathering, null)).IsSuccess);
    }

    // AC-F20-9
    [Fact]
    public async Task UpcomingFairs_AreTheOnesStillToEnd_NearestFirst()
    {
        var f = Create();
        var later = await EventAsync(f, startsInHours: 72);
        var happening = await EventAsync(f, startsInHours: -1);
        await EventAsync(f, startsInHours: -5);
        await EventAsync(f, kind: EventKind.General);
        await EventAsync(f, status: EventStatus.Canceled);
        await EventAsync(f, territoryId: Guid.NewGuid());

        var fairs = await f.Service.ListUpcomingTradeFairsAsync(TerritoryId, CancellationToken.None);

        Assert.Equal(new[] { happening, later }, fairs.Select(s => s.Event.Id));
    }
}
