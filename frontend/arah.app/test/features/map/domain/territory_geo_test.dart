import 'package:arah_app/features/map/domain/territory_geo.dart';
import 'package:arah_app/features/territories/data/repositories/territories_repository.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  // Contorno de Camburi (São Sebastião) usado no piloto.
  const camburi = TerritoryDetail(
    id: 'camburi',
    name: 'Camburi',
    latitude: -23.76281,
    longitude: -45.63691,
    radiusKm: 3.5,
    boundaryPolygon: [
      (lat: -23.77712, lng: -45.6605),
      (lat: -23.7622, lng: -45.66387),
      (lat: -23.74968, lng: -45.66118),
      (lat: -23.73371, lng: -45.62439),
      (lat: -23.75068, lng: -45.60883),
      (lat: -23.76304, lng: -45.60608),
      (lat: -23.77456, lng: -45.62988),
      (lat: -23.78168, lng: -45.63744),
      (lat: -23.78252, lng: -45.65002),
    ],
  );

  test('ponto no centro de Camburi está dentro', () {
    expect(isInsideTerritory(camburi, -23.762, -45.637), isTrue);
  });

  test('São Paulo capital está fora de Camburi', () {
    expect(isInsideTerritory(camburi, -23.55, -46.63), isFalse);
  });

  test('sem contorno, usa o raio', () {
    const circle = TerritoryDetail(id: 'c', name: 'C', latitude: -22.9, longitude: -46.2, radiusKm: 1);
    expect(isInsideTerritory(circle, -22.905, -46.2), isTrue);
    expect(isInsideTerritory(circle, -22.95, -46.2), isFalse);
  });

  test('sem contorno nem raio, não recusa', () {
    const bare = TerritoryDetail(id: 'b', name: 'B', latitude: 0, longitude: 0);
    expect(isInsideTerritory(bare, 10, 10), isTrue);
  });
}
