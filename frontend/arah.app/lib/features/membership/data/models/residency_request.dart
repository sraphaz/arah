/// Pedido para morar que chegou para mim (curadoria ou pessoa indicada).
class ResidencyRequest {
  const ResidencyRequest({
    required this.id,
    required this.territoryId,
    required this.requesterUserId,
    required this.requesterName,
    this.message,
    this.createdAtUtc,
  });

  final String id;
  final String territoryId;
  final String requesterUserId;
  final String requesterName;
  final String? message;
  final DateTime? createdAtUtc;

  static ResidencyRequest? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['joinRequestId']?.toString() ?? '';
    final requester = json['requesterUserId']?.toString() ?? '';
    if (id.isEmpty || requester.isEmpty) return null;
    final message = json['message']?.toString().trim();
    return ResidencyRequest(
      id: id,
      territoryId: json['territoryId']?.toString() ?? '',
      requesterUserId: requester,
      requesterName: json['requesterDisplayName']?.toString().trim() ?? '',
      message: message == null || message.isEmpty ? null : message,
      createdAtUtc: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
    );
  }
}
