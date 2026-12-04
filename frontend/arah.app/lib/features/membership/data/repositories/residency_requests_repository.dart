import '../../../../core/network/bff_client.dart';
import '../models/residency_request.dart';

/// Pedidos para morar recebidos, pela jornada `join-requests` do BFF.
class ResidencyRequestsRepository {
  ResidencyRequestsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET join-requests/incoming/paged — os pendentes que chegaram para mim.
  Future<List<ResidencyRequest>> listIncoming({int pageSize = 50}) async {
    final response = await _client.get(
      'join-requests',
      'incoming/paged',
      queryParameters: {'pageNumber': 1, 'pageSize': pageSize},
    );
    final data = response.data;
    final items = data is Map ? data['items'] : null;
    if (items is! List) return const [];
    return items.map(ResidencyRequest.fromJson).whereType<ResidencyRequest>().toList();
  }

  /// POST join-requests/{id}/approve — a pessoa vira moradora.
  Future<void> approve(String id) async {
    await _client.post('join-requests', '${Uri.encodeComponent(id)}/approve');
  }

  /// POST join-requests/{id}/reject.
  Future<void> reject(String id) async {
    await _client.post('join-requests', '${Uri.encodeComponent(id)}/reject');
  }
}
