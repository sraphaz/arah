import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/features/purchases/data/purchases.dart';
import 'package:arah_app/features/purchases/presentation/purchases_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeRepo extends PurchasesRepository {
  _FakeRepo() : super(client: BffClient(config: const AppConfig(bffBaseUrl: 'http://test')));

  final confirmed = <String>[];

  @override
  Future<void> confirmReceived(String id) async => confirmed.add(id);
}

Widget _app(List<Override> overrides) => ProviderScope(
      overrides: overrides,
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: const PurchasesScreen(),
      ),
    );

void main() {
  testWidgets('compra esperando: confirma "recebi o pedido"', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app([
      purchasesRepositoryProvider.overrideWithValue(repo),
      myPurchasesProvider.overrideWith((ref) async => [
            Purchase(
              id: 'c1',
              totalAmount: 50,
              currency: 'BRL',
              createdAt: DateTime.now().toUtc(),
              storeName: 'Doces da Vila (demo)',
              awaitingReceipt: true,
            ),
          ]),
    ]));
    await tester.pumpAndSettle();

    expect(find.text('Doces da Vila (demo)'), findsOneWidget);
    await tester.tap(find.text('Recebi o pedido'));
    await tester.pumpAndSettle();

    expect(repo.confirmed, ['c1']);
    expect(find.text('Recebi o pedido'), findsNothing);
    expect(find.text('Recebido'), findsOneWidget);
  });

  testWidgets('sem compras: estado vazio leva ao Mercado', (tester) async {
    await tester.pumpWidget(_app([myPurchasesProvider.overrideWith((ref) async => const [])]));
    await tester.pumpAndSettle();
    expect(find.text('Você ainda não comprou pelo app.'), findsOneWidget);
    expect(find.text('Ir ao Mercado'), findsOneWidget);
  });

  test('Purchase lê a resposta da API', () {
    final p = Purchase.fromJson({
      'id': 'c1',
      'totalAmount': 12.5,
      'currency': 'BRL',
      'createdAtUtc': '2026-12-19T10:00:00Z',
      'storeName': 'Horta (demo)',
      'awaitingReceipt': true,
    })!;
    expect(p.totalAmount, 12.5);
    expect(p.awaitingReceipt, isTrue);
    expect(Purchase.fromJson({'id': ''}), isNull);
  });
}
