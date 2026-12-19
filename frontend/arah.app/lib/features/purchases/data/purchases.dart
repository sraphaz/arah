import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Uma compra paga (UserPurchaseActivityResponse).
class Purchase {
  const Purchase({
    required this.id,
    required this.totalAmount,
    required this.currency,
    required this.createdAt,
    this.storeName,
    this.awaitingReceipt = false,
  });

  final String id;
  final double totalAmount;
  final String currency;
  final DateTime createdAt;
  final String? storeName;

  /// A venda ainda espera "recebi o pedido" (ou o fim do prazo de reclamação).
  final bool awaitingReceipt;

  Purchase copyWith({bool? awaitingReceipt}) => Purchase(
        id: id,
        totalAmount: totalAmount,
        currency: currency,
        createdAt: createdAt,
        storeName: storeName,
        awaitingReceipt: awaitingReceipt ?? this.awaitingReceipt,
      );

  static Purchase? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    final total = json['totalAmount'];
    final store = json['storeName']?.toString();
    return Purchase(
      id: id,
      totalAmount: total is num ? total.toDouble() : double.tryParse(total?.toString() ?? '') ?? 0,
      currency: json['currency']?.toString() ?? 'BRL',
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ??
          DateTime.fromMillisecondsSinceEpoch(0, isUtc: true),
      storeName: store == null || store.isEmpty ? null : store,
      awaitingReceipt: json['awaitingReceipt'] == true,
    );
  }
}

/// Minhas compras e "recebi o pedido".
class PurchasesRepository {
  PurchasesRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// Páginas lidas no máximo (50 compras cada): cobre o histórico de quem compra muito sem travar a tela.
  static const int maxPages = 20;

  /// GET me/purchases — compras pagas, mais recentes primeiro, página por página.
  Future<List<Purchase>> list() async {
    final all = <Purchase>[];
    for (var page = 1; page <= maxPages; page++) {
      final response = await _client.get('me', 'purchases', queryParameters: {'pageNumber': page, 'pageSize': 50});
      final data = response.data;
      final items = data is Map<String, dynamic> ? data['items'] : data;
      if (items is! List) break;
      all.addAll(items.map(Purchase.fromJson).whereType<Purchase>());
      final hasNext = data is Map<String, dynamic> && data['hasNextPage'] == true;
      if (!hasNext || items.isEmpty) break;
    }
    return all;
  }

  /// POST marketplace-v1/transactions/{id}/confirm-received — a venda entra no próximo repasse.
  Future<void> confirmReceived(String id) async {
    await _client.post('marketplace-v1', 'transactions/${Uri.encodeComponent(id)}/confirm-received');
  }
}

final purchasesRepositoryProvider = Provider<PurchasesRepository>(
  (ref) => PurchasesRepository(client: ref.watch(bffClientProvider)),
);

final myPurchasesProvider = FutureProvider.autoDispose<List<Purchase>>(
  (ref) => ref.watch(purchasesRepositoryProvider).list(),
);
