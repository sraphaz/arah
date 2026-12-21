/// Pin do mapa (entidade, post, evento, asset, alerta, projeto). Alinhado à API map/pins.
class MapPin {
  const MapPin({
    required this.pinType,
    required this.latitude,
    required this.longitude,
    required this.title,
    this.entityId,
    this.postId,
    this.eventId,
    this.assetId,
    this.status,
    this.assetType,
    this.assetSubtype,
    this.kind,
    this.projectId,
  });

  final String pinType;
  final double latitude;
  final double longitude;
  final String title;
  final String? entityId;
  final String? postId;
  final String? eventId;
  final String? assetId;
  final String? status;
  final String? assetType;
  final String? assetSubtype;

  /// Tipo específico do lugar (cachoeira, comida, hospedagem...): ícone e filtro do mapa.
  final String? kind;

  /// Projeto do território (pinType `project`, FASE63).
  final String? projectId;

  /// Chave visual: subtype hídrico > tipo do lugar > type do asset > pinType genérico.
  String get visualType {
    final subtype = assetSubtype?.trim();
    if (subtype != null && subtype.isNotEmpty) return subtype;
    final placeKind = kind?.trim();
    if (placeKind != null && placeKind.isNotEmpty) return placeKind;
    final type = assetType?.trim();
    if (type != null && type.isNotEmpty && type != 'natural') return type;
    return pinType;
  }

  factory MapPin.fromJson(Map<String, dynamic> json) {
    String? guidToString(dynamic v) =>
        v == null ? null : v is String ? v : v.toString();

    return MapPin(
      pinType: json['pinType'] as String? ?? 'entity',
      latitude: (json['latitude'] as num?)?.toDouble() ?? 0,
      longitude: (json['longitude'] as num?)?.toDouble() ?? 0,
      title: json['title'] as String? ?? '',
      entityId: guidToString(json['entityId']),
      postId: guidToString(json['postId']),
      eventId: guidToString(json['eventId']),
      assetId: guidToString(json['assetId']),
      status: json['status'] as String?,
      assetType: json['assetType'] as String?,
      assetSubtype: json['assetSubtype'] as String?,
      kind: json['kind'] as String?,
      projectId: guidToString(json['projectId']),
    );
  }
}
