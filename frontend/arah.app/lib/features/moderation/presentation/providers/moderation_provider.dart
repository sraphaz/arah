import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../data/models/work_item.dart';
import '../../data/repositories/moderation_repository.dart';

enum ModerationTab { queue, cases, evidences }

class ModerationState {
  const ModerationState({
    this.items = const [],
    this.isLoading = false,
    this.error,
    this.tab = ModerationTab.queue,
    this.summaryItems,
  });

  final List<WorkItem> items;

  /// Todos os itens do território (sem o filtro da aba), para os números do
  /// topo não mudarem quando a aba muda. Nulo = ainda não carregado.
  final List<WorkItem>? summaryItems;
  final bool isLoading;
  final Object? error;
  final ModerationTab tab;

  ModerationState copyWith({
    List<WorkItem>? items,
    bool? isLoading,
    Object? error,
    ModerationTab? tab,
    List<WorkItem>? summaryItems,
  }) {
    return ModerationState(
      items: items ?? this.items,
      isLoading: isLoading ?? this.isLoading,
      error: error,
      tab: tab ?? this.tab,
      summaryItems: summaryItems ?? this.summaryItems,
    );
  }
}

class ModerationNotifier extends StateNotifier<ModerationState> {
  ModerationNotifier(this._ref) : super(const ModerationState()) {
    refresh();
  }

  final Ref _ref;

  ModerationRepository get _repo => ModerationRepository(client: _ref.read(bffClientProvider));

  void setTab(ModerationTab tab) {
    state = state.copyWith(tab: tab);
    refresh();
  }

  Future<void> refresh() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      state = const ModerationState();
      return;
    }
    state = state.copyWith(items: state.items, isLoading: true, error: null);
    try {
      final type = switch (state.tab) {
        ModerationTab.queue => null,
        ModerationTab.cases => 'MODERATIONCASE',
        ModerationTab.evidences => 'RESIDENCYVERIFICATION',
      };
      // Casos e Evidências mostram só o que espera decisão (PENDING ou
      // REQUIRESHUMANREVIEW): filtra aqui, já que a API filtra um status só.
      final fetched = await _repo.listWorkItems(territoryId, type: type);
      final items = state.tab == ModerationTab.queue
          ? fetched
          : fetched.where((i) => i.isPending).toList();
      // Números do topo: sempre sobre todos os itens do território.
      var summary = state.tab == ModerationTab.queue ? fetched : state.summaryItems;
      if (summary == null) {
        try {
          summary = await _repo.listWorkItems(territoryId);
        } catch (_) {
          summary = null;
        }
      }
      state = state.copyWith(items: items, isLoading: false, summaryItems: summary);
    } catch (e) {
      state = state.copyWith(error: e, isLoading: false);
    }
  }

  Future<void> decideItem(WorkItem item, String outcome, {String? notes}) async {
    final territoryId = _requireTerritoryId();
    if (item.isModerationCase) {
      await _repo.decideModerationCase(
        territoryId: territoryId,
        workItemId: item.id,
        outcome: outcome,
        notes: notes,
      );
    } else if (item.isResidencyVerification) {
      await _repo.decideResidencyVerification(
        territoryId: territoryId,
        workItemId: item.id,
        outcome: outcome,
        notes: notes,
      );
    } else if (item.isTerritoryProposal) {
      await _repo.decideTerritoryProposal(
        territoryId: territoryId,
        workItemId: item.id,
        outcome: outcome,
        notes: notes,
      );
    }
    await refresh();
  }

  /// Decide um sinal externo (aprovar publica no território).
  Future<void> decideSignal(
    WorkItem item, {
    required String outcome,
    String? notes,
    String? title,
    String? summary,
    String? severity,
    DateTime? validUntilUtc,
  }) async {
    await _repo.decideSignalReview(
      territoryId: _requireTerritoryId(),
      workItemId: item.id,
      outcome: outcome,
      notes: notes,
      title: title,
      summary: summary,
      severity: severity,
      validUntilUtc: validUntilUtc,
    );
    await refresh();
  }

  Future<int> downloadEvidence(WorkItem item) async {
    final territoryId = _requireTerritoryId();
    final evidenceId = item.evidenceId;
    if (evidenceId == null || evidenceId.isEmpty) {
      throw StateError('Evidência não encontrada no item.');
    }
    final bytes = await _repo.downloadEvidence(territoryId: territoryId, evidenceId: evidenceId);
    return bytes.length;
  }

  String _requireTerritoryId() {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      throw StateError('Território não selecionado');
    }
    return territoryId;
  }
}

final moderationProvider =
    StateNotifierProvider.autoDispose<ModerationNotifier, ModerationState>((ref) {
  return ModerationNotifier(ref);
});
