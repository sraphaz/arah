import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../models/marketplace_item.dart';
import '../models/seller_balance.dart';
import '../models/store_item.dart';
import '../models/store_product.dart';

/// O Mercado está desligado neste território (a API responde 404 nas rotas do carrinho).
/// A curadoria liga em Funções do território.
class MarketplaceDisabledException implements Exception {
  const MarketplaceDisabledException();
}

class MarketplaceRepository {
  MarketplaceRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<List<MarketplaceSearchItem>> search({
    required String territoryId,
    String? query,
    int pageNumber = 1,
    int pageSize = 20,
  }) async {
    final params = <String, dynamic>{
      'territoryId': territoryId,
      'pageNumber': pageNumber,
      'pageSize': pageSize,
    };
    if (query != null && query.isNotEmpty) params['query'] = query;

    final response = await _client.get('marketplace', 'search', queryParameters: params);
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final data = response.data as Map<String, dynamic>?;
    final items = data?['items'] as List? ?? [];
    return items.whereType<Map<String, dynamic>>().map(MarketplaceSearchItem.fromJson).toList();
  }

  Future<void> addToCart({
    required String territoryId,
    required String itemId,
    int quantity = 1,
  }) async {
    final response = await _client.post(
      'marketplace',
      'add-to-cart',
      body: {'territoryId': territoryId, 'itemId': itemId, 'quantity': quantity},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
  }

  Future<Map<String, dynamic>> checkout({
    required String territoryId,
    String? message,
  }) async {
    final response = await _client.post(
      'marketplace',
      'checkout',
      body: {'territoryId': territoryId, 'message': message},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return response.data as Map<String, dynamic>? ?? {};
  }

  Future<Map<String, dynamic>> getCart(String territoryId) async {
    final BffResponse response;
    try {
      response = await _client.get(
        'marketplace-v1',
        'cart',
        queryParameters: {'territoryId': territoryId},
      );
    } on ApiException catch (e) {
      // 404 no carrinho = Mercado desligado no território (não é erro para mostrar cru).
      if (e.statusCode == 404) throw const MarketplaceDisabledException();
      rethrow;
    }
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return response.data as Map<String, dynamic>? ?? {};
  }

  Future<MyStore?> getMyStore(String territoryId) async {
    final BffResponse response;
    try {
      response = await _client.get(
        'marketplace-v1',
        'stores/me',
        queryParameters: {'territoryId': territoryId},
      );
    } on ApiException catch (e) {
      // 404: a pessoa ainda não tem loja (ou o Mercado está desligado). O cliente lança no 404.
      if (e.statusCode == 404) return null;
      rethrow;
    }
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return MyStore.fromJson(response.data as Map<String, dynamic>);
  }

  Future<MyStore> upsertMyStore({
    required String territoryId,
    required String displayName,
    String? description,
    String? phone,
    String? whatsapp,
    String? instagram,
  }) async {
    final hasContact = [phone, whatsapp, instagram].any((v) => v != null && v.trim().isNotEmpty);
    String? clean(String? v) => v == null || v.trim().isEmpty ? null : v.trim();
    final response = await _client.post(
      'marketplace-v1',
      'stores',
      body: {
        'territoryId': territoryId,
        'displayName': displayName,
        'description': description,
        'contactVisibility': 'PUBLIC',
        if (hasContact)
          'contact': {
            'phone': clean(phone),
            'whatsapp': clean(whatsapp),
            'instagram': clean(instagram),
            'preferredContactMethod': clean(whatsapp) != null ? 'whatsapp' : (clean(phone) != null ? 'phone' : null),
          },
      },
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return MyStore.fromJson(response.data as Map<String, dynamic>);
  }

  /// POST marketplace-v1/transactions/{id}/pay — inicia PIX (mock gateway em dev).
  Future<Map<String, dynamic>> payWithPix(String transactionId) async {
    final response = await _client.post(
      'marketplace-v1',
      'transactions/$transactionId/pay',
      body: const <String, dynamic>{'method': 'pix'},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return response.data as Map<String, dynamic>? ?? {};
  }

  /// POST marketplace-v1/transactions/{id}/confirm-payment
  Future<Map<String, dynamic>> confirmPayment({
    required String transactionId,
    required String gatewayPaymentId,
  }) async {
    final response = await _client.post(
      'marketplace-v1',
      'transactions/$transactionId/confirm-payment',
      body: <String, dynamic>{'gatewayPaymentId': gatewayPaymentId},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return response.data as Map<String, dynamic>? ?? {};
  }

  /// PUT marketplace-v1/stores/{id}/produces-locally
  Future<MyStore> setProducesLocally({required String storeId, required bool enabled}) async {
    final response = await _client.put(
      'marketplace-v1',
      'stores/$storeId/produces-locally',
      body: <String, dynamic>{'enabled': enabled},
    );
    return MyStore.fromJson(response.data as Map<String, dynamic>);
  }

  /// POST marketplace-v1/stores/{id}/payments/enable
  Future<MyStore> setPaymentsEnabled({
    required String storeId,
    required bool enabled,
  }) async {
    final response = await _client.post(
      'marketplace-v1',
      'stores/$storeId/payments/enable',
      body: <String, dynamic>{'enabled': enabled},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return MyStore.fromJson(response.data as Map<String, dynamic>);
  }

  /// GET territories/{id}/seller-balance/me — 404 ⇒ saldo zerado (ainda sem vendas).
  Future<SellerBalance> getSellerBalance(String territoryId) async {
    try {
      final response = await _client.get(
        'territories',
        '$territoryId/seller-balance/me',
      );
      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw ApiException(
          'HTTP ${response.statusCode}',
          statusCode: response.statusCode,
        );
      }
      return SellerBalance.fromJson(response.data as Map<String, dynamic>);
    } on ApiException catch (e) {
      // Dio/BffClient lança em 404 — sem ledger ainda = zeros, não erro de UI.
      if (e.statusCode == 404) return SellerBalance.zero();
      rethrow;
    }
  }

  /// GET marketplace-v1/items?territoryId= — filtra por storeId no cliente.
  Future<List<StoreProduct>> listStoreProducts({
    required String territoryId,
    required String storeId,
  }) async {
    final response = await _client.get(
      'marketplace-v1',
      'items',
      queryParameters: {'territoryId': territoryId},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final raw = response.data;
    final list = raw is List
        ? raw
        : (raw is Map ? (raw['items'] as List? ?? raw['value'] as List? ?? []) : []);
    return list
        .whereType<Map<String, dynamic>>()
        .map(StoreProduct.fromJson)
        .where((p) => p.storeId == storeId && !p.isArchived)
        .toList();
  }

  Future<StoreProduct> getProduct(String itemId) async {
    final response = await _client.get('marketplace-v1', 'items/$itemId');
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return StoreProduct.fromJson(response.data as Map<String, dynamic>);
  }

  Future<StoreProduct> createProduct({
    required String territoryId,
    required String storeId,
    required String title,
    String? description,
    String? category,
    required String pricingType,
    double? priceAmount,
    String currency = 'BRL',
    String type = 'Product',
    List<String>? mediaIds,
  }) async {
    final response = await _client.post(
      'marketplace-v1',
      'items',
      body: <String, dynamic>{
        'territoryId': territoryId,
        'storeId': storeId,
        'type': type,
        'title': title,
        'description': description,
        'category': category,
        'pricingType': pricingType,
        'priceAmount': priceAmount,
        'currency': currency,
        'status': 'Active',
        if (mediaIds != null && mediaIds.isNotEmpty) 'mediaIds': mediaIds,
      },
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return StoreProduct.fromJson(response.data as Map<String, dynamic>);
  }

  Future<StoreProduct> updateProduct({
    required String itemId,
    String? title,
    String? description,
    String? category,
    String? pricingType,
    double? priceAmount,
    bool includePriceAmount = false,
    String? currency,
    String? type,
    List<String>? mediaIds,
    bool includeMediaIds = false,
  }) async {
    final body = <String, dynamic>{
      if (title != null) 'title': title,
      if (description != null) 'description': description,
      if (category != null) 'category': category,
      if (pricingType != null) 'pricingType': pricingType,
      if (includePriceAmount || priceAmount != null) 'priceAmount': priceAmount,
      if (currency != null) 'currency': currency,
      if (type != null) 'type': type,
      if (includeMediaIds) 'mediaIds': mediaIds ?? const <String>[],
    };
    final response = await _client.patch(
      'marketplace-v1',
      'items/$itemId',
      body: body,
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return StoreProduct.fromJson(response.data as Map<String, dynamic>);
  }

  /// Estoque do item: `null` desliga o controle; 0 deixa esgotado.
  Future<StoreProduct> setStock(String itemId, int? quantity) async {
    final response = await _client.put(
      'marketplace-v1',
      'items/$itemId/stock',
      body: {'quantity': quantity},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return StoreProduct.fromJson(response.data as Map<String, dynamic>);
  }

  Future<void> archiveProduct(String itemId) async {
    final response = await _client.post(
      'marketplace-v1',
      'items/$itemId/archive',
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
  }
}
