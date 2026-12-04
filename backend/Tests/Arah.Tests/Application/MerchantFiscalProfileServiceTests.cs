using Arah.Application.Services;
using Arah.Application.Services.Fiscal;
using Arah.Domain.Fiscal;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// KYC comercial (FASE62.a): cadastro fiscal da loja (CPF/CNPJ com dígitos, regime, município),
/// conferência pela administração e o gate de venda quando o território tem o pacote fiscal ativo.
/// </summary>
public sealed class MerchantFiscalProfileServiceTests
{
    private const string ValidCpf = "529.982.247-25";
    private const string ValidCnpj = "11.222.333/0001-81";

    private sealed record Fixture(
        MerchantFiscalProfileService Service,
        MerchantFiscalGate Gate,
        InMemoryDataStore Data,
        InMemoryTerritoryFiscalPackBindingRepository Bindings,
        Store Store,
        Guid Owner,
        Guid Admin);

    private static async Task<Fixture> CreateAsync()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var permissions = new InMemorySystemPermissionRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            permissions,
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var admin = Guid.NewGuid();
        await permissions.AddAsync(new SystemPermission(Guid.NewGuid(), admin, SystemPermissionType.SystemAdmin, DateTime.UtcNow, Guid.NewGuid(), null, null),
            CancellationToken.None);

        var owner = Guid.NewGuid();
        var store = new Store(Guid.NewGuid(), Guid.NewGuid(), owner, "Peixaria da Marta", null, StoreStatus.Active, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow);
        var stores = new InMemoryStoreRepository(data);
        await stores.AddAsync(store, CancellationToken.None);

        var bindings = new InMemoryTerritoryFiscalPackBindingRepository(data);
        var profiles = new InMemoryMerchantFiscalProfileRepository(data);
        var gate = new MerchantFiscalGate(bindings, new InMemoryFiscalPackCatalog(), profiles);
        var service = new MerchantFiscalProfileService(profiles, stores, gate, access, permissions,
            new InMemoryOutbox(data), new InMemoryAuditLogger(data), new InMemoryUnitOfWork());
        return new Fixture(service, gate, data, bindings, store, owner, admin);
    }

    private static Task ActivatePackAsync(Fixture f) =>
        f.Bindings.AddAsync(new TerritoryFiscalPackBinding(Guid.NewGuid(), f.Store.TerritoryId, "brazil.v1", FiscalPackBindingStatus.Active,
            f.Admin, DateTimeOffset.UtcNow, "3550308", DateTimeOffset.UtcNow), CancellationToken.None);

    private static T Ok<T>(CommunityResult<T> result)
    {
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    // AC-62a-1
    [Fact]
    public void Profile_ChecksDocumentDigits_RegimeAndMunicipality()
    {
        MerchantFiscalProfile Make(MerchantTaxIdType type, string taxId, MerchantTaxRegime regime, string ibge = "3550308", string name = "Marta Souza") =>
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), type, taxId, name, ibge, regime, null, MerchantKycStatus.Pending, null, DateTime.UtcNow, null, null);

        var cpf = Make(MerchantTaxIdType.Cpf, ValidCpf, MerchantTaxRegime.PessoaFisica);
        Assert.Equal("52998224725", cpf.TaxId);
        Assert.Equal("***.982.247-**", cpf.MaskedTaxId);
        Assert.Equal("11222333000181", Make(MerchantTaxIdType.Cnpj, ValidCnpj, MerchantTaxRegime.Mei).TaxId);

        Assert.Throws<ArgumentException>(() => Make(MerchantTaxIdType.Cpf, "529.982.247-26", MerchantTaxRegime.PessoaFisica));
        Assert.Throws<ArgumentException>(() => Make(MerchantTaxIdType.Cpf, "111.111.111-11", MerchantTaxRegime.PessoaFisica));
        Assert.Throws<ArgumentException>(() => Make(MerchantTaxIdType.Cnpj, "11.222.333/0001-80", MerchantTaxRegime.Mei));
        // CPF vende como pessoa física; MEI e empresas têm CNPJ.
        Assert.Throws<ArgumentException>(() => Make(MerchantTaxIdType.Cpf, ValidCpf, MerchantTaxRegime.Mei));
        Assert.Throws<ArgumentException>(() => Make(MerchantTaxIdType.Cnpj, ValidCnpj, MerchantTaxRegime.PessoaFisica));
        Assert.Throws<ArgumentException>(() => Make(MerchantTaxIdType.Cpf, ValidCpf, MerchantTaxRegime.PessoaFisica, ibge: "355030"));
        Assert.Throws<ArgumentException>(() => Make(MerchantTaxIdType.Cpf, ValidCpf, MerchantTaxRegime.PessoaFisica, name: "M"));
        Assert.Throws<ArgumentException>(() => cpf.Reject(Guid.NewGuid(), " ", DateTime.UtcNow));
    }

    // AC-62a-2
    [Fact]
    public async Task WithoutAnActivePack_NothingIsRequired_AndTheStoreSells()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;

        var status = Ok(await f.Service.GetAsync(f.Owner, f.Store.Id, ct));
        Assert.False(status.Required);
        Assert.True(status.CanSell);
        Assert.Null(await f.Gate.GetBlockReasonAsync(f.Store.Id, f.Store.TerritoryId, ct));
    }

    // AC-62a-2, AC-62a-3
    [Fact]
    public async Task WithThePackActive_TheStoreSellsOnlyAfterApproval_AndOnlyTheOwnerSeesItsData()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;
        await ActivatePackAsync(f);

        var before = Ok(await f.Service.GetAsync(f.Owner, f.Store.Id, ct));
        Assert.True(before.Required);
        Assert.False(before.CanSell);
        Assert.Equal("3550308", before.DefaultMunicipalityIbge);
        Assert.NotNull(await f.Gate.GetBlockReasonAsync(f.Store.Id, f.Store.TerritoryId, ct));

        // Só a dona vê e envia.
        var stranger = Guid.NewGuid();
        Assert.Equal(CommunityError.Forbidden, (await f.Service.GetAsync(stranger, f.Store.Id, ct)).Error);
        var input = new MerchantFiscalInput(MerchantTaxIdType.Cpf, ValidCpf, "Marta Souza", null, MerchantTaxRegime.PessoaFisica, null);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.SubmitAsync(stranger, f.Store.Id, input, ct)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.SubmitAsync(f.Owner, f.Store.Id, input with { TaxId = "123.456.789-00" }, ct)).Error);

        var pending = Ok(await f.Service.SubmitAsync(f.Owner, f.Store.Id, input, ct));
        Assert.Equal(MerchantKycStatus.Pending, pending.Profile!.KycStatus);
        Assert.Equal("3550308", pending.Profile.MunicipalityIbge); // veio do pacote fiscal do território
        Assert.False(pending.CanSell);
        Assert.Contains(f.Data.OutboxMessages, m => m.PayloadJson.Contains("merchant.kyc.submitted"));

        // A administração confere: quem não é admin não aprova.
        Assert.Equal(CommunityError.Forbidden, (await f.Service.ReviewAsync(f.Owner, f.Store.Id, 1, true, null, ct)).Error);
        var queue = Ok(await f.Service.ListForReviewAsync(f.Admin, MerchantKycStatus.Pending, 1, 20, ct));
        var item = Assert.Single(queue);
        Assert.Equal("Peixaria da Marta", item.StoreName);
        Assert.True(Ok(await f.Service.ReviewAsync(f.Admin, f.Store.Id, item.Profile.Revision, true, null, ct)).IsApproved);
        Assert.Contains(f.Data.OutboxMessages, m => m.PayloadJson.Contains("merchant.kyc.approved"));
        Assert.Null(await f.Gate.GetBlockReasonAsync(f.Store.Id, f.Store.TerritoryId, ct));
        Assert.Equal(CommunityError.Conflict, (await f.Service.ReviewAsync(f.Admin, f.Store.Id, item.Profile.Revision, true, null, ct)).Error);

        // Os mesmos dados não tiram a aprovação; dados novos voltam para a conferência.
        Assert.True(Ok(await f.Service.SubmitAsync(f.Owner, f.Store.Id, input, ct)).CanSell);
        var changed = Ok(await f.Service.SubmitAsync(f.Owner, f.Store.Id,
            new MerchantFiscalInput(MerchantTaxIdType.Cnpj, ValidCnpj, "Peixaria da Marta ME", null, MerchantTaxRegime.Mei, "4722901"), ct));
        Assert.Equal(MerchantKycStatus.Pending, changed.Profile!.KycStatus);
        Assert.False(changed.CanSell);
    }

    // AC-62a-3
    [Fact]
    public async Task ARejection_NeedsAReason_TellsTheOwner_AndCanBeFixed()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;
        await ActivatePackAsync(f);
        var input = new MerchantFiscalInput(MerchantTaxIdType.Cpf, ValidCpf, "Marta Souza", "3550308", MerchantTaxRegime.PessoaFisica, null);
        Ok(await f.Service.SubmitAsync(f.Owner, f.Store.Id, input, ct));

        Assert.Equal(CommunityError.Invalid, (await f.Service.ReviewAsync(f.Admin, f.Store.Id, 1, false, " ", ct)).Error);
        var rejected = Ok(await f.Service.ReviewAsync(f.Admin, f.Store.Id, 1, false, "Nome diferente do CPF", ct));
        Assert.Equal(MerchantKycStatus.Rejected, rejected.KycStatus);
        Assert.Contains(f.Data.OutboxMessages, m => m.PayloadJson.Contains("merchant.kyc.rejected") && m.PayloadJson.Contains("Nome diferente do CPF"));

        var again = Ok(await f.Service.SubmitAsync(f.Owner, f.Store.Id, input with { LegalName = "Marta Souza Lima" }, ct));
        Assert.Equal(MerchantKycStatus.Pending, again.Profile!.KycStatus);
        Assert.Null(again.Profile.ReviewNote);
    }

    // AC-62a-2
    [Fact]
    public async Task TheGate_ListsOnlyStoresThatCannotSell_InTerritoriesThatRequireIt()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;
        var elsewhere = (StoreId: Guid.NewGuid(), TerritoryId: Guid.NewGuid());
        Assert.Empty(await f.Gate.BlockedStoresAsync(new[] { (f.Store.Id, f.Store.TerritoryId), elsewhere }, ct));

        await ActivatePackAsync(f);
        Assert.Equal(new[] { f.Store.Id }, await f.Gate.BlockedStoresAsync(new[] { (f.Store.Id, f.Store.TerritoryId), elsewhere }, ct));
    }

    // AC-62a-3
    [Fact]
    public async Task ADecision_OnAVersionTheStoreAlreadyReplaced_IsRefused()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;
        await ActivatePackAsync(f);
        var input = new MerchantFiscalInput(MerchantTaxIdType.Cpf, ValidCpf, "Marta Souza", null, MerchantTaxRegime.PessoaFisica, null);
        var first = Ok(await f.Service.SubmitAsync(f.Owner, f.Store.Id, input, ct)).Profile!.Revision;

        // A administração leu a versão 1; a loja reenviou outros dados antes da decisão.
        var second = Ok(await f.Service.SubmitAsync(f.Owner, f.Store.Id, input with { LegalName = "Outra Pessoa" }, ct)).Profile!.Revision;
        Assert.Equal(first + 1, second);
        Assert.Equal(CommunityError.Conflict, (await f.Service.ReviewAsync(f.Admin, f.Store.Id, first, true, null, ct)).Error);
        Assert.NotNull(await f.Gate.GetBlockReasonAsync(f.Store.Id, f.Store.TerritoryId, ct));

        Assert.True(Ok(await f.Service.ReviewAsync(f.Admin, f.Store.Id, second, true, null, ct)).IsApproved);
    }
}
