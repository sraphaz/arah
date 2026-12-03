import 'package:arah_app/features/subscriptions/data/models/subscription_models.dart';
import 'package:arah_app/features/subscriptions/presentation/providers/subscriptions_provider.dart';
import 'package:arah_app/features/subscriptions/presentation/screens/subscriptions_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeSubscriptionsNotifier extends SubscriptionsNotifier {
  _FakeSubscriptionsNotifier(super.ref, SubscriptionsState initial) {
    state = initial;
  }

  @override
  Future<void> refresh() async {}
}

Widget _app(SubscriptionsState state) => ProviderScope(
      overrides: [
        subscriptionsProvider
            .overrideWith((ref) => _FakeSubscriptionsNotifier(ref, state)),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: SubscriptionsScreen(),
      ),
    );

const _plans = [
  SubscriptionPlan(
      id: 'p1', name: 'Apoiador', description: 'Mantém o mapa no ar.', priceAmount: 9.9, currency: 'BRL'),
  SubscriptionPlan(
      id: 'p2', name: 'Guardião', description: 'Ajuda a curadoria.', priceAmount: 19.9, currency: 'BRL'),
];

void main() {
  testWidgets('planos em cards; escolher libera "Apoiar o território"',
      (tester) async {
    await tester.pumpWidget(_app(const SubscriptionsState(plans: _plans)));
    await tester.pumpAndSettle();

    expect(find.text('Apoiador'), findsOneWidget);
    expect(find.textContaining(RegExp(r'^R\$\s9,90$')), findsOneWidget);
    expect(find.text('Escolha um plano'), findsOneWidget);
    await tester.tap(find.text('Guardião'));
    await tester.pumpAndSettle();
    expect(find.text('Apoiar o território'), findsOneWidget);
  });

  testWidgets('assinatura ativa aparece com o nome do plano e Plano atual',
      (tester) async {
    await tester.pumpWidget(_app(const SubscriptionsState(
      plans: _plans,
      mySubscription: MySubscription(id: 's1', planId: 'p1', status: 'ACTIVE'),
    )));
    await tester.pumpAndSettle();

    expect(find.text('Minha assinatura'), findsOneWidget);
    expect(find.text('Plano atual'), findsOneWidget);
  });
}
