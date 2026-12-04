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
  Future<void> approve(String id) => _decide(id, 'approve', 'APPROVED');

  /// POST join-requests/{id}/reject.
  Future<void> reject(String id) => _decide(id, 'reject', 'REJECTED');

  /// Baixa o comprovante privado do pedido (só curadoria ou moderação).
  Future<List<int>> downloadProof({
    required String territoryId,
    required String evidenceId,
  }) =>
      _client.getBytes(
        'moderation',
        '${Uri.encodeComponent(territoryId)}/evidences/${Uri.encodeComponent(evidenceId)}/download',
      );

  /// A API responde 200 também quando o pedido já tinha sido respondido por
  /// outra pessoa (devolve o status de antes): confere o status devolvido.
  Future<void> _decide(String id, String action, String expected) async {
    final response =
        await _client.post('join-requests', '${Uri.encodeComponent(id)}/$action');
    final data = response.data;
    final status = data is Map ? data['status']?.toString().toUpperCase() : null;
    if (status != null && status != expected) {
      throw AlreadyDecidedException(status);
    }
  }
}

/// O pedido já tinha sido respondido (aprovado, recusado ou cancelado).
class AlreadyDecidedException implements Exception {
  const AlreadyDecidedException(this.status);

  final String status;

  @override
  String toString() => 'AlreadyDecidedException($status)';
}
