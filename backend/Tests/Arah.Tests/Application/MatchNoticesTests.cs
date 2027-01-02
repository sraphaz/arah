using Arah.Application.Events;
using Arah.Application.Models;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Quantos avisos de "combina com a sua oferta" uma pessoa recebe (AC-F65-8).</summary>
public sealed class MatchNoticesTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly string Garden = Guid.NewGuid().ToString();

    private static UserNotification Notice(string kind, double hoursAgo, string? projectId = null, bool read = false) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "t", null, kind, projectId is null ? null : $$"""{"projectId":"{{projectId}}"}""",
            Now.AddHours(-hoursAgo), read ? Now : null, null);

    private static bool HasRoom(string kind, string? projectId, params UserNotification[] recent) =>
        MatchNotices.HasRoomFor(
            kind, projectId is null ? null : new Dictionary<string, string> { ["projectId"] = projectId }, recent, Now);

    [Fact]
    public void ThreeADay_CountingRequestsAndProjectsTogether()
    {
        var two = new[] { Notice(MatchNotices.Demand, 1), Notice(MatchNotices.Project, 2, read: true) };

        Assert.True(HasRoom(MatchNotices.Demand, null, [.. two, Notice(MatchNotices.Demand, 30), Notice("demand.offer.received", 1)]));
        Assert.False(HasRoom(MatchNotices.Demand, null, [.. two, Notice(MatchNotices.Demand, 23)]));
        Assert.False(HasRoom(MatchNotices.Project, Garden, [.. two, Notice(MatchNotices.Demand, 23)]));
    }

    [Fact]
    public void OnePerProject_WhileItIsUnread()
    {
        Assert.False(HasRoom(MatchNotices.Project, Garden, Notice(MatchNotices.Project, 48, Garden)));
        Assert.True(HasRoom(MatchNotices.Project, Garden, Notice(MatchNotices.Project, 48, Garden, read: true)));
        Assert.True(HasRoom(MatchNotices.Project, Garden, Notice(MatchNotices.Project, 48, Guid.NewGuid().ToString())));
        Assert.True(HasRoom(MatchNotices.Project, Garden, Notice("project.activated", 1, Garden)));
    }
}
