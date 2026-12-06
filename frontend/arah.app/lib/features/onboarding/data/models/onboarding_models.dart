/// Um território sugerido pelo backend (onboarding/suggested-territories).
class TerritorySuggestion {
  const TerritorySuggestion({
    required this.id,
    required this.name,
    this.description,
    required this.distanceKm,
    required this.latitude,
    required this.longitude,
    this.isPending = false,
  });

  final String id;
  final String name;
  final String? description;
  final double distanceKm;
  final double latitude;
  final double longitude;
  final bool isPending;

  factory TerritorySuggestion.fromJson(Map<String, dynamic> json) {
    final id = json['id'] ?? json['Id'];
    final name = json['name'] ?? json['Name'];
    final description = json['description'] ?? json['Description'];
    final distanceKm = json['distanceKm'] ?? json['DistanceKm'];
    final lat = json['latitude'] ?? json['Latitude'];
    final lng = json['longitude'] ?? json['Longitude'];
    return TerritorySuggestion(
      id: id == null ? '' : id.toString(),
      name: name is String ? name : (name?.toString() ?? ''),
      description: description is String ? description : (description?.toString()),
      distanceKm: (distanceKm is num) ? distanceKm.toDouble() : 0,
      latitude: (lat is num) ? lat.toDouble() : 0,
      longitude: (lng is num) ? lng.toDouble() : 0,
      isPending: _readBool(json['isPending'] ?? json['IsPending']),
    );
  }

  static bool _readBool(dynamic value) {
    if (value is bool) return value;
    if (value is String) return value.toLowerCase() == 'true';
    return false;
  }
}

/// Resposta do POST onboarding/complete (resumo para sucesso).
class CompleteOnboardingResult {
  const CompleteOnboardingResult({
    required this.territoryId,
    required this.territoryName,
  });

  final String territoryId;
  final String territoryName;

  factory CompleteOnboardingResult.fromJson(Map<String, dynamic> json) {
    final territory = json['territory'] as Map<String, dynamic>?;
    final id = territory?['id'];
    return CompleteOnboardingResult(
      territoryId: id == null ? '' : id.toString(),
      territoryName: territory?['name'] as String? ?? '',
    );
  }
}

/// Território do bairro onde a pessoa está (POST onboarding/locate).
class TerritoryLocation {
  const TerritoryLocation({
    required this.territoryId,
    required this.name,
    required this.city,
    required this.state,
    required this.isNeighborhood,
    required this.created,
    required this.peopleCount,
    required this.residentCount,
  });

  final String territoryId;
  final String name;
  final String city;
  final String state;
  final bool isNeighborhood;
  final bool created;

  /// Pessoas que já estão no território: 0 = esta pessoa é a primeira ali.
  final int peopleCount;

  /// Moradores cadastrados: 0 = ninguém mora ali pelo app ainda.
  final int residentCount;

  bool get isFirstPerson => peopleCount == 0;

  factory TerritoryLocation.fromJson(Map<String, dynamic> json) {
    String str(String k) => (json[k] ?? json[k[0].toUpperCase() + k.substring(1)])?.toString() ?? '';
    int number(String k) {
      final v = json[k] ?? json[k[0].toUpperCase() + k.substring(1)];
      return v is num ? v.toInt() : int.tryParse('$v') ?? 0;
    }

    bool flag(String k) {
      final v = json[k] ?? json[k[0].toUpperCase() + k.substring(1)];
      return v == true || (v is String && v.toLowerCase() == 'true');
    }

    return TerritoryLocation(
      territoryId: str('territoryId'),
      name: str('name'),
      city: str('city'),
      state: str('state'),
      isNeighborhood: flag('isNeighborhood'),
      created: flag('created'),
      peopleCount: number('peopleCount'),
      residentCount: number('residentCount'),
    );
  }
}

/// Resultado da busca por nome (GET onboarding/search-places): território que já existe,
/// ou município do IBGE ainda sem território ([territoryId] nulo).
class TerritoryPlace {
  const TerritoryPlace({
    this.territoryId,
    required this.name,
    this.city,
    this.state,
    this.ibgeCode,
    this.isNeighborhood = false,
  });

  final String? territoryId;
  final String name;
  final String? city;
  final String? state;
  final int? ibgeCode;
  final bool isNeighborhood;

  bool get existsOnArah => territoryId != null && territoryId!.isNotEmpty;

  factory TerritoryPlace.fromJson(Map<String, dynamic> json) {
    dynamic read(String k) => json[k] ?? json[k[0].toUpperCase() + k.substring(1)];
    final id = read('territoryId');
    final ibge = read('ibgeCode');
    final neighborhood = read('isNeighborhood');
    return TerritoryPlace(
      territoryId: id?.toString(),
      name: read('name')?.toString() ?? '',
      city: read('city')?.toString(),
      state: read('state')?.toString(),
      ibgeCode: ibge is num ? ibge.toInt() : int.tryParse('${ibge ?? ''}'),
      isNeighborhood: neighborhood == true || (neighborhood is String && neighborhood.toLowerCase() == 'true'),
    );
  }
}
