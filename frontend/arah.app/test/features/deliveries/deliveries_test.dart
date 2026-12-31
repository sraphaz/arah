import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/deliveries/data/delivery.dart';
import 'package:arah_app/features/deliveries/presentation/deliveries_providers.dart';
import 'package:arah_app/features/deliveries/presentation/deliveries_screen.dart';
import 'package:arah_app/features/deliveries/presentation/delivery_detail_screen.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

class _FakeRepo implements DeliveriesRepository {
  _FakeRepo({this.mine = const [], this.open = const [], this.detail, this.pageSize = 50});

  final int pageSize;
  final List<Delivery> mine;
  final List<Delivery> open;
  Delivery? detail;
  Courier? currentCourier;
  final calls = <String>[];

  @override
  Future<DeliveryPage> list(String territoryId, {required String scope, int page = 1}) async {
    calls.add('list:$scope:$page');
    final all = scope == 'mine' ? mine : (scope == 'open' ? open : const <Delivery>[]);
    final start = (page - 1) * pageSize;
    final items = all.skip(start).take(pageSize).toList();
    return DeliveryPage(items: items, hasMore: start + pageSize < all.length);
  }

  @override
  Future<Delivery> get(String id) async => detail!;

  @override
  Future<Delivery> create({
    required String territoryId,
    required String pickup,
    required String dropoff,
    required String description,
    required String size,
    int? feeCents,
  }) async {
    calls.add('create:$pickup:$dropoff:$description:$size:$feeCents');
    return _delivery(id: 'new');
  }

  @override
  Future<Delivery> act(String id, String action) async {
    calls.add('$action:$id');
    return detail!;
  }

  @override
  Future<CourierLocation?> courierLocation(String id) async => null;

  @override
  Future<Courier?> courier(String territoryId) async => currentCourier;

  @override
  Future<Courier> setCourier(String territoryId, {required String vehicle, required bool isAvailable}) async {
    calls.add('courier:$vehicle:$isAvailable');
    return currentCourier = Courier(vehicle: vehicle, isAvailable: isAvailable);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Delivery _delivery({
  String id = 'd1',
  String status = 'Open',
  bool requester = false,
  bool courier = false,
  String? courierName,
}) =>
    Delivery(
      id: id,
      pickup: 'Padaria da praça',
      dropoff: 'Rua das Flores, 12',
      description: 'Duas sacolas de pão',
      feeCents: 800,
      status: status,
      requesterId: requester ? 'me' : 'u2',
      requesterName: requester ? 'Eu' : 'Dona Marta',
      courierId: courierName == null ? null : 'u3',
      courierName: courierName,
      courierVehicle: courierName == null ? null : 'Bicycle',
      isRequester: requester,
      isCourier: courier,
      createdAt: DateTime.now().toUtc(),
    );

Widget _app(_FakeRepo repo, Widget home) => ProviderScope(
      overrides: [
        deliveriesRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(
              ref,
              MembershipInfo(id: 'm1', userId: 'me', territoryId: 't1', role: 'RESIDENT'),
            )),
      ],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: GoRouter(routes: [
          GoRoute(path: '/', builder: (_, __) => home),
          GoRoute(path: '/deliveries/:id', builder: (_, state) => Text('detalhe ${state.pathParameters['id']}')),
        ]),
      ),
    );

void main() {
  testWidgets('meus pedidos mostram o trajeto, e o pedido novo vai para a API', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo(mine: [_delivery(requester: true, status: 'Accepted', courierName: 'Ana Ribeiro')]);
    await tester.pumpWidget(_app(repo, const DeliveriesScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Padaria da praça → Rua das Flores, 12'), findsOneWidget);
    expect(find.text('Entregador a caminho'), findsOneWidget);
    expect(find.textContaining('Entregador: Ana Ribeiro'), findsOneWidget);

    await tester.tap(find.text('Solicitar entrega').first);
    await tester.pumpAndSettle();
    await tester.enterText(find.widgetWithText(TextField, 'Onde buscar'), 'Mercadinho');
    await tester.enterText(find.widgetWithText(TextField, 'Onde entregar'), 'Casa 4');
    await tester.enterText(find.widgetWithText(TextField, 'O que vai ser levado'), 'Botijão de gás');
    await tester.tap(find.text('Grande (carro)'));
    await tester.enterText(find.widgetWithText(TextField, 'Quanto paga ao entregador (opcional)'), '15');
    await tester.tap(find.text('Solicitar entrega').last);
    await tester.pumpAndSettle();
    expect(repo.calls, contains('create:Mercadinho:Casa 4:Botijão de gás:Large:1500'));
    expect(find.text('detalhe new'), findsOneWidget);
  });

  testWidgets('a lista traz mais pedidos com "Carregar mais"', (tester) async {
    tester.view.physicalSize = const Size(1080, 4000);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo(
      pageSize: 2,
      mine: [for (var i = 1; i <= 3; i++) _delivery(id: 'd$i', requester: true)],
    );
    await tester.pumpWidget(_app(repo, const DeliveriesScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Padaria da praça → Rua das Flores, 12'), findsNWidgets(2));
    await tester.tap(find.text('Carregar mais'));
    await tester.pumpAndSettle();

    expect(find.text('Padaria da praça → Rua das Flores, 12'), findsNWidgets(3));
    expect(find.text('Carregar mais'), findsNothing);
    expect(repo.calls, containsAllInOrder(['list:mine:1', 'list:mine:2']));
  });

  testWidgets('para entregar: quem ainda não entrega vê "Quero entregar" e se cadastra', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo(open: [_delivery()]);
    await tester.pumpWidget(_app(repo, const DeliveriesScreen(initialTab: DeliveriesTab.open)));
    await tester.pumpAndSettle();

    expect(repo.calls, contains('list:open:1'));
    expect(find.textContaining('Pedido por Dona Marta'), findsOneWidget);
    await tester.tap(find.text('Quero entregar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Moto'));
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('courier:Motorcycle:true'));
  });

  testWidgets('o entregador retira e depois entrega', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo(detail: _delivery(status: 'Accepted', courier: true, courierName: 'Eu'));
    await tester.pumpWidget(_app(repo, const DeliveryDetailScreen(deliveryId: 'd1')));
    await tester.pumpAndSettle();

    expect(find.text('Não vou poder ir'), findsOneWidget);
    expect(find.text('Mostrar onde estou'), findsOneWidget);
    await tester.tap(find.text('Retirei'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('pickup:d1'));
    expect(find.text('Cancelar entrega'), findsNothing);
  });

  test('aviso de entrega abre a entrega', () {
    final item = NotificationItem.fromJson({
      'id': 'n1',
      'kind': 'delivery.accepted',
      'title': 'Um entregador aceitou',
      'body': '',
      'dataJson': '{"deliveryId":"d1","territoryId":"t1"}',
      'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
    });
    expect(item.route, '/deliveries/d1');
  });
}
