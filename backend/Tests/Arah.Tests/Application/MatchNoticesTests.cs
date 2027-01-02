using Arah.Application.Events;
using Arah.Application.Models;
using Arah.Infrastructure.InMemory;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Quantos avisos de "combina com a sua oferta" uma pessoa recebe (AC-F65-8).</summary>
public sealed class MatchNoticesTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly string Garden = Guid.NewGuid().ToString();

    private static readonly Guid Person = Guid.NewGuid();

    private static UserNotification Notice(string kind, double hoursAgo, string? projectId = null, bool read = false) =>
        new(Guid.NewGuid(), Person, "t", null, kind, projectId is null ? null : $$"""{"projectId":"{{projectId}}"}""",
            Now.AddHours(-hoursAgo), read ? Now : null, null);

    private static Task<bool> HasRoomAsync(string kind, string? projectId, params UserNotification[] inbox)
    {
        var store = new InMemoryDataStore();
        store.UserNotifications.AddRange(inbox);
        return MatchNotices.HasRoomForAsync(
            new InMemoryNotificationInboxRepository(store), Person, kind,
            projectId is null ? null : new Dictionary<string, string> { ["projectId"] = projectId }, Now, CancellationToken.None);
    }

    [Fact]
    public async Task ThreeADay_CountingRequestsAndProjectsTogether()
    {
        var two = new[] { Notice(MatchNotices.Demand, 1), Notice(MatchNotices.Project, 2, read: true) };

        Assert.True(await HasRoomAsync(MatchNotices.Demand, null,
            [.. two, Notice(MatchNotices.Demand, 30), Notice("demand.offer.received", 1)]));
        Assert.False(await HasRoomAsync(MatchNotices.Demand, null, [.. two, Notice(MatchNotices.Demand, 23)]));
        Assert.False(await HasRoomAsync(MatchNotices.Project, Garden, [.. two, Notice(MatchNotices.Demand, 23)]));
    }

    [Fact]
    public async Task OnePerProject_WhileItIsUnread_HoweverManyOthersCameLater()
    {
        var later = Enumerable.Range(0, 150).Select(_ => Notice("comment.created", 1)).ToArray();

        Assert.False(await HasRoomAsync(MatchNotices.Project, Garden, [Notice(MatchNotices.Project, 48, Garden), .. later]));
        Assert.True(await HasRoomAsync(MatchNotices.Project, Garden, Notice(MatchNotices.Project, 48, Garden, read: true)));
        Assert.True(await HasRoomAsync(MatchNotices.Project, Garden, Notice(MatchNotices.Project, 48, Guid.NewGuid().ToString())));
        Assert.True(await HasRoomAsync(MatchNotices.Project, Garden, Notice("project.activated", 1, Garden)));
    }
}
