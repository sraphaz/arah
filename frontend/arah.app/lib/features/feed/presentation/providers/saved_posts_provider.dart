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

/// Marca que os salvos antigos (só do aparelho) já subiram para a conta.
/// Depois disso, o servidor manda: o que sumiu dele foi tirado em outro aparelho.
String savedPostsMigratedKeyFor(String ownerId) => '$savedPostsPrefsKey.migrated.$ownerId';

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
    final local = await (_localRead = _readLocal());
    // O que foi marcado enquanto a cópia local carregava vale sobre ela.
    if (mounted) state = _withTouched(local);

    final repo = repository?.call();
    if (repo == null) return;
    try {
      final remote = await repo.list();
      final remoteIds = remote.map((p) => p.postId).toSet();
      final kept = <SavedPost>[];
      if (!await _isMigrated()) {
        // Primeira sincronização da conta neste aparelho: o que só estava aqui sobe.
        final onlyLocal = local
            .where((p) => !remoteIds.contains(p.postId) && !_touched.containsKey(p.postId))
            .toList();
        var allUp = true;
        for (final post in onlyLocal) {
          try {
            await repo.save(post.postId);
            kept.add(post);
          } on SavedPostUnavailableException {
            // Saiu do ar: não há o que guardar.
          } catch (_) {
            // Falha passageira: fica no aparelho e tenta de novo na próxima carga.
            kept.add(post);
            allUp = false;
          }
        }
        if (allUp) await _setMigrated();
      }
      if (!mounted) return;
      state = _withTouched([...remote, ...kept]);
      await _writeLocal();
    } catch (_) {
      // Sem rede: fica a cópia local.
    }
  }

  /// Leitura da cópia local da carga em curso; marcar espera por ela antes de
  /// gravar, para não sobrescrever o aparelho com uma lista ainda vazia.
  Future<List<SavedPost>>? _localRead;

  List<SavedPost> _withTouched(List<SavedPost> base) {
    final merged = <String, SavedPost>{for (final p in base) p.postId: p};
    _touched.forEach((id, post) {
      if (post == null) {
        merged.remove(id);
      } else {
        merged[id] = post;
      }
    });
    return merged.values.toList()..sort((a, b) => b.savedAt.compareTo(a.savedAt));
  }

  Future<bool> _isMigrated() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      return prefs.getBool(savedPostsMigratedKeyFor(ownerId!)) ?? false;
    } catch (_) {
      return false;
    }
  }

  Future<void> _setMigrated() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setBool(savedPostsMigratedKeyFor(ownerId!), true);
    } catch (_) {
      // Sem armazenamento: tenta marcar de novo na próxima carga.
    }
  }

  bool isSaved(String postId) => state.any((p) => p.postId == postId);

  /// Contador por post: só a última marcação de um post pode desfazer a si mesma.
  final Map<String, int> _ops = {};

  /// Marca ou desmarca na hora; se o servidor recusar, desfaz só essa marcação
  /// (as outras feitas no meio do caminho ficam como estão).
  Future<void> toggle(SavedPost post) async {
    final saving = !isSaved(post.postId);
    final op = (_ops[post.postId] ?? 0) + 1;
    _ops[post.postId] = op;
    if (_loading != null) _touched[post.postId] = saving ? post : null;
    _apply(post, saving: saving);
    if (!_hasOwner) return;
    final localRead = _localRead;
    if (localRead != null) await localRead;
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
      if (!mounted || _ops[post.postId] != op) return;
      if (_loading != null) _touched[post.postId] = saving ? null : post;
      _apply(post, saving: !saving);
      await _writeLocal();
    }
  }

  void _apply(SavedPost post, {required bool saving}) {
    final without = state.where((p) => p.postId != post.postId);
    state = saving
        ? ([post, ...without]..sort((a, b) => b.savedAt.compareTo(a.savedAt)))
        : without.toList();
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
