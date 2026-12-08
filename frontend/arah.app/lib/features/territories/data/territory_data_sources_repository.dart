import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Uma fonte de dados abertos do território (`territories/{id}/data-sources`).
class TerritoryDataSource {
  const TerritoryDataSource({
    required this.code,
    required this.name,
    required this.description,
    required this.kind,
    required this.license,
    required this.attribution,
    required this.available,
    required this.enabled,
    required this.canToggle,
    required this.refreshMinutes,
    required this.refreshIsDefault,
    required this.defaultRefreshMinutes,
    required this.minRefreshMinutes,
    required this.maxRefreshMinutes,
    this.lastRunAt,
    this.lastStatus,
    this.lastItemCount = 0,
  });

  final String code;
  final String name;
  final String description;

  /// Places, Reference, Alerts ou Knowledge.
  final String kind;
  final String license;
  final String attribution;

  /// Falso = ainda sem conector ("em breve").
  final bool available;
  final bool enabled;

  /// Falso nos alertas oficiais de risco para quem não é da administração.
  final bool canToggle;
  final int refreshMinutes;
  final bool refreshIsDefault;
  final int defaultRefreshMinutes;
  final int minRefreshMinutes;
  final int maxRefreshMinutes;
  final DateTime? lastRunAt;

  /// ok ou error.
  final String? lastStatus;
  final int lastItemCount;

  bool get failed => lastStatus == 'error';

  factory TerritoryDataSource.fromJson(Map<String, dynamic> json) {
    int asInt(Object? v) => v is num ? v.toInt() : int.tryParse('$v') ?? 0;
    DateTime? asDate(Object? v) => v is String ? DateTime.tryParse(v)?.toLocal() : null;
    return TerritoryDataSource(
      code: '${json['code'] ?? ''}',
      name: '${json['name'] ?? ''}',
      description: '${json['description'] ?? ''}',
      kind: '${json['kind'] ?? ''}',
      license: '${json['license'] ?? ''}',
      attribution: '${json['attribution'] ?? ''}',
      available: json['available'] == true,
      enabled: json['enabled'] == true,
      canToggle: json['canToggle'] != false,
      refreshMinutes: asInt(json['refreshMinutes']),
      refreshIsDefault: json['refreshIsDefault'] != false,
      defaultRefreshMinutes: asInt(json['defaultRefreshMinutes']),
      minRefreshMinutes: asInt(json['minRefreshMinutes']),
      maxRefreshMinutes: asInt(json['maxRefreshMinutes']),
      lastRunAt: asDate(json['lastRunAtUtc']),
      lastStatus: json['lastStatus'] as String?,
      lastItemCount: asInt(json['lastItemCount']),
    );
  }
}

/// Fontes de dados abertos que a curadoria liga, desliga e ajusta no território.
class TerritoryDataSourcesRepository {
  TerritoryDataSourcesRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  String _base(String territoryId) => '${Uri.encodeComponent(territoryId)}/data-sources';

  Future<List<TerritoryDataSource>> load(String territoryId) async {
    final response = await _client.get('territories', _base(territoryId));
    final data = response.data;
    final list = data is Map<String, dynamic> ? data['sources'] : null;
    if (list is! List) return const [];
    return list.whereType<Map<String, dynamic>>().map(TerritoryDataSource.fromJson).toList();
  }

  /// Liga/desliga ou muda a frequência (0 volta ao padrão). Devolve a fonte como ficou.
  Future<TerritoryDataSource> update(String territoryId, String code, {bool? enabled, int? refreshMinutes}) async {
    final response = await _client.patch(
      'territories',
      '${_base(territoryId)}/${Uri.encodeComponent(code)}',
      body: {
        if (enabled != null) 'enabled': enabled,
        if (refreshMinutes != null) 'refreshMinutes': refreshMinutes,
      },
    );
    return TerritoryDataSource.fromJson(response.data as Map<String, dynamic>);
  }

  /// Atualiza agora; lugares novos entram no mapa como sugestão.
  Future<TerritoryDataSource> runNow(String territoryId, String code) async {
    final response = await _client.post('territories', '${_base(territoryId)}/${Uri.encodeComponent(code)}/run');
    return TerritoryDataSource.fromJson(response.data as Map<String, dynamic>);
  }
}

final territoryDataSourcesRepositoryProvider = Provider<TerritoryDataSourcesRepository>(
  (ref) => TerritoryDataSourcesRepository(client: ref.watch(bffClientProvider)),
);

final territoryDataSourcesProvider = FutureProvider.autoDispose.family<List<TerritoryDataSource>, String>(
  (ref, territoryId) => ref.watch(territoryDataSourcesRepositoryProvider).load(territoryId),
);
