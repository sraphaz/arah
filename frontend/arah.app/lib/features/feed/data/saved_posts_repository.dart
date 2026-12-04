import '../../../core/network/bff_client.dart';
import '../presentation/providers/saved_posts_provider.dart';

/// Salvos no servidor (jornada `me` do BFF → api/v1/users/me/saved-posts).
class SavedPostsRepository {
  SavedPostsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET me/saved-posts — mais recentes primeiro.
  Future<List<SavedPost>> list() async {
    final response = await _client.get('me', 'saved-posts', queryParameters: {'pageSize': 100});
    final data = response.data;
    final items = data is Map ? data['items'] : null;
    if (items is! List) return const [];
    return items
        .map((e) => e is Map
            ? SavedPost.fromJson({
                'postId': e['postId'],
                'territoryId': e['territoryId'],
                'title': e['title'],
                'authorName': e['authorName'],
                'savedAt': e['savedAtUtc'],
              })
            : null)
        .whereType<SavedPost>()
        .toList();
  }

  /// PUT me/saved-posts/{postId}.
  Future<void> save(String postId) async {
    await _client.put('me', 'saved-posts/${Uri.encodeComponent(postId)}');
  }

  /// DELETE me/saved-posts/{postId}.
  Future<void> remove(String postId) async {
    await _client.delete('me', 'saved-posts/${Uri.encodeComponent(postId)}');
  }
}
