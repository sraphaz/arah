import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';
import '../../../core/providers/paged_list.dart';

/// Um produto à venda de quem produz no território.
class LocalProduct {
  const LocalProduct({required this.id, required this.title, this.priceAmount, this.currency, this.unit});

  static LocalProduct? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['itemId']?.toString() ?? '';
    final title = json['title']?.toString() ?? '';
    if (id.isEmpty || title.isEmpty) return null;
    final price = json['priceAmount'];
    return LocalProduct(
      id: id,
      title: title,
      priceAmount: price is num ? price : null,
      currency: json['currency']?.toString(),
      unit: json['unit']?.toString(),
    );
  }

  final String id;
  final String title;
  final num? priceAmount;
  final String? currency;
  final String? unit;
}

/// Uma loja que marcou "produzo aqui" (FASE17), com o que tem à venda.
class LocalProducer {
  const LocalProducer({required this.storeId, required this.storeName, this.description, this.products = const []});

  static LocalProducer? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['storeId']?.toString() ?? '';
    if (id.isEmpty) return null;
    final products = json['products'];
    return LocalProducer(
      storeId: id,
      storeName: json['storeName']?.toString() ?? '',
      description: json['description']?.toString(),
      products: products is List ? products.map(LocalProduct.fromJson).whereType<LocalProduct>().toList() : const [],
    );
  }

  final String storeId;
  final String storeName;
  final String? description;
  final List<LocalProduct> products;
}

class LocalProducersRepository {
  LocalProducersRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET marketplace-v1/stores/producers — 404 quando o Mercado está desligado no território.
  Future<PagedResult<LocalProducer>> list(String territoryId, {int page = 1}) async {
    final response = await _client.get(
      'marketplace-v1',
      'stores/producers',
      queryParameters: {'territoryId': territoryId, 'pageNumber': page},
    );
    final data = response.data;
    final items = data is Map ? data['items'] : null;
    return (
      items: items is List ? items.map(LocalProducer.fromJson).whereType<LocalProducer>().toList() : <LocalProducer>[],
      hasMore: data is Map && data['hasNextPage'] == true,
    );
  }
}

final localProducersRepositoryProvider = Provider<LocalProducersRepository>(
  (ref) => LocalProducersRepository(client: ref.watch(bffClientProvider)),
);

final localProducersProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<LocalProducer>, PagedListState<LocalProducer>, String>((ref, territoryId) {
  final repo = ref.watch(localProducersRepositoryProvider);
  return PagedListNotifier<LocalProducer>((page) => repo.list(territoryId, page: page), (p) => p.storeId);
});
