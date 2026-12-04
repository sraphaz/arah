/// Marca, na mensagem do pedido, o comprovante guardado como evidência privada.
String residencyProofMarker(String evidenceId) => '[comprovante: evidence:$evidenceId]';

final _proofPattern = RegExp(r'\s*\[comprovante: evidence:([0-9a-fA-F-]{8,})\]\s*');

/// Pedido para morar que chegou para mim (curadoria ou pessoa indicada).
class ResidencyRequest {
  const ResidencyRequest({
    required this.id,
    required this.territoryId,
    required this.requesterUserId,
    required this.requesterName,
    this.message,
    this.createdAtUtc,
    this.proofEvidenceId,
  });

  final String id;
  final String territoryId;
  final String requesterUserId;
  final String requesterName;
  /// Mensagem sem a marca do comprovante.
  final String? message;
  final DateTime? createdAtUtc;

  /// Comprovante privado anexado ao pedido (só a curadoria baixa).
  final String? proofEvidenceId;

  static ResidencyRequest? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['joinRequestId']?.toString() ?? '';
    final requester = json['requesterUserId']?.toString() ?? '';
    if (id.isEmpty || requester.isEmpty) return null;
    final raw = json['message']?.toString() ?? '';
    final proof = _proofPattern.firstMatch(raw)?.group(1);
    final message = raw.replaceAll(_proofPattern, ' ').trim();
    return ResidencyRequest(
      id: id,
      territoryId: json['territoryId']?.toString() ?? '',
      requesterUserId: requester,
      requesterName: json['requesterDisplayName']?.toString().trim() ?? '',
      message: message.isEmpty ? null : message,
      createdAtUtc: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
      proofEvidenceId: proof,
    );
  }
}
