import 'package:arah_app/core/geo/geo_location_provider.dart';
import 'package:arah_app/features/map/data/models/map_pin.dart';
import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:arah_app/features/search/search_providers.dart';
import 'package:flutter_test/flutter_test.dart';

MapPin _pin(String title, String kind, {double lat = -22.59, String type = 'entity'}) =>
    MapPin(pinType: type, latitude: lat, longitude: -46.52, title: title, entityId: title, kind: kind);

void main() {
  final pins = [
    _pin('Drogaria Central', 'health', lat: -22.60),
    _pin('Farmácia São José', 'health', lat: -22.70),
    _pin('Santa Casa', 'health', lat: -22.591),
    _pin('Cachoeira do Monjolinho', 'waterfall'),
    _pin('Post sobre farmácia', 'health', type: 'post'),
  ];

  test('AC-F67-10: acha pelo nome antes do tipo, e o mais perto primeiro', () {
    final hits = searchPlaces('farmacia', pins, from: const GeoPosition(latitude: -22.59, longitude: -46.52), territoryId: 't1');
    expect(hits.map((h) => h.title), ['Farmácia São José', 'Santa Casa', 'Drogaria Central']);
    expect(hits.last.distanceKm, closeTo(1.1, 0.1));
    expect(hits.first.route, '/map?territoryId=t1&lat=-22.7&lon=-46.52');
  });

  test('duas letras só procuram no nome', () {
    expect(searchPlaces('fa', pins).map((h) => h.title), ['Farmácia São José']);
    expect(searchPlaces('xyz', pins), isEmpty);
  });

  test('AC-F67-12: produto com foto aparece primeiro, sem perder a ordem', () {
    MarketplaceSearchItem item(String id, String? photo) => MarketplaceSearchItem(
        id: id, title: id, description: '', priceAmount: 1, currency: 'BRL', storeName: 'Loja', primaryImageUrl: photo);
    final sorted = withPhotosFirst([item('a', null), item('b', 'x'), item('c', ''), item('d', 'y')]);
    expect(sorted.map((i) => i.id), ['b', 'd', 'a', 'c']);
  });
}
