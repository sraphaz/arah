import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../data/models/alert_item.dart';
import '../../data/models/official_alert.dart';
import '../../data/repositories/alerts_repository.dart';

class AlertsState {
  const AlertsState({
    this.items = const [],
    this.isLoading = false,
    this.error,
  });

  final List<AlertItem> items;
  final bool isLoading;
  final Object? error;
}

class AlertsNotifier extends StateNotifier<AlertsState> {
  AlertsNotifier(this._ref) : super(const AlertsState()) {
    refresh();
  }

  final Ref _ref;

  AlertsRepository get _repository => AlertsRepository(client: _ref.read(bffClientProvider));

  Future<void> refresh() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      state = const AlertsState();
      return;
    }

    state = AlertsState(items: state.items, isLoading: true, error: null);
    try {
      final items = await _repository.listAlerts(territoryId: territoryId);
      state = AlertsState(items: items);
    } catch (e) {
      state = AlertsState(error: e);
    }
  }

  Future<void> createAlert({required String title, required String description}) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return;
    await _repository.createAlert(
      territoryId: territoryId,
      title: title,
      description: description,
    );
    await refresh();
  }
}

final alertsProvider = StateNotifierProvider.autoDispose<AlertsNotifier, AlertsState>((ref) {
  return AlertsNotifier(ref);
});

final alertsRepositoryProvider = Provider<AlertsRepository>((ref) {
  return AlertsRepository(client: ref.watch(bffClientProvider));
});

/// De quanto em quanto tempo os alertas oficiais são lidos de novo com o app aberto.
const officialAlertsRefresh = Duration(minutes: 5);

/// A última leitura que deu certo em cada território: se a próxima falha, os prazos dela continuam valendo.
final _lastOfficialAlertsProvider = Provider.family<ValueNotifier<OfficialAlerts?>, String>((ref, _) {
  final last = ValueNotifier<OfficialAlerts?>(null);
  ref.onDispose(last.dispose);
  return last;
});

/// Alertas oficiais em vigor: a mesma leitura para o feed, a tela Alertas e Meu Território. As abas ficam
/// vivas no shell, então a leitura se renova sozinha: aviso novo entra e vencido sai sem reabrir o app.
final officialAlertsProvider = FutureProvider.autoDispose.family<OfficialAlerts, String>((ref, territoryId) async {
  var timer = Timer(officialAlertsRefresh, ref.invalidateSelf);
  var disposed = false;
  ref.onDispose(() {
    disposed = true;
    timer.cancel();
  });
  final last = ref.watch(_lastOfficialAlertsProvider(territoryId));
  try {
    final alerts = await ref.watch(alertsRepositoryProvider).listOfficial(territoryId);
    if (!disposed) last.value = alerts;
    return alerts;
  } finally {
    // Um alerta que vence antes da próxima leitura sai da tela na hora, não minutos depois, também se esta falhou.
    if (!disposed) {
      final left = last.value?.nextExpiry?.difference(DateTime.now());
      if (left != null && left < officialAlertsRefresh) {
        timer.cancel();
        timer = Timer(left + const Duration(seconds: 1), ref.invalidateSelf);
      }
    }
  }
});
