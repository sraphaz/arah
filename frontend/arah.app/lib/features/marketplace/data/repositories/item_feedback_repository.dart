import '../../../../core/network/bff_client.dart';
import '../models/item_feedback.dart';

/// Avaliações e perguntas de um produto (jornada `marketplace-v1` → api/v1).
class ItemFeedbackRepository {
  ItemFeedbackRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  String _item(String itemId) => 'items/${Uri.encodeComponent(itemId)}';

  /// GET items/{id}/ratings + items/{id}/ratings/average.
  Future<ItemRatings> ratings(String itemId) async {
    final results = await Future.wait([
      _client.get('marketplace-v1', '${_item(itemId)}/ratings'),
      _client
          .get('marketplace-v1', '${_item(itemId)}/ratings/average')
          .then<BffResponse?>((r) => r)
          .catchError((Object _) => null),
    ]);
    final list = results[0]?.data;
    final average = results[1]?.data;
    final items = list is List
        ? (list.map(ItemRating.fromJson).whereType<ItemRating>().toList()
          ..sort((a, b) => b.createdAt.compareTo(a.createdAt)))
        : <ItemRating>[];
    return ItemRatings(
      items: items,
      average: average is num ? average.toDouble() : null,
    );
  }

  /// POST items/{id}/ratings — nota 1 a 5 e comentário opcional. Avaliar de
  /// novo atualiza a avaliação anterior.
  Future<ItemRating?> rate(String itemId, {required int rating, String? comment}) async {
    final text = comment?.trim();
    final response = await _client.post(
      'marketplace-v1',
      '${_item(itemId)}/ratings',
      body: {
        'rating': rating.clamp(1, 5),
        if (text != null && text.isNotEmpty) 'comment': text,
      },
    );
    return ItemRating.fromJson(response.data);
  }

  /// POST items/{id}/inquiries — pergunta ao vendedor; devolve o contato da
  /// loja quando ela libera.
  Future<StoreContact?> ask(String itemId, String message) async {
    final response = await _client.post(
      'marketplace-v1',
      '${_item(itemId)}/inquiries',
      body: {'message': message.trim()},
    );
    final data = response.data;
    return data is Map<String, dynamic>
        ? StoreContact.fromJson(data['storeContact'])
        : null;
  }

  /// GET inquiries/me — minhas perguntas sobre este produto, mais recentes primeiro.
  Future<List<ItemQuestion>> myQuestions(String itemId) async {
    final response = await _client.get('marketplace-v1', 'inquiries/me');
    final data = response.data;
    if (data is! List) return const [];
    return data
        .map(ItemQuestion.fromJson)
        .whereType<ItemQuestion>()
        .where((q) => q.listingId == itemId)
        .toList()
      ..sort((a, b) => b.createdAt.compareTo(a.createdAt));
  }
}
