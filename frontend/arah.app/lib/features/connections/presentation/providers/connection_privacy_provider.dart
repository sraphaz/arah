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

  Future<void> load() async {
    state = const AsyncValue.loading();
    try {
      final privacy = await _repository.getPrivacy();
      if (mounted) state = AsyncValue.data(privacy);
    } catch (e, st) {
      if (mounted) state = AsyncValue.error(e, st);
    }
  }

  /// Mostra a mudança na hora e grava; se a API recusar, volta e lança.
  Future<void> update(ConnectionPrivacy next) async {
    final before = state.valueOrNull;
    state = AsyncValue.data(next);
    try {
      final saved = await _repository.updatePrivacy(next);
      if (mounted) state = AsyncValue.data(saved);
    } catch (_) {
      if (mounted && before != null) state = AsyncValue.data(before);
      rethrow;
    }
  }
}
