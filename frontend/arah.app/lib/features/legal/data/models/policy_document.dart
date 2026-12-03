/// Tipo de documento legal que o usuário lê e aceita.
enum PolicyKind {
  terms('terms', 'termsId'),
  privacy('privacy', 'policyId');

  const PolicyKind(this.journey, this.acceptIdField);

  /// Jornada do BFF (`terms/...` → api/v1/terms, `privacy/...` → api/v1/privacy).
  final String journey;

  /// Campo do corpo do aceite que repete o id da rota (a API confere os dois).
  final String acceptIdField;
}

/// Termos de uso ou política de privacidade (TermsOfServiceResponse /
/// PrivacyPolicyResponse da API: mesmo formato).
class PolicyDocument {
  const PolicyDocument({
    required this.kind,
    required this.id,
    required this.version,
    required this.title,
    required this.content,
    this.effectiveDate,
  });

  final PolicyKind kind;
  final String id;
  final String version;
  final String title;
  final String content;
  final DateTime? effectiveDate;

  static PolicyDocument? fromJson(PolicyKind kind, Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return PolicyDocument(
      kind: kind,
      id: id,
      version: json['version']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      content: json['content']?.toString() ?? '',
      effectiveDate:
          DateTime.tryParse(json['effectiveDate']?.toString() ?? '')?.toLocal(),
    );
  }

  /// Lista da API → documentos válidos, do mais recente para o mais antigo.
  static List<PolicyDocument> listFromJson(PolicyKind kind, Object? json) {
    if (json is! List) return const [];
    final docs = json
        .map((entry) => PolicyDocument.fromJson(kind, entry))
        .whereType<PolicyDocument>()
        .toList();
    docs.sort((a, b) {
      final da = a.effectiveDate, db = b.effectiveDate;
      if (da == null && db == null) return 0;
      if (da == null) return 1;
      if (db == null) return -1;
      return db.compareTo(da);
    });
    return docs;
  }
}
