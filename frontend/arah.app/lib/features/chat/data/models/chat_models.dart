class ChatConversationSummary {
  const ChatConversationSummary({
    required this.id,
    required this.name,
    required this.kind,
    required this.status,
    this.unreadCount = 0,
  });

  factory ChatConversationSummary.fromJson(Map<String, dynamic> json) {
    return ChatConversationSummary(
      id: json['id']?.toString() ?? '',
      name: json['name']?.toString() ?? 'Conversa',
      kind: json['kind']?.toString() ?? 'CHANNEL',
      status: json['status']?.toString() ?? 'ACTIVE',
      unreadCount: (json['unreadCount'] as num?)?.toInt() ?? 0,
    );
  }

  final String id;
  final String name;
  final String kind;
  final String status;

  /// Mensagens não lidas (o ponto no ícone de Mensagens da top bar).
  final int unreadCount;
}

class ChatMessage {
  const ChatMessage({
    required this.id,
    required this.text,
    required this.senderUserId,
    required this.createdAtUtc,
    this.mediaUrl,
    this.senderName,
  });

  factory ChatMessage.fromJson(Map<String, dynamic> json) {
    final mediaUrl = json['mediaUrl']?.toString() ?? '';
    final senderName = json['senderDisplayName']?.toString().trim() ?? '';
    return ChatMessage(
      id: json['id']?.toString() ?? '',
      text: json['text']?.toString() ?? '',
      senderUserId: json['senderUserId']?.toString() ?? '',
      createdAtUtc: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ??
          DateTime.now().toUtc(),
      mediaUrl: mediaUrl.isEmpty ? null : mediaUrl,
      senderName: senderName.isEmpty ? null : senderName,
    );
  }

  final String id;
  final String text;
  final String senderUserId;
  final DateTime createdAtUtc;

  /// Foto da mensagem (a API aceita uma por mensagem); a mensagem pode ser só a foto.
  final String? mediaUrl;

  /// Nome de quem enviou (canais e grupos têm várias pessoas).
  final String? senderName;
}

/// Conversa direta (DM) na caixa de entrada (GET chat/direct).
class DirectConversation {
  const DirectConversation({
    required this.conversationId,
    required this.otherUserId,
    required this.otherDisplayName,
    this.lastPreview,
    this.lastMessageAt,
    this.lastMessageIsMine = false,
    this.hasUnread = false,
  });

  final String conversationId;
  final String otherUserId;
  final String otherDisplayName;
  final String? lastPreview;
  final DateTime? lastMessageAt;
  final bool lastMessageIsMine;
  final bool hasUnread;

  static DirectConversation? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['conversationId']?.toString() ?? '';
    if (id.isEmpty) return null;
    return DirectConversation(
      conversationId: id,
      otherUserId: json['otherUserId']?.toString() ?? '',
      otherDisplayName: json['otherDisplayName']?.toString() ?? '',
      lastPreview: json['lastPreview']?.toString(),
      lastMessageAt: DateTime.tryParse(json['lastMessageAtUtc']?.toString() ?? ''),
      lastMessageIsMine: json['lastMessageIsMine'] == true,
      hasUnread: json['hasUnread'] == true,
    );
  }
}

/// Uma página da caixa de entrada de DMs (GET chat/direct).
class DirectInboxPage {
  const DirectInboxPage({
    this.items = const [],
    this.hasMore = false,
    this.hasUnreadLater = false,
  });

  final List<DirectConversation> items;

  /// Há página seguinte.
  final bool hasMore;

  /// Há conversa não lida nas páginas seguintes (o ponto da barra de cima conta).
  final bool hasUnreadLater;

  static DirectInboxPage fromJson(Object? json) {
    if (json is! Map) return const DirectInboxPage();
    final items = json['items'];
    return DirectInboxPage(
      items: items is List
          ? items.map(DirectConversation.fromJson).whereType<DirectConversation>().toList()
          : const [],
      hasMore: json['hasMore'] == true,
      hasUnreadLater: json['hasUnreadLater'] == true,
    );
  }
}
