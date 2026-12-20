import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Um número da visão. `value` nulo: a fonte não respondeu (indisponível, nunca zero inventado).
class InsightIndicator {
  const InsightIndicator({required this.key, required this.value, required this.capped});

  final String key;
  final int? value;

  /// A leitura tem limite: há pelo menos esse número.
  final bool capped;
}

class InsightDimension {
  const InsightDimension({required this.key, required this.indicators});

  /// economy | community | nature | governance
  final String key;
  final List<InsightIndicator> indicators;
}

class InsightReference {
  const InsightReference({required this.kind, required this.id, required this.title});

  /// Demand | Project | Alert | Voting
  final String kind;
  final String id;
  final String title;

  static InsightReference? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return InsightReference(kind: json['kind']?.toString() ?? '', id: id, title: json['title']?.toString() ?? '');
  }
}

class TerritoryInsight {
  const TerritoryInsight({
    required this.rule,
    required this.dimension,
    required this.confidence,
    required this.facts,
    required this.evidence,
    required this.action,
    this.limitation,
    this.actionTarget,
    this.key = '',
  });

  /// Chave estável para dispensar a sugestão.
  final String key;

  /// similar-needs | need-meets-offer | project-needs-help | alerts-call-for-care | open-decision | pending-project-approval
  final String rule;
  final String dimension;

  /// high | medium
  final String confidence;
  final String? limitation;
  final Map<String, String> facts;
  final List<InsightReference> evidence;

  /// create_group_buy | create_project | answer_demand | contribute_project | join_voting | decide_project
  final String action;
  final InsightReference? actionTarget;

  String fact(String key) => facts[key] ?? '';
}

class TerritoryInsights {
  const TerritoryInsights({required this.generatedAt, required this.dimensions, required this.insights});

  final DateTime generatedAt;
  final List<InsightDimension> dimensions;
  final List<TerritoryInsight> insights;

  static TerritoryInsights fromJson(Object? json) {
    final map = json is Map<String, dynamic> ? json : const <String, dynamic>{};
    final dimensions = (map['dimensions'] is List ? map['dimensions'] as List : const [])
        .whereType<Map<String, dynamic>>()
        .map((d) => InsightDimension(
              key: d['key']?.toString() ?? '',
              indicators: (d['indicators'] is List ? d['indicators'] as List : const [])
                  .whereType<Map<String, dynamic>>()
                  .map((i) => InsightIndicator(
                        key: i['key']?.toString() ?? '',
                        value: (i['value'] as num?)?.toInt(),
                        capped: i['capped'] == true,
                      ))
                  .toList(),
            ))
        .toList();
    final insights = (map['insights'] is List ? map['insights'] as List : const [])
        .whereType<Map<String, dynamic>>()
        .map((i) {
          final facts = i['facts'] is Map ? (i['facts'] as Map).map((k, v) => MapEntry(k.toString(), v?.toString() ?? '')) : <String, String>{};
          final limitation = i['limitation']?.toString();
          return TerritoryInsight(
            rule: i['rule']?.toString() ?? '',
            dimension: i['dimension']?.toString() ?? '',
            confidence: i['confidence']?.toString() ?? 'medium',
            limitation: limitation == null || limitation.isEmpty ? null : limitation,
            facts: facts,
            evidence: (i['evidence'] is List ? i['evidence'] as List : const [])
                .map(InsightReference.fromJson)
                .whereType<InsightReference>()
                .toList(),
            action: i['action']?.toString() ?? '',
            actionTarget: InsightReference.fromJson(i['actionTarget']),
            key: i['key']?.toString() ?? '',
          );
        })
        .toList();
    return TerritoryInsights(
      generatedAt: DateTime.tryParse(map['generatedAtUtc']?.toString() ?? '') ?? DateTime.now().toUtc(),
      dimensions: dimensions,
      insights: insights,
    );
  }
}

/// Regras de sugestão do território: regra → ligada.
class InsightRules {
  const InsightRules({required this.rules, required this.canEdit});

  final Map<String, bool> rules;
  final bool canEdit;
}

/// Insights do território (jornada `territories` → api/v1/territories/{id}/insights).
class InsightsRepository {
  InsightsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<TerritoryInsights> get(String territoryId) async {
    final response = await _client.get('territories', '${Uri.encodeComponent(territoryId)}/insights');
    return TerritoryInsights.fromJson(response.data);
  }

  /// Dispensa a sugestão para mim (ela não volta).
  Future<void> dismiss(String territoryId, String key) async {
    await _client.post('territories', '${Uri.encodeComponent(territoryId)}/insights/dismiss', body: {'key': key});
  }

  /// Regras do território (ligadas ou não) e se eu posso mudar.
  Future<InsightRules> rules(String territoryId) async {
    final response = await _client.get('territories', '${Uri.encodeComponent(territoryId)}/insights/rules');
    final data = response.data is Map<String, dynamic> ? response.data as Map<String, dynamic> : const <String, dynamic>{};
    final list = data['rules'] is List ? data['rules'] as List : const [];
    return InsightRules(
      canEdit: data['canEdit'] == true,
      rules: {
        for (final r in list.whereType<Map<String, dynamic>>())
          if ((r['rule']?.toString() ?? '').isNotEmpty) r['rule'].toString(): r['enabled'] == true,
      },
    );
  }

  Future<void> setRule(String territoryId, String rule, {required bool enabled}) async {
    await _client.put('territories', '${Uri.encodeComponent(territoryId)}/insights/rules/${Uri.encodeComponent(rule)}',
        body: {'enabled': enabled});
  }

  /// Se quem pede pode criar a demonstração do Rio do Peixe (administração).
  Future<bool> canRunCycleDemo(String territoryId) async {
    final response = await _client.get('territories', '${Uri.encodeComponent(territoryId)}/cycle-demo');
    final data = response.data;
    return data is Map<String, dynamic> && data['canRun'] == true;
  }

  /// Cria o cenário; devolve `Done` ou `AlreadyThere`.
  Future<String> runCycleDemo(String territoryId) async {
    final response = await _client.post('territories', '${Uri.encodeComponent(territoryId)}/cycle-demo');
    final data = response.data;
    return data is Map<String, dynamic> ? data['status']?.toString() ?? '' : '';
  }
}

final insightsRepositoryProvider = Provider<InsightsRepository>(
  (ref) => InsightsRepository(client: ref.watch(bffClientProvider)),
);

final territoryInsightsProvider = FutureProvider.autoDispose.family<TerritoryInsights, String>(
  (ref, territoryId) => ref.watch(insightsRepositoryProvider).get(territoryId),
);

/// Administração vê o botão da demonstração; erro (sem login, rede) vira "não".
final canRunCycleDemoProvider = FutureProvider.autoDispose.family<bool, String>((ref, territoryId) async {
  try {
    return await ref.watch(insightsRepositoryProvider).canRunCycleDemo(territoryId);
  } catch (_) {
    return false;
  }
});

final insightRulesProvider = FutureProvider.autoDispose.family<InsightRules?, String>((ref, territoryId) async {
  try {
    return await ref.watch(insightsRepositoryProvider).rules(territoryId);
  } catch (_) {
    return null;
  }
});
