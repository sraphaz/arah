using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Domain.Financial;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

/// <summary>
/// Serviço para gerenciar payouts de vendedores e rastreabilidade financeira.
/// </summary>
public sealed class SellerPayoutService
{
    private readonly ICheckoutRepository _checkoutRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly ISellerTransactionRepository _sellerTransactionRepository;
    private readonly ISellerBalanceRepository _sellerBalanceRepository;
    private readonly IFinancialTransactionRepository _financialTransactionRepository;
    private readonly ITransactionStatusHistoryRepository _transactionStatusHistoryRepository;
    private readonly IPlatformRevenueTransactionRepository _platformRevenueTransactionRepository;
    private readonly IPlatformFinancialBalanceRepository _platformFinancialBalanceRepository;
    private readonly IPlatformExpenseTransactionRepository _platformExpenseTransactionRepository;
    private readonly ITerritoryPayoutConfigRepository _payoutConfigRepository;
    private readonly IPayoutGateway _payoutGateway;
    private readonly IAuditLogger _auditLogger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReceivingAccountRepository? _receivingAccounts;
    private readonly IResourceLock _locks;

    public SellerPayoutService(
        ICheckoutRepository checkoutRepository,
        IStoreRepository storeRepository,
        ISellerTransactionRepository sellerTransactionRepository,
        ISellerBalanceRepository sellerBalanceRepository,
        IFinancialTransactionRepository financialTransactionRepository,
        ITransactionStatusHistoryRepository transactionStatusHistoryRepository,
        IPlatformRevenueTransactionRepository platformRevenueTransactionRepository,
        IPlatformFinancialBalanceRepository platformFinancialBalanceRepository,
        IPlatformExpenseTransactionRepository platformExpenseTransactionRepository,
        ITerritoryPayoutConfigRepository payoutConfigRepository,
        IPayoutGateway payoutGateway,
        IAuditLogger auditLogger,
        IUnitOfWork unitOfWork,
        IReceivingAccountRepository? receivingAccounts = null,
        IResourceLock? locks = null)
    {
        _locks = locks ?? NoResourceLock.Instance;
        _checkoutRepository = checkoutRepository;
        _storeRepository = storeRepository;
        _sellerTransactionRepository = sellerTransactionRepository;
        _sellerBalanceRepository = sellerBalanceRepository;
        _financialTransactionRepository = financialTransactionRepository;
        _transactionStatusHistoryRepository = transactionStatusHistoryRepository;
        _platformRevenueTransactionRepository = platformRevenueTransactionRepository;
        _platformFinancialBalanceRepository = platformFinancialBalanceRepository;
        _platformExpenseTransactionRepository = platformExpenseTransactionRepository;
        _payoutConfigRepository = payoutConfigRepository;
        _payoutGateway = payoutGateway;
        _auditLogger = auditLogger;
        _unitOfWork = unitOfWork;
        _receivingAccounts = receivingAccounts;
    }

    /// <summary>
    /// Processa um checkout pago, criando SellerTransaction e atualizando saldos.
    /// Deve ser chamado quando um checkout é marcado como Paid.
    /// </summary>
    public async Task<OperationResult> ProcessPaidCheckoutAsync(
        Guid checkoutId,
        CancellationToken cancellationToken)
    {
        // Buscar checkout
        var checkout = await _checkoutRepository.GetByIdAsync(checkoutId, cancellationToken);
        if (checkout is null)
        {
            return OperationResult.Failure("Checkout not found.");
        }

        if (checkout.Status != CheckoutStatus.Paid)
        {
            return OperationResult.Failure($"Checkout is not paid. Current status: {checkout.Status}");
        }

        // Verificar se já existe SellerTransaction para este checkout
        var existingTransaction = await _sellerTransactionRepository.GetByCheckoutIdAsync(checkoutId, cancellationToken);
        if (existingTransaction is not null)
        {
            return OperationResult.Success(); // Já processado
        }

        // Buscar store para obter sellerUserId
        var store = await _storeRepository.GetByIdAsync(checkout.StoreId, cancellationToken);
        if (store is null)
        {
            return OperationResult.Failure("Store not found.");
        }

        if (checkout.TotalAmount is null || checkout.PlatformFeeAmount is null || checkout.ItemsSubtotalAmount is null)
        {
            return OperationResult.Failure("Checkout amounts are not set.");
        }

        // Converter valores para centavos
        var (grossAmountInCents, platformFeeInCents, netAmountInCents) = ComputeCheckoutAmounts(checkout);

        var sellerTransaction = await AddSellerTransactionAsync(
            checkout,
            store,
            grossAmountInCents,
            platformFeeInCents,
            cancellationToken);

        var sellerBalance = await AccrueSellerPendingBalanceAsync(
            checkout,
            store,
            netAmountInCents,
            cancellationToken);

        // Verificar configuração de payout para aplicar retenção e valor mínimo
        await TryMarkTransactionAsReadyForPayoutAsync(
            sellerTransaction,
            sellerBalance,
            checkout.TerritoryId,
            cancellationToken);

        var sellerFinancialTransaction = await AddSellerFinancialTransactionAsync(
            checkout,
            store,
            sellerTransaction,
            netAmountInCents,
            cancellationToken);

        await AddPlatformRevenueLedgerAsync(
            checkout,
            platformFeeInCents,
            sellerFinancialTransaction,
            cancellationToken);

        await AccruePlatformRevenueBalanceAsync(checkout, platformFeeInCents, cancellationToken);

        // Auditoria
        await LogSellerTransactionCreatedAsync(checkout, store, sellerTransaction, cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }

    private static (long GrossAmountInCents, long PlatformFeeInCents, long NetAmountInCents) ComputeCheckoutAmounts(Checkout checkout)
    {
        var grossAmountInCents = (long)(checkout.ItemsSubtotalAmount!.Value * 100);
        var platformFeeInCents = (long)(checkout.PlatformFeeAmount!.Value * 100);
        var netAmountInCents = grossAmountInCents - platformFeeInCents;
        return (grossAmountInCents, platformFeeInCents, netAmountInCents);
    }

    private async Task<SellerTransaction> AddSellerTransactionAsync(
        Checkout checkout,
        Store store,
        long grossAmountInCents,
        long platformFeeInCents,
        CancellationToken cancellationToken)
    {
        var sellerTransaction = new SellerTransaction(
            Guid.NewGuid(),
            checkout.TerritoryId,
            checkout.StoreId,
            checkout.Id,
            store.OwnerUserId,
            grossAmountInCents,
            platformFeeInCents,
            checkout.Currency);

        await _sellerTransactionRepository.AddAsync(sellerTransaction, cancellationToken);
        return sellerTransaction;
    }

    private async Task<SellerBalance> AccrueSellerPendingBalanceAsync(
        Checkout checkout,
        Store store,
        long netAmountInCents,
        CancellationToken cancellationToken)
    {
        var sellerBalance = await _sellerBalanceRepository.GetByTerritoryAndSellerAsync(
            checkout.TerritoryId,
            store.OwnerUserId,
            cancellationToken);

        if (sellerBalance is null)
        {
            sellerBalance = new SellerBalance(
                Guid.NewGuid(),
                checkout.TerritoryId,
                store.OwnerUserId,
                checkout.Currency);
            await _sellerBalanceRepository.AddAsync(sellerBalance, cancellationToken);
        }

        sellerBalance.AddPendingAmount(netAmountInCents);
        await _sellerBalanceRepository.UpdateAsync(sellerBalance, cancellationToken);
        return sellerBalance;
    }

    private async Task<FinancialTransaction> AddSellerFinancialTransactionAsync(
        Checkout checkout,
        Store store,
        SellerTransaction sellerTransaction,
        long netAmountInCents,
        CancellationToken cancellationToken)
    {
        // Criar FinancialTransaction para rastreabilidade
        var financialTransaction = new FinancialTransaction(
            Guid.NewGuid(),
            checkout.TerritoryId,
            TransactionType.Seller,
            netAmountInCents,
            checkout.Currency,
            $"Seller transaction for checkout {checkout.Id}",
            checkout.Id,
            "Checkout",
            new Dictionary<string, string>
            {
                { "checkoutId", checkout.Id.ToString() },
                { "storeId", checkout.StoreId.ToString() },
                { "sellerUserId", store.OwnerUserId.ToString() }
            });

        await _financialTransactionRepository.AddAsync(financialTransaction, cancellationToken);
        sellerTransaction.SetFinancialTransactionId(financialTransaction.Id);

        // Criar TransactionStatusHistory
        var statusHistory = new TransactionStatusHistory(
            Guid.NewGuid(),
            financialTransaction.Id,
            TransactionStatus.Pending,
            TransactionStatus.Pending,
            null,
            "Initial status when seller transaction created");
        await _transactionStatusHistoryRepository.AddAsync(statusHistory, cancellationToken);

        return financialTransaction;
    }

    private async Task AddPlatformRevenueLedgerAsync(
        Checkout checkout,
        long platformFeeInCents,
        FinancialTransaction sellerFinancialTransaction,
        CancellationToken cancellationToken)
    {
        // Criar PlatformRevenueTransaction (fee da plataforma)
        var platformRevenueTransaction = new PlatformRevenueTransaction(
            Guid.NewGuid(),
            checkout.TerritoryId,
            checkout.Id,
            platformFeeInCents,
            checkout.Currency);

        await _platformRevenueTransactionRepository.AddAsync(platformRevenueTransaction, cancellationToken);

        // Criar FinancialTransaction para fee da plataforma
        var platformFeeTransaction = new FinancialTransaction(
            Guid.NewGuid(),
            checkout.TerritoryId,
            TransactionType.PlatformFee,
            platformFeeInCents,
            checkout.Currency,
            $"Platform fee for checkout {checkout.Id}",
            checkout.Id,
            "Checkout",
            new Dictionary<string, string>
            {
                { "checkoutId", checkout.Id.ToString() },
                { "storeId", checkout.StoreId.ToString() }
            });

        await _financialTransactionRepository.AddAsync(platformFeeTransaction, cancellationToken);
        platformRevenueTransaction.SetFinancialTransactionId(platformFeeTransaction.Id);

        // Relacionar transações
        sellerFinancialTransaction.AddRelatedTransaction(platformFeeTransaction.Id);
        platformFeeTransaction.AddRelatedTransaction(sellerFinancialTransaction.Id);
        await _financialTransactionRepository.UpdateAsync(sellerFinancialTransaction, cancellationToken);
        await _financialTransactionRepository.UpdateAsync(platformFeeTransaction, cancellationToken);
    }

    private async Task AccruePlatformRevenueBalanceAsync(
        Checkout checkout,
        long platformFeeInCents,
        CancellationToken cancellationToken)
    {
        // Atualizar ou criar PlatformFinancialBalance
        var platformBalance = await _platformFinancialBalanceRepository.GetByTerritoryIdAsync(
            checkout.TerritoryId,
            cancellationToken);

        if (platformBalance is null)
        {
            platformBalance = new PlatformFinancialBalance(
                Guid.NewGuid(),
                checkout.TerritoryId,
                checkout.Currency);
            await _platformFinancialBalanceRepository.AddAsync(platformBalance, cancellationToken);
        }

        platformBalance.AddRevenue(platformFeeInCents);
        await _platformFinancialBalanceRepository.UpdateAsync(platformBalance, cancellationToken);
    }

    private async Task LogSellerTransactionCreatedAsync(
        Checkout checkout,
        Store store,
        SellerTransaction sellerTransaction,
        CancellationToken cancellationToken)
    {
        await _auditLogger.LogAsync(
            new Models.AuditEntry(
                "seller.transaction.created",
                store.OwnerUserId,
                checkout.TerritoryId,
                sellerTransaction.Id,
                DateTime.UtcNow),
            cancellationToken);
    }

    /// <summary>
    /// Reverte ledger de checkout pago (DOD-06). Append-only: lançamentos negativos em
    /// <see cref="FinancialTransaction"/>; cancela <see cref="SellerTransaction"/> pendente.
    /// Idempotente se já revertido.
    /// </summary>
    /// <summary>
    /// Diz se o pedido pago ainda pode ser estornado: o repasse para quem vendeu não pode ter sido feito nem
    /// estar em andamento. Usado antes de devolver o dinheiro no provedor, para nada se mover em vão.
    /// </summary>
    public async Task<OperationResult> CheckRefundableAsync(Guid checkoutId, CancellationToken cancellationToken)
    {
        var sellerTransaction = await _sellerTransactionRepository.GetByCheckoutIdAsync(checkoutId, cancellationToken);
        return sellerTransaction?.Status switch
        {
            SellerTransactionStatus.Paid => OperationResult.Failure("Cannot refund: seller payout already completed."),
            SellerTransactionStatus.ProcessingPayout => OperationResult.Failure("Cannot refund while payout is processing."),
            _ => OperationResult.Success()
        };
    }

    public async Task<OperationResult> ReversePaidCheckoutAsync(
        Guid checkoutId,
        CancellationToken cancellationToken)
    {
        var checkout = await _checkoutRepository.GetByIdAsync(checkoutId, cancellationToken);
        if (checkout is null)
        {
            return OperationResult.Failure("Checkout not found.");
        }

        if (checkout.Status != CheckoutStatus.Paid)
        {
            return OperationResult.Failure($"Checkout is not paid. Current status: {checkout.Status}");
        }

        var existingLedger = await _financialTransactionRepository.GetByRelatedEntityIdAsync(
            checkoutId,
            "Checkout",
            cancellationToken);

        if (existingLedger.Any(t =>
                t.Type == TransactionType.Refund ||
                (t.Metadata?.ContainsKey("refundOfCheckout") == true &&
                 t.Metadata["refundOfCheckout"] == checkoutId.ToString())))
        {
            return OperationResult.Success();
        }

        if (checkout.TotalAmount is null ||
            checkout.PlatformFeeAmount is null ||
            checkout.ItemsSubtotalAmount is null)
        {
            return OperationResult.Failure("Checkout amounts are not set.");
        }

        var platformFeeInCents = (long)(checkout.PlatformFeeAmount.Value * 100);
        var netAmountInCents = (long)(checkout.ItemsSubtotalAmount.Value * 100) - platformFeeInCents;

        var sellerTransaction = await _sellerTransactionRepository.GetByCheckoutIdAsync(checkoutId, cancellationToken);
        if (sellerTransaction is not null)
        {
            if (sellerTransaction.Status == SellerTransactionStatus.Paid)
            {
                return OperationResult.Failure("Cannot refund: seller payout already completed.");
            }

            if (sellerTransaction.Status == SellerTransactionStatus.ProcessingPayout)
            {
                return OperationResult.Failure("Cannot refund while payout is processing.");
            }

            var sellerBalance = await _sellerBalanceRepository.GetByTerritoryAndSellerAsync(
                checkout.TerritoryId,
                sellerTransaction.SellerUserId,
                cancellationToken);

            if (sellerBalance is not null &&
                sellerTransaction.Status is SellerTransactionStatus.Pending or SellerTransactionStatus.ReadyForPayout)
            {
                sellerBalance.ReverseHeldAmount(sellerTransaction.NetAmountInCents);
                await _sellerBalanceRepository.UpdateAsync(sellerBalance, cancellationToken);
            }

            if (sellerTransaction.Status != SellerTransactionStatus.Canceled)
            {
                sellerTransaction.Cancel();
                await _sellerTransactionRepository.UpdateAsync(sellerTransaction, cancellationToken);
            }
        }

        var originalSellerTx = existingLedger.FirstOrDefault(t => t.Type == TransactionType.Seller);
        var originalFeeTx = existingLedger.FirstOrDefault(t => t.Type == TransactionType.PlatformFee);

        var refundMetadata = new Dictionary<string, string>
        {
            { "refundOfCheckout", checkoutId.ToString() }
        };

        var sellerRefund = new FinancialTransaction(
            Guid.NewGuid(),
            checkout.TerritoryId,
            TransactionType.Refund,
            -netAmountInCents,
            checkout.Currency,
            $"Refund seller portion for checkout {checkoutId}",
            checkoutId,
            "Checkout",
            refundMetadata);

        var feeRefund = new FinancialTransaction(
            Guid.NewGuid(),
            checkout.TerritoryId,
            TransactionType.Refund,
            -platformFeeInCents,
            checkout.Currency,
            $"Refund platform fee for checkout {checkoutId}",
            checkoutId,
            "Checkout",
            refundMetadata);

        if (originalSellerTx is not null)
        {
            sellerRefund.AddRelatedTransaction(originalSellerTx.Id);
            originalSellerTx.AddRelatedTransaction(sellerRefund.Id);
            await _financialTransactionRepository.UpdateAsync(originalSellerTx, cancellationToken);
        }

        if (originalFeeTx is not null)
        {
            feeRefund.AddRelatedTransaction(originalFeeTx.Id);
            originalFeeTx.AddRelatedTransaction(feeRefund.Id);
            await _financialTransactionRepository.UpdateAsync(originalFeeTx, cancellationToken);
        }

        // Define o status final antes de persistir: repositórios que mapeiam o agregado
        // no AddAsync (Postgres) não capturam mutações posteriores no objeto de domínio.
        sellerRefund.UpdateStatus(TransactionStatus.Completed);
        feeRefund.UpdateStatus(TransactionStatus.Completed);

        await _financialTransactionRepository.AddAsync(sellerRefund, cancellationToken);
        await _financialTransactionRepository.AddAsync(feeRefund, cancellationToken);

        await _transactionStatusHistoryRepository.AddAsync(
            new TransactionStatusHistory(
                Guid.NewGuid(),
                sellerRefund.Id,
                TransactionStatus.Pending,
                TransactionStatus.Completed,
                null,
                "Refund seller portion"),
            cancellationToken);

        await _transactionStatusHistoryRepository.AddAsync(
            new TransactionStatusHistory(
                Guid.NewGuid(),
                feeRefund.Id,
                TransactionStatus.Pending,
                TransactionStatus.Completed,
                null,
                "Refund platform fee"),
            cancellationToken);

        if (platformFeeInCents > 0)
        {
            var platformBalance = await _platformFinancialBalanceRepository.GetByTerritoryIdAsync(
                checkout.TerritoryId,
                cancellationToken);

            if (platformBalance is not null)
            {
                platformBalance.ReverseRevenue(platformFeeInCents);
                await _platformFinancialBalanceRepository.UpdateAsync(platformBalance, cancellationToken);
            }
        }

        await _auditLogger.LogAsync(
            new Models.AuditEntry(
                "checkout.refunded",
                checkout.BuyerUserId,
                checkout.TerritoryId,
                checkoutId,
                DateTime.UtcNow),
            cancellationToken);

        // Status do checkout muda no MESMO commit da reversão do ledger — evita estado
        // inconsistente (ledger revertido mas checkout ainda Paid) e mantém idempotência.
        checkout.SetStatus(CheckoutStatus.Refunded, DateTime.UtcNow);
        await _checkoutRepository.UpdateAsync(checkout, cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }

    /// <summary>
    /// Tenta marcar transação como ReadyForPayout baseado na configuração (retenção e valor mínimo).
    /// </summary>
    private async Task TryMarkTransactionAsReadyForPayoutAsync(
        SellerTransaction transaction,
        SellerBalance balance,
        Guid territoryId,
        CancellationToken cancellationToken)
    {
        var config = await _payoutConfigRepository.GetActiveAsync(territoryId, cancellationToken);
        if (config is null || !config.IsActive)
        {
            // Sem configuração, não marca como ready
            return;
        }

        // Verificar período de retenção
        var retentionPeriodEnd = transaction.CreatedAtUtc.AddDays(config.RetentionPeriodDays);
        if (DateTime.UtcNow < retentionPeriodEnd)
        {
            // Ainda está no período de retenção
            return;
        }

        // Verificar valor mínimo (verificar saldo total ready + pending)
        var totalReadyForPayout = balance.ReadyForPayoutAmountInCents + transaction.NetAmountInCents;
        if (totalReadyForPayout < config.MinimumPayoutAmountInCents)
        {
            // Não atingiu valor mínimo ainda
            return;
        }

        // Marcar transação como ReadyForPayout
        transaction.MarkAsReadyForPayout();
        balance.MoveToReadyForPayout(transaction.NetAmountInCents);

        await _sellerTransactionRepository.UpdateAsync(transaction, cancellationToken);
        await _sellerBalanceRepository.UpdateAsync(balance, cancellationToken);
    }

    /// <summary>
    /// Libera para o repasse as vendas que ficaram confirmadas: passou o prazo de retenção do território
    /// (o prazo para reclamar) sem estorno. Antes, uma venda que ficava pendente na hora do pagamento
    /// nunca era reavaliada. A taxa já está descontada (o repasse usa o líquido).
    /// </summary>
    public async Task<int> ReleaseMaturedSalesAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var config = await _payoutConfigRepository.GetActiveAsync(territoryId, cancellationToken);
        if (config is null || !config.IsActive)
        {
            return 0;
        }

        var cutoff = nowUtc.AddDays(-config.RetentionPeriodDays);
        var candidates = (await _sellerTransactionRepository.GetByStatusAsync(territoryId, SellerTransactionStatus.Pending, cancellationToken))
            .Where(t => t.CreatedAtUtc <= cutoff)
            .ToList();
        if (candidates.Count == 0)
        {
            return 0;
        }

        // Mesma trava do estorno: um estorno em andamento termina antes; relida a lista, a venda estornada não sai.
        await using var held = await _locks.AcquireAsync(candidates.Select(t => ResourceLockKeys.Checkout(t.CheckoutId)).ToList(), cancellationToken);
        var ids = candidates.Select(t => t.Id).ToHashSet();
        var fresh = (await _sellerTransactionRepository.GetByStatusAsync(territoryId, SellerTransactionStatus.Pending, cancellationToken))
            .Where(t => ids.Contains(t.Id) && t.CreatedAtUtc <= cutoff)
            .ToList();

        var released = 0;
        foreach (var transaction in fresh)
        {
            if (await MoveSaleToReadyAsync(transaction, cancellationToken))
            {
                released++;
            }
        }

        if (released > 0)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        return released;
    }

    /// <summary>
    /// O comprador confirma que recebeu o pedido: a venda fica confirmada na hora e entra no próximo repasse,
    /// sem esperar o prazo. Só quem comprou; idempotente (venda já liberada, paga ou estornada não muda).
    /// </summary>
    public async Task<ConfirmReceivedOutcome> ConfirmReceivedAsync(Guid checkoutId, Guid buyerUserId, CancellationToken cancellationToken)
    {
        await using var held = await _locks.AcquireAsync(new[] { ResourceLockKeys.Checkout(checkoutId) }, cancellationToken);

        var checkout = await _checkoutRepository.GetByIdAsync(checkoutId, cancellationToken);
        if (checkout is null || checkout.BuyerUserId != buyerUserId)
        {
            return ConfirmReceivedOutcome.NotFound;
        }

        if (checkout.Status != CheckoutStatus.Paid)
        {
            return ConfirmReceivedOutcome.NotPaid;
        }

        var transaction = await _sellerTransactionRepository.GetByCheckoutIdAsync(checkoutId, cancellationToken);
        if (transaction is null)
        {
            return ConfirmReceivedOutcome.NotFound;
        }

        if (transaction.Status != SellerTransactionStatus.Pending)
        {
            return ConfirmReceivedOutcome.AlreadySettled;
        }

        if (!await MoveSaleToReadyAsync(transaction, cancellationToken))
        {
            return ConfirmReceivedOutcome.AlreadySettled;
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return ConfirmReceivedOutcome.Released;
    }

    private async Task<bool> MoveSaleToReadyAsync(SellerTransaction transaction, CancellationToken cancellationToken)
    {
        var balance = await _sellerBalanceRepository.GetByTerritoryAndSellerAsync(
            transaction.TerritoryId, transaction.SellerUserId, cancellationToken);
        if (balance is null || balance.PendingAmountInCents < transaction.NetAmountInCents)
        {
            return false;
        }

        transaction.MarkAsReadyForPayout();
        balance.MoveToReadyForPayout(transaction.NetAmountInCents);
        await _sellerTransactionRepository.UpdateAsync(transaction, cancellationToken);
        await _sellerBalanceRepository.UpdateAsync(balance, cancellationToken);
        return true;
    }

    /// <summary>
    /// Processa payouts pendentes para um território (chamado por background job ou manualmente).
    /// </summary>
    public async Task<OperationResult<int>> ProcessPendingPayoutsAsync(
        Guid territoryId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var config = await _payoutConfigRepository.GetActiveAsync(territoryId, cancellationToken);
        if (config is null || !config.IsActive || !config.AutoPayoutEnabled)
        {
            return OperationResult<int>.Success(0); // Nenhum payout processado
        }

        // Vendas que passaram do prazo de reclamação entram neste repasse.
        await ReleaseMaturedSalesAsync(territoryId, DateTime.UtcNow, cancellationToken);

        // Buscar transações prontas para payout
        var candidates = await _sellerTransactionRepository.GetReadyForPayoutAsync(
            territoryId,
            cancellationToken);

        if (candidates.Count == 0)
        {
            return OperationResult<int>.Success(0);
        }

        // Trava os pedidos até o fim do lote (depois do commit): um estorno desses pedidos espera, e um estorno
        // que já estava em andamento termina antes. Relida a lista, o pedido estornado não entra no repasse.
        await using var held = await _locks.AcquireAsync(candidates.Select(t => ResourceLockKeys.Checkout(t.CheckoutId)).ToList(), cancellationToken);
        var lockedIds = candidates.Select(t => t.Id).ToHashSet();
        var readyTransactions = (await _sellerTransactionRepository.GetReadyForPayoutAsync(territoryId, cancellationToken))
            .Where(t => lockedIds.Contains(t.Id))
            .ToList();
        if (readyTransactions.Count == 0)
        {
            return OperationResult<int>.Success(0);
        }

        // Agrupar por sellerUserId e moeda
        var groupedTransactions = readyTransactions
            .GroupBy(t => new { t.SellerUserId, t.Currency })
            .ToList();

        int processedCount = 0;

        foreach (var group in groupedTransactions)
        {
            var sellerUserId = group.Key.SellerUserId;
            var currency = group.Key.Currency;
            var transactions = group.ToList();

            // Calcular valor total do payout
            var totalAmountInCents = transactions.Sum(t => t.NetAmountInCents);

            // Verificar valor mínimo (não deve ser necessário aqui, mas verificamos de novo)
            if (totalAmountInCents < config.MinimumPayoutAmountInCents)
            {
                continue; // Não atingiu valor mínimo
            }

            // Verificar valor máximo (dividir em múltiplos payouts se necessário)
            if (config.MaximumPayoutAmountInCents.HasValue &&
                totalAmountInCents > config.MaximumPayoutAmountInCents.Value)
            {
                // Dividir em múltiplos payouts
                var remainingAmount = totalAmountInCents;
                var transactionIndex = 0;

                while (remainingAmount > 0 && transactionIndex < transactions.Count)
                {
                    var payoutAmount = Math.Min(remainingAmount, config.MaximumPayoutAmountInCents.Value);
                    var payoutTransactions = new List<SellerTransaction>();

                    // Selecionar transações para este payout
                    long accumulated = 0;
                    for (int i = transactionIndex; i < transactions.Count && accumulated < payoutAmount; i++)
                    {
                        payoutTransactions.Add(transactions[i]);
                        accumulated += transactions[i].NetAmountInCents;
                        transactionIndex++;
                    }

                    var payoutResult = await CreatePayoutAsync(
                        territoryId,
                        sellerUserId,
                        currency,
                        payoutAmount,
                        payoutTransactions,
                        userId,
                        cancellationToken);

                    if (payoutResult.IsSuccess)
                    {
                        processedCount++;
                    }

                    remainingAmount -= payoutAmount;
                }
            }
            else
            {
                // Payout único
                var payoutResult = await CreatePayoutAsync(
                    territoryId,
                    sellerUserId,
                    currency,
                    totalAmountInCents,
                    transactions,
                    userId,
                    cancellationToken);

                if (payoutResult.IsSuccess)
                {
                    processedCount++;
                }
            }
        }

        // Commit único ao final do batch (fronteira transacional compartilhada).
        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult<int>.Success(processedCount);
    }

    /// <summary>
    /// Cria um payout através do gateway e atualiza transações e saldos.
    /// Não faz commit — o caller controla a fronteira transacional (batch ou unitário).
    /// </summary>
    private async Task<OperationResult> CreatePayoutAsync(
        Guid territoryId,
        Guid sellerUserId,
        string currency,
        long amountInCents,
        List<SellerTransaction> transactions,
        Guid userId,
        CancellationToken cancellationToken)
    {
        // Para onde vai o dinheiro: a conta do "Receber pelo Arah". Sem conta ativa, o repasse espera
        // (as transações seguem prontas e o saldo fica guardado até a pessoa cadastrar).
        // Sem o repositório (testes antigos), mantém o id da pessoa como antes.
        string sellerAccountId;
        if (_receivingAccounts is null)
        {
            sellerAccountId = sellerUserId.ToString();
        }
        else
        {
            var account = await _receivingAccounts.GetByUserAsync(sellerUserId, cancellationToken);
            if (account is null || !account.IsActive)
            {
                return OperationResult.Failure("Seller has no active receiving account.");
            }

            sellerAccountId = account.ProviderAccountId!;
        }

        // Criar payout no gateway
        var payoutResult = await _payoutGateway.CreatePayoutAsync(
            amountInCents,
            currency,
            sellerAccountId,
            $"Payout for {transactions.Count} transaction(s)",
            new Dictionary<string, string>
            {
                { "territoryId", territoryId.ToString() },
                { "sellerUserId", sellerUserId.ToString() },
                { "transactionCount", transactions.Count.ToString() }
            },
            cancellationToken);

        if (!payoutResult.IsSuccess)
        {
            return OperationResult.Failure($"Failed to create payout: {payoutResult.Error}");
        }

        var payout = payoutResult.Value!;
        var payoutId = payout.PayoutId;

        await StartPayoutForTransactionsAsync(transactions, payoutId, userId, cancellationToken);

        await MarkSellerBalancePaidAsync(territoryId, sellerUserId, amountInCents, cancellationToken);

        var expenseFinancialTransaction = await AddPayoutExpenseTransactionAsync(
            territoryId,
            sellerUserId,
            currency,
            amountInCents,
            payoutId,
            transactions,
            cancellationToken);

        await AddPlatformExpenseTransactionsAsync(
            transactions,
            territoryId,
            currency,
            payoutId,
            expenseFinancialTransaction,
            cancellationToken);

        await AccruePlatformExpenseBalanceAsync(territoryId, currency, amountInCents, cancellationToken);

        // Auditoria (usar primeira transação como relatedEntityId já que payoutId é string)
        await LogPayoutCreatedAsync(territoryId, userId, transactions, cancellationToken);

        return OperationResult.Success();
    }

    private async Task StartPayoutForTransactionsAsync(
        List<SellerTransaction> transactions,
        string payoutId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        // Atualizar todas as transações
        foreach (var transaction in transactions)
        {
            transaction.StartPayout(payoutId);

            // Atualizar status da FinancialTransaction relacionada
            if (transaction.FinancialTransactionId.HasValue)
            {
                var financialTransaction = await _financialTransactionRepository.GetByIdAsync(
                    transaction.FinancialTransactionId.Value,
                    cancellationToken);

                if (financialTransaction is not null)
                {
                    financialTransaction.UpdateStatus(TransactionStatus.Processing);
                    await _financialTransactionRepository.UpdateAsync(financialTransaction, cancellationToken);

                    // Registrar mudança de status
                    var statusHistory = new TransactionStatusHistory(
                        Guid.NewGuid(),
                        financialTransaction.Id,
                        TransactionStatus.Pending,
                        TransactionStatus.Processing,
                        userId,
                        $"Payout started: {payoutId}");
                    await _transactionStatusHistoryRepository.AddAsync(statusHistory, cancellationToken);
                }
            }

            await _sellerTransactionRepository.UpdateAsync(transaction, cancellationToken);
        }
    }

    private async Task MarkSellerBalancePaidAsync(
        Guid territoryId,
        Guid sellerUserId,
        long amountInCents,
        CancellationToken cancellationToken)
    {
        // Atualizar SellerBalance
        var sellerBalance = await _sellerBalanceRepository.GetByTerritoryAndSellerAsync(
            territoryId,
            sellerUserId,
            cancellationToken);

        if (sellerBalance is not null)
        {
            sellerBalance.MarkAsPaid(amountInCents);
            await _sellerBalanceRepository.UpdateAsync(sellerBalance, cancellationToken);
        }
    }

    private async Task<FinancialTransaction> AddPayoutExpenseTransactionAsync(
        Guid territoryId,
        Guid sellerUserId,
        string currency,
        long amountInCents,
        string payoutId,
        List<SellerTransaction> transactions,
        CancellationToken cancellationToken)
    {
        // Criar FinancialTransaction para despesa (uma única transação financeira para todo o payout)
        var expenseFinancialTransaction = new FinancialTransaction(
            Guid.NewGuid(),
            territoryId,
            TransactionType.Payout,
            amountInCents,
            currency,
            $"Payout {payoutId} for {transactions.Count} transaction(s)",
            transactions.First().Id,
            "SellerTransaction",
            new Dictionary<string, string>
            {
                { "payoutId", payoutId },
                { "sellerUserId", sellerUserId.ToString() },
                { "transactionCount", transactions.Count.ToString() }
            });

        await _financialTransactionRepository.AddAsync(expenseFinancialTransaction, cancellationToken);
        return expenseFinancialTransaction;
    }

    private async Task AddPlatformExpenseTransactionsAsync(
        List<SellerTransaction> transactions,
        Guid territoryId,
        string currency,
        string payoutId,
        FinancialTransaction expenseFinancialTransaction,
        CancellationToken cancellationToken)
    {
        // Criar PlatformExpenseTransaction para cada transação
        foreach (var transaction in transactions)
        {
            var expenseTransaction = new PlatformExpenseTransaction(
                Guid.NewGuid(),
                territoryId,
                transaction.Id,
                transaction.NetAmountInCents,
                currency,
                payoutId);

            // Associar FinancialTransaction imediatamente
            expenseTransaction.SetFinancialTransactionId(expenseFinancialTransaction.Id);
            await _platformExpenseTransactionRepository.AddAsync(expenseTransaction, cancellationToken);
        }
    }

    private async Task AccruePlatformExpenseBalanceAsync(
        Guid territoryId,
        string currency,
        long amountInCents,
        CancellationToken cancellationToken)
    {
        // Atualizar PlatformFinancialBalance
        var platformBalance = await _platformFinancialBalanceRepository.GetByTerritoryIdAsync(
            territoryId,
            cancellationToken);

        if (platformBalance is null)
        {
            platformBalance = new PlatformFinancialBalance(
                Guid.NewGuid(),
                territoryId,
                currency);
            await _platformFinancialBalanceRepository.AddAsync(platformBalance, cancellationToken);
        }

        platformBalance.AddExpense(amountInCents);
        await _platformFinancialBalanceRepository.UpdateAsync(platformBalance, cancellationToken);
    }

    private async Task LogPayoutCreatedAsync(
        Guid territoryId,
        Guid userId,
        List<SellerTransaction> transactions,
        CancellationToken cancellationToken)
    {
        await _auditLogger.LogAsync(
            new Models.AuditEntry(
                "seller.payout.created",
                userId,
                territoryId,
                transactions.First().Id,
                DateTime.UtcNow),
            cancellationToken);
    }

    /// <summary>
    /// Atualiza o status de um payout baseado no status do gateway.
    /// </summary>
    public async Task<OperationResult> UpdatePayoutStatusAsync(
        string payoutId,
        CancellationToken cancellationToken)
    {
        // Buscar transações com este payoutId
        var transactionsWithPayout = await _sellerTransactionRepository.GetByPayoutIdAsync(
            payoutId,
            cancellationToken);

        if (transactionsWithPayout.Count == 0)
        {
            return OperationResult.Failure("No transactions found for this payout.");
        }

        // Buscar status no gateway
        var statusResult = await _payoutGateway.GetPayoutStatusAsync(payoutId, cancellationToken);
        if (!statusResult.IsSuccess)
        {
            return OperationResult.Failure($"Failed to get payout status: {statusResult.Error}");
        }

        var payoutStatus = statusResult.Value!;

        // Atualizar transações baseado no status
        foreach (var transaction in transactionsWithPayout)
        {
            switch (payoutStatus.Status)
            {
                case PayoutStatus.Completed:
                    transaction.CompletePayout();
                    break;
                case PayoutStatus.Failed:
                    transaction.FailPayout();
                    break;
                case PayoutStatus.Canceled:
                    transaction.Cancel();
                    break;
                // Pending e Processing não mudam nada
            }

            await _sellerTransactionRepository.UpdateAsync(transaction, cancellationToken);
        }

        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }
}

/// <summary>Resultado de "recebi o pedido".</summary>
public enum ConfirmReceivedOutcome
{
    /// <summary>Venda confirmada agora: entra no próximo repasse.</summary>
    Released,

    /// <summary>Já estava liberada, paga ou estornada.</summary>
    AlreadySettled,

    /// <summary>Pedido não existe ou não é de quem pediu.</summary>
    NotFound,

    /// <summary>Pedido ainda não foi pago.</summary>
    NotPaid
}
