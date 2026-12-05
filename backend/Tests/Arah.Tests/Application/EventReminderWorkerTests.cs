using Arah.Infrastructure.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Arah.Tests.Application;

public sealed class EventReminderWorkerTests
{
    [Fact]
    public void EventReminderWorker_CanBeInstantiated()
    {
        // Arrange
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var logger = new Mock<ILogger<EventReminderWorker>>();

        // Act
        var worker = new EventReminderWorker(scopeFactory.Object, logger.Object);

        // Assert
        Assert.NotNull(worker);
    }

    [Fact]
    public void EventReminderWorker_ImplementsBackgroundService()
    {
        // Arrange
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var logger = new Mock<ILogger<EventReminderWorker>>();

        // Act
        var worker = new EventReminderWorker(scopeFactory.Object, logger.Object);

        // Assert
        Assert.IsAssignableFrom<Microsoft.Extensions.Hosting.BackgroundService>(worker);
    }

    private static readonly DateTime Now = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ReminderWindow_FirstRun_CoversOneHourAroundTwentyFourHours()
    {
        var (start, end) = EventReminderWorker.ReminderWindow(Now, null);

        Assert.Equal(Now.AddHours(23), start);
        Assert.Equal(Now.AddHours(24), end);
    }

    [Fact]
    public void ReminderWindow_ConsecutiveRuns_DoNotOverlap()
    {
        var first = EventReminderWorker.ReminderWindow(Now, null);
        var second = EventReminderWorker.ReminderWindow(Now.AddHours(1).AddMinutes(2), first.EndUtc);

        // A segunda janela começa onde a primeira terminou: nenhum evento recebe dois lembretes
        // e nenhum fica sem lembrete, mesmo com atraso de alguns minutos entre execuções.
        Assert.Equal(first.EndUtc, second.StartUtc);
        Assert.Equal(Now.AddHours(25).AddMinutes(2), second.EndUtc);
    }

    [Fact]
    public void ReminderWindow_AfterLongPause_NeverStartsInThePast()
    {
        var (start, end) = EventReminderWorker.ReminderWindow(Now, Now.AddHours(-3));

        Assert.Equal(Now, start);
        Assert.Equal(Now.AddHours(24), end);
    }

    [Fact]
    public void NextWindowStart_AfterFailure_RestartsAtTheFailedEvent()
    {
        var end = Now.AddHours(24);
        var failed = Now.AddHours(23).AddMinutes(10);

        Assert.Equal(end, EventReminderWorker.NextWindowStart(end, null));
        Assert.Equal(failed, EventReminderWorker.NextWindowStart(end, failed));
    }
}
