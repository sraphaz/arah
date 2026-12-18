using System.Diagnostics;
using Arah.Infrastructure.Geo;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Auditoria 08/12, M4: consultas ao Nominatim com cache por ponto, um pedido por vez com intervalo mínimo,
/// prazo máximo (quem espera demais segue sem a resposta) e só respostas válidas no cache.
/// </summary>
public sealed class NominatimGateTests
{
    private const string Ok = "{\"display_name\":\"Camburi\"}";

    // Prazo de espera folgado por padrão: com a suíte inteira em paralelo o pool de threads pode atrasar
    // as continuações por vários segundos, e com o prazo de produção (10 s) quem espera desistia e o teste
    // falhava sem relação com o que testa. Só o teste do prazo usa um prazo curto, explícito.
    private static NominatimRequestGate Gate(TimeSpan? interval = null, TimeSpan? maxWait = null, Func<DateTime>? clock = null) =>
        new(interval ?? TimeSpan.Zero, TimeSpan.FromHours(24), maxWait ?? TimeSpan.FromMinutes(2), clock);

    [Fact]
    public async Task SamePoint_IsFetchedOnce_AcrossConcurrentMisses()
    {
        var gate = Gate();
        var calls = 0;
        async Task<string?> Fetch(CancellationToken ct)
        {
            Interlocked.Increment(ref calls);
            await Task.Delay(50, ct);
            return Ok;
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => gate.GetAsync("city:1", Fetch, CancellationToken.None)));

        Assert.All(results, r => Assert.Equal(Ok, r));
        Assert.Equal(1, calls);
    }

    [Fact]
    public void DistinctPoints_HaveDistinctKeys_SamePointTheSameKey()
    {
        Assert.NotEqual(NominatimGate.Key("neighborhood", -23.0101, -44.9901), NominatimGate.Key("neighborhood", -23.0104, -44.9904));
        Assert.Equal(NominatimGate.Key("neighborhood", -23.0101, -44.9901), NominatimGate.Key("neighborhood", -23.0101, -44.9901));
        Assert.NotEqual(NominatimGate.Key("city", -23.0101, -44.9901), NominatimGate.Key("neighborhood", -23.0101, -44.9901));
    }

    [Fact]
    public async Task Requests_AreSpaced_EvenAcrossQueryKinds()
    {
        var gate = Gate(interval: TimeSpan.FromMilliseconds(300));
        var starts = new List<long>();
        var clock = Stopwatch.StartNew();
        Task<string?> Fetch(CancellationToken _)
        {
            lock (starts) starts.Add(clock.ElapsedMilliseconds);
            return Task.FromResult<string?>(Ok);
        }

        await gate.GetAsync("city:1", Fetch, CancellationToken.None);
        await gate.GetAsync("neighborhood:1", Fetch, CancellationToken.None);

        Assert.Equal(2, starts.Count);
        Assert.True(starts[1] - starts[0] >= 250, $"intervalo de {starts[1] - starts[0]} ms");
    }

    [Fact]
    public async Task Failures_AndInvalidBodies_AreNotCached()
    {
        var gate = Gate();
        var calls = 0;
        var responses = new Queue<string?>(new[] { null, "{trunc", Ok, "nunca" });
        Task<string?> Fetch(CancellationToken _)
        {
            calls++;
            return Task.FromResult(responses.Dequeue());
        }

        Assert.Null(await gate.GetAsync("k", Fetch, CancellationToken.None));
        Assert.Equal("{trunc", await gate.GetAsync("k", Fetch, CancellationToken.None));
        Assert.Equal(Ok, await gate.GetAsync("k", Fetch, CancellationToken.None));
        Assert.Equal(Ok, await gate.GetAsync("k", Fetch, CancellationToken.None));
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task CachedAnswer_Expires()
    {
        var now = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
        var gate = Gate(clock: () => now);
        var calls = 0;
        Task<string?> Fetch(CancellationToken _)
        {
            calls++;
            return Task.FromResult<string?>(Ok);
        }

        await gate.GetAsync("k", Fetch, CancellationToken.None);
        now = now.AddHours(23);
        await gate.GetAsync("k", Fetch, CancellationToken.None);
        Assert.Equal(1, calls);
        now = now.AddHours(2);
        await gate.GetAsync("k", Fetch, CancellationToken.None);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task LongQueue_GivesUp_AtTheDeadline_SoTheCallerCanFallBack()
    {
        var gate = Gate(maxWait: TimeSpan.FromMilliseconds(200));
        var release = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        // O primeiro pedido segura a fila (um Nominatim que não responde ao cancelamento).
        var slow = gate.GetAsync("a", _ => release.Task, CancellationToken.None);
        // O segundo fica na fila e desiste no prazo, sem esperar o primeiro terminar.
        // (Sem medir tempo: em CI carregado o relógio engana. O primeiro só termina quando liberado,
        // então ele ainda estar pendente prova que o segundo não esperou por ele.)
        var queued = await gate.GetAsync("b", _ => Task.FromResult<string?>(Ok), CancellationToken.None);

        Assert.Null(queued);
        Assert.False(slow.IsCompleted);

        release.SetResult(Ok);
        Assert.Equal(Ok, await slow);
    }

    [Fact]
    public async Task CallerCancellation_IsHonored()
    {
        var gate = Gate();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            gate.GetAsync("k", ct => Task.FromResult<string?>(Ok), cts.Token));
    }
}
