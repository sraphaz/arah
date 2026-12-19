import '../../../core/network/bff_client.dart';

/// Motivo de denúncia. O código vai para a API (campo `reason`) e a curadoria
/// lê o mesmo código em qualquer idioma.
enum ReportReason {
  spam('SPAM'),
  harassment('HARASSMENT'),
  hate('HATE_SPEECH'),
  misinformation('MISINFORMATION'),
  inappropriate('INAPPROPRIATE'),
  other('OTHER');

  const ReportReason(this.code);

  final String code;
}

/// Resultado de uma denúncia: nova ou repetida (a API não duplica).
enum ReportOutcome { created, alreadyReported }

/// Denúncia e bloqueio pelas jornadas `reports` e `blocks` do BFF.
class SafetyRepository {
  SafetyRepository({required this.client});

  final BffClient client;

  static const maxDetailsLength = 2000;

  Map<String, dynamic> _body(ReportReason reason, String? details) {
    final text = details?.trim() ?? '';
    return {
      'reason': reason.code,
      if (text.isNotEmpty)
        'details': text.length > maxDetailsLength
            ? text.substring(0, maxDetailsLength)
            : text,
    };
  }

  ReportOutcome _outcome(Object? data) =>
      data is Map && data['isDuplicate'] == true
          ? ReportOutcome.alreadyReported
          : ReportOutcome.created;

  /// POST reports/posts/{postId}.
  Future<ReportOutcome> reportPost(
    String postId, {
    required ReportReason reason,
    String? details,
  }) async {
    final response = await client.post(
      'reports',
      'posts/${Uri.encodeComponent(postId)}',
      body: _body(reason, details),
    );
    return _outcome(response.data);
  }

  /// POST reports/users/{userId}.
  Future<ReportOutcome> reportUser(
    String userId, {
    required ReportReason reason,
    String? details,
  }) async {
    final response = await client.post(
      'reports',
      'users/${Uri.encodeComponent(userId)}',
      body: _body(reason, details),
    );
    return _outcome(response.data);
  }

  /// POST reports/content/{kind}/{id}: `demand` (pedido, oferta ou troca),
  /// `stay-listing`, `group-buy` ou `delivery`.
  Future<ReportOutcome> reportContent(
    String kind,
    String id, {
    required ReportReason reason,
    String? details,
  }) async {
    final response = await client.post(
      'reports',
      'content/${Uri.encodeComponent(kind)}/${Uri.encodeComponent(id)}',
      body: _body(reason, details),
    );
    return _outcome(response.data);
  }

  /// POST blocks/users/{userId}.
  Future<void> blockUser(String userId) async {
    await client.post('blocks', 'users/${Uri.encodeComponent(userId)}');
  }

  /// GET blocks/users: quem esta conta bloqueou, com o nome. Vale em qualquer
  /// aparelho (antes a lista ficava só no celular onde o bloqueio foi feito).
  Future<List<({String userId, String displayName})>> listBlockedUsers() async {
    final response = await client.get('blocks', 'users');
    final data = response.data;
    if (data is! List) return const [];
    return [
      for (final item in data.whereType<Map<String, dynamic>>())
        if ((item['userId']?.toString() ?? '').isNotEmpty)
          (
            userId: item['userId'].toString(),
            displayName: item['displayName']?.toString() ?? '',
          ),
    ];
  }

  /// DELETE blocks/users/{userId}.
  Future<void> unblockUser(String userId) async {
    await client.delete('blocks', 'users/${Uri.encodeComponent(userId)}');
  }
}
