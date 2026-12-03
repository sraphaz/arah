import 'dart:convert';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// Post guardado pelo botão "Salvar" do card. Fica no aparelho (ainda não há
/// endpoint de salvos no BFF); guarda o suficiente para listar e reabrir.
class SavedPost {
  const SavedPost({
    required this.postId,
    required this.territoryId,
    required this.title,
    this.authorName,
    required this.savedAt,
  });

  final String postId;
  final String territoryId;
  final String title;
  final String? authorName;
  final DateTime savedAt;

  Map<String, dynamic> toJson() => {
        'postId': postId,
        'territoryId': territoryId,
        'title': title,
        if (authorName != null) 'authorName': authorName,
        'savedAt': savedAt.toUtc().toIso8601String(),
      };

  static SavedPost? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final postId = json['postId']?.toString() ?? '';
    final territoryId = json['territoryId']?.toString() ?? '';
    if (postId.isEmpty || territoryId.isEmpty) return null;
    return SavedPost(
      postId: postId,
      territoryId: territoryId,
      title: json['title']?.toString() ?? '',
      authorName: json['authorName']?.toString(),
      savedAt: DateTime.tryParse(json['savedAt']?.toString() ?? '') ??
          DateTime.now().toUtc(),
    );
  }
}

const savedPostsPrefsKey = 'arah_saved_posts';

/// Salvos, do mais recente para o mais antigo.
final savedPostsProvider =
    StateNotifierProvider<SavedPostsNotifier, List<SavedPost>>(
  (ref) => SavedPostsNotifier()..load(),
);

class SavedPostsNotifier extends StateNotifier<List<SavedPost>> {
  SavedPostsNotifier() : super(const []);

  Future<void> load() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final raw = prefs.getString(savedPostsPrefsKey);
      if (raw == null || !mounted) return;
      final list = jsonDecode(raw) as List;
      state = list.map(SavedPost.fromJson).whereType<SavedPost>().toList();
    } catch (_) {
      // Sem armazenamento ou conteúdo inválido: começa vazio.
    }
  }

  bool isSaved(String postId) => state.any((p) => p.postId == postId);

  Future<void> toggle(SavedPost post) async {
    state = isSaved(post.postId)
        ? state.where((p) => p.postId != post.postId).toList()
        : [post, ...state];
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(
        savedPostsPrefsKey,
        jsonEncode(state.map((p) => p.toJson()).toList()),
      );
    } catch (_) {
      // Sem armazenamento: o salvo vale até fechar o app.
    }
  }
}
