using Arah.Domain.Financial;

namespace Arah.Application.Interfaces;

/// <summary>Contas de recebimento ("Receber pelo Arah"), uma por pessoa.</summary>
public interface IReceivingAccountRepository
{
    Task<ReceivingAccount?> GetByUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Contas das pessoas (as que existem), para repasses em lote.</summary>
    Task<IReadOnlyList<ReceivingAccount>> ListByUsersAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    Task AddAsync(ReceivingAccount account, CancellationToken cancellationToken);
    Task UpdateAsync(ReceivingAccount account, CancellationToken cancellationToken);

    /// <summary>Apaga a conta de recebimento da pessoa (exclusão de conta, LGPD). Grava na hora.</summary>
    Task DeleteByUserAsync(Guid userId, CancellationToken cancellationToken);
}
