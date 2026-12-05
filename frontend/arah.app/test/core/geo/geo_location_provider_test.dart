import 'package:arah_app/core/geo/geo_location_provider.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('erro de plataforma ao pedir localização vira "sem posição", sem exceção', () async {
    final notifier = GeoLocationNotifier(
      platformFetch: () async => throw Exception('No location permissions are defined in the manifest'),
    );

    expect(await notifier.fetch(), isNull);
    expect(notifier.state, isNull);
  });

  test('posição obtida atualiza o estado', () async {
    const position = GeoPosition(latitude: -22.59, longitude: -46.52);
    final notifier = GeoLocationNotifier(platformFetch: () async => position);

    expect(await notifier.fetch(), same(position));
    expect(notifier.state, same(position));
  });
}
