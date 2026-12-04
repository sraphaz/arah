using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Fiscal;
using Arah.Domain.Users;
using Arah.Modules.Marketplace.Application.Interfaces;

namespace Arah.Application.Services.Fiscal;

/// <summary>O que a loja manda no cadastro fiscal.</summary>
public sealed record MerchantFiscalInput(
    MerchantTaxIdType TaxIdType,
    string TaxId,
    string LegalName,
    string? MunicipalityIbge,
    MerchantTaxRegime TaxRegime,
    string? Cnae);

/// <summary>
/// Situação fiscal da loja: se o território exige o cadastro, o município sugerido (o do pacote
/// fiscal) e o cadastro enviado, se houver.
/// </summary>
public sealed record MerchantFiscalStatus(
    Guid StoreId,
    Guid TerritoryId,
    bool Required,
    bool CanSell,
    string? DefaultMunicipalityIbge,
    MerchantFiscalProfile? Profile);

/// <summary>Um cadastro na fila da conferência, com o nome da loja.</summary>
public sealed record MerchantFiscalReviewItem(MerchantFiscalProfile Profile, string StoreName);

/// <summary>
/// Cadastro fiscal das lojas (FASE62.a). Só quem é dono da loja vê e envia os dados; a administração
/// da plataforma confere (aprova ou recusa com motivo). Enviar de novo volta para a conferência.
/// </summary>
public sealed class MerchantFiscalProfileService
{
    public const int MaxPageSize = 50;

    private readonly IMerchantFiscalProfileRepository _profiles;
    private readonly IStoreRepository _stores;
    private readonly MerchantFiscalGate _gate;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly ISystemPermissionRepository _systemPermissions;
    private readonly IOutbox _outbox;
    private readonly IAuditLogger _auditLogger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CacheInvalidationService? _cacheInvalidation;

    public MerchantFiscalProfileService(
        IMerchantFiscalProfileRepository profiles,
        IStoreRepository stores,
        MerchantFiscalGate gate,
        AccessEvaluator accessEvaluator,
        ISystemPermissionRepository systemPermissions,
        IOutbox outbox,
        IAuditLogger auditLogger,
        IUnitOfWork unitOfWork,
        CacheInvalidationService? cacheInvalidation = null)
    {
        _profiles = profiles;
        _stores = stores;
        _gate = gate;
        _accessEvaluator = accessEvaluator;
        _systemPermissions = systemPermissions;
        _outbox = outbox;
        _auditLogger = auditLogger;
        _unitOfWork = unitOfWork;
        _cacheInvalidation = cacheInvalidation;
    }

    public async Task<CommunityResult<MerchantFiscalStatus>> GetAsync(Guid userId, Guid storeId, CancellationToken ct)
    {
        var store = await _stores.GetByIdAsync(storeId, ct);
        if (store is null) return CommunityResult<MerchantFiscalStatus>.Fail(CommunityError.NotFound, "Store not found.");
        if (store.OwnerUserId != userId && !await IsAdminAsync(userId, ct))
            return CommunityResult<MerchantFiscalStatus>.Fail(CommunityError.Forbidden, "Only the store owner sees its fiscal data.");

        return CommunityResult<MerchantFiscalStatus>.Ok(await StatusAsync(store.Id, store.TerritoryId, ct));
    }

    /// <summary>A dona da loja envia (ou corrige) o cadastro; vai para a conferência.</summary>
    public async Task<CommunityResult<MerchantFiscalStatus>> SubmitAsync(Guid userId, Guid storeId, MerchantFiscalInput input, CancellationToken ct)
    {
        var store = await _stores.GetByIdAsync(storeId, ct);
        if (store is null) return CommunityResult<MerchantFiscalStatus>.Fail(CommunityError.NotFound, "Store not found.");
        if (store.OwnerUserId != userId)
            return CommunityResult<MerchantFiscalStatus>.Fail(CommunityError.Forbidden, "Only the store owner sends its fiscal data.");

        var binding = await _gate.ActiveKycBindingAsync(store.TerritoryId, ct);
        var municipality = string.IsNullOrWhiteSpace(input.MunicipalityIbge) ? binding?.MunicipalityIbge : input.MunicipalityIbge;
        var now = DateTime.UtcNow;
        var existing = await _profiles.GetByStoreIdAsync(store.Id, ct);
        MerchantFiscalProfile profile;
        try
        {
            if (existing is null)
            {
                profile = new MerchantFiscalProfile(store.Id, store.TerritoryId, userId, input.TaxIdType, input.TaxId, input.LegalName,
                    municipality ?? string.Empty, input.TaxRegime, input.Cnae, MerchantKycStatus.Pending, null, now, null, null);
            }
            else
            {
                profile = existing;
                var before = (profile.TaxIdType, profile.TaxId, profile.LegalName, profile.MunicipalityIbge, profile.TaxRegime, profile.Cnae);
                var probe = new MerchantFiscalProfile(store.Id, store.TerritoryId, userId, input.TaxIdType, input.TaxId, input.LegalName,
                    municipality ?? string.Empty, input.TaxRegime, input.Cnae, MerchantKycStatus.Pending, null, now, null, null);
                // Os mesmos dados de um cadastro já aprovado: nada muda (a loja continua vendendo).
                if (profile.IsApproved && before == (probe.TaxIdType, probe.TaxId, probe.LegalName, probe.MunicipalityIbge, probe.TaxRegime, probe.Cnae))
                    return CommunityResult<MerchantFiscalStatus>.Ok(await StatusAsync(store.Id, store.TerritoryId, ct));
                profile.Resubmit(input.TaxIdType, input.TaxId, input.LegalName, municipality ?? string.Empty, input.TaxRegime, input.Cnae, now);
            }
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<MerchantFiscalStatus>.Fail(CommunityError.Invalid, ex.Message);
        }

        if (existing is null) await _profiles.AddAsync(profile, ct);
        else await _profiles.UpdateAsync(profile, ct);
        await _auditLogger.LogAsync(new AuditEntry("merchant.kyc.submitted", userId, store.TerritoryId, store.Id, now), ct);
        await NotifyAdminsAsync(store.DisplayName, store.Id, store.TerritoryId, userId, now, ct);
        await _unitOfWork.CommitAsync(ct);
        _cacheInvalidation?.InvalidateStoreCache(store.TerritoryId, store.Id);
        return CommunityResult<MerchantFiscalStatus>.Ok(await StatusAsync(store.Id, store.TerritoryId, ct));
    }

    /// <summary>Fila da conferência (administração da plataforma), mais antigos primeiro.</summary>
    public async Task<CommunityResult<IReadOnlyList<MerchantFiscalReviewItem>>> ListForReviewAsync(
        Guid adminId, MerchantKycStatus status, int pageNumber, int pageSize, CancellationToken ct)
    {
        if (!await IsAdminAsync(adminId, ct))
            return CommunityResult<IReadOnlyList<MerchantFiscalReviewItem>>.Fail(CommunityError.Forbidden, "Only platform admins review fiscal data.");

        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = (Math.Max(pageNumber, 1) - 1) * size;
        var profiles = await _profiles.ListByStatusAsync(status, skip, size, ct);
        var stores = (await _stores.ListByIdsAsync(profiles.Select(p => p.StoreId).ToList(), ct)).ToDictionary(s => s.Id, s => s.DisplayName);
        return CommunityResult<IReadOnlyList<MerchantFiscalReviewItem>>.Ok(
            profiles.Select(p => new MerchantFiscalReviewItem(p, stores.GetValueOrDefault(p.StoreId) ?? string.Empty)).ToList());
    }

    /// <summary>A administração aprova ou recusa (com motivo) um cadastro na conferência.</summary>
    public async Task<CommunityResult<MerchantFiscalProfile>> ReviewAsync(
        Guid adminId, Guid storeId, int revision, bool approve, string? reason, CancellationToken ct)
    {
        if (!await IsAdminAsync(adminId, ct))
            return CommunityResult<MerchantFiscalProfile>.Fail(CommunityError.Forbidden, "Only platform admins review fiscal data.");
        var profile = await _profiles.GetByStoreIdAsync(storeId, ct);
        if (profile is null) return CommunityResult<MerchantFiscalProfile>.Fail(CommunityError.NotFound, "Fiscal profile not found.");
        if (profile.KycStatus != MerchantKycStatus.Pending)
            return CommunityResult<MerchantFiscalProfile>.Fail(CommunityError.Conflict, "Only pending fiscal profiles can be reviewed.");
        if (profile.Revision != revision)
            return CommunityResult<MerchantFiscalProfile>.Fail(CommunityError.Conflict, "The store sent new data; review the current version.");

        var now = DateTime.UtcNow;
        try
        {
            if (approve) profile.Approve(adminId, now);
            else profile.Reject(adminId, reason ?? string.Empty, now);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<MerchantFiscalProfile>.Fail(CommunityError.Invalid, ex.Message);
        }

        // A loja pode ter reenviado entre a leitura e a decisão: grava só na versão conferida.
        if (!await _profiles.TrySaveReviewAsync(profile, revision, ct))
            return CommunityResult<MerchantFiscalProfile>.Fail(CommunityError.Conflict, "The store sent new data; review the current version.");
        await _auditLogger.LogAsync(new AuditEntry(approve ? "merchant.kyc.approved" : "merchant.kyc.rejected", adminId, profile.TerritoryId, storeId, now), ct);
        await NotifyOwnerAsync(profile, now, ct);
        await _unitOfWork.CommitAsync(ct);
        _cacheInvalidation?.InvalidateStoreCache(profile.TerritoryId, storeId);
        return CommunityResult<MerchantFiscalProfile>.Ok(profile);
    }

    private async Task<MerchantFiscalStatus> StatusAsync(Guid storeId, Guid territoryId, CancellationToken ct)
    {
        var binding = await _gate.ActiveKycBindingAsync(territoryId, ct);
        var profile = await _profiles.GetByStoreIdAsync(storeId, ct);
        var canSell = binding is null || profile is { IsApproved: true };
        return new MerchantFiscalStatus(storeId, territoryId, binding is not null, canSell, binding?.MunicipalityIbge, profile);
    }

    private Task<bool> IsAdminAsync(Guid userId, CancellationToken ct) =>
        _accessEvaluator.HasSystemPermissionAsync(userId, SystemPermissionType.SystemAdmin, ct);

    private async Task NotifyAdminsAsync(string storeName, Guid storeId, Guid territoryId, Guid ownerId, DateTime now, CancellationToken ct)
    {
        var admins = await _systemPermissions.ListUserIdsWithPermissionAsync(SystemPermissionType.SystemAdmin, ct);
        var recipients = admins.Where(id => id != ownerId).Distinct().ToList();
        if (recipients.Count == 0) return;
        await EnqueueAsync(new NotificationDispatchPayload(
            "merchant.kyc.submitted",
            recipients,
            "Cadastro fiscal para conferir",
            $"A loja {storeName} enviou o cadastro fiscal.",
            new Dictionary<string, string> { ["storeId"] = storeId.ToString(), ["territoryId"] = territoryId.ToString() }), now, ct);
    }

    private Task NotifyOwnerAsync(MerchantFiscalProfile profile, DateTime now, CancellationToken ct) =>
        EnqueueAsync(new NotificationDispatchPayload(
            profile.IsApproved ? "merchant.kyc.approved" : "merchant.kyc.rejected",
            new[] { profile.OwnerUserId },
            profile.IsApproved ? "Cadastro fiscal aprovado" : "Cadastro fiscal recusado",
            profile.IsApproved
                ? "Sua loja já pode vender neste território."
                : $"Corrija e envie de novo: {profile.ReviewNote}",
            new Dictionary<string, string> { ["storeId"] = profile.StoreId.ToString(), ["territoryId"] = profile.TerritoryId.ToString() }), now, ct);

    private Task EnqueueAsync(NotificationDispatchPayload payload, DateTime now, CancellationToken ct) =>
        _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch",
                JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web)), now),
            ct);
}
