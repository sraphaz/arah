/// Um alerta oficial em vigor (INMET, INPE...): o mesmo que está no feed ([postId]).
class OfficialAlert {
  const OfficialAlert({
    required this.postId,
    required this.title,
    required this.attribution,
    this.description = '',
    this.severity,
    this.expiresAt,
  });

  factory OfficialAlert.fromJson(Map<String, dynamic> json) => OfficialAlert(
        postId: json['postId']?.toString() ?? '',
        title: json['title']?.toString() ?? '',
        description: json['description']?.toString() ?? '',
        severity: json['severity']?.toString(),
        attribution: json['attribution']?.toString() ?? '',
        expiresAt: DateTime.tryParse(json['expiresAtUtc']?.toString() ?? '')?.toLocal(),
      );

  final String postId;
  final String title;
  final String description;

  /// watch, warning, emergency ou null quando a fonte não informa o grau.
  final String? severity;
  final String attribution;
  final DateTime? expiresAt;

  bool isActiveAt(DateTime now) => expiresAt?.isAfter(now) ?? true;

  /// Risco alto: mostra os telefones de emergência.
  bool get isHighRisk => severity == 'warning' || severity == 'emergency';
}

/// Alertas em vigor e as fontes que não deu para conferir agora. Com alguma sem conferir, a tela não
/// diz que não há alerta.
class OfficialAlerts {
  const OfficialAlerts({List<OfficialAlert> items = const [], this.uncheckedSources = const []}) : _items = items;

  factory OfficialAlerts.fromJson(Object? json) {
    if (json is! Map) return const OfficialAlerts();
    return OfficialAlerts(
      items: (json['alerts'] as List? ?? const []).whereType<Map<String, dynamic>>().map(OfficialAlert.fromJson).toList(),
      uncheckedSources: (json['uncheckedSources'] as List? ?? const []).map((s) => s.toString()).toList(),
    );
  }

  final List<OfficialAlert> _items;
  final List<String> uncheckedSources;

  /// Só os que ainda valem: um alerta vencido sai da tela mesmo que a atualização falhe.
  List<OfficialAlert> get items => _items.where((a) => a.isActiveAt(DateTime.now())).toList();

  /// Quando o próximo alerta em vigor vence.
  DateTime? get nextExpiry {
    DateTime? next;
    for (final alert in items) {
      final at = alert.expiresAt;
      if (at != null && (next == null || at.isBefore(next))) next = at;
    }
    return next;
  }
}

/// Quanto do aviso cabe no feed: o começo do primeiro parágrafo, sem a linha técnica do INMET
/// ("INMET publica aviso iniciando em: ..."). O texto completo fica no detalhe.
String officialAlertSummary(String content, {int maxLength = 140}) {
  final first = content.split(RegExp(r'\n\s*\n')).first.replaceAll(RegExp(r'\s+'), ' ').trim();
  final text = first.replaceFirst(RegExp(r'^INMET publica aviso iniciando em:?\s*[\d/]+\s+[\d:]+\.?\s*', caseSensitive: false), '');
  if (text.length <= maxLength) return text;
  final cut = text.substring(0, maxLength);
  final space = cut.lastIndexOf(' ');
  return '${cut.substring(0, space > maxLength ~/ 2 ? space : maxLength).replaceFirst(RegExp(r'[,;:.\s]+$'), '')}…';
}
