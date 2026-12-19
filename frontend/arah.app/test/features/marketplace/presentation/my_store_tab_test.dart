import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/features/marketplace/data/models/seller_balance.dart';
import 'package:arah_app/features/marketplace/data/models/store_item.dart';
import 'package:arah_app/features/marketplace/data/models/store_product.dart';
import 'package:arah_app/features/marketplace/presentation/providers/marketplace_provider.dart';
import 'package:arah_app/features/marketplace/presentation/widgets/my_store_tab.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _app(MarketplaceState state) => ProviderScope(
      overrides: [currentTerritoryNameProvider.overrideWithValue('Camburi')],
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
}
