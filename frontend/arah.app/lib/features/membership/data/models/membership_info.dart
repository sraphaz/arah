class MembershipInfo {
  const MembershipInfo({
    required this.id,
    required this.userId,
    required this.territoryId,
    required this.role,
    this.residencyVerification,
    this.lastGeoVerifiedAt,
    this.lastDocumentVerifiedAt,
  });

  factory MembershipInfo.fromJson(Map<String, dynamic> json) {
    return MembershipInfo(
      id: json['id']?.toString() ?? '',
      userId: json['userId']?.toString() ?? '',
      territoryId: json['territoryId']?.toString() ?? '',
      role: json['role']?.toString() ?? 'VISITOR',
      residencyVerification: json['residencyVerification']?.toString(),
      lastGeoVerifiedAt:
          DateTime.tryParse(json['lastGeoVerifiedAtUtc']?.toString() ?? '')?.toLocal(),
      lastDocumentVerifiedAt: DateTime.tryParse(
              json['lastDocumentVerifiedAtUtc']?.toString() ?? '')
          ?.toLocal(),
    );
  }

  final String id;
  final String userId;
  final String territoryId;
  final String role;
  final String? residencyVerification;
  final DateTime? lastGeoVerifiedAt;
  final DateTime? lastDocumentVerifiedAt;

  /// As flags da API ("GeoVerified, DocumentVerified") mandam: ao mudar de
  /// residência a API zera as flags e mantém as datas antigas, que servem só
  /// para mostrar quando foi.
  bool get isGeoVerified =>
      (residencyVerification ?? '').toLowerCase().contains('geo');

  bool get isDocumentVerified =>
      (residencyVerification ?? '').toLowerCase().contains('document');

  bool get isVerified => isGeoVerified || isDocumentVerified;

  bool get isResident => role.toUpperCase() == 'RESIDENT';

  bool get isVisitor {
    final r = role.toUpperCase();
    return r == 'VISITOR' || r == 'VISITANTE' || r.isEmpty;
  }
}
