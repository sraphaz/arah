using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Events;
using Arah.Domain.Governance;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

public enum MarketDemoStatus { Done, AlreadyThere, Forbidden, NotFound }

public sealed record MarketDemoResult(MarketDemoStatus Status, int Stores, int Items, bool EventCreated, bool VotingCreated);

/// <summary>
/// Cenário de demonstração do Mercado num território (só a administração roda): liga o Mercado, define a
/// taxa (8%), o prazo de reclamação do repasse (7 dias), e cria lojas, produtos, um evento e uma votação
/// fictícios. Tudo leva "(demonstração)" no nome e as pessoas são contas de demonstração sem login
/// (provedor "demo") e sem vínculo de morador, para ninguém confundir com comércio ou gente de verdade e
/// para não mexer na fundação nem na curadoria do território. Rodar de novo não duplica.
/// </summary>
public sealed class MarketDemoScenarioService
{
    public const string Marker = "(demonstração)";
    public const string DemoProvider = "demo";

    private sealed record DemoItem(string Title, string Category, ItemType Type, decimal Price, string? Unit, int? Stock, string Description);

    private sealed record DemoStore(string Owner, string Name, string Description, string Whatsapp, DemoItem[] Items);

    private static readonly DemoStore[] Stores =
    {
        new("Ana Demonstração", $"Pão da Serra {Marker}", "Pães de fermentação natural e bolos caseiros, feitos de madrugada.", "(19) 90000-0001",
            new[]
            {
                new DemoItem($"Pão de fermentação natural {Marker}", "padaria", ItemType.Product, 18m, "un", 12, "Casca crocante, miolo aerado. Sai às 7h."),
                new DemoItem($"Bolo de fubá com goiabada {Marker}", "padaria", ItemType.Product, 25m, "un", 6, "Receita da avó, com goiabada cascão."),
                new DemoItem($"Broa de milho {Marker}", "padaria", ItemType.Product, 4.5m, "un", 30, "Pequena, boa para o café."),
            }),
        new("Beto Demonstração", $"Horta Boa Terra {Marker}", "Verduras e legumes colhidos no dia, sem agrotóxico.", "(19) 90000-0002",
            new[]
            {
                new DemoItem($"Cesta da semana {Marker}", "hortifruti", ItemType.Product, 45m, "cesta", 10, "Oito itens da estação, escolhidos na colheita."),
                new DemoItem($"Alface crespa {Marker}", "hortifruti", ItemType.Product, 4m, "pé", 25, "Colhida de manhã."),
                new DemoItem($"Ovos caipiras {Marker}", "hortifruti", ItemType.Product, 16m, "dúzia", 15, "Galinhas soltas no quintal."),
            }),
        new("Cida Demonstração", $"Ateliê Fio de Cor {Marker}", "Peças em tecido e cerâmica feitas à mão, e aulas no ateliê.", "(19) 90000-0003",
            new[]
            {
                new DemoItem($"Caneca de cerâmica {Marker}", "artesanato", ItemType.Product, 55m, "un", 8, "Esmalte azul, cada uma diferente."),
                new DemoItem($"Bolsa de tecido bordada {Marker}", "artesanato", ItemType.Product, 80m, "un", 4, "Algodão cru com bordado à mão."),
                new DemoItem($"Aula de cerâmica (2 h) {Marker}", "aulas", ItemType.Service, 90m, "aula", null, "Turma de até 4 pessoas, material incluso."),
            }),
        new("Davi Demonstração", $"Café do Mirante {Marker}", "Café torrado na região e doces para levar.", "(19) 90000-0004",
            new[]
            {
                new DemoItem($"Café torrado e moído 250 g {Marker}", "café", ItemType.Product, 32m, "pacote", 20, "Torra média, notas de chocolate."),
                new DemoItem($"Doce de leite em pote {Marker}", "doces", ItemType.Product, 22m, "pote", 10, "Feito no tacho."),
            }),
    };

    private readonly ITerritoryRepository _territories;
    private readonly IUserRepository _users;
    private readonly IStoreRepository _stores;
    private readonly IStoreItemRepository _items;
    private readonly ITerritoryEventRepository _events;
    private readonly IVotingRepository _votings;
    private readonly PlatformFeeService _fees;
    private readonly ITerritoryPayoutConfigRepository _payoutConfigs;
    private readonly IFeatureFlagService _flags;
    private readonly AccessEvaluator _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly FeatureFlagCacheService? _flagCache;
    private readonly Func<DateTime> _clock;

    public MarketDemoScenarioService(
        ITerritoryRepository territories,
        IUserRepository users,
        IStoreRepository stores,
        IStoreItemRepository items,
        ITerritoryEventRepository events,
        IVotingRepository votings,
        PlatformFeeService fees,
        ITerritoryPayoutConfigRepository payoutConfigs,
        IFeatureFlagService flags,
        AccessEvaluator access,
        IUnitOfWork unitOfWork,
        Func<DateTime>? clock = null,
        FeatureFlagCacheService? flagCache = null)
    {
        _territories = territories;
        _users = users;
        _stores = stores;
        _items = items;
        _events = events;
        _votings = votings;
        _fees = fees;
        _payoutConfigs = payoutConfigs;
        _flags = flags;
        _access = access;
        _unitOfWork = unitOfWork;
        _flagCache = flagCache;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public async Task<MarketDemoResult> RunAsync(Guid adminUserId, Guid territoryId, CancellationToken cancellationToken)
    {
        if (!await _access.IsSystemAdminAsync(adminUserId, cancellationToken))
        {
            return new MarketDemoResult(MarketDemoStatus.Forbidden, 0, 0, false, false);
        }

        var territory = await _territories.GetByIdAsync(territoryId, cancellationToken);
        if (territory is null)
        {
            return new MarketDemoResult(MarketDemoStatus.NotFound, 0, 0, false, false);
        }

        var now = _clock();

        // Mercado ligado (mantém as outras funções já ligadas). Grava e confirma já, como a tela de funções
        // do território faz: no piloto o Mercado não ficou ligado quando a gravação ia junto com o resto.
        var flags = _flags.GetEnabledFlags(territoryId).ToList();
        if (!flags.Contains(FeatureFlag.MarketplaceEnabled))
        {
            flags.Add(FeatureFlag.MarketplaceEnabled);
            _flags.SetEnabledFlags(territoryId, flags);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        // Camada do território (FASE66): o padrão de 3% só onde o território ainda não definiu a sua.
        var configured = await _fees.ListActiveAsync(territoryId, cancellationToken);
        foreach (var type in new[] { ItemType.Product, ItemType.Service })
        {
            if (!configured.Any(c => c.ItemType == type))
            {
                await _fees.UpsertFeeConfigAsync(territoryId, type, PlatformFeeMode.Percentage, 0.03m, "BRL", true, cancellationToken);
            }
        }

        // Venda confirmada depois de 7 dias sem reclamação (ou quando quem comprou confirma).
        if (await _payoutConfigs.GetActiveAsync(territoryId, cancellationToken) is null)
        {
            await _payoutConfigs.AddAsync(new TerritoryPayoutConfig(Guid.NewGuid(), territoryId, 7, 0, null,
                PayoutFrequency.Weekly, autoPayoutEnabled: false, requiresApproval: false, currency: "BRL"), cancellationToken);
        }

        var existingStores = await _stores.ListByTerritoryAsync(territoryId, cancellationToken);
        var storesCreated = 0;
        var itemsCreated = 0;
        Guid? firstOwner = null;
        foreach (var demo in Stores)
        {
            if (existingStores.Any(s => s.DisplayName == demo.Name))
            {
                firstOwner ??= existingStores.First(s => s.DisplayName == demo.Name).OwnerUserId;
                continue;
            }

            var ownerId = Guid.NewGuid();
            firstOwner ??= ownerId;
            await _users.AddAsync(new User(ownerId, demo.Owner, null, null, $"DEMO-{ownerId:N}"[..17], null, null,
                DemoProvider, $"demo-{ownerId:N}", now), cancellationToken);
            // Sem vínculo de morador: as contas de demonstração não contam para a fundação nem para votações.

            var store = new Store(Guid.NewGuid(), territoryId, ownerId, demo.Name, demo.Description, StoreStatus.Active, false,
                StoreContactVisibility.Public, null, demo.Whatsapp, null, null, null, "whatsapp", now, now);
            await _stores.AddAsync(store, cancellationToken);
            storesCreated++;

            foreach (var item in demo.Items)
            {
                await _items.AddAsync(new StoreItem(Guid.NewGuid(), territoryId, store.Id, item.Type, item.Title, item.Description,
                    item.Category, "demonstração", ItemPricingType.Fixed, item.Price, "BRL", item.Unit, null, null, ItemStatus.Active,
                    now, now, item.Stock), cancellationToken);
                itemsCreated++;
            }
        }

        var organizer = firstOwner ?? adminUserId;
        var eventTitle = $"Feira de produtores {Marker}";
        var eventCreated = false;
        var events = await _events.ListByTerritoryAsync(territoryId, null, null, null, cancellationToken);
        if (!events.Any(e => e.Title == eventTitle))
        {
            var saturday = now.Date.AddDays(((int)DayOfWeek.Saturday - (int)now.DayOfWeek + 7) % 7 + 7).AddHours(11); // 8h em Brasília
            await _events.AddAsync(new TerritoryEvent(Guid.NewGuid(), territoryId, eventTitle,
                "Encontro das lojas do Mercado na praça: pão, horta, artesanato e café. Evento fictício para demonstrar o app.",
                saturday, saturday.AddHours(4), territory.Latitude, territory.Longitude, $"Praça central {Marker}",
                organizer, MembershipRole.Resident, EventStatus.Scheduled, now, now), cancellationToken);
            eventCreated = true;
        }

        var votingTitle = $"Prioridade do fundo do território {Marker}";
        var votingCreated = false;
        var votings = await _votings.ListByTerritoryAsync(territoryId, null, null, cancellationToken);
        if (!votings.Any(v => v.Title == votingTitle))
        {
            await _votings.AddAsync(new Voting(Guid.NewGuid(), territoryId, organizer, VotingType.ThemePrioritization, votingTitle,
                "Onde usar primeiro o dinheiro que o Mercado junta no fundo do território? Votação fictícia para demonstrar o app.",
                new[] { "Iluminação da praça", "Feira mensal", "Coleta seletiva" }, VotingVisibility.ResidentsOnly, VotingStatus.Open,
                now, now.AddDays(14), now, now), cancellationToken);
            votingCreated = true;
        }

        await _unitOfWork.CommitAsync(cancellationToken);

        // O Mercado ligado aparece na hora (sem esperar o cache das funções do território vencer).
        if (_flagCache is not null)
        {
            await _flagCache.InvalidateFlagsAsync(territoryId, cancellationToken);
        }

        var anything = storesCreated > 0 || eventCreated || votingCreated;
        return new MarketDemoResult(anything ? MarketDemoStatus.Done : MarketDemoStatus.AlreadyThere,
            storesCreated, itemsCreated, eventCreated, votingCreated);
    }
}
