import 'package:arah_app/features/numbers/data/owner_numbers.dart';
import 'package:arah_app/features/numbers/presentation/owner_numbers_section.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _app(Widget section, Future<OwnerNumbers> Function() load) => ProviderScope(
      overrides: [ownerNumbersProvider.overrideWith((ref, id) => load())],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(body: SingleChildScrollView(child: section)),
      ),
    );

void main() {
  const store = StoreNumbersSection(territoryId: 't1');
  const stays = StayNumbersSection(territoryId: 't1');

  test('os números vêm da API; sem loja nem hospedagem, vêm vazios', () {
    final numbers = OwnerNumbers.fromJson({
      'month': '2027-01-01',
      'store': {
        'current': {'sales': 2, 'soldAmount': 42.5, 'currency': 'BRL'},
        'previous': {'sales': 1, 'soldAmount': null, 'currency': null},
      },
      'stays': {
        'current': {'stays': 1, 'nights': 5, 'agreedCents': 25000},
        'previous': {'stays': 0, 'nights': 2, 'agreedCents': 0},
        'waitingReply': 3,
      },
    });
    expect(numbers.store!.current.soldAmount, 42.5);
    expect(numbers.store!.previous.soldAmount, isNull);
    expect(numbers.stays!.current.nights, 5);
    expect(numbers.waitingReply, 3);

    final none = OwnerNumbers.fromJson({'month': '2027-01-01', 'store': null, 'stays': null});
    expect(none.store, isNull);
    expect(none.stays, isNull);
  });

  testWidgets('loja: este mês à direita e o mês passado embaixo', (tester) async {
    await tester.pumpWidget(_app(
      store,
      () async => const OwnerNumbers(store: (
        current: StoreMonth(sales: 3, soldAmount: 120, currency: 'BRL'),
        previous: StoreMonth(sales: 12),
      )),
    ));
    await tester.pumpAndSettle();

    expect(find.text('ESTE MÊS'), findsOneWidget);
    expect(find.text('3'), findsOneWidget);
    expect(find.text('Mês passado: 12'), findsOneWidget);
    expect(find.textContaining('120,00'), findsOneWidget);
    // Moedas diferentes não são somadas: um traço, e não zero.
    expect(find.text('Mês passado: —'), findsOneWidget);
  });

  testWidgets('hospedagem: pedidos esperando resposta só aparecem quando há', (tester) async {
    OwnerNumbers numbers(int waiting) => OwnerNumbers(
          stays: (
            current: const StayMonth(stays: 2, nights: 7, agreedCents: 63000),
            previous: const StayMonth(stays: 1, nights: 4, agreedCents: 36000),
          ),
          waitingReply: waiting,
        );
    await tester.pumpWidget(_app(stays, () async => numbers(1)));
    await tester.pumpAndSettle();
    expect(find.text('Noites ocupadas'), findsOneWidget);
    expect(find.textContaining('630,00'), findsOneWidget);
    expect(find.text('Pedidos esperando sua resposta'), findsOneWidget);

    await tester.pumpWidget(const SizedBox());
    await tester.pumpWidget(_app(stays, () async => numbers(0)));
    await tester.pumpAndSettle();
    expect(find.text('Noites ocupadas'), findsOneWidget);
    expect(find.text('Pedidos esperando sua resposta'), findsNothing);
  });

  testWidgets('quem não vende não vê o quadro; se falhar, a tela diz', (tester) async {
    await tester.pumpWidget(_app(store, () async => const OwnerNumbers()));
    await tester.pumpAndSettle();
    expect(find.text('ESTE MÊS'), findsNothing);

    await tester.pumpWidget(const SizedBox());
    await tester.pumpWidget(_app(store, () => Future.error(Exception('sem rede'))));
    await tester.pumpAndSettle();
    expect(find.text('Não foi possível carregar os seus números.'), findsOneWidget);
  });
}
