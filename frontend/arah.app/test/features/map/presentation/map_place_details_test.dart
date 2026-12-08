import 'package:arah_app/features/map/data/models/map_place_details.dart';
import 'package:arah_app/features/map/presentation/widgets/map_place_details_view.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _wrap(Widget child) => MaterialApp(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: Scaffold(body: SingleChildScrollView(child: child)),
    );

void main() {
  test('lê os detalhes da API e trata vazio como sem detalhes', () {
    final details = MapPlaceDetails.fromJson({
      'entityId': 'e1',
      'description': 'Pousada com vista para a serra.',
      'imageUrl': 'https://upload.wikimedia.org/x/800px-a.jpg',
      'imageCredit': 'Foto: Fulano · CC BY-SA 4.0 · Wikimedia Commons',
      'address': 'Rua Coronel Bento, 120 – Centro',
      'phone': ' ',
      'source': 'osm',
    });
    expect(details.description, 'Pousada com vista para a serra.');
    expect(details.phone, isNull);
    expect(details.isEmpty, isFalse);
    expect(MapPlaceDetails.fromJson(const {'source': 'osm'}).isEmpty, isTrue);
  });

  testWidgets('mostra descrição, endereço, contatos e o crédito dos dados', (tester) async {
    await tester.pumpWidget(_wrap(const MapPlaceDetailsBody(
      details: MapPlaceDetails(
        description: 'Pousada com vista para a serra.',
        address: 'Rua Coronel Bento, 120 – Centro',
        phone: '+55 19 3895-0000',
        website: 'https://www.pousadaboavista.com.br/',
        openingHours: 'Mo-Su 08:00-20:00',
      ),
    )));

    expect(find.text('Pousada com vista para a serra.'), findsOneWidget);
    expect(find.text('Rua Coronel Bento, 120 – Centro'), findsOneWidget);
    expect(find.text('+55 19 3895-0000'), findsOneWidget);
    expect(find.text('pousadaboavista.com.br'), findsOneWidget);
    expect(find.text('Mo-Su 08:00-20:00'), findsOneWidget);
    expect(find.text('Dados: © OpenStreetMap contributors'), findsOneWidget);
    expect(find.byKey(const ValueKey('place-photo')), findsNothing);
  });
}
