import 'dart:convert';

class WorkItem {
  const WorkItem({
    required this.id,
    required this.type,
    required this.status,
    required this.subjectType,
    required this.createdAtUtc,
    this.subjectId,
    this.payloadJson,
  });

  factory WorkItem.fromJson(Map<String, dynamic> json) {
    return WorkItem(
      id: json['id']?.toString() ?? '',
      type: json['type']?.toString() ?? '',
      status: json['status']?.toString() ?? '',
      subjectType: json['subjectType']?.toString() ?? '',
      createdAtUtc: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ?? DateTime.now().toUtc(),
      subjectId: json['subjectId']?.toString(),
      payloadJson: json['payloadJson']?.toString(),
    );
  }

  final String id;
  final String type;
  final String status;
  final String subjectType;
  final DateTime createdAtUtc;
  final String? subjectId;
  final String? payloadJson;

  String get _status => status.toUpperCase().replaceAll('_', '');

  /// Aguardando decisão de pessoa: `PENDING` ou `REQUIRESHUMANREVIEW` (denúncias
  /// e verificações de residência entram assim na fila).
  bool get isPending => _status == 'PENDING' || _status == 'REQUIRESHUMANREVIEW';

  /// Já resolvido: concluído, cancelado ou processado automaticamente.
  bool get isDecided => !isPending;
  bool get isModerationCase => type.toUpperCase() == 'MODERATIONCASE';
  bool get isResidencyVerification => type.toUpperCase() == 'RESIDENCYVERIFICATION';

  /// Proposta de território desenhada no mapa dentro deste território (a curadoria aprova ou recusa).
  bool get isTerritoryProposal => type.toUpperCase() == 'TERRITORYPROPOSAL';

  /// Sinal externo (inteligência territorial) esperando a decisão da curadoria: aprovar, ajustar ou recusar.
  bool get isSignalReview => type.toUpperCase() == 'SIGNALREVIEW';

  /// Sinal: título, resumo, gravidade (info, watch, warning, emergency), fonte e validade.
  String? get signalTitle => _payloadText('title');
  String? get signalSummary => _payloadText('summary');
  String get signalSeverity => _payloadText('severity') ?? 'info';
  String? get signalAttribution => _payloadText('attribution');
  DateTime? get signalExpiresAtUtc => DateTime.tryParse(_payloadText('expiresAtUtc') ?? '');
  int? get signalScore => int.tryParse(_payloadText('score') ?? '');

  /// Parcelas da nota (rótulo e pontos), na ordem em que a API manda.
  List<(String, int)> get signalScoreParts {
    final parts = _payload?['scoreParts'];
    if (parts is! List) return const [];
    return [
      for (final p in parts.whereType<Map<String, dynamic>>())
        (p['label']?.toString() ?? '', (p['points'] as num?)?.toInt() ?? 0),
    ];
  }

  /// Cidade e UF da proposta de território.
  String? get proposalPlace {
    final city = _payloadText('city');
    final state = _payloadText('state');
    if (city == null) return null;
    return state == null ? city : '$city/$state';
  }

  Map<String, dynamic>? get _payload {
    final raw = payloadJson;
    if (raw == null || raw.isEmpty) return null;
    try {
      final decoded = jsonDecode(raw);
      return decoded is Map<String, dynamic> ? decoded : null;
    } catch (_) {
      return null;
    }
  }

  String? _payloadText(String key) {
    final value = _payload?[key]?.toString().trim();
    return value == null || value.isEmpty ? null : value;
  }

  String? get evidenceId => _payloadText('evidenceId');

  /// Denúncia: o que foi denunciado (`POST`, `USER`, `DEMAND`, `STAYLISTING`,
  /// `GROUPBUY`, `DELIVERY`), um título curto e o código do motivo.
  String? get reportTargetType => _payloadText('targetType');
  String? get reportTargetLabel => _payloadText('targetLabel');
  String? get reportReason => _payloadText('reason');
}
