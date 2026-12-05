using Arah.Api.Controllers.Platform;
using Arah.Api.Extensions;
using Arah.Infrastructure.Background;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// TE-25.4 (FASE54): tarefas periódicas rodam em laço (InProcess) ou por chamada do agendador
/// (Scheduled), respeitando o intervalo de cada uma.
/// </summary>
public sealed class RecurringJobRunnerTests
{
    private sealed class CountingJob : IRecurringJob
    {
        public CountingJob(string name, TimeSpan interval, bool fail = false)
        {
            Name = name;
            Interval = interval;
            Fail = fail;
        }

        public string Name { get; }
        public TimeSpan Interval { get; }
        public bool Fail { get; set; }
        public int Runs { get; private set; }

        public Task RunOnceAsync(CancellationToken cancellationToken)
        {
            Runs++;
            if (Fail)
            {
                throw new InvalidOperationException("boom with internal detail");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class BlockingJob : IRecurringJob
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string Name => "blocking";
        public TimeSpan Interval => TimeSpan.Zero;

        public async Task RunOnceAsync(CancellationToken cancellationToken)
        {
            Started.TrySetResult();
            await Release.Task;
        }
    }

    private sealed class FakeWorker : BackgroundService, IRecurringJob
    {
        public string Name => "fake";
        public TimeSpan Interval => TimeSpan.FromMinutes(1);
        public Task RunOnceAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;
    }

    private static RecurringJobRunner Runner(params IRecurringJob[] jobs) =>
        new(jobs, NullLogger<RecurringJobRunner>.Instance);

    private static readonly DateTimeOffset T0 = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FirstCall_RunsEveryJob()
    {
        var outbox = new CountingJob("outbox", TimeSpan.FromSeconds(5));
        var reminders = new CountingJob("event-reminders", TimeSpan.FromHours(1));

        var results = await Runner(outbox, reminders).RunDueAsync(T0, CancellationToken.None);

        Assert.NotNull(results);
        Assert.All(results!, r => Assert.True(r.Ran && r.Succeeded));
        Assert.Equal(1, outbox.Runs);
        Assert.Equal(1, reminders.Runs);
    }

    [Fact]
    public async Task FrequentCalls_RespectEachJobInterval()
    {
        var outbox = new CountingJob("outbox", TimeSpan.FromSeconds(5));
        var reminders = new CountingJob("event-reminders", TimeSpan.FromHours(1));
        var runner = Runner(outbox, reminders);

        await runner.RunDueAsync(T0, CancellationToken.None);
        var second = await runner.RunDueAsync(T0.AddMinutes(1), CancellationToken.None);
        await runner.RunDueAsync(T0.AddHours(1), CancellationToken.None);

        Assert.Equal(3, outbox.Runs);
        Assert.Equal(2, reminders.Runs);
        Assert.False(second!.Single(r => r.Job == "event-reminders").Ran);
    }

    [Fact]
    public async Task FailedJob_IsRetriedOnNextCall_WithoutLeakingDetails()
    {
        var job = new CountingJob("payouts", TimeSpan.FromHours(1), fail: true);
        var runner = Runner(job);

        var first = await runner.RunDueAsync(T0, CancellationToken.None);
        job.Fail = false;
        var second = await runner.RunDueAsync(T0.AddMinutes(1), CancellationToken.None);

        var failed = first!.Single();
        Assert.False(failed.Succeeded);
        Assert.Equal("failed", failed.Error);
        Assert.True(second!.Single().Succeeded);
        Assert.Equal(2, job.Runs);
    }

    [Fact]
    public async Task ConcurrentCall_IsRejected()
    {
        var job = new BlockingJob();
        var runner = Runner(job);

        var running = runner.RunDueAsync(T0, CancellationToken.None);
        await job.Started.Task;
        var concurrent = await runner.RunDueAsync(T0, CancellationToken.None);
        job.Release.SetResult();
        var finished = await running;

        Assert.Null(concurrent);
        Assert.NotNull(finished);
    }

    [Theory]
    [InlineData("InProcess", true)]
    [InlineData("Scheduled", false)]
    public void Registration_DependsOnMode(string mode, bool hostedService)
    {
        var services = new ServiceCollection();
        services.AddRecurringJob<FakeWorker>(new BackgroundJobsOptions { Mode = mode });

        Assert.Contains(services, d => d.ServiceType == typeof(IRecurringJob));
        Assert.Equal(hostedService, services.Any(d => d.ServiceType == typeof(IHostedService)));
    }

    [Theory]
    [InlineData("secret-token", "secret-token", true)]
    [InlineData("secret-token", "other", false)]
    [InlineData("secret-token", "", false)]
    [InlineData("secret-token", null, false)]
    public void TriggerToken_IsComparedSafely(string expected, string? provided, bool ok) =>
        Assert.Equal(ok, InternalJobsController.TokenMatches(expected, provided));
}
