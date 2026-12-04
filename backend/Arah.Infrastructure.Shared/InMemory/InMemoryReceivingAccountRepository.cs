using Arah.Application.Interfaces;
using Arah.Domain.Financial;

namespace Arah.Infrastructure.Shared.InMemory;

public sealed class InMemoryReceivingAccountRepository : IReceivingAccountRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryReceivingAccountRepository(InMemorySharedStore store) => _store = store;

    public Task<ReceivingAccount?> GetByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (_store.ReceivingAccounts)
        {
            return Task.FromResult(_store.ReceivingAccounts.FirstOrDefault(a => a.UserId == userId));
        }
    }

    public Task<IReadOnlyList<ReceivingAccount>> ListByUsersAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        lock (_store.ReceivingAccounts)
        {
            IReadOnlyList<ReceivingAccount> list = _store.ReceivingAccounts.Where(a => userIds.Contains(a.UserId)).ToList();
            return Task.FromResult(list);
        }
    }

    public Task AddAsync(ReceivingAccount account, CancellationToken cancellationToken)
    {
        lock (_store.ReceivingAccounts)
        {
            if (_store.ReceivingAccounts.Any(a => a.UserId == account.UserId))
                throw new InvalidOperationException("The user already has a receiving account.");
            _store.ReceivingAccounts.Add(account);
        }

        return Task.CompletedTask;
    }

    // O objeto da lista é o mesmo que o serviço alterou.
    public Task UpdateAsync(ReceivingAccount account, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (_store.ReceivingAccounts)
        {
            _store.ReceivingAccounts.RemoveAll(a => a.UserId == userId);
        }

        return Task.CompletedTask;
    }
}
