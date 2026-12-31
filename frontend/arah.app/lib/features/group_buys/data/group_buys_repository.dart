import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import 'group_buy.dart';

/// Compra coletiva (jornada `group-buys` do BFF → api/v1/group-buys).
class GroupBuysRepository {
  GroupBuysRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'group-buys';
  static const pageSize = 20;

  /// GET group-buys — abertas do território ou as minhas (`mine: true`).
  Future<GroupBuyPage> list(String territoryId, {bool mine = false, int page = 1}) async {
    final response = await _client.get(_journey, '', queryParameters: {
      'territoryId': territoryId,
      'scope': mine ? 'mine' : 'open',
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return GroupBuyPage.fromJson(response.data);
  }

  Future<GroupBuyDetail> get(String id) async {
    final response = await _client.get(_journey, Uri.encodeComponent(id));
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// POST group-buys — abre uma compra coletiva.
  Future<GroupBuyDetail> create({
    required String territoryId,
    required String title,
    String? description,
    required String unit,
    required int goalQuantity,
    required List<GroupBuyTier> tiers,
    required DateTime deadline,
    GroupBuyRecurrence recurrence = GroupBuyRecurrence.none,
    String? pickup,
    String? storeItemId,
  }) async {
    final response = await _client.post(_journey, '', body: {
      'territoryId': territoryId,
      'title': title,
      if (description != null && description.trim().isNotEmpty) 'description': description.trim(),
      'unit': unit,
      'goalQuantity': goalQuantity,
      'tiers': tiers.map((t) => t.toJson()).toList(),
      'deadlineUtc': deadline.toUtc().toIso8601String(),
      'recurrence': recurrence.apiName,
      if (pickup != null && pickup.trim().isNotEmpty) 'pickup': pickup.trim(),
      if (storeItemId != null) 'storeItemId': storeItemId,
    });
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// PUT group-buys/{id}/participation — entra ou muda a quantidade.
  Future<GroupBuyDetail> join(String id, int quantity) async {
    final response = await _client.put(_journey, '${Uri.encodeComponent(id)}/participation', body: {'quantity': quantity});
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// DELETE group-buys/{id}/participation — sai.
  Future<GroupBuyDetail> leave(String id) async {
    final response = await _client.delete(_journey, '${Uri.encodeComponent(id)}/participation');
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// PUT group-buys/{id}/recurrence — muda ou para a repetição (quem organizou, com a rodada aberta).
  Future<GroupBuyDetail> setRecurrence(String id, GroupBuyRecurrence recurrence) async {
    final response = await _client.put(_journey, '${Uri.encodeComponent(id)}/recurrence', body: {'recurrence': recurrence.apiName});
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// PUT group-buys/{id}/pickup — onde e quando retirar (quem organizou); vazio tira.
  Future<GroupBuyDetail> setPickup(String id, String pickup) async {
    final response = await _client.put(_journey, '${Uri.encodeComponent(id)}/pickup', body: {'pickup': pickup.trim()});
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// PUT group-buys/{id}/next-items — o que pode vir na próxima rodada (quem organizou); vazio tira a votação.
  Future<GroupBuyDetail> setNextItems(String id, List<String> items) => _putItems(id, 'next-items', items);

  /// PUT group-buys/{id}/next-items/vote — o que eu quero na próxima rodada; vazio tira o voto.
  Future<GroupBuyDetail> voteNextItems(String id, List<String> items) => _putItems(id, 'next-items/vote', items);

  Future<GroupBuyDetail> _putItems(String id, String path, List<String> items) async {
    final response = await _client.put(_journey, '${Uri.encodeComponent(id)}/$path', body: {'items': items});
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  Future<GroupBuyDetail> confirm(String id) => _action(id, 'confirm');

  Future<GroupBuyDetail> cancel(String id) => _action(id, 'cancel');

  Future<GroupBuyDetail> _action(String id, String action) async {
    final response = await _client.post(_journey, '${Uri.encodeComponent(id)}/$action');
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  GroupBuyDetail _detail(Object? data, int? statusCode) {
    final detail = GroupBuyDetail.fromJson(data);
    if (detail == null) throw ApiException('Resposta inválida.', statusCode: statusCode);
    return detail;
  }

  void _ensure(int? statusCode) {
    final code = statusCode ?? 0;
    if (code < 200 || code >= 300) throw ApiException('HTTP $code', statusCode: code);
  }
}
