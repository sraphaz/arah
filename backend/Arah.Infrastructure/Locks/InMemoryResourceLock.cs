using System.Collections.Concurrent;
using Arah.Application.Interfaces;

namespace Arah.Infrastructure.Locks;

/// <summary>Trava por chave dentro do processo (modo em memória e testes).</summary>
public sealed class InMemoryResourceLock : IResourceLock
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new();

    public async Task<IAsyncDisposable> AcquireAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        var held = new List<SemaphoreSlim>();
        try
        {
            foreach (var key in keys.Distinct().OrderBy(k => k, StringComparer.Ordinal))
            {
                var gate = _gates.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
                await gate.WaitAsync(cancellationToken);
                held.Add(gate);
            }
        }
        catch
        {
            foreach (var gate in held) gate.Release();
            throw;
        }

        return new Releaser(held);
    }

    private sealed class Releaser(List<SemaphoreSlim> held) : IAsyncDisposable
    {
        private int _released;

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                foreach (var gate in held) gate.Release();
            }

            return ValueTask.CompletedTask;
        }
    }
}
