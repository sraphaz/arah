import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../models/chat_models.dart';

class ChatRepository {
  ChatRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<List<ChatConversationSummary>> listChannels(String territoryId) async {
    final response = await _client.get('territories', '$territoryId/chat/channels');
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final data = response.data as Map<String, dynamic>?;
    final channels = data?['channels'] as List? ?? [];
    return channels.whereType<Map<String, dynamic>>().map(ChatConversationSummary.fromJson).toList();
  }

  Future<List<ChatConversationSummary>> listGroups(String territoryId) async {
    final response = await _client.get('territories', '$territoryId/chat/groups');
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final data = response.data as Map<String, dynamic>?;
    final groups = data?['groups'] as List? ?? [];
    return groups.whereType<Map<String, dynamic>>().map(ChatConversationSummary.fromJson).toList();
  }

  Future<ChatConversationSummary> createGroup({
    required String territoryId,
    required String name,
  }) async {
    final response = await _client.post(
      'territories',
      '$territoryId/chat/groups',
      body: {'name': name},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final data = response.data as Map<String, dynamic>;
    return ChatConversationSummary.fromJson(data);
  }

  Future<List<ChatMessage>> getMessages(String conversationId, {int limit = 50}) async {
    final response = await _client.get(
      'chat',
      'conversations/$conversationId/messages',
      queryParameters: {'limit': limit},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final data = response.data as Map<String, dynamic>?;
    final messages = data?['messages'] as List? ?? [];
    return messages.whereType<Map<String, dynamic>>().map(ChatMessage.fromJson).toList();
  }

  Future<ChatMessage> sendMessage({
    required String conversationId,
    required String text,
    String? mediaId,
  }) async {
    final response = await _client.post(
      'chat',
      'conversations/$conversationId/messages',
      body: {'text': text, if (mediaId != null) 'mediaId': mediaId},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return ChatMessage.fromJson(response.data as Map<String, dynamic>);
  }

  /// POST chat/conversations/{id}/read — marca como lido até [messageId].
  Future<void> markRead({required String conversationId, required String messageId}) async {
    final response = await _client.post(
      'chat',
      'conversations/$conversationId/read',
      body: {'messageId': messageId},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
  }

  /// Tamanho da página da caixa de entrada de DMs.
  static const directPageSize = 30;

  /// GET chat/direct?territoryId=&pageNumber=&pageSize= — uma página da caixa
  /// de entrada de DMs (mais recente primeiro).
  Future<DirectInboxPage> listDirect(String territoryId, {int page = 1}) async {
    final response = await _client.get('chat', 'direct', queryParameters: {
      'territoryId': territoryId,
      'pageNumber': page,
      'pageSize': directPageSize,
    });
    return DirectInboxPage.fromJson(response.data);
  }

  /// POST chat/direct — abre (ou devolve) a conversa direta com [userId];
  /// devolve o id da conversa.
  Future<String> openDirect({
    required String territoryId,
    required String userId,
  }) async {
    final response = await _client.post('chat', 'direct',
        body: {'territoryId': territoryId, 'userId': userId});
    final data = response.data;
    final id = data is Map ? data['id']?.toString() : null;
    if (id == null || id.isEmpty) {
      throw ApiException('Resposta inválida', statusCode: response.statusCode);
    }
    return id;
  }
}
