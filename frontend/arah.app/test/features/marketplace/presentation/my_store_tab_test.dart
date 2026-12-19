import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/marketplace/data/models/market_fees.dart';
import 'package:arah_app/features/marketplace/data/models/store_activity.dart';
import 'package:arah_app/features/marketplace/data/place_claims.dart';
import 'package:arah_app/features/marketplace/presentation/providers/market_fees_provider.dart';
import 'package:arah_app/features/marketplace/presentation/widgets/store_activity_section.dart';
import 'package:arah_app/features/marketplace/data/models/seller_balance.dart';
import 'package:arah_app/features/marketplace/data/models/store_item.dart';
import 'package:arah_app/features/marketplace/data/models/store_product.dart';
import 'package:arah_app/features/marketplace/presentation/providers/marketplace_provider.dart';
import 'package:arah_app/features/marketplace/presentation/widgets/my_store_tab.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _app(MarketplaceState state, {List<Override> extra = const []}) => ProviderScope(
      overrides: [currentTerritoryNameProvider.overrideWithValue('Camburi'), ...extra],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(
          body: Consumer(
            builder: (context, ref, _) => MyStoreTab(
              state: state,
              notifier: ref.read(marketplaceProvider.notifier),
            ),
          ),
        ),
      ),
    );

void main() {
  testWidgets('sem loja: convite para abrir, como no UI kit', (tester) async {
    await tester.pumpWidget(_app(const MarketplaceState()));
    await tester.pumpAndSettle();

    expect(find.text('Abra sua loja'), findsOneWidget);
    expect(find.text('Receba via PIX'), findsOneWidget);
    // O botão fica abaixo da dobra: a lista é preguiçosa.
    await tester.scrollUntilVisible(find.text('Abrir minha loja'), 200,
        scrollable: find.byType(Scrollable).first);
    expect(find.text('Abrir minha loja'), findsOneWidget);
  });

  testWidgets('com loja: cabeçalho, saldo, pagamento e produtos', (tester) async {
    const state = MarketplaceState(
      myStore: MyStore(
        id: 's1',
        territoryId: 't1',
        displayName: 'Peixaria da Marta',
        status: 'ACTIVE',
        paymentsEnabled: true,
      ),
      sellerBalance: SellerBalance(
        pendingAmountInCents: 1250,
        readyForPayoutAmountInCents: 8000,
        paidAmountInCents: 0,
        currency: 'BRL',
      ),
      myProducts: [
        StoreProduct(
          id: 'p1',
          territoryId: 't1',
          storeId: 's1',
          type: 'PRODUCT',
          title: 'Robalo fresco',
          pricingType: 'FIXED',
          status: 'ACTIVE',
          priceAmount: 45,
          currency: 'BRL',
        ),
      ],
    );
    await tester.pumpWidget(_app(state));
    await tester.pumpAndSettle();

    expect(find.text('Peixaria da Marta'), findsOneWidget);
    expect(find.text('Loja ativa em Camburi'), findsOneWidget);
    expect(find.text('Pronto para saque'), findsOneWidget);
    expect(find.text('PAGAMENTOS'), findsOneWidget);
    await tester.scrollUntilVisible(find.text('Robalo fresco'), 200,
        scrollable: find.byType(Scrollable).first);
    expect(find.text('Robalo fresco'), findsOneWidget);
  });

  testWidgets('loja pausada mostra o status real', (tester) async {
    const state = MarketplaceState(
      myStore: MyStore(
        id: 's1',
        territoryId: 't1',
        displayName: 'Peixaria da Marta',
        status: 'PAUSED',
      ),
    );
    await tester.pumpWidget(_app(state));
    await tester.pumpAndSettle();

    expect(find.text('Loja ativa em Camburi'), findsNothing);
    expect(find.text('Status: Pausada'), findsOneWidget);
  });

  testWidgets('sem loja: mostra que não tem mensalidade', (tester) async {
    await tester.pumpWidget(_app(const MarketplaceState()));
    await tester.pumpAndSettle();
    await tester.scrollUntilVisible(find.text('Sem mensalidade'), 200,
        scrollable: find.byType(Scrollable).first);
    expect(find.text('Sem mensalidade'), findsOneWidget);
  });

  testWidgets('com loja: taxa do território e a taxa de cada venda', (tester) async {
    const state = MarketplaceState(
      myStore: MyStore(
        id: 's1',
        territoryId: 't1',
        displayName: 'Peixaria da Marta',
        status: 'ACTIVE',
        paymentsEnabled: true,
      ),
    );
    await tester.pumpWidget(_app(state, extra: [
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      marketFeesProvider.overrideWith((ref, id) async => const MarketFees(
            fees: [MarketFee(itemType: 'PRODUCT', isPercentage: true, percent: 8)],
            implementerPercent: 40,
            territoryFundPercent: 30,
            platformPercent: 30,
          )),
      storeSalesProvider.overrideWith((ref, id) async => [
            SellerSale(
              id: 'v1',
              netAmountInCents: 4600,
              grossAmountInCents: 5000,
              platformFeeInCents: 400,
              currency: 'BRL',
              status: 'Pending',
              createdAt: DateTime.utc(2026, 12, 19),
            ),
          ]),
      receivedInquiriesProvider.overrideWith((ref, id) async => const []),
      myPlaceClaimsProvider.overrideWith((ref, id) async => const []),
    ]));
    await tester.pumpAndSettle();

    expect(find.text('Taxa do Mercado'), findsOneWidget);
    expect(find.text('Sem mensalidade: 8% de cada venda confirmada pelo app, descontado no repasse.'),
        findsOneWidget);

    await tester.tap(find.text('Taxa do Mercado'));
    await tester.pumpAndSettle();
    expect(find.textContaining('30% vai para o fundo do território'), findsOneWidget);
    expect(find.text('Venda combinada pelo chat e paga por fora não tem taxa.'), findsOneWidget);
    Navigator.of(tester.element(find.text('Venda combinada pelo chat e paga por fora não tem taxa.'))).pop();
    await tester.pumpAndSettle();

    await tester.scrollUntilVisible(find.textContaining('Aguardando liberação · taxa'), 200,
        scrollable: find.byType(Scrollable).first);
    expect(find.textContaining('Aguardando liberação · taxa'), findsOneWidget);
  });

  testWidgets('taxas diferentes por tipo aparecem uma a uma', (tester) async {
    const state = MarketplaceState(
      myStore: MyStore(id: 's1', territoryId: 't1', displayName: 'Peixaria da Marta', status: 'ACTIVE'),
    );
    await tester.pumpWidget(_app(state, extra: [
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      marketFeesProvider.overrideWith((ref, id) async => const MarketFees(fees: [
            MarketFee(itemType: 'PRODUCT', isPercentage: true, percent: 8),
            MarketFee(itemType: 'SERVICE', isPercentage: false, fixedAmount: 2.5),
          ])),
      storeSalesProvider.overrideWith((ref, id) async => const []),
      receivedInquiriesProvider.overrideWith((ref, id) async => const []),
      myPlaceClaimsProvider.overrideWith((ref, id) async => const []),
    ]));
    await tester.pumpAndSettle();

    expect(find.textContaining('Produtos: 8% · Serviços:'), findsOneWidget);
    expect(find.textContaining('por unidade'), findsOneWidget);
  });

  test('percentLabel usa vírgula em português e ponto em inglês', () {
    expect(percentLabel(8), '8');
    expect(percentLabel(7.5), '7,5');
    expect(percentLabel(7.5, languageCode: 'en'), '7.5');
    expect(percentLabel(8.25), '8,25');
    expect(percentLabel(8.2), '8,2');
  });

  test('MarketFees lê taxas, divisão e assinatura', () {
    final fees = MarketFees.fromJson({
      'fees': [
        {'itemType': 'PRODUCT', 'mode': 'PERCENTAGE', 'percent': 8, 'currency': 'BRL'},
        {'itemType': 'SERVICE', 'mode': 'FIXED', 'fixedAmount': 2.505},
      ],
      'split': {'implementerPercent': 40, 'territoryFundPercent': 30, 'platformPercent': 30},
      'subscriptionRequired': false,
    });
    expect(fees.uniformPercent, isNull);
    expect(fees.fees.last.fixedAmount, 2.505);
    expect(fees.hasSplit, isTrue);
    expect(fees.subscriptionRequired, isFalse);
    expect(MarketFees.fromJson(null).fees, isEmpty);
  });
}
