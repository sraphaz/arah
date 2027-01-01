import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../data/models/marketplace_item.dart';
import '../../data/models/seller_balance.dart';
import '../../data/models/store_item.dart';
import '../../data/models/store_product.dart';
import '../../data/repositories/marketplace_repository.dart';

class MarketplaceState {
  const MarketplaceState({
    this.items = const [],
    this.cart,
    this.myStore,
    this.myProducts = const [],
    this.sellerBalance,
    this.isLoading = false,
    this.isStoreLoading = false,
    this.isProductsLoading = false,
    this.isBalanceLoading = false,
    this.balanceLoadFailed = false,
    this.error,
    this.query = '',
    this.disabled = false,
  });

  final List<MarketplaceSearchItem> items;
  final Map<String, dynamic>? cart;
  final MyStore? myStore;
  final List<StoreProduct> myProducts;
  final SellerBalance? sellerBalance;
  final bool isLoading;
  final bool isStoreLoading;
  final bool isProductsLoading;
  final bool isBalanceLoading;
  /// True quando o GET de saldo falhou (≠ 404 sem ledger).
  final bool balanceLoadFailed;
  final Object? error;
  final String query;

  /// O Mercado está desligado no território: a tela explica em vez de mostrar erro.
  final bool disabled;

  MarketplaceState copyWith({
    List<MarketplaceSearchItem>? items,
    Map<String, dynamic>? cart,
    MyStore? myStore,
    List<StoreProduct>? myProducts,
    SellerBalance? sellerBalance,
    bool? isLoading,
    bool? isStoreLoading,
    bool? isProductsLoading,
    bool? isBalanceLoading,
    bool? balanceLoadFailed,
    Object? error,
    String? query,
    bool? disabled,
    bool clearError = false,
    bool clearSellerBalance = false,
  }) {
    return MarketplaceState(
      items: items ?? this.items,
      cart: cart ?? this.cart,
      myStore: myStore ?? this.myStore,
      myProducts: myProducts ?? this.myProducts,
      sellerBalance:
          clearSellerBalance ? null : (sellerBalance ?? this.sellerBalance),
      isLoading: isLoading ?? this.isLoading,
      isStoreLoading: isStoreLoading ?? this.isStoreLoading,
      isProductsLoading: isProductsLoading ?? this.isProductsLoading,
      isBalanceLoading: isBalanceLoading ?? this.isBalanceLoading,
      balanceLoadFailed: balanceLoadFailed ?? this.balanceLoadFailed,
      error: clearError ? null : (error ?? this.error),
      query: query ?? this.query,
      disabled: disabled ?? this.disabled,
    );
  }
}

class MarketplaceNotifier extends StateNotifier<MarketplaceState> {
  MarketplaceNotifier(this._ref) : super(const MarketplaceState());

  final Ref _ref;
  int _productsLoadGen = 0;
  int _storeLoadGen = 0;
  int _balanceLoadGen = 0;

  MarketplaceRepository get _repo =>
      MarketplaceRepository(client: _ref.read(bffClientProvider));

  Future<void> search(String query) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return;

    state = state.copyWith(isLoading: true, query: query, clearError: true);
    try {
      final items = await _repo.search(territoryId: territoryId, query: query);
      final cart = await _repo.getCart(territoryId);
      state = state.copyWith(items: items, cart: cart, isLoading: false, disabled: false);
    } on MarketplaceDisabledException {
      state = state.copyWith(items: const [], isLoading: false, disabled: true);
    } catch (e) {
      state = state.copyWith(error: e, isLoading: false);
    }
  }

  Future<void> loadMyStore() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return;

    final gen = ++_storeLoadGen;
    // Limpa saldo ao trocar território/recarregar — evita valores stale.
    state = state.copyWith(
      isStoreLoading: true,
      clearError: true,
      clearSellerBalance: true,
      balanceLoadFailed: false,
      isBalanceLoading: false,
    );
    try {
      final store = await _repo.getMyStore(territoryId);
      if (gen != _storeLoadGen ||
          _ref.read(selectedTerritoryIdValueProvider) != territoryId) {
        return;
      }
      state = MarketplaceState(
        items: state.items,
        cart: state.cart,
        myStore: store,
        myProducts: store == null ? const [] : state.myProducts,
        isStoreLoading: false,
        query: state.query,
        disabled: state.disabled,
      );
      if (store != null) {
        await Future.wait([loadMyProducts(), loadSellerBalance()]);
      }
    } catch (e) {
      if (gen != _storeLoadGen ||
          _ref.read(selectedTerritoryIdValueProvider) != territoryId) {
        return;
      }
      state = state.copyWith(error: e, isStoreLoading: false);
    }
  }

  Future<void> loadSellerBalance() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty || state.myStore == null) {
      return;
    }
    final gen = ++_balanceLoadGen;
    state = state.copyWith(
      isBalanceLoading: true,
      clearSellerBalance: true,
      balanceLoadFailed: false,
    );
    try {
      final balance = await _repo.getSellerBalance(territoryId);
      if (gen != _balanceLoadGen ||
          _ref.read(selectedTerritoryIdValueProvider) != territoryId) {
        return;
      }
      state = state.copyWith(
        sellerBalance: balance,
        isBalanceLoading: false,
        balanceLoadFailed: false,
      );
    } catch (e) {
      if (gen != _balanceLoadGen ||
          _ref.read(selectedTerritoryIdValueProvider) != territoryId) {
        return;
      }
      // Não mascarar falha com zeros (parece “sem ganhos”).
      state = state.copyWith(
        clearSellerBalance: true,
        isBalanceLoading: false,
        balanceLoadFailed: true,
      );
    }
  }

  Future<void> loadMyProducts() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    final store = state.myStore;
    if (territoryId == null || territoryId.isEmpty || store == null) return;
    final storeId = store.id;
    final gen = ++_productsLoadGen;

    state = state.copyWith(isProductsLoading: true);
    try {
      final products = await _repo.listStoreProducts(
        territoryId: territoryId,
        storeId: storeId,
      );
      if (gen != _productsLoadGen ||
          _ref.read(selectedTerritoryIdValueProvider) != territoryId ||
          state.myStore?.id != storeId) {
        return;
      }
      state = state.copyWith(myProducts: products, isProductsLoading: false);
    } catch (e) {
      if (gen != _productsLoadGen ||
          _ref.read(selectedTerritoryIdValueProvider) != territoryId ||
          state.myStore?.id != storeId) {
        return;
      }
      state = state.copyWith(error: e, isProductsLoading: false);
    }
  }

  Future<void> saveMyStore({
    required String displayName,
    String? description,
    String? phone,
    String? whatsapp,
    String? instagram,
  }) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return;

    final store = await _repo.upsertMyStore(
      territoryId: territoryId,
      displayName: displayName,
      description: description,
      phone: phone,
      whatsapp: whatsapp,
      instagram: instagram,
    );
    state = state.copyWith(myStore: store);
    await Future.wait([loadMyProducts(), loadSellerBalance()]);
  }

  Future<void> addToCart(String itemId) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    // Sem território não há sacola: falha (a tela mostra o erro) em vez de
    // fingir que adicionou.
    if (territoryId == null || territoryId.isEmpty) {
      throw StateError('Território ativo não definido.');
    }
    await _repo.addToCart(territoryId: territoryId, itemId: itemId);
    final cart = await _repo.getCart(territoryId);
    state = state.copyWith(cart: cart);
  }

  Future<Map<String, dynamic>> checkout({String? message}) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return {};
    final result =
        await _repo.checkout(territoryId: territoryId, message: message);
    final cart = await _repo.getCart(territoryId);
    state = state.copyWith(cart: cart);
    return result;
  }

  Future<Map<String, dynamic>> payWithPix(String transactionId) {
    return _repo.payWithPix(transactionId);
  }

  Future<Map<String, dynamic>> confirmPayment({
    required String transactionId,
    required String gatewayPaymentId,
  }) {
    return _repo.confirmPayment(
      transactionId: transactionId,
      gatewayPaymentId: gatewayPaymentId,
    );
  }

  Future<void> setProducesLocally(bool enabled) async {
    final store = state.myStore;
    if (store == null) return;
    final updated = await _repo.setProducesLocally(storeId: store.id, enabled: enabled);
    state = state.copyWith(myStore: updated);
  }

  Future<void> setPaymentsEnabled(bool enabled) async {
    final store = state.myStore;
    if (store == null) return;
    final updated = await _repo.setPaymentsEnabled(
      storeId: store.id,
      enabled: enabled,
    );
    state = state.copyWith(myStore: updated);
  }

  Future<StoreProduct> createProduct({
    required String title,
    String? description,
    String? category,
    required String pricingType,
    double? priceAmount,
    String currency = 'BRL',
    List<String>? mediaIds,
  }) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    final store = state.myStore;
    if (territoryId == null || territoryId.isEmpty || store == null) {
      throw StateError('Store required');
    }
    final created = await _repo.createProduct(
      territoryId: territoryId,
      storeId: store.id,
      title: title,
      description: description,
      category: category,
      pricingType: pricingType,
      priceAmount: priceAmount,
      currency: currency,
      mediaIds: mediaIds,
    );
    // Atualização local: GET items pode vir do cache BFF (TTL 60s).
    state = state.copyWith(
      myProducts: [
        created,
        ...state.myProducts.where((p) => p.id != created.id),
      ],
    );
    return created;
  }

  Future<StoreProduct> updateProduct({
    required String itemId,
    required String title,
    String? description,
    String? category,
    required String pricingType,
    double? priceAmount,
    String currency = 'BRL',
    List<String>? mediaIds,
    bool includeMediaIds = false,
  }) async {
    final updated = await _repo.updateProduct(
      itemId: itemId,
      title: title,
      description: description,
      category: category,
      pricingType: pricingType,
      priceAmount: pricingType == 'Fixed' ? priceAmount : null,
      includePriceAmount: true,
      currency: currency,
      mediaIds: mediaIds,
      includeMediaIds: includeMediaIds,
    );
    state = state.copyWith(
      myProducts: state.myProducts
          .map((p) => p.id == updated.id ? updated : p)
          .toList(),
    );
    return updated;
  }

  /// Grava o estoque do item e atualiza a lista local da loja.
  Future<StoreProduct> setStock(String itemId, int? quantity) async {
    final updated = await _repo.setStock(itemId, quantity);
    state = state.copyWith(
      myProducts: state.myProducts.map((p) => p.id == updated.id ? updated : p).toList(),
    );
    return updated;
  }

  Future<void> archiveProduct(String itemId) async {
    await _repo.archiveProduct(itemId);
    state = state.copyWith(
      myProducts: state.myProducts.where((p) => p.id != itemId).toList(),
    );
  }

  Future<StoreProduct> getProduct(String itemId) => _repo.getProduct(itemId);
}

/// Não autoDispose: a jornada de produto e o checkout compartilham o mesmo estado
/// ao navegar entre rotas irmãs (`/marketplace` ↔ `/add-product-journey`).
final marketplaceProvider =
    StateNotifierProvider<MarketplaceNotifier, MarketplaceState>((ref) {
  return MarketplaceNotifier(ref);
});
