import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Algo que espera a decisão da curadoria: um lugar sugerido no mapa ou um alerta.
class PendingValidation {
  const PendingValidation({
    required this.id,
    required this.kind,
    required this.title,
    required this.detail,
    required this.createdAtUtc,
    this.confirmations = 0,
  });

  final String id;
  final PendingKind kind;
  final String title;

  /// Categoria do lugar ou descrição do alerta.
  final String detail;
  final DateTime createdAtUtc;

  /// Quantos moradores disseram "esse lugar existe" (só lugares).
  final int confirmations;
}

enum PendingKind { place, alert }

/// Fila de validação da curadoria: lugares sugeridos e alertas pendentes do território.
class CurationRepository {
  CurationRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<List<PendingValidation>> pendingPlaces(String territoryId) async {
    final response = await _client.get('map', 'entities', queryParameters: {'territoryId': territoryId});
    final data = response.data;
    if (data is! List) return const [];
    return data
        .whereType<Map<String, dynamic>>()
        .where((e) => e['status']?.toString().toUpperCase() == 'SUGGESTED')
        .map((e) => PendingValidation(
              id: e['id']?.toString() ?? '',
              kind: PendingKind.place,
              title: e['name']?.toString() ?? '',
              detail: e['category']?.toString() ?? '',
              createdAtUtc: _date(e['createdAtUtc']),
              confirmations: (e['confirmationCount'] as num?)?.toInt() ?? 0,
            ))
        .toList();
  }

  Future<List<PendingValidation>> pendingAlerts(String territoryId) async {
    final response = await _client.get('alerts', '', queryParameters: {'territoryId': territoryId});
    final data = response.data;
    if (data is! List) return const [];
    return data
        .whereType<Map<String, dynamic>>()
        .where((e) => e['status']?.toString().toUpperCase() == 'PENDING')
        .map((e) => PendingValidation(
              id: e['id']?.toString() ?? '',
              kind: PendingKind.alert,
              title: e['title']?.toString() ?? '',
              detail: e['description']?.toString() ?? '',
              createdAtUtc: _date(e['createdAtUtc']),
            ))
        .toList();
  }

  /// Aprovar um lugar o torna oficial e visível para todos; recusar tira do mapa.
  /// Aprovar um alerta o publica no feed (se o território tiver alertas no feed ligados).
  Future<void> decide(String territoryId, PendingValidation item, {required bool approve}) async {
    final status = approve ? 'Validated' : 'Rejected';
    final query = 'territoryId=${Uri.encodeQueryComponent(territoryId)}';
    final id = Uri.encodeComponent(item.id);
    switch (item.kind) {
      case PendingKind.place:
        await _client.patch('map', 'entities/$id/validation?$query', body: {'status': status});
      case PendingKind.alert:
        await _client.patch('alerts', '$id/validation?$query', body: {'status': status});
    }
  }

  static DateTime _date(Object? raw) => DateTime.tryParse(raw?.toString() ?? '') ?? DateTime.now().toUtc();
}

final curationRepositoryProvider = Provider<CurationRepository>(
  (ref) => CurationRepository(client: ref.watch(bffClientProvider)),
);

/// Tudo que espera validação no território, lugares primeiro e depois alertas, do mais antigo ao mais novo.
final pendingValidationsProvider = FutureProvider.autoDispose.family<List<PendingValidation>, String>((ref, territoryId) async {
  final repo = ref.watch(curationRepositoryProvider);
  final places = await repo.pendingPlaces(territoryId);
  final alerts = await repo.pendingAlerts(territoryId);
  int byDate(PendingValidation a, PendingValidation b) => a.createdAtUtc.compareTo(b.createdAtUtc);
  return [...places..sort(byDate), ...alerts..sort(byDate)];
});
