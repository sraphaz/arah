import 'dart:convert';

/// Item de notificação in-app. Alinhado à API notifications (NotificationResponse).
class NotificationItem {
  const NotificationItem({
    required this.id,
    required this.title,
    this.body,
    required this.kind,
    this.dataJson,
    required this.createdAtUtc,
    this.readAtUtc,
  });

  final String id;
  final String title;
  final String? body;
  final String kind;
  final String? dataJson;
  final DateTime createdAtUtc;
  final DateTime? readAtUtc;

  bool get isRead => readAtUtc != null;

  /// A mesma notificação como não lida (desfazer uma marcação que falhou).
  NotificationItem asUnread() => NotificationItem(
        id: id,
        title: title,
        body: body,
        kind: kind,
        dataJson: dataJson,
        createdAtUtc: createdAtUtc,
      );

  /// Território da notificação, quando a API manda (`territoryId` no dataJson).
  String? get territoryId {
    final value = data['territoryId']?.trim();
    return value == null || value.isEmpty ? null : value;
  }

  NotificationItem copyWith({DateTime? readAtUtc}) => NotificationItem(
        id: id,
        title: title,
        body: body,
        kind: kind,
        dataJson: dataJson,
        createdAtUtc: createdAtUtc,
        readAtUtc: readAtUtc ?? this.readAtUtc,
      );

  /// Dados da notificação (`dataJson` da API: postId, territoryId, eventId…).
  Map<String, String> get data {
    final raw = dataJson;
    if (raw == null || raw.isEmpty) return const {};
    try {
      final decoded = jsonDecode(raw);
      if (decoded is! Map) return const {};
      return {
        for (final entry in decoded.entries)
          if (entry.value != null) entry.key.toString(): entry.value.toString(),
      };
    } catch (_) {
      return const {};
    }
  }

  /// Família do tipo: "post.created" → "post", "connection.request" → "connection".
  String get family {
    final normalized = kind.trim().toLowerCase();
    final dot = normalized.indexOf('.');
    return dot < 0 ? normalized : normalized.substring(0, dot);
  }

  /// Rota do app que a notificação abre, ou null se não houver destino.
  String? get route {
    final d = data;
    String? q(String key) {
      final value = d[key]?.trim();
      return value == null || value.isEmpty ? null : Uri.encodeQueryComponent(value);
    }

    switch (family) {
      case 'post':
      case 'comment':
      case 'feed':
        final postId = q('postId');
        final territoryId = q('territoryId');
        if (postId != null && territoryId != null) {
          return '/post?territoryId=$territoryId&postId=$postId';
        }
        return null;
      case 'event':
        return '/events';
      case 'alert':
        return '/alerts';
      case 'connection':
        return '/connections';
      case 'report':
        return '/moderation';
      case 'asset':
        return '/assets';
      case 'subscription':
      case 'payment':
        return '/subscriptions';
      case 'terms':
        return '/legal/terms';
      case 'privacy':
        return '/legal/privacy';
      case 'map':
      case 'entity':
        return '/map';
      case 'groupbuy':
        final groupBuyId = d['groupBuyId']?.trim();
        return groupBuyId == null || groupBuyId.isEmpty
            ? '/group-buys'
            : '/group-buys/${Uri.encodeComponent(groupBuyId)}';
      case 'stay':
        // Pedido novo vai para quem hospeda; aceite e recusa, para quem pediu.
        return switch (kind) {
          'stay.requested' || 'stay.booked' || 'stay.checkedin' => '/stays?tab=hosting',
          'stay.accepted' || 'stay.declined' => '/stays?tab=trips',
          _ => d['listingId']?.trim().isNotEmpty == true ? '/stays/${Uri.encodeComponent(d['listingId']!.trim())}' : '/stays',
        };
      case 'delivery':
        final deliveryId = d['deliveryId']?.trim();
        return deliveryId == null || deliveryId.isEmpty
            ? '/deliveries'
            : '/deliveries/${Uri.encodeComponent(deliveryId)}';
      case 'merchant':
        final storeId = d['storeId']?.trim();
        return storeId == null || storeId.isEmpty
            ? '/marketplace'
            : '/store-fiscal?storeId=${Uri.encodeQueryComponent(storeId)}';
      case 'wellness':
        // Agendamento novo ou cancelado por quem agendou vai para quem atende; o resto, para quem agendou.
        // Pedido ao espaço abre o espaço (para responder); a resposta abre o serviço.
        final spaceId = q('spaceId');
        final offeringId = q('offeringId');
        return switch (kind) {
          'wellness.space_request' when spaceId != null => '/wellness/spaces/$spaceId',
          'wellness.space_approved' || 'wellness.space_rejected' when offeringId != null => '/wellness/offerings/$offeringId',
          'wellness.booked' || 'wellness.booking_cancelled' => '/wellness/provider',
          _ => '/wellness/agenda',
        };
      case 'wallet':
        return switch (kind) {
          'wallet.credited' => '/wallet/credits',
          'wallet.fund' => '/wallet/fund',
          _ => '/wallet',
        };
      case 'intelligence':
        // Alerta da inteligência territorial: abre o detalhe no território do alerta.
        final alertId = q('alertId');
        final territoryId = q('territoryId');
        if (alertId == null) return null;
        return territoryId == null
            ? '/intelligence/alert?id=$alertId'
            : '/intelligence/alert?id=$alertId&territoryId=$territoryId';
      case 'demand':
        final demandId = d['demandId']?.trim();
        return demandId == null || demandId.isEmpty
            ? '/demands'
            : '/demands/${Uri.encodeComponent(demandId)}';
      case 'project':
        final projectId = d['projectId']?.trim();
        return projectId == null || projectId.isEmpty
            ? '/projects'
            : '/projects/${Uri.encodeComponent(projectId)}';
      default:
        return null;
    }
  }

  factory NotificationItem.fromJson(Map<String, dynamic> json) {
    final id = json['id'];
    final createdAt = json['createdAtUtc'];
    final readAt = json['readAtUtc'];
    return NotificationItem(
      id: id == null ? '' : id.toString(),
      title: json['title'] as String? ?? '',
      body: json['body'] as String?,
      kind: json['kind'] as String? ?? 'info',
      dataJson: json['dataJson'] as String?,
      createdAtUtc: createdAt != null
          ? DateTime.tryParse(createdAt.toString()) ?? DateTime.now()
          : DateTime.now(),
      readAtUtc: readAt != null ? DateTime.tryParse(readAt.toString()) : null,
    );
  }
}
