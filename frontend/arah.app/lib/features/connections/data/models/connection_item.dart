class ConnectionItem {
  const ConnectionItem({
    required this.id,
    required this.requesterUserId,
    required this.targetUserId,
    required this.status,
    this.territoryId,
    this.direction,
    this.otherUserId,
    this.otherDisplayName,
    this.requestedAt,
    this.respondedAt,
  });

  factory ConnectionItem.fromJson(Map<String, dynamic> json) {
    return ConnectionItem(
      id: json['id']?.toString() ?? '',
      requesterUserId: json['requesterUserId']?.toString() ?? '',
      targetUserId: json['targetUserId']?.toString() ?? '',
      status: json['status']?.toString() ?? 'Pending',
      territoryId: json['territoryId']?.toString(),
      direction: json['direction']?.toString(),
      otherUserId: json['otherUserId']?.toString(),
      otherDisplayName: json['otherDisplayName']?.toString(),
      requestedAt: DateTime.tryParse(json['requestedAtUtc']?.toString() ?? ''),
      respondedAt: DateTime.tryParse(json['respondedAtUtc']?.toString() ?? ''),
    );
  }

  final String id;
  final String requesterUserId;
  final String targetUserId;
  final String status;
  final String? territoryId;
  final String? direction;

  /// A outra pessoa da conexão (quem pediu, se recebida; para quem foi, se enviada).
  final String? otherUserId;
  final String? otherDisplayName;
  final DateTime? requestedAt;
  final DateTime? respondedAt;

  /// Id da outra pessoa, mesmo quando a API antiga não manda [otherUserId].
  String otherIdFor(String? me) =>
      otherUserId ?? (requesterUserId == me ? targetUserId : requesterUserId);

  bool get isPending => status.toLowerCase() == 'pending';
  bool get isAccepted => status.toLowerCase() == 'accepted';
  bool get isIncoming => direction?.toLowerCase() == 'incoming';
}
