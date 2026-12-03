import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../data/models/connection_privacy.dart';
import '../../data/repositories/connections_repository.dart';

final connectionsRepositoryProvider = Provider<ConnectionsRepository>(
  (ref) => ConnectionsRepository(client: ref.watch(bffClientProvider)),
);

/// Privacidade das conexões do usuário: carrega da API e grava cada mudança.
final connectionPrivacyProvider = StateNotifierProvider.autoDispose<
    ConnectionPrivacyNotifier, AsyncValue<ConnectionPrivacy>>(
  (ref) => ConnectionPrivacyNotifier(ref.read(connectionsRepositoryProvider))
    ..load(),
);

class ConnectionPrivacyNotifier
    extends StateNotifier<AsyncValue<ConnectionPrivacy>> {
  ConnectionPrivacyNotifier(this._repository)
      : super(const AsyncValue.loading());

  final ConnectionsRepository _repository;

  /// Último valor confirmado pela API (para onde voltar se ela recusar).
  ConnectionPrivacy? _confirmed;

  /// O que o usuário escolheu por último e ainda falta gravar.
  ConnectionPrivacy? _wanted;

  /// Gravação em andamento: as escolhas seguintes esperam por ela.
  Future<void>? _saving;

  Future<void> load() async {
    state = const AsyncValue.loading();
    try {
      final privacy = await _repository.getPrivacy();
      _confirmed = privacy;
      if (mounted) state = AsyncValue.data(privacy);
    } catch (e, st) {
      if (mounted) state = AsyncValue.error(e, st);
    }
  }

  /// Mostra a escolha na hora e grava em fila: uma requisição por vez, sempre
  /// com a escolha mais recente, para uma resposta antiga não sobrescrever a
  /// nova. Se a API recusar, volta ao último valor confirmado e lança.
  ///
  /// Quem entra numa gravação já em andamento não recebe o erro dela: só quem
  /// abriu a fila avisa, uma vez por recusa.
  Future<void> update(ConnectionPrivacy next) {
    _wanted = next;
    if (mounted) state = AsyncValue.data(next);
    final running = _saving;
    if (running != null) return running.catchError((Object _) {});
    return _saving = _drain().whenComplete(() => _saving = null);
  }

  @override
  void dispose() {
    // Tela fechada: escolhas ainda na fila não são mais enviadas, para não
    // sobrescrever o que uma tela nova gravar depois.
    _wanted = null;
    super.dispose();
  }

  Future<void> _drain() async {
    while (_wanted != null && mounted) {
      final sending = _wanted!;
      _wanted = null;
      try {
        final saved = await _repository.updatePrivacy(sending);
        _confirmed = saved;
        // Só mostra a resposta se nada mais novo foi escolhido enquanto isso.
        if (_wanted == null && mounted) state = AsyncValue.data(saved);
      } catch (_) {
        _wanted = null;
        final back = _confirmed;
        if (mounted && back != null) state = AsyncValue.data(back);
        rethrow;
      }
    }
  }
}
