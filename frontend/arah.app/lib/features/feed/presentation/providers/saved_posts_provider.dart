import 'dart:convert';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../data/saved_posts_repository.dart';

/// Post guardado pelo botão "Salvar" do card. Fica no servidor (o mesmo em
/// qualquer aparelho) e numa cópia local, para abrir rápido e sem rede.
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

/// Chave dos salvos de um usuário: cada conta no aparelho tem a sua lista.
String savedPostsKeyFor(String ownerId) => '$savedPostsPrefsKey.$ownerId';

final savedPostsRepositoryProvider = Provider<SavedPostsRepository>(
  (ref) => SavedPostsRepository(client: ref.watch(bffClientProvider)),
);

/// Salvos do usuário logado, do mais recente para o mais antigo. Trocar de
/// conta recria a lista; sem usuário identificado, os salvos ficam só na
/// memória (nada é gravado sem dono).
final savedPostsProvider =
    StateNotifierProvider<SavedPostsNotifier, List<SavedPost>>(
  (ref) => SavedPostsNotifier(
    ref.watch(currentUserIdProvider),
    repository: () => ref.read(savedPostsRepositoryProvider),
  )..load(),
);

class SavedPostsNotifier extends StateNotifier<List<SavedPost>> {
  SavedPostsNotifier(this.ownerId, {this.repository}) : super(const []);

  final String? ownerId;

  /// Servidor; sem ele (ou sem rede), vale a cópia local.
  final SavedPostsRepository Function()? repository;

  bool get _hasOwner => ownerId != null && ownerId!.isNotEmpty;

  Future<void>? _loading;

  /// O que foi marcado (post) ou desmarcado (null) enquanto a carga corria:
  /// vale sobre o que veio do servidor e não sobe de novo na migração.
  final Map<String, SavedPost?> _touched = {};

  /// Mostra a cópia local na hora e depois acerta com o servidor. O que só
  /// existia no aparelho (de antes dos salvos no servidor) sobe uma vez.
  /// Chamadas simultâneas compartilham a mesma carga.
  Future<void> load() => _loading ??= _load().whenComplete(() {
        _loading = null;
        _touched.clear();
      });

  Future<void> _load() async {
    if (!_hasOwner) return;
    final local = await _readLocal();
    if (local.isNotEmpty && mounted && _touched.isEmpty) state = local;

    final repo = repository?.call();
    if (repo == null) return;
    try {
      final remote = await repo.list();
      final remoteIds = remote.map((p) => p.postId).toSet();
      final onlyLocal = local
          .where((p) => !remoteIds.contains(p.postId) && !_touched.containsKey(p.postId))
          .toList();
      final migrated = <SavedPost>[];
      for (final post in onlyLocal) {
        try {
          await repo.save(post.postId);
          migrated.add(post);
        } catch (_) {
          // Post que saiu do ar (404) fica de fora.
        }
      }
      if (!mounted) return;
      final merged = <String, SavedPost>{
        for (final p in [...remote, ...migrated]) p.postId: p,
      };
      _touched.forEach((id, post) {
        if (post == null) {
          merged.remove(id);
        } else {
          merged[id] = post;
        }
      });
      state = merged.values.toList()..sort((a, b) => b.savedAt.compareTo(a.savedAt));
      await _writeLocal();
    } catch (_) {
      // Sem rede: fica a cópia local.
    }
  }

  bool isSaved(String postId) => state.any((p) => p.postId == postId);

  /// Marca ou desmarca na hora; se o servidor recusar, volta como estava.
  Future<void> toggle(SavedPost post) async {
    final before = state;
    final saving = !isSaved(post.postId);
    if (_loading != null) _touched[post.postId] = saving ? post : null;
    state = saving
        ? [post, ...state]
        : state.where((p) => p.postId != post.postId).toList();
    if (!_hasOwner) return;
    await _writeLocal();

    final repo = repository?.call();
    if (repo == null) return;
    try {
      if (saving) {
        await repo.save(post.postId);
      } else {
        await repo.remove(post.postId);
      }
    } catch (_) {
      if (!mounted) return;
      if (_loading != null) _touched[post.postId] = saving ? null : post;
      state = before;
      await _writeLocal();
    }
  }

  Future<List<SavedPost>> _readLocal() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final raw = prefs.getString(savedPostsKeyFor(ownerId!));
      if (raw == null) return const [];
      final list = jsonDecode(raw) as List;
      return list.map(SavedPost.fromJson).whereType<SavedPost>().toList();
    } catch (_) {
      return const [];
    }
  }

  Future<void> _writeLocal() async {
    if (!_hasOwner) return;
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(
        savedPostsKeyFor(ownerId!),
        jsonEncode(state.map((p) => p.toJson()).toList()),
      );
    } catch (_) {
      // Sem armazenamento: o salvo vale até fechar o app.
    }
  }
}
