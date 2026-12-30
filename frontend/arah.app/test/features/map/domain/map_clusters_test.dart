import 'dart:ui';

import 'package:arah_app/features/map/data/models/map_pin.dart';
import 'package:arah_app/features/map/domain/map_clusters.dart';
import 'package:flutter_test/flutter_test.dart';

// Latitude e longitude já em pixels: o teste é da distância na tela.
MapPin _pin(double x, double y, {String type = 'entity'}) =>
    MapPin(pinType: type, latitude: y, longitude: x, title: '$x,$y');

List<MapPinGroup> _cluster(List<MapPin> pins, {double zoom = 13}) =>
    clusterPins(pins, (p) => Offset(p.longitude, p.latitude), zoom: zoom);

void main() {
  test('AC-F67-14: três pontos cobertos viram um grupo com o número', () {
    final groups = _cluster([_pin(0, 0), _pin(10, 0), _pin(0, 10), _pin(300, 300)]);
    expect(groups.map((g) => g.pins.length).toList()..sort(), [1, 3]);
  });

  test('dois pontos encostados continuam separados', () {
    expect(_cluster([_pin(0, 0), _pin(10, 0)]).every((g) => !g.isCluster), isTrue);
  });

  test('alerta nunca some num grupo', () {
    final groups = _cluster([_pin(0, 0), _pin(5, 0), _pin(0, 5), _pin(5, 5, type: 'alert')]);
    expect(groups.where((g) => !g.isCluster).single.pins.single.pinType, 'alert');
  });

  test('de perto, cada ponto aparece sozinho e nenhum se perde', () {
    final pins = [for (var i = 0; i < 20; i++) _pin(i.toDouble(), 0)];
    expect(_cluster(pins, zoom: kClusterMaxZoom), hasLength(20));
    expect(_cluster(pins).fold<int>(0, (n, g) => n + g.pins.length), 20);
  });
}
