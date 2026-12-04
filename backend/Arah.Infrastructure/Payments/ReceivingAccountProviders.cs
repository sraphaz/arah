using Arah.Application.Interfaces;
using Arah.Domain.Financial;

namespace Arah.Infrastructure.Payments;

/// <summary>
/// Conta de recebimento simulada (desenvolvimento e testes): aprova na hora e devolve um id estável
/// por pessoa, para os repasses simulados terem para onde ir.
/// </summary>
public sealed class MockReceivingAccountProvider : IReceivingAccountProvider
{
    public Task<ReceivingAccountProviderResult> RegisterAsync(ReceivingAccountRegistration registration, CancellationToken cancellationToken) =>
        Task.FromResult(new ReceivingAccountProviderResult(
            registration.ExistingProviderAccountId ?? $"mock_acc_{registration.UserId:N}",
            ReceivingAccountStatus.Active,
            null));
}

/// <summary>
/// Sem provedor de contas ligado (produção sem configuração, ou provedor de cobrança sem a parte de
/// subcontas ainda): guarda os dados e deixa a conta em análise, sem fingir que ela recebe.
/// </summary>
public sealed class PendingReceivingAccountProvider : IReceivingAccountProvider
{
    public const string Reason = "Receiving accounts are not configured yet.";

    public Task<ReceivingAccountProviderResult> RegisterAsync(ReceivingAccountRegistration registration, CancellationToken cancellationToken) =>
        Task.FromResult(new ReceivingAccountProviderResult(registration.ExistingProviderAccountId, ReceivingAccountStatus.Pending, Reason));
}
