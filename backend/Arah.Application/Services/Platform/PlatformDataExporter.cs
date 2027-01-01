using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Media;
using Arah.Application.Models;
using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>
/// Exportação LGPD das partes do app fora das funções da comunidade: mensagens que a pessoa enviou,
/// lojas, produtos e pedidos (como compradora e como vendedora), pontos sugeridos no mapa, arquivos
/// enviados e assinaturas. Cada repositório é opcional (módulo desligado = lista vazia). Leituras
/// grandes vão em lotes.
/// </summary>
public sealed class PlatformDataExporter
{
    private const int Batch = 500;

    private readonly IChatMessageRepository? _chatMessages;
    private readonly IStoreRepository? _stores;
    private readonly IStoreItemRepository? _storeItems;
    private readonly ICheckoutRepository? _checkouts;
    private readonly IMapRepository? _map;
    private readonly IMediaAssetRepository? _media;
    private readonly ISubscriptionRepository? _subscriptions;

    public PlatformDataExporter(
        IChatMessageRepository? chatMessages = null,
        IStoreRepository? stores = null,
        IStoreItemRepository? storeItems = null,
        ICheckoutRepository? checkouts = null,
        IMapRepository? map = null,
        IMediaAssetRepository? media = null,
        ISubscriptionRepository? subscriptions = null)
    {
        _chatMessages = chatMessages;
        _stores = stores;
        _storeItems = storeItems;
        _checkouts = checkouts;
        _map = map;
        _media = media;
        _subscriptions = subscriptions;
    }

    public async Task<PlatformExportData> ExportAsync(Guid userId, CancellationToken ct)
    {
        var messages = _chatMessages is null
            ? new List<Arah.Domain.Chat.ChatMessage>()
            : await AllAsync((skip, take) => _chatMessages.ListBySenderAsync(userId, skip, take, ct));
        IReadOnlyList<Arah.Modules.Marketplace.Domain.Store> stores = _stores is null ? Array.Empty<Arah.Modules.Marketplace.Domain.Store>() : await _stores.ListByOwnerAsync(userId, ct);

        var items = new List<StoreItemExportData>();
        var orders = new List<OrderExportData>();
        foreach (var store in stores)
        {
            if (_storeItems is not null)
            {
                items.AddRange((await _storeItems.ListByStoreAsync(store.Id, ct)).Select(i => new StoreItemExportData(
                    i.Id, i.StoreId, i.Type.ToString(), i.Title, i.Description, i.Category, i.PriceAmount, i.Currency,
                    i.Status.ToString(), i.CreatedAtUtc)));
            }

            if (_checkouts is not null)
            {
                orders.AddRange((await _checkouts.ListByStoreAsync(store.Id, ct)).Select(c => Order(c, "Seller")));
            }
        }

        if (_checkouts is not null)
        {
            orders.AddRange((await _checkouts.ListByUserAsync(userId, ct)).Select(c => Order(c, "Buyer")));
        }

        var mapEntities = _map is null
            ? new List<Arah.Modules.Map.Domain.MapEntity>()
            : await AllAsync((skip, take) => _map.ListByCreatorAsync(userId, skip, take, ct));
        IReadOnlyList<Arah.Domain.Media.MediaAsset> media = _media is null ? Array.Empty<Arah.Domain.Media.MediaAsset>() : await _media.ListByUserIdAsync(userId, ct);
        IReadOnlyList<Arah.Domain.Subscriptions.Subscription> subscriptions = _subscriptions is null
            ? Array.Empty<Arah.Domain.Subscriptions.Subscription>()
            : await _subscriptions.GetByUserIdAsync(userId, ct);

        return new PlatformExportData
        {
            ChatMessages = messages.Select(m => new ChatMessageExportData(m.Id, m.ConversationId, m.ContentType.ToString(),
                m.DeletedAtUtc is null ? m.Text : null, m.CreatedAtUtc, m.EditedAtUtc, m.DeletedAtUtc)).ToList(),
            Stores = stores.Select(s => new StoreExportData(s.Id, s.TerritoryId, s.DisplayName, s.Description, s.Status.ToString(),
                s.Phone, s.Whatsapp, s.Email, s.Instagram, s.Website, s.CreatedAtUtc, s.ProducesLocally)).ToList(),
            StoreItems = items,
            Orders = orders.OrderByDescending(o => o.CreatedAtUtc).ToList(),
            MapEntities = mapEntities.Select(e => new MapEntityExportData(e.Id, e.TerritoryId, e.Name, e.Category, e.Latitude, e.Longitude,
                e.Status.ToString(), e.CreatedAtUtc)).ToList(),
            MediaAssets = media.Select(a => new MediaAssetExportData(a.Id, a.MediaType.ToString(), a.MimeType, a.SizeBytes, a.CreatedAtUtc,
                a.DeletedAtUtc)).ToList(),
            Subscriptions = subscriptions.Select(s => new SubscriptionExportData(s.Id, s.TerritoryId, s.PlanId, s.Status.ToString(),
                s.CurrentPeriodStart, s.CurrentPeriodEnd, s.CanceledAt, s.CreatedAtUtc)).ToList()
        };
    }

    private static OrderExportData Order(Arah.Modules.Marketplace.Domain.Checkout c, string role) =>
        new(c.Id, role, c.TerritoryId, c.StoreId, c.Status.ToString(), c.Currency, c.TotalAmount, c.CreatedAtUtc);

    private static async Task<List<T>> AllAsync<T>(Func<int, int, Task<IReadOnlyList<T>>> load)
    {
        var all = new List<T>();
        while (true)
        {
            var page = await load(all.Count, Batch);
            all.AddRange(page);
            if (page.Count < Batch) return all;
        }
    }
}
