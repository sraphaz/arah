import '../../../core/network/bff_client.dart';

/// Números do território nos últimos 30 dias (membros são o total).
class TerritoryMetrics {
  const TerritoryMetrics({
    this.members = 0,
    this.newMembers = 0,
    this.posts = 0,
    this.events = 0,
    this.salesCount = 0,
    this.salesAmount = 0,
  });

  final int members;
  final int newMembers;
  final int posts;
  final int events;
  final int salesCount;
  final double salesAmount;

  static TerritoryMetrics fromJson(Object? json) {
    if (json is! Map) return const TerritoryMetrics();
    int n(String key) => (json[key] as num?)?.toInt() ?? 0;
    return TerritoryMetrics(
      members: n('totalMembers'),
      newMembers: n('newMembersLast30Days'),
      posts: n('totalPosts'),
      events: n('totalEvents'),
      salesCount: n('totalSalesCount'),
      salesAmount: (json['totalSalesAmount'] as num?)?.toDouble() ?? 0,
    );
  }
}

/// GET analytics/territories/{id}/stats pela jornada `analytics` do BFF.
class TerritoryMetricsRepository {
  TerritoryMetricsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// Período: de [since] até agora. Sem o fim explícito, a API contaria também
  /// os eventos marcados para o futuro.
  Future<TerritoryMetrics> load(String territoryId, {required DateTime since, DateTime? until}) async {
    final day = DateTime.utc(since.year, since.month, since.day);
    final end = (until ?? DateTime.now()).toUtc();
    final response = await _client.get(
      'analytics',
      'territories/${Uri.encodeComponent(territoryId)}/stats',
      queryParameters: {'fromUtc': day.toIso8601String(), 'toUtc': end.toIso8601String()},
    );
    return TerritoryMetrics.fromJson(response.data);
  }
}
