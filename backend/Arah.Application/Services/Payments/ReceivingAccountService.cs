using Arah.Application.Interfaces;
using Arah.Domain.Financial;

namespace Arah.Application.Services.Payments;

/// <summary>Dados digitados no "Receber pelo Arah".</summary>
public sealed record ReceivingAccountInput(
    string HolderName,
    ReceivingDocumentType DocumentType,
    string Document,
    PixKeyType PixKeyType,
    string PixKey);

/// <summary>
/// "Receber pelo Arah" (FASE7): quem vende, hospeda ou organiza compra coletiva diz para onde vai o
/// dinheiro. O Arah valida CPF/CNPJ e a chave Pix, guarda os dados e pede ao provedor a conta que
/// recebe os repasses e a parte de cada um no split.
/// </summary>
public sealed class ReceivingAccountService
{
    private readonly IReceivingAccountRepository _accounts;
    private readonly IReceivingAccountProvider _provider;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;

    public ReceivingAccountService(
        IReceivingAccountRepository accounts,
        IReceivingAccountProvider provider,
        IUserRepository users,
        IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _provider = provider;
        _users = users;
        _unitOfWork = unitOfWork;
    }

    public Task<ReceivingAccount?> GetMineAsync(Guid userId, CancellationToken cancellationToken) =>
        _accounts.GetByUserAsync(userId, cancellationToken);

    /// <summary>
    /// Cria ou troca os dados. Quando algo mudou (ou a conta ainda não está ativa), pede de novo ao
    /// provedor. Se o provedor falhar, os dados ficam salvos como "em análise" e a pessoa pode tentar de novo.
    /// </summary>
    public async Task<CommunityResult<ReceivingAccount>> SaveAsync(
        Guid userId,
        ReceivingAccountInput input,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return CommunityResult<ReceivingAccount>.Fail(CommunityError.NotFound, "User not found.");

        var now = DateTime.UtcNow;
        var account = await _accounts.GetByUserAsync(userId, cancellationToken);
        var isNew = account is null;
        bool changed;
        try
        {
            if (account is null)
            {
                account = new ReceivingAccount(
                    Guid.NewGuid(), userId, input.HolderName, input.DocumentType, input.Document,
                    input.PixKeyType, input.PixKey, ReceivingAccountStatus.Pending, null, null, now, now);
                changed = true;
            }
            else
            {
                changed = account.Update(input.HolderName, input.DocumentType, input.Document, input.PixKeyType, input.PixKey, now);
            }
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<ReceivingAccount>.Fail(CommunityError.Invalid, ex.Message);
        }

        if (changed || !account.IsActive)
        {
            ReceivingAccountProviderResult result;
            try
            {
                result = await _provider.RegisterAsync(
                    new ReceivingAccountRegistration(
                        userId, account.HolderName, account.DocumentType, account.Document,
                        account.PixKeyType, account.PixKey, user.Email, account.ProviderAccountId),
                    cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                // Provedor fora do ar: os dados ficam guardados e a conta segue em análise.
                result = new ReceivingAccountProviderResult(null, ReceivingAccountStatus.Pending, "Provider unavailable. Try again later.");
            }

            account.SetProviderResult(result.ProviderAccountId, result.Status, result.Reason, now);
        }

        if (isNew)
            await _accounts.AddAsync(account, cancellationToken);
        else
            await _accounts.UpdateAsync(account, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return CommunityResult<ReceivingAccount>.Ok(account);
    }
}
