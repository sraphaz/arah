import 'dart:ui' show Offset;

import '../data/models/map_pin.dart';

/// Um ponto sozinho ou vários tão próximos na tela que os desenhos se cobririam.
class MapPinGroup {
  MapPinGroup(this.pins, this.center);

  final List<MapPin> pins;

  /// Centro do grupo na tela.
  final Offset center;

  bool get isCluster => pins.length > 1;
  double get latitude => pins.map((p) => p.latitude).reduce((a, b) => a + b) / pins.length;
  double get longitude => pins.map((p) => p.longitude).reduce((a, b) => a + b) / pins.length;
}

/// Distância na tela em que dois pinos (34 px) se cobrem.
const kClusterRadiusPx = 36.0;

/// Dois pinos encostados ainda se leem; a partir de três vira um número.
const kClusterMinPins = 3;

/// Daqui para perto cada ponto aparece sozinho: aproximar mais não separaria quem está no mesmo endereço.
const kClusterMaxZoom = 17.0;

/// Junta os pontos próximos no zoom atual. Alerta nunca entra em grupo: perigo não pode sumir num número.
List<MapPinGroup> clusterPins(List<MapPin> pins, Offset Function(MapPin pin) toScreen, {required double zoom}) {
  final singles = <MapPinGroup>[];
  final groupable = <(MapPin, Offset)>[];
  for (final pin in pins) {
    final at = toScreen(pin);
    if (zoom >= kClusterMaxZoom || pin.pinType.toLowerCase() == 'alert') {
      singles.add(MapPinGroup([pin], at));
    } else {
      groupable.add((pin, at));
    }
  }

  // Grade com o lado do raio: cada ponto só é comparado com os quadrados vizinhos.
  (int, int) cell(Offset o) => ((o.dx / kClusterRadiusPx).floor(), (o.dy / kClusterRadiusPx).floor());
  final grid = <(int, int), List<int>>{};
  for (var i = 0; i < groupable.length; i++) {
    grid.putIfAbsent(cell(groupable[i].$2), () => []).add(i);
  }
  final used = List.filled(groupable.length, false);
  final groups = <MapPinGroup>[];
  for (var i = 0; i < groupable.length; i++) {
    if (used[i]) continue;
    final seed = groupable[i].$2;
    final (cx, cy) = cell(seed);
    final near = <int>[
      for (var x = cx - 1; x <= cx + 1; x++)
        for (var y = cy - 1; y <= cy + 1; y++)
          for (final j in grid[(x, y)] ?? const <int>[])
            if (!used[j] && (groupable[j].$2 - seed).distance <= kClusterRadiusPx) j,
    ];
    if (near.length < kClusterMinPins) {
      used[i] = true;
      groups.add(MapPinGroup([groupable[i].$1], seed));
      continue;
    }
    var sum = Offset.zero;
    for (final j in near) {
      used[j] = true;
      sum += groupable[j].$2;
    }
    groups.add(MapPinGroup([for (final j in near) groupable[j].$1], sum / near.length.toDouble()));
  }
  return [...groups, ...singles];
}
