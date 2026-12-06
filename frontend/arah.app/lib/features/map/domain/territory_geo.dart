import 'dart:math' as math;

import '../../territories/data/repositories/territories_repository.dart';

/// O ponto está dentro do território? Usa o contorno quando existe; senão o raio a partir do centro.
/// Sem contorno nem raio, não há como dizer que está fora: devolve true.
bool isInsideTerritory(TerritoryDetail territory, double latitude, double longitude) {
  final polygon = territory.boundaryPolygon;
  if (polygon != null && polygon.length >= 3) {
    var inside = false;
    for (var i = 0, j = polygon.length - 1; i < polygon.length; j = i++) {
      final a = polygon[i];
      final b = polygon[j];
      final crosses = (a.lat > latitude) != (b.lat > latitude) &&
          longitude < (b.lng - a.lng) * (latitude - a.lat) / (b.lat - a.lat) + a.lng;
      if (crosses) inside = !inside;
    }
    return inside;
  }
  final radiusKm = territory.radiusKm;
  if (radiusKm != null && radiusKm > 0) {
    return _distanceKm(territory.latitude, territory.longitude, latitude, longitude) <= radiusKm;
  }
  return true;
}

double _distanceKm(double lat1, double lng1, double lat2, double lng2) {
  const earthKm = 6371.0;
  double rad(double d) => d * math.pi / 180;
  final dLat = rad(lat2 - lat1);
  final dLng = rad(lng2 - lng1);
  final h = math.pow(math.sin(dLat / 2), 2) +
      math.cos(rad(lat1)) * math.cos(rad(lat2)) * math.pow(math.sin(dLng / 2), 2);
  return 2 * earthKm * math.asin(math.sqrt(h));
}
