import 'dart:convert';
import 'dart:typed_data';

import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/paged_list.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/marketplace/data/local_producers.dart';
import 'package:arah_app/features/marketplace/data/models/store_item.dart';
import 'package:arah_app/features/marketplace/data/repositories/marketplace_repository.dart';
import 'package:arah_app/features/marketplace/presentation/providers/marketplace_provider.dart';
import 'package:arah_app/features/marketplace/presentation/screens/producers_screen.dart';
import 'package:arah_app/features/marketplace/presentation/widgets/my_store_tab.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

const _horta = LocalProducer(
  storeId: 's1',
  storeName: 'Horta da Lúcia',
  description: 'Hortaliças sem veneno',
  products: [
    LocalProduct(id: 'p1', title: 'Couve', priceAmount: 5, currency: 'BRL', unit: 'maço'),
    LocalProduct(id: 'p2', title: 'Mudas'),
  ],
);
const _apiario = LocalProducer(storeId: 's2', storeName: 'Apiário da serra');

class _FakeProducers implements LocalProducersRepository {
  _FakeProducers({this.items = const [], this.failure});

  final List<LocalProducer> items;
  final Object? failure;

  @override
  Future<PagedResult<LocalProducer>> list(String territoryId, {int page = 1}) async {
    if (failure != null) throw failure!;
    return (items: items, hasMore: false);
  }
}

class _StoreNotifier extends MarketplaceNotifier {
  _StoreNotifier(super.ref, MyStore store) {
    state = MarketplaceState(myStore: store);
  }

  final marks = <bool>[];

  @override
  Future<void> setProducesLocally(bool enabled) async => marks.add(enabled);
}

/// Guarda o pedido e responde com a loja marcada.
class _StoreAdapter implements HttpClientAdapter {
  RequestOptions? sent;

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async {
    sent = options;
    return ResponseBody.fromString(jsonEncode({'id': 's1', 'displayName': 'Horta', 'producesLocally': true}), 200,
        headers: {Headers.contentTypeHeader: ['application/json']});
  }

  @override
  void close({bool force = false}) {}
}

Future<void> _open(WidgetTester tester, _FakeProducers repo) async {
  final router = GoRouter(routes: [
    GoRoute(path: '/', builder: (_, __) => const ProducersScreen()),
    GoRoute(path: '/products/:id', builder: (_, state) => Text('produto ${state.uri}')),
  ]);
  await tester.pumpWidget(ProviderScope(
    overrides: [
      localProducersRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ],
    child: MaterialApp.router(
      routerConfig: router,
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
    ),
  ));
  await tester.pumpAndSettle();
}

void main() {
  test('lê o produtor da API e ignora o que vem sem id', () {
    final producer = LocalProducer.fromJson({
      'storeId': 's1',
      'storeName': 'Horta da Lúcia',
      'products': [
        {'itemId': 'p1', 'title': 'Couve', 'priceAmount': 5.5, 'currency': 'BRL', 'unit': 'maço'},
        {'title': 'sem id'},
      ],
    })!;
    expect(producer.products.single.priceAmount, 5.5);
    expect(LocalProducer.fromJson({'storeName': 'sem id'}), isNull);
  });

  group('AC-F17-21', () {
    testWidgets('cada produtor mostra o que tem à venda, e o produto abre', (tester) async {
      await _open(tester, _FakeProducers(items: const [_horta, _apiario]));

      expect(find.text('Horta da Lúcia'), findsOneWidget);
      expect(find.text('Hortaliças sem veneno'), findsOneWidget);
      expect(find.textContaining('5,00 / maço'), findsOneWidget);
      expect(find.text('Mudas'), findsOneWidget);
      expect(find.text('Apiário da serra'), findsOneWidget);
      expect(find.text('Nada à venda agora'), findsOneWidget);

      await tester.tap(find.text('Couve'));
      await tester.pumpAndSettle();
      expect(find.text('produto /products/p1?q=Couve'), findsOneWidget);
    });

    testWidgets('ninguém marcou ainda: diz como aparecer', (tester) async {
      await _open(tester, _FakeProducers());
      expect(find.text('Nenhuma loja marcou “Produzo aqui” ainda'), findsOneWidget);
      expect(find.textContaining('na aba Minha loja'), findsOneWidget);
    });

    testWidgets('Mercado desligado e falha não parecem lista vazia', (tester) async {
      await _open(tester, _FakeProducers(failure: ApiException('HTTP 404', statusCode: 404)));
      expect(find.text('O Mercado ainda não está ativo aqui'), findsOneWidget);

      await tester.pumpWidget(const SizedBox());
      await _open(tester, _FakeProducers(failure: ApiException('HTTP 500', statusCode: 500)));
      expect(find.text('Tentar de novo'), findsOneWidget);
      expect(find.text('Nenhuma loja marcou “Produzo aqui” ainda'), findsNothing);
    });

    testWidgets('na loja, "Produzo aqui" liga pela chave', (tester) async {
      const store = MyStore(id: 's1', territoryId: 't1', displayName: 'Horta da Lúcia', status: 'ACTIVE');
      late _StoreNotifier notifier;
      await tester.pumpWidget(ProviderScope(
        overrides: [
          marketplaceProvider.overrideWith((ref) => notifier = _StoreNotifier(ref, store)),
          currentTerritoryNameProvider.overrideWithValue('Camburi'),
        ],
        child: MaterialApp(
          locale: const Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          home: Scaffold(
            body: Consumer(
              builder: (_, ref, __) => MyStoreTab(
                state: ref.watch(marketplaceProvider),
                notifier: ref.read(marketplaceProvider.notifier),
              ),
            ),
          ),
        ),
      ));
      await tester.pumpAndSettle();
      final label = find.text('Produzo aqui');
      await tester.scrollUntilVisible(label, 200, scrollable: find.byType(Scrollable).first);
      await tester.ensureVisible(label);
      await tester.pumpAndSettle();

      final row = find.ancestor(of: label, matching: find.byType(Row)).first;
      await tester.tap(find.descendant(of: row, matching: find.byType(Switch)));
      await tester.pumpAndSettle();

      expect(notifier.marks, [true]);
    });

    test('a marca vai para a loja certa e volta na resposta', () async {
      final adapter = _StoreAdapter();
      final client = BffClient(config: const AppConfig(bffBaseUrl: 'http://bff'), accessToken: 't');
      client.dio.httpClientAdapter = adapter;

      final store = await MarketplaceRepository(client: client).setProducesLocally(storeId: 's1', enabled: true);

      expect(adapter.sent!.method, 'PUT');
      expect(adapter.sent!.uri.path, endsWith('/marketplace-v1/stores/s1/produces-locally'));
      expect(adapter.sent!.data, {'enabled': true});
      expect(store.producesLocally, isTrue);
    });
  });
}
