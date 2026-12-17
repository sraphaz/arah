using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Domain.Users;

namespace Arah.Application.Services;

/// <summary>Como está a fundação de um território, para quem está olhando.</summary>
public sealed record TerritoryFoundingStatus(
    Guid TerritoryId,
    TerritoryFoundingPhase Phase,
    bool Enabled,
    int ResidentCount,
    int ResidentGoal,
    DateTime? StartedAtUtc,
    DateTime? EndsAtUtc,
    Guid? FounderUserId,
    string? FounderName,
    bool IsFounder,
    bool CanFound,
    int FoundingDays);

/// <summary>
/// Fase de fundação de territórios novos. Num território sem moradores verificados e sem curadoria,
/// a primeira pessoa que confirma pela localização que mora ali (dentro do contorno) vira moradora
/// verificada e curadora provisória, para aprovar os próximos moradores e cuidar da moderação.
/// Isso vale até o território ter o mínimo de moradores ou até o prazo (configuráveis); depois, a
/// eleição de curadoria confirma quem fica, e até lá a fundadora segue cuidando (o território não
/// fica sem ninguém). Tudo é auditado, e a equipe da plataforma é avisada de cada fundação.
/// </summary>
public sealed class TerritoryFoundingService
{
    public const string FounderCapabilityReason = "Fundação do território (curadoria provisória)";

    private static readonly TimeSpan StaleClaimAfter = TimeSpan.FromMinutes(5);

    private readonly ITerritoryFoundingRepository _foundings;
    private readonly ITerritoryRepository _territories;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IMembershipSettingsRepository _settings;
    private readonly IMembershipCapabilityRepository _capabilities;
    private readonly ISystemPermissionRepository _systemPermissions;
    private readonly IUserRepository _users;
    private readonly IAuditLogger _auditLogger;
    private readonly IOutbox _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TerritoryFoundingOptions _options;
    private readonly ResidencyGeoOptions _geo;
    private readonly CacheInvalidationService? _cacheInvalidation;
    private readonly IFeatureFlagService? _featureFlags;

    public TerritoryFoundingService(
        ITerritoryFoundingRepository foundings,
        ITerritoryRepository territories,
        ITerritoryMembershipRepository memberships,
        IMembershipSettingsRepository settings,
        IMembershipCapabilityRepository capabilities,
        ISystemPermissionRepository systemPermissions,
        IUserRepository users,
        IAuditLogger auditLogger,
        IOutbox outbox,
        IUnitOfWork unitOfWork,
        TerritoryFoundingOptions? options = null,
        ResidencyGeoOptions? geo = null,
        CacheInvalidationService? cacheInvalidation = null,
        IFeatureFlagService? featureFlags = null)
    {
        _foundings = foundings;
        _territories = territories;
        _memberships = memberships;
        _settings = settings;
        _capabilities = capabilities;
        _systemPermissions = systemPermissions;
        _users = users;
        _auditLogger = auditLogger;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _options = options ?? new TerritoryFoundingOptions();
        _geo = geo ?? new ResidencyGeoOptions();
        _cacheInvalidation = cacheInvalidation;
        _featureFlags = featureFlags;
    }

    public async Task<CommunityResult<TerritoryFoundingStatus>> GetStatusAsync(Guid userId, Guid territoryId, CancellationToken ct)
    {
        var territory = await _territories.GetByIdAsync(territoryId, ct);
        if (territory is null)
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.NotFound, "Territory not found.");
        return CommunityResult<TerritoryFoundingStatus>.Ok(await StatusAsync(userId, territory, ct));
    }

    /// <summary>
    /// Funda o território com a localização de quem chama. Recusa se a fundação estiver desligada,
    /// se o território já tiver fundadora, curadoria ou moradores verificados, se o ponto estiver fora
    /// do território, ou se a pessoa já mora em outro território.
    /// </summary>
    public async Task<CommunityResult<TerritoryFoundingStatus>> FoundAsync(
        Guid userId,
        Guid territoryId,
        double latitude,
        double longitude,
        CancellationToken ct)
    {
        if (!_options.Enabled)
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.Forbidden, "Territory founding is disabled.");
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180)
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.Invalid, "Invalid latitude or longitude.");

        var territory = await _territories.GetByIdAsync(territoryId, ct);
        if (territory is null || territory.Status != TerritoryStatus.Active)
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.NotFound, "Territory not found.");

        var status = await StatusAsync(userId, territory, ct);
        if (status.Phase != TerritoryFoundingPhase.Open)
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.Conflict, "This territory already has a founder or curators.");
        if (!TerritoryGeometry.Contains(territory, latitude, longitude, _geo.DefaultRadiusKm))
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.Invalid, "Your location is outside this territory.");

        var residentElsewhere = await _memberships.GetResidentMembershipAsync(userId, ct);
        if (residentElsewhere is not null && residentElsewhere.TerritoryId != territoryId)
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.Conflict, "You already live in another territory. Transfer your residency first.");

        var now = DateTime.UtcNow;
        var capabilityId = Guid.NewGuid();
        var founding = new TerritoryFounding(
            territoryId, userId, capabilityId, Math.Max(1, _options.ResidentGoal), now, now.AddDays(Math.Max(1, _options.MaxDays)), null);

        // Quem gravar primeiro funda; o resto do passo só roda para essa pessoa.
        if (!await _foundings.TryAddAsync(founding, ct))
            return CommunityResult<TerritoryFoundingStatus>.Fail(CommunityError.Conflict, "This territory already has a founder.");

        try
        {
            var membership = await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, ct);
            if (membership is null)
            {
                membership = new TerritoryMembership(Guid.NewGuid(), userId, territoryId, MembershipRole.Resident,
                    ResidencyVerification.None, null, null, now);
                membership.AddGeoVerification(now);
                await _memberships.AddAsync(membership, ct);
                await _settings.AddAsync(new MembershipSettings(membership.Id, marketplaceOptIn: false, now, now), ct);
            }
            else
            {
                membership.UpdateRole(MembershipRole.Resident);
                membership.AddGeoVerification(now);
                await _memberships.UpdateAsync(membership, ct);
                if (await _settings.GetByMembershipIdAsync(membership.Id, ct) is null)
                    await _settings.AddAsync(new MembershipSettings(membership.Id, marketplaceOptIn: false, now, now), ct);
            }

            await _capabilities.AddAsync(
                new MembershipCapability(capabilityId, membership.Id, MembershipCapabilityType.Curator, now, null, null, FounderCapabilityReason),
                ct);
            TurnOnDefaultFeatures(territoryId);
            await _auditLogger.LogAsync(new AuditEntry("territory.founded", userId, territoryId, membership.Id, now), ct);
            await NotifyAdminsAsync(territory, userId, now, ct);
            await _unitOfWork.CommitAsync(ct);
        }
        catch
        {
            // Sem o token do pedido: se ele foi cancelado, a limpeza ainda precisa rodar.
            await _foundings.RemoveAsync(territoryId, capabilityId, CancellationToken.None);
            throw;
        }

        _cacheInvalidation?.InvalidateMembershipCache(userId, territoryId);
        return CommunityResult<TerritoryFoundingStatus>.Ok(await StatusAsync(userId, territory, ct));
    }

    /// <summary>
    /// O território nasce com o básico ligado (mercado, eventos, avisos, fotos, conexões), para quem chega
    /// não encontrar telas de "desligado". Soma ao que já estiver ligado; nada é desligado aqui. Grava junto
    /// com a fundação (mesmo commit).
    /// </summary>
    private void TurnOnDefaultFeatures(Guid territoryId)
    {
        if (_featureFlags is null) return;
        var flags = _featureFlags.GetEnabledFlags(territoryId)
            .Concat(_options.EffectiveDefaultFeatures)
            .Distinct()
            .ToList();
        _featureFlags.SetEnabledFlags(territoryId, flags);
    }

    private async Task<TerritoryFoundingStatus> StatusAsync(Guid userId, Territory territory, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var residents = await _memberships.ListResidentUserIdsAsync(territory.Id, ct);
        var founding = await _foundings.GetAsync(territory.Id, ct);
        // Fundação gravada sem a curadoria há mais que alguns minutos: o passo caiu no meio (ex.:
        // processo reiniciado) e não vale; o território volta a ficar aberto. A folga evita apagar
        // uma fundação que está sendo gravada agora.
        if (founding is not null &&
            founding.StartedAtUtc < now - StaleClaimAfter &&
            await _capabilities.GetByIdAsync(founding.FounderCapabilityId, ct) is null)
        {
            await _foundings.RemoveAsync(territory.Id, founding.FounderCapabilityId, CancellationToken.None);
            founding = null;
        }

        if (founding is not null)
        {
            var founder = await _users.GetByIdAsync(founding.FounderUserId, ct);
            return new TerritoryFoundingStatus(
                territory.Id,
                founding.PhaseAt(now, residents.Count),
                _options.Enabled,
                residents.Count,
                founding.ResidentGoal,
                founding.StartedAtUtc,
                founding.EndsAtUtc,
                founding.FounderUserId,
                founder?.DisplayName,
                founding.FounderUserId == userId,
                CanFound: false,
                FoundingDays: (int)Math.Round((founding.EndsAtUtc - founding.StartedAtUtc).TotalDays));
        }

        // Sem registro de fundação: território já vivo (moradores verificados ou curadoria) ou aberto.
        var curators = await _capabilities.ListMembershipIdsWithCapabilityAsync(MembershipCapabilityType.Curator, territory.Id, ct);
        var established = residents.Count > 0 || curators.Count > 0;
        var phase = established ? TerritoryFoundingPhase.Established : TerritoryFoundingPhase.Open;
        var canFound = !established && _options.Enabled && territory.Status == TerritoryStatus.Active;
        if (canFound)
        {
            var residentElsewhere = await _memberships.GetResidentMembershipAsync(userId, ct);
            canFound = residentElsewhere is null || residentElsewhere.TerritoryId == territory.Id;
        }

        return new TerritoryFoundingStatus(
            territory.Id, phase, _options.Enabled, residents.Count, Math.Max(1, _options.ResidentGoal),
            null, null, null, null, false, canFound, Math.Max(1, _options.MaxDays));
    }

    /// <summary>A equipe da plataforma acompanha cada fundação (uma notificação para os administradores).</summary>
    private async Task NotifyAdminsAsync(Territory territory, Guid founderId, DateTime now, CancellationToken ct)
    {
        var admins = await _systemPermissions.ListUserIdsWithPermissionAsync(SystemPermissionType.SystemAdmin, ct);
        var recipients = admins.Where(id => id != founderId).Distinct().ToList();
        if (recipients.Count == 0) return;

        var founder = await _users.GetByIdAsync(founderId, ct);
        var payload = new NotificationDispatchPayload(
            "territory.founded",
            recipients,
            "Território fundado",
            $"{founder?.DisplayName ?? "Uma pessoa"} fundou {territory.Name} ({territory.City}/{territory.State}) e cuida da curadoria provisória.",
            new Dictionary<string, string> { ["territoryId"] = territory.Id.ToString() });
        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch",
                JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web)), now),
            ct);
    }
}
