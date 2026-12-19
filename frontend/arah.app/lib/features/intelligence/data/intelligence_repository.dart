import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Um registro da linha do tempo do alerta (só acrescenta).
class AlertTimelineEntry {
  const AlertTimelineEntry({required this.kind, required this.text, required this.createdAt});

  factory AlertTimelineEntry.fromJson(Map<String, dynamic> json) => AlertTimelineEntry(
        kind: json['kind']?.toString() ?? '',
        text: json['text']?.toString() ?? '',
        createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '')?.toLocal() ?? DateTime.now(),
      );

  /// Published, Update, Resolved ou Expired.
  final String kind;
  final String text;
  final DateTime createdAt;
}

/// Onde o alerta vale (retângulo), para o mapa.
class AlertArea {
  const AlertArea({required this.west, required this.south, required this.east, required this.north});

  static AlertArea? fromJson(Object? json) {
    if (json is! Map) return null;
    double? d(String k) => (json[k] as num?)?.toDouble();
    final w = d('west'), s = d('south'), e = d('east'), n = d('north');
    if (w == null || s == null || e == null || n == null) return null;
    return AlertArea(west: w, south: s, east: e, north: n);
  }

  final double west;
  final double south;
  final double east;
  final double north;

  double get centerLatitude => (south + north) / 2;
  double get centerLongitude => (west + east) / 2;
}

/// Alerta da inteligência territorial: sempre com o bloco de fonte.
class TerritorialAlert {
  const TerritorialAlert({
    required this.id,
    required this.title,
    required this.severity,
    required this.status,
    required this.sourceBlock,
    this.postId,
    this.summary,
    this.sourceUrl,
    this.autoPublished = false,
    this.validUntil,
    this.timeline = const [],
    this.viewerCanUpdate = false,
    this.area,
  });

  factory TerritorialAlert.fromJson(Map<String, dynamic> json) => TerritorialAlert(
        id: json['id']?.toString() ?? '',
        postId: json['postId']?.toString(),
        title: json['title']?.toString() ?? '',
        summary: json['summary']?.toString(),
        severity: json['severity']?.toString() ?? 'info',
        status: json['status']?.toString() ?? 'active',
        sourceBlock: json['sourceBlock']?.toString() ?? '',
        sourceUrl: json['sourceUrl']?.toString(),
        autoPublished: json['autoPublished'] == true,
        validUntil: DateTime.tryParse(json['validUntilUtc']?.toString() ?? '')?.toLocal(),
        timeline: (json['timeline'] as List? ?? const [])
            .whereType<Map<String, dynamic>>()
            .map(AlertTimelineEntry.fromJson)
            .toList(),
        viewerCanUpdate: json['viewerCanUpdate'] == true,
        area: AlertArea.fromJson(json['area']),
      );

  /// Onde vale (null se o sinal não trouxe área).
  final AlertArea? area;

  final String id;
  final String? postId;

  /// A API diz se quem vê é da curadoria do território (mesma regra de quem pode atualizar).
  final bool viewerCanUpdate;
  final String title;
  final String? summary;
  final String severity;

  /// active ou ended.
  final String status;
  final String sourceBlock;
  final String? sourceUrl;
  final bool autoPublished;
  final DateTime? validUntil;
  final List<AlertTimelineEntry> timeline;

  bool get isActive => status == 'active';
}

class IntelligenceRepository {
  IntelligenceRepository(this._client);

  final BffClient _client;

  Future<List<TerritorialAlert>> list(String territoryId) async {
    final response = await _client.get('intelligence', '$territoryId/intelligence/alerts');
    final data = response.data;
    if (data is! List) return const [];
    return data.whereType<Map<String, dynamic>>().map(TerritorialAlert.fromJson).toList();
  }

  Future<TerritorialAlert> get(String territoryId, String alertId) async {
    final response = await _client.get('intelligence', '$territoryId/intelligence/alerts/$alertId');
    final data = response.data;
    if (data is! Map<String, dynamic>) throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    return TerritorialAlert.fromJson(data);
  }

  /// O alerta de um post do feed, direto pela API (não depende da lista dos recentes).
  Future<TerritorialAlert?> byPost(String territoryId, String postId) async {
    try {
      final response = await _client.get('intelligence', '$territoryId/intelligence/alerts/by-post/$postId');
      final data = response.data;
      return data is Map<String, dynamic> ? TerritorialAlert.fromJson(data) : null;
    } on ApiException catch (e) {
      if (e.statusCode == 404) return null;
      rethrow;
    }
  }

  /// Curadoria acrescenta uma atualização; [resolved] encerra o alerta.
  Future<void> addUpdate(String territoryId, String alertId, String text, {bool resolved = false}) async {
    await _client.post('intelligence', '$territoryId/intelligence/alerts/$alertId/updates',
        body: {'text': text, 'resolved': resolved});
  }
}

final intelligenceRepositoryProvider =
    Provider<IntelligenceRepository>((ref) => IntelligenceRepository(ref.watch(bffClientProvider)));

/// Alertas verificados do território (ativos e encerrados). O feed usa para montar o cartão do alerta.
final territoryIntelligenceAlertsProvider = FutureProvider.autoDispose.family<List<TerritorialAlert>, String>(
    (ref, territoryId) => ref.watch(intelligenceRepositoryProvider).list(territoryId));
