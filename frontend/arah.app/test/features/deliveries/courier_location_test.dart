import 'dart:async';

import 'package:arah_app/core/geo/geo_location_provider.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/widgets/arah_page.dart';
import 'package:arah_app/features/deliveries/data/delivery.dart';
import 'package:arah_app/features/deliveries/presentation/courier_location.dart';
import 'package:arah_app/features/deliveries/presentation/deliveries_providers.dart';
import 'package:arah_app/features/stays/presentation/stay_map.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _NoTiles extends TileProvider {
  @override
  ImageProvider getImage(TileCoordinates coordinates, TileLayer options) => MemoryImage(TileProvider.transparentImage);
}

class _FakeRepo implements DeliveriesRepository {
  final calls = <String>[];
  CourierLocation? last;
  ApiException? shareFailure;
  ApiException? stopFailure;

  /// Segura o envio até o teste liberar.
  Completer<void>? holdShare;

  @override
  Future<CourierLocation?> courierLocation(String id) async {
    calls.add('get');
    return last;
  }

  @override
  Future<void> shareLocation(String id, {required double latitude, required double longitude}) async {
    await holdShare?.future;
    calls.add('share:$latitude,$longitude');
    if (shareFailure != null) throw shareFailure!;
  }

  @override
  Future<void> stopSharingLocation(String id) async {
    calls.add('stop');
    if (stopFailure != null) throw stopFailure!;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

const _run = Delivery(
  id: 'd1',
  pickup: 'Padaria da praça',
  dropoff: 'Rua das Flores, 12',
  description: 'Pão',
  status: 'PickedUp',
  requesterId: 'u2',
  requesterName: 'Dona Marta',
  courierId: 'u3',
  courierName: 'Caio Prado',
  courierVehicle: 'Bicycle',
);

const _here = GeoPosition(latitude: -23.76, longitude: -45.63);

Widget _app(_FakeRepo repo, Widget child, {GeoPosition? position = _here, Future<GeoPosition?> Function()? locate}) => ProviderScope(
      overrides: [
        deliveriesRepositoryProvider.overrideWithValue(repo),
        courierPositionProvider.overrideWithValue(locate ?? () async => position),
        stayTileProvider.overrideWithValue(_NoTiles()),
      ],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(body: child),
      ),
    );

Future<void> _toggle(WidgetTester tester) async {
  await tester.tap(find.byType(Switch));
  await tester.pump();
  await tester.pump();
}

/// Como o sistema avisa que o app saiu da vista ou voltou.
Future<void> _lifecycle(WidgetTester tester, AppLifecycleState state) => tester.binding.defaultBinaryMessenger
    .handlePlatformMessage('flutter/lifecycle', const StringCodec().encodeMessage(state.toString()), (_) {});

bool _isOn(WidgetTester tester) => tester.widget<Switch>(find.byType(Switch)).value;

void main() {
  test('a posição vem da API; sem coordenadas, não há posição', () {
    final location = CourierLocation.fromJson({'latitude': -23.7, 'longitude': -45, 'atUtc': '2026-12-31T12:00:00Z'})!;
    expect((location.latitude, location.longitude), (-23.7, -45.0));
    expect(location.at, DateTime.utc(2026, 12, 31, 12));
    expect(CourierLocation.fromJson(null), isNull);
    expect(CourierLocation.fromJson({'latitude': 1}), isNull);
  });

  group('AC-F21-13: o entregador', () {
    const share = ShareCourierLocation(delivery: _run);

    testWidgets('começa desligado; ligado, envia agora e a cada 15 segundos', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, share));
      expect(_isOn(tester), isFalse);
      expect(find.text('Só Dona Marta vê, com esta tela aberta. Desligar apaga.'), findsOneWidget);
      await tester.pump(courierLocationInterval);
      expect(repo.calls, isEmpty);

      await _toggle(tester);
      expect(_isOn(tester), isTrue);
      expect(repo.calls, ['share:-23.76,-45.63']);
      await tester.pump(courierLocationInterval);
      await tester.pump();
      expect(repo.calls, hasLength(2));
    });

    testWidgets('desligar para de enviar e apaga', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, share));
      await _toggle(tester);
      await _toggle(tester);
      expect(_isOn(tester), isFalse);
      await tester.pump(courierLocationInterval * 2);
      expect(repo.calls, ['share:-23.76,-45.63', 'stop']);
    });

    testWidgets('um envio atrasado chega antes de apagar, não depois', (tester) async {
      final repo = _FakeRepo()..holdShare = Completer<void>();
      await tester.pumpWidget(_app(repo, share));
      await _toggle(tester);
      await _toggle(tester);
      expect(repo.calls, isEmpty);

      repo.holdShare!.complete();
      await tester.pump();
      await tester.pump();
      expect(repo.calls, ['share:-23.76,-45.63', 'stop']);
    });

    testWidgets('fechar a tela para de enviar e deixa a última posição', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, share));
      await _toggle(tester);
      await tester.pumpWidget(_app(repo, const SizedBox()));
      await tester.pump(courierLocationInterval * 2);
      expect(repo.calls, ['share:-23.76,-45.63']);
    });

    testWidgets('com o app em segundo plano, nada é enviado', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, share));
      await _toggle(tester);
      await _lifecycle(tester, AppLifecycleState.hidden);
      await tester.pump(courierLocationInterval * 2);
      expect(repo.calls, hasLength(1));

      await _lifecycle(tester, AppLifecycleState.resumed);
      await tester.pump();
      await tester.pump();
      expect(repo.calls, hasLength(2));
    });

    testWidgets('o app sai da vista enquanto o aparelho procura a posição: ela não é enviada', (tester) async {
      final repo = _FakeRepo();
      Completer<GeoPosition?>? search;
      await tester.pumpWidget(_app(repo, share, locate: () async {
        final pending = search;
        return pending == null ? _here : await pending.future;
      }));
      await _toggle(tester);
      expect(repo.calls, hasLength(1));

      search = Completer<GeoPosition?>();
      await tester.pump(courierLocationInterval);
      await _lifecycle(tester, AppLifecycleState.hidden);
      search.complete(_here);
      await tester.pump();
      await tester.pump();
      expect(repo.calls, hasLength(1));

      await _lifecycle(tester, AppLifecycleState.resumed);
      await tester.pump();
      await tester.pump();
      expect(repo.calls, hasLength(2));
    });

    testWidgets('rolar a tela não desliga', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, const ArahPageList(children: [share, SizedBox(height: 5000)])));
      await _toggle(tester);
      await tester.drag(find.byType(ListView), const Offset(0, -3000));
      await tester.pump();
      expect(find.byType(Switch), findsNothing);
      await tester.pump(courierLocationInterval);
      await tester.pump();
      expect(repo.calls, hasLength(2));

      await tester.drag(find.byType(ListView), const Offset(0, 3000));
      await tester.pump();
      expect(_isOn(tester), isTrue);
    });

    testWidgets('sem posição do aparelho, não liga e diz o que conferir', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, share, position: null));
      await _toggle(tester);
      expect(_isOn(tester), isFalse);
      expect(find.textContaining('Não deu para saber onde você está'), findsOneWidget);
      expect(repo.calls, isEmpty);
    });

    testWidgets('se não deu para apagar, a chave continua ligada', (tester) async {
      final repo = _FakeRepo()..stopFailure = ApiException('HTTP 500', statusCode: 500);
      await tester.pumpWidget(_app(repo, share));
      await _toggle(tester);
      await _toggle(tester);
      expect(_isOn(tester), isTrue);
      expect(find.textContaining('Não deu para parar'), findsOneWidget);
    });

    testWidgets('a corrida acabou: desliga sozinho', (tester) async {
      final repo = _FakeRepo()..shareFailure = ApiException('HTTP 409', statusCode: 409);
      await tester.pumpWidget(_app(repo, share));
      await _toggle(tester);
      await tester.pump();
      expect(_isOn(tester), isFalse);
      await tester.pump(courierLocationInterval * 2);
      expect(repo.calls, hasLength(1));
    });
  });

  group('AC-F21-13: quem pediu', () {
    const where = CourierWhereabouts(delivery: _run);

    testWidgets('sem posição, nada aparece; quando ele mostra, o mapa e a hora', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, where));
      await tester.pump();
      expect(find.byType(StayLocationMap), findsNothing);

      repo.last = CourierLocation(latitude: -23.76, longitude: -45.63, at: DateTime.now().toUtc().subtract(const Duration(minutes: 5)));
      await tester.pump(courierLocationInterval);
      await tester.pump();
      expect(find.byType(StayLocationMap), findsOneWidget);
      expect(find.text('ONDE ESTÁ CAIO PRADO'), findsOneWidget);
      expect(find.text('Última posição: há 5 min'), findsOneWidget);

      repo.last = null; // ele desligou
      await tester.pump(courierLocationInterval);
      await tester.pump();
      expect(find.byType(StayLocationMap), findsNothing);
    });
  });
}
