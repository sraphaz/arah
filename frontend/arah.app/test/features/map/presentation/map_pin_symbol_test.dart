import 'package:arah_app/core/widgets/material_symbols_codepoints.g.dart';
import 'package:arah_app/features/map/presentation/screens/map_screen.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('cada tipo de pin tem um ícone do subconjunto de Material Symbols', () {
    const types = [
      'entity', 'post', 'event', 'asset', 'media', 'alert', 'viewpoint',
      'river', 'stream', 'spring', 'waterfall', 'well', 'potable_water', 'x',
      // tipos de lugar vindos dos dados abertos
      'beach', 'peak', 'nature', 'park', 'camping', 'lodging', 'food', 'shop', 'health', 'school',
      'worship', 'government', 'bank', 'fuel', 'attraction', 'sport', 'service',
    ];
    for (final type in types) {
      final symbol = mapPinSymbol(type);
      expect(MaterialSymbols.byName[symbol], isNotNull, reason: '$type → $symbol');
    }
    expect(mapPinSymbol('EVENT'), 'event');
    expect(mapPinSymbol('spring'), 'water_drop');
    expect(mapPinSymbol('lodging'), 'bedroom_parent');
    expect(mapPinSymbol('food'), 'lunch_dining');
  });
}
