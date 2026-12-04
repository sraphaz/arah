import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../data/models/residency_request.dart';
import '../../data/repositories/residency_requests_repository.dart';

final residencyRequestsRepositoryProvider = Provider<ResidencyRequestsRepository>(
  (ref) => ResidencyRequestsRepository(client: ref.watch(bffClientProvider)),
);

class ResidencyRequestsState {
  const ResidencyRequestsState({
    this.items = const [],
    this.isLoading = false,
    this.error,
    this.busyIds = const {},
  });

  final List<ResidencyRequest> items;
  final bool isLoading;
  final Object? error;

  /// Pedidos com aprovar/recusar em andamento.
  final Set<String> busyIds;

  ResidencyRequestsState copyWith({
    List<ResidencyRequest>? items,
    bool? isLoading,
    Object? error,
    Set<String>? busyIds,
  }) =>
      ResidencyRequestsState(
        items: items ?? this.items,
        isLoading: isLoading ?? false,
        error: error,
        busyIds: busyIds ?? this.busyIds,
      );
}

class ResidencyRequestsNotifier extends StateNotifier<ResidencyRequestsState> {
  ResidencyRequestsNotifier(this._ref, {Duration poll = const Duration(minutes: 2)})
      : super(const ResidencyRequestsState()) {
    refresh();
    // O Perfil fica vivo na MainShell: sem isto, um pedido que chegasse depois
    // da primeira carga só apareceria ao reabrir o app.
    _poll = Timer.periodic(poll, (_) => refresh());
  }

  final Ref _ref;
  Timer? _poll;

  @override
  void dispose() {
    _poll?.cancel();
    super.dispose();
  }

  ResidencyRequestsRepository get _repo => _ref.read(residencyRequestsRepositoryProvider);

  Future<void> refresh() async {
    final me = _ref.read(currentUserIdProvider);
    if (me == null || me.isEmpty) {
      state = const ResidencyRequestsState();
      return;
    }
    state = state.copyWith(isLoading: true);
    try {
      final items = await _repo.listIncoming();
      if (mounted) state = state.copyWith(items: items);
    } catch (e) {
      if (mounted) state = state.copyWith(error: e);
    }
  }

  /// Aprova ou recusa; o pedido sai da lista quando a API confirma.
  Future<void> decide(ResidencyRequest request, {required bool approve}) async {
    state = state.copyWith(busyIds: {...state.busyIds, request.id});
    try {
      if (approve) {
        await _repo.approve(request.id);
      } else {
        await _repo.reject(request.id);
      }
      if (!mounted) return;
      state = state.copyWith(
        items: state.items.where((r) => r.id != request.id).toList(),
        busyIds: {...state.busyIds}..remove(request.id),
      );
    } on AlreadyDecidedException {
      // Outra pessoa respondeu antes: o pedido sai da lista.
      if (mounted) {
        state = state.copyWith(
          items: state.items.where((r) => r.id != request.id).toList(),
          busyIds: {...state.busyIds}..remove(request.id),
        );
      }
      rethrow;
    } catch (_) {
      if (mounted) {
        state = state.copyWith(busyIds: {...state.busyIds}..remove(request.id));
      }
      rethrow;
    }
  }
}

/// Pedidos para morar que chegaram para mim.
final residencyRequestsProvider =
    StateNotifierProvider.autoDispose<ResidencyRequestsNotifier, ResidencyRequestsState>(
  (ref) {
    ref.watch(currentUserIdProvider);
    return ResidencyRequestsNotifier(ref);
  },
);

/// Quantos pedidos esperam resposta (para os atalhos da Gestão e do Perfil).
final pendingResidencyRequestsCountProvider = Provider.autoDispose<int>(
  (ref) => ref.watch(residencyRequestsProvider).items.length,
);
