import 'dart:convert';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../data/safety_repository.dart';

final safetyRepositoryProvider = Provider<SafetyRepository>(
  (ref) => SafetyRepository(client: ref.watch(bffClientProvider)),
);

/// Pessoa bloqueada por este usuário.
class BlockedUser {
  const BlockedUser({required this.userId, required this.displayName});

  final String userId;
  final String displayName;

  Map<String, dynamic> toJson() => {'userId': userId, 'displayName': displayName};

  static BlockedUser? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['userId']?.toString() ?? '';
    if (id.isEmpty) return null;
    return BlockedUser(
      userId: id,
      displayName: json['displayName']?.toString() ?? '',
    );
  }
}

const blockedUsersPrefsKey = 'arah_blocked_users';

String blockedUsersKeyFor(String ownerId) => '$blockedUsersPrefsKey.$ownerId';

/// Bloqueios feitos neste aparelho. A API filtra o feed de quem foi bloqueado,
/// mas não lista os bloqueios; esta lista serve para esconder na hora o que já
/// está na tela e para desbloquear em Configurações.
final blockedUsersProvider =
    StateNotifierProvider<BlockedUsersNotifier, List<BlockedUser>>((ref) {
  return BlockedUsersNotifier(
    ownerId: ref.watch(currentUserIdProvider),
    repository: () => ref.read(safetyRepositoryProvider),
  )..load();
});

/// Ids bloqueados, para filtrar listas.
final blockedUserIdsProvider = Provider<Set<String>>(
  (ref) => ref.watch(blockedUsersProvider).map((u) => u.userId).toSet(),
);

class BlockedUsersNotifier extends StateNotifier<List<BlockedUser>> {
  BlockedUsersNotifier({required this.ownerId, required this.repository})
      : super(const []);

  final String? ownerId;
  final SafetyRepository Function() repository;

  /// Espelho de [state] que continua válido depois do dispose, para gravar o
  /// resultado de uma operação que terminou com a conta já trocada.
  List<BlockedUser> _current = const [];

  void _publish(List<BlockedUser> next) {
    _current = next;
    if (mounted) state = next;
  }

  Future<void> load() async {
    final owner = ownerId;
    if (owner == null || owner.isEmpty) return;
    try {
      final prefs = await SharedPreferences.getInstance();
      final raw = prefs.getString(blockedUsersKeyFor(owner));
      if (raw == null) return;
      final stored = (jsonDecode(raw) as List)
          .map(BlockedUser.fromJson)
          .whereType<BlockedUser>();
      // Junta com o que entrou enquanto lia (um bloqueio feito nesse meio-tempo
      // não pode sumir).
      final known = _current.map((u) => u.userId).toSet();
      _publish([..._current, ...stored.where((u) => !known.contains(u.userId))]);
    } catch (_) {
      // Sem armazenamento ou conteúdo inválido: começa vazio.
    }
  }

  bool isBlocked(String userId) => _current.any((u) => u.userId == userId);

  /// Bloqueia na API e registra aqui. Lança se a API recusar. Com a API de
  /// acordo, grava para a conta dona mesmo se o app já trocou de conta.
  Future<void> block(BlockedUser user) async {
    await repository().blockUser(user.userId);
    final next = [user, ..._current.where((u) => u.userId != user.userId)];
    _publish(next);
    await _persist(next);
  }

  /// Desbloqueia na API e tira daqui. Lança se a API recusar.
  Future<void> unblock(String userId) async {
    await repository().unblockUser(userId);
    final next = _current.where((u) => u.userId != userId).toList();
    _publish(next);
    await _persist(next);
  }

  Future<void> _persist(List<BlockedUser> list) async {
    final owner = ownerId;
    if (owner == null || owner.isEmpty) return;
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(
        blockedUsersKeyFor(owner),
        jsonEncode(list.map((u) => u.toJson()).toList()),
      );
    } catch (_) {
      // Sem armazenamento: o registro vale até fechar o app.
    }
  }
}
