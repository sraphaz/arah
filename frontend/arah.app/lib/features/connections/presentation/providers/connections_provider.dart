import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../data/models/connection_item.dart';
import '../../data/models/connection_user.dart';
import '../../data/repositories/connections_repository.dart';
import 'connection_privacy_provider.dart';

class ConnectionsState {
  const ConnectionsState({
    this.accepted = const [],
    this.incoming = const [],
    this.outgoing = const [],
    this.isLoading = false,
    this.error,
  });

  /// Conexões aceitas.
  final List<ConnectionItem> accepted;

  /// Pedidos que chegaram e esperam resposta.
  final List<ConnectionItem> incoming;

  /// Pedidos enviados ainda sem resposta (dá para cancelar).
  final List<ConnectionItem> outgoing;
  final bool isLoading;
  final Object? error;

  bool get isEmpty => accepted.isEmpty && incoming.isEmpty && outgoing.isEmpty;
}

class ConnectionsNotifier extends StateNotifier<ConnectionsState> {
  ConnectionsNotifier(this._ref) : super(const ConnectionsState()) {
    refresh();
  }

  final Ref _ref;

  ConnectionsRepository get _repository => _ref.read(connectionsRepositoryProvider);

  Future<void> refresh() async {
    state = ConnectionsState(
      accepted: state.accepted,
      incoming: state.incoming,
      outgoing: state.outgoing,
      isLoading: true,
    );
    try {
      // Conexões são da pessoa, não do território: lista todas (aceitas e pendentes).
      final items = await _repository.listConnections();
      final me = _ref.read(currentUserIdProvider);
      int byName(ConnectionItem a, ConnectionItem b) =>
          (a.otherDisplayName ?? '').toLowerCase().compareTo((b.otherDisplayName ?? '').toLowerCase());
      int newest(ConnectionItem a, ConnectionItem b) =>
          (b.requestedAt ?? DateTime(0)).compareTo(a.requestedAt ?? DateTime(0));
      bool incomingFor(ConnectionItem c) =>
          c.direction != null ? c.isIncoming : c.targetUserId == me;
      state = ConnectionsState(
        accepted: items.where((c) => c.isAccepted).toList()..sort(byName),
        incoming: items.where((c) => c.isPending && incomingFor(c)).toList()..sort(newest),
        outgoing: items.where((c) => c.isPending && !incomingFor(c)).toList()..sort(newest),
      );
    } catch (e) {
      state = ConnectionsState(error: e);
    }
  }

  Future<void> accept(String connectionId) async {
    await _repository.accept(connectionId);
    await refresh();
  }

  Future<void> reject(String connectionId) async {
    await _repository.reject(connectionId);
    await refresh();
  }

  /// Desfaz uma conexão aceita ou cancela um pedido enviado (mesmo endpoint).
  Future<void> remove(String connectionId) async {
    await _repository.remove(connectionId);
    await refresh();
  }

  Future<List<ConnectionUser>> searchUsers(String query) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    return _repository.searchUsers(query: query, territoryId: territoryId);
  }

  Future<List<ConnectionUser>> getSuggestions() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    return _repository.getSuggestions(territoryId: territoryId);
  }

  Future<void> sendRequest(String targetUserId) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    await _repository.sendRequest(targetUserId: targetUserId, territoryId: territoryId);
    await refresh();
  }
}

final connectionsProvider =
    StateNotifierProvider.autoDispose<ConnectionsNotifier, ConnectionsState>((ref) {
  return ConnectionsNotifier(ref);
});
