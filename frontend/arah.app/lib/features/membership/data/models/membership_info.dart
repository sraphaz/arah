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

  /// A API manda flags ("GeoVerified, DocumentVerified"); vale qualquer uma.
  bool get isGeoVerified =>
      (residencyVerification ?? '').toLowerCase().contains('geo') ||
      lastGeoVerifiedAt != null;

  bool get isDocumentVerified =>
      (residencyVerification ?? '').toLowerCase().contains('document') ||
      lastDocumentVerifiedAt != null;

  bool get isVerified => isGeoVerified || isDocumentVerified;

  bool get isResident => role.toUpperCase() == 'RESIDENT';

  bool get isVisitor {
    final r = role.toUpperCase();
    return r == 'VISITOR' || r == 'VISITANTE' || r.isEmpty;
  }
}
