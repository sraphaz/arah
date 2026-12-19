import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';
import '../../auth/presentation/providers/auth_state_provider.dart';
import 'models/marketplace_item.dart';

/// Item do Mercado salvo (aba Mercado de Salvos).
class SavedMarketItem {
  const SavedMarketItem({
    required this.itemId,
    required this.title,
    required this.storeName,
    required this.priceAmount,
    required this.currency,
    required this.available,
    required this.savedAt,
    this.unit,
    this.territoryId,
  });

  factory SavedMarketItem.fromJson(Map<String, dynamic> json) => SavedMarketItem(
        itemId: json['itemId']?.toString() ?? '',
        title: json['title']?.toString() ?? '',
        storeName: json['storeName']?.toString() ?? '',
        priceAmount: (json['priceAmount'] as num?)?.toDouble(),
        currency: json['currency']?.toString() ?? 'BRL',
        unit: json['unit']?.toString(),
        available: json['available'] != false,
        savedAt: DateTime.tryParse(json['savedAtUtc']?.toString() ?? '') ?? DateTime.now(),
        territoryId: json['territoryId']?.toString(),
      );

  final String itemId;
  final String title;
  final String storeName;
  final double? priceAmount;
  final String currency;
  final String? unit;

  /// Falso quando o item esgotou ou a loja pausou: continua salvo, mas não dá para comprar agora.
  final bool available;
  final DateTime savedAt;
  final String? territoryId;

  /// Para abrir a página do produto a partir dos salvos.
  MarketplaceSearchItem toSearchItem() => MarketplaceSearchItem(
        id: itemId,
        title: title,
        description: '',
        priceAmount: priceAmount ?? 0,
        currency: currency,
        storeName: storeName,
        // Indisponível (esgotado ou loja pausada) abre como esgotado: sem "Adicionar à sacola".
        stockQuantity: available ? null : 0,
        territoryId: territoryId,
      );
}

/// Salvos do Mercado no servidor (jornada `me` do BFF → api/v1/users/me/saved-items).
class SavedItemsRepository {
  SavedItemsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// Mesmo teto do servidor: todos os salvos vêm de uma vez (o marcador de cada produto depende disso).
  static const maxItems = 500;

  Future<List<SavedMarketItem>> list() async {
    final response = await _client.get('me', 'saved-items', queryParameters: {'pageSize': maxItems});
    final data = response.data;
    if (data is! List) return const [];
    return [
      for (final e in data.whereType<Map<String, dynamic>>())
        if ((e['itemId']?.toString() ?? '').isNotEmpty) SavedMarketItem.fromJson(e),
    ];
  }

  Future<void> save(String itemId) => _client.put('me', 'saved-items/${Uri.encodeComponent(itemId)}');

  Future<void> remove(String itemId) => _client.delete('me', 'saved-items/${Uri.encodeComponent(itemId)}');
}

final savedItemsRepositoryProvider = Provider<SavedItemsRepository>(
  (ref) => SavedItemsRepository(client: ref.watch(bffClientProvider)),
);

/// Itens salvos da conta. Marcar e desmarcar atualizam na hora e voltam atrás se a API recusar.
final savedItemsProvider =
    StateNotifierProvider<SavedItemsNotifier, AsyncValue<List<SavedMarketItem>>>((ref) {
  ref.watch(currentUserIdProvider);
  return SavedItemsNotifier(() => ref.read(savedItemsRepositoryProvider))..load();
});

/// Se o item está nos salvos (para o marcador da página do produto).
final isItemSavedProvider = Provider.family<bool, String>((ref, itemId) {
  final items = ref.watch(savedItemsProvider).valueOrNull ?? const [];
  return items.any((i) => i.itemId == itemId);
});

class SavedItemsNotifier extends StateNotifier<AsyncValue<List<SavedMarketItem>>> {
  SavedItemsNotifier(this._repository) : super(const AsyncLoading());

  final SavedItemsRepository Function() _repository;

  /// Marcado (item) ou desmarcado (null) enquanto a carga corria: vale sobre o que veio do servidor.
  final Map<String, SavedMarketItem?> _touched = {};
  bool _loading = false;

  Future<void> load() async {
    _loading = true;
    try {
      var items = await _repository().list();
      if (_touched.isNotEmpty) {
        items = [
          for (final t in _touched.values) if (t != null && !items.any((i) => i.itemId == t.itemId)) t,
          ...items.where((i) => !_touched.containsKey(i.itemId) || _touched[i.itemId] != null),
        ];
      }
      if (mounted) state = AsyncData(items);
    } catch (e, st) {
      if (mounted) state = AsyncError(e, st);
    } finally {
      _loading = false;
      _touched.clear();
    }
  }

  /// Marca ou desmarca. [item] dá título, loja e preço para a lista na hora.
  Future<void> toggle(MarketplaceSearchItem item) async {
    final before = state.valueOrNull ?? const <SavedMarketItem>[];
    final saved = before.any((i) => i.itemId == item.id);
    final entry = SavedMarketItem(
      itemId: item.id,
      title: item.title,
      storeName: item.storeName,
      priceAmount: item.priceAmount,
      currency: item.currency,
      available: !item.isSoldOut,
      savedAt: DateTime.now(),
      territoryId: item.territoryId,
    );
    if (_loading) _touched[item.id] = saved ? null : entry;
    state = AsyncData(saved ? before.where((i) => i.itemId != item.id).toList() : [entry, ...before]);
    try {
      if (saved) {
        await _repository().remove(item.id);
      } else {
        await _repository().save(item.id);
      }
    } catch (_) {
      if (mounted) state = AsyncData(before);
      rethrow;
    }
  }
}
