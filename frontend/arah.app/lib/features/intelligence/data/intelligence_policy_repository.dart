import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Categoria do catálogo da política (TI-202).
class IntelligenceCategory {
  const IntelligenceCategory({required this.key, this.onByDefault = false, this.neverAutoPublish = false});

  factory IntelligenceCategory.fromJson(Map<String, dynamic> json) => IntelligenceCategory(
        key: json['key']?.toString() ?? '',
        onByDefault: json['onByDefault'] == true,
        neverAutoPublish: json['neverAutoPublish'] == true,
      );

  final String key;
  final bool onByDefault;

  /// Sensível (deslocamento, saúde, notícias...): nunca publica sem revisão humana.
  final bool neverAutoPublish;
}

/// Uma mudança da política: quando, e o antes e o depois.
class IntelligencePolicyChange {
  const IntelligencePolicyChange({required this.changedAt, required this.before, required this.after});

  factory IntelligencePolicyChange.fromJson(Map<String, dynamic> json) => IntelligencePolicyChange(
        changedAt: DateTime.tryParse(json['changedAtUtc']?.toString() ?? '')?.toLocal() ?? DateTime.now(),
        before: json['before'] is Map<String, dynamic> ? json['before'] as Map<String, dynamic> : const {},
        after: json['after'] is Map<String, dynamic> ? json['after'] as Map<String, dynamic> : const {},
      );

  final DateTime changedAt;
  final Map<String, dynamic> before;
  final Map<String, dynamic> after;
}

/// Política de inteligência do território: o que entra na fila, o prazo, quem é avisado e o que publica sozinho.
class IntelligencePolicy {
  const IntelligencePolicy({
    required this.enabledCategories,
    required this.reviewThreshold,
    required this.reviewSlaMinutes,
    required this.minNotifySeverity,
    required this.autoPublishCategories,
    this.isDefault = true,
    this.updatedAt,
    this.categories = const [],
    this.severities = const ['info', 'watch', 'warning', 'emergency'],
    this.minSlaMinutes = 15,
    this.maxSlaMinutes = 1440,
    this.viewerCanEdit = false,
    this.viewerCanRunScenario = false,
    this.changes = const [],
  });

  factory IntelligencePolicy.fromJson(Map<String, dynamic> json) {
    List<String> strings(Object? v) => (v as List? ?? const []).map((e) => e.toString()).toList();
    return IntelligencePolicy(
      enabledCategories: strings(json['enabledCategories']).toSet(),
      reviewThreshold: (json['reviewThreshold'] as num?)?.toInt() ?? 40,
      reviewSlaMinutes: (json['reviewSlaMinutes'] as num?)?.toInt() ?? 60,
      minNotifySeverity: json['minNotifySeverity']?.toString() ?? 'warning',
      autoPublishCategories: strings(json['autoPublishCategories']).toSet(),
      isDefault: json['isDefault'] != false,
      updatedAt: DateTime.tryParse(json['updatedAtUtc']?.toString() ?? '')?.toLocal(),
      categories: (json['categories'] as List? ?? const [])
          .whereType<Map<String, dynamic>>()
          .map(IntelligenceCategory.fromJson)
          .toList(),
      severities: json['severities'] is List ? strings(json['severities']) : const ['info', 'watch', 'warning', 'emergency'],
      minSlaMinutes: (json['minSlaMinutes'] as num?)?.toInt() ?? 15,
      maxSlaMinutes: (json['maxSlaMinutes'] as num?)?.toInt() ?? 1440,
      viewerCanEdit: json['viewerCanEdit'] == true,
      viewerCanRunScenario: json['viewerCanRunScenario'] == true,
      changes: (json['changes'] as List? ?? const [])
          .whereType<Map<String, dynamic>>()
          .map(IntelligencePolicyChange.fromJson)
          .toList(),
    );
  }

  final Set<String> enabledCategories;
  final int reviewThreshold;
  final int reviewSlaMinutes;
  final String minNotifySeverity;
  final Set<String> autoPublishCategories;
  final bool isDefault;
  final DateTime? updatedAt;
  final List<IntelligenceCategory> categories;
  final List<String> severities;
  final int minSlaMinutes;
  final int maxSlaMinutes;
  final bool viewerCanEdit;
  final bool viewerCanRunScenario;
  final List<IntelligencePolicyChange> changes;

  IntelligencePolicy copyWith({
    Set<String>? enabledCategories,
    int? reviewThreshold,
    int? reviewSlaMinutes,
    String? minNotifySeverity,
    Set<String>? autoPublishCategories,
  }) =>
      IntelligencePolicy(
        enabledCategories: enabledCategories ?? this.enabledCategories,
        reviewThreshold: reviewThreshold ?? this.reviewThreshold,
        reviewSlaMinutes: reviewSlaMinutes ?? this.reviewSlaMinutes,
        minNotifySeverity: minNotifySeverity ?? this.minNotifySeverity,
        autoPublishCategories: autoPublishCategories ?? this.autoPublishCategories,
        isDefault: isDefault,
        updatedAt: updatedAt,
        categories: categories,
        severities: severities,
        minSlaMinutes: minSlaMinutes,
        maxSlaMinutes: maxSlaMinutes,
        viewerCanEdit: viewerCanEdit,
        viewerCanRunScenario: viewerCanRunScenario,
        changes: changes,
      );

  /// Mesmos valores que a outra (para saber se há algo a salvar).
  bool sameValues(IntelligencePolicy o) =>
      reviewThreshold == o.reviewThreshold &&
      reviewSlaMinutes == o.reviewSlaMinutes &&
      minNotifySeverity == o.minNotifySeverity &&
      enabledCategories.length == o.enabledCategories.length &&
      enabledCategories.containsAll(o.enabledCategories) &&
      autoPublishCategories.length == o.autoPublishCategories.length &&
      autoPublishCategories.containsAll(o.autoPublishCategories);

  Map<String, dynamic> toJson() => {
        'enabledCategories': enabledCategories.toList(),
        'reviewThreshold': reviewThreshold,
        'reviewSlaMinutes': reviewSlaMinutes,
        'minNotifySeverity': minNotifySeverity,
        // Só o que está ligado pode publicar sozinho.
        'autoPublishCategories': autoPublishCategories.where(enabledCategories.contains).toList(),
      };
}

/// Situação de um provedor (administração): saúde, cota e a última busca (quebra de contrato).
class IntelligenceProviderStatus {
  const IntelligenceProviderStatus({
    required this.key,
    required this.enabled,
    required this.quotaUsedToday,
    required this.dailyQuota,
    this.health,
    this.lastRunAt,
    this.lastFetched = 0,
    this.lastStored = 0,
    this.lastRejected = 0,
    this.contractDrift = false,
    this.driftDetail,
  });

  factory IntelligenceProviderStatus.fromJson(Map<String, dynamic> json) => IntelligenceProviderStatus(
        key: json['key']?.toString() ?? '',
        enabled: json['enabled'] == true,
        quotaUsedToday: (json['quotaUsedToday'] as num?)?.toInt() ?? 0,
        dailyQuota: (json['dailyQuota'] as num?)?.toInt() ?? 0,
        health: json['health']?.toString(),
        lastRunAt: DateTime.tryParse(json['lastRunAtUtc']?.toString() ?? '')?.toLocal(),
        lastFetched: (json['lastFetched'] as num?)?.toInt() ?? 0,
        lastStored: (json['lastStored'] as num?)?.toInt() ?? 0,
        lastRejected: (json['lastRejected'] as num?)?.toInt() ?? 0,
        contractDrift: json['contractDrift'] == true,
        driftDetail: json['driftDetail']?.toString(),
      );

  final String key;
  final bool enabled;
  final int quotaUsedToday;
  final int dailyQuota;
  final String? health;
  final DateTime? lastRunAt;
  final int lastFetched;
  final int lastStored;
  final int lastRejected;
  final bool contractDrift;
  final String? driftDetail;
}

class IntelligenceOpsStatus {
  const IntelligenceOpsStatus({required this.enabled, required this.emergencyOff, required this.providers});

  factory IntelligenceOpsStatus.fromJson(Map<String, dynamic> json) => IntelligenceOpsStatus(
        enabled: json['enabled'] == true,
        emergencyOff: json['emergencyOff'] == true,
        providers: (json['providers'] as List? ?? const [])
            .whereType<Map<String, dynamic>>()
            .map(IntelligenceProviderStatus.fromJson)
            .toList(),
      );

  final bool enabled;
  final bool emergencyOff;
  final List<IntelligenceProviderStatus> providers;
}

class ScenarioOutcome {
  const ScenarioOutcome(this.signalsCreated, this.reviewsOpened, this.autoPublished);

  final int signalsCreated;
  final int reviewsOpened;
  final int autoPublished;
}

class IntelligencePolicyRepository {
  IntelligencePolicyRepository(this._client);

  final BffClient _client;

  Map<String, dynamic> _map(BffResponse response) {
    final data = response.data;
    if (data is! Map<String, dynamic>) throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    return data;
  }

  Future<IntelligencePolicy> get(String territoryId) async =>
      IntelligencePolicy.fromJson(_map(await _client.get('intelligence', '$territoryId/intelligence/policy')));

  Future<IntelligencePolicy> save(String territoryId, IntelligencePolicy policy) async =>
      IntelligencePolicy.fromJson(
          _map(await _client.put('intelligence', '$territoryId/intelligence/policy', body: policy.toJson())));

  Future<ScenarioOutcome> runScenario(String territoryId) async {
    final data = _map(await _client.post('intelligence', '$territoryId/intelligence/scenario'));
    int n(String k) => (data[k] as num?)?.toInt() ?? 0;
    return ScenarioOutcome(n('signalsCreated'), n('reviewsOpened'), n('autoPublished'));
  }

  /// Administração: situação da ingestão e dos provedores.
  Future<IntelligenceOpsStatus> opsStatus() async =>
      IntelligenceOpsStatus.fromJson(_map(await _client.get('admin', 'intelligence')));

  Future<void> setEmergencyOff(bool off) async {
    await _client.post('admin', 'intelligence/emergency-off', body: {'off': off});
  }
}

final intelligencePolicyRepositoryProvider =
    Provider<IntelligencePolicyRepository>((ref) => IntelligencePolicyRepository(ref.watch(bffClientProvider)));

final intelligencePolicyProvider = FutureProvider.autoDispose.family<IntelligencePolicy, String>(
    (ref, territoryId) => ref.watch(intelligencePolicyRepositoryProvider).get(territoryId));

final intelligenceOpsProvider = FutureProvider.autoDispose<IntelligenceOpsStatus>(
    (ref) => ref.watch(intelligencePolicyRepositoryProvider).opsStatus());
