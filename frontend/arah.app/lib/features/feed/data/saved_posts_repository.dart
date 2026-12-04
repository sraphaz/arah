import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import '../presentation/providers/saved_posts_provider.dart';

/// Salvos no servidor (jornada `me` do BFF → api/v1/users/me/saved-posts).
class SavedPostsRepository {
  SavedPostsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  static const pageSize = 100;

  /// Teto de páginas por sincronização (10 mil salvos), para nunca girar sem fim.
  static const maxPages = 100;

  /// GET me/saved-posts — todas as páginas, mais recentes primeiro. Segue
  /// enquanto o servidor disser que há mais (`hasMore`).
  Future<List<SavedPost>> list() async {
    final all = <SavedPost>[];
    for (var page = 1; page <= maxPages; page++) {
      final response = await _client.get('me', 'saved-posts',
          queryParameters: {'pageNumber': page, 'pageSize': pageSize});
      final data = response.data;
      final items = data is Map ? data['items'] : null;
      if (items is! List) break;
      all.addAll(items
          .map((e) => e is Map
              ? SavedPost.fromJson({
                  'postId': e['postId'],
                  'territoryId': e['territoryId'],
                  'title': e['title'],
                  'authorName': e['authorName'],
                  'savedAt': e['savedAtUtc'],
                })
              : null)
          .whereType<SavedPost>());
      if (data is! Map || data['hasMore'] != true) break;
    }
    return all;
  }

  /// PUT me/saved-posts/{postId}. Post que saiu do ar (ou que a pessoa não
  /// pode mais ver) vira [SavedPostUnavailableException].
  Future<void> save(String postId) async {
    try {
      final response = await _client.put('me', 'saved-posts/${Uri.encodeComponent(postId)}');
      if (response.statusCode == 404) throw const SavedPostUnavailableException();
    } on ApiException catch (e) {
      if (e.statusCode == 404) throw const SavedPostUnavailableException();
      rethrow;
    }
  }

  /// DELETE me/saved-posts/{postId}.
  Future<void> remove(String postId) async {
    await _client.delete('me', 'saved-posts/${Uri.encodeComponent(postId)}');
  }
}

/// O servidor respondeu 404 ao guardar: o post não existe mais para a pessoa.
class SavedPostUnavailableException implements Exception {
  const SavedPostUnavailableException();
}
