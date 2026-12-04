import 'dart:async';

import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/features/subscriptions/data/models/subscription_models.dart';
import 'package:arah_app/features/subscriptions/data/repositories/subscriptions_repository.dart';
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

class _FakeRepo implements SubscriptionsRepository {
  final subscribed = <String>[];
  Completer<void>? hold;

  @override
  Future<SubscriptionCoupon> validateCoupon(String code) async {
    if (hold != null) await hold!.future;
    if (code.trim().toUpperCase() != 'BEMVINDO10') {
      throw ApiException('Coupon not found.', statusCode: 404);
    }
    return SubscriptionCoupon.fromJson({
      'code': 'BEMVINDO10',
      'name': 'Bem-vindo',
      'discountType': 'Percentage',
      'discountValue': 10,
    })!;
  }

  @override
  Future<MySubscription> subscribe({
    required String planId,
    String? territoryId,
    String? couponCode,
  }) async {
    subscribed.add('$planId:$couponCode');
    return MySubscription(id: 's1', planId: planId, status: 'ACTIVE');
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(SubscriptionsState state, {SubscriptionsRepository? repo}) => ProviderScope(
      overrides: [
        subscriptionsProvider
            .overrideWith((ref) => _FakeSubscriptionsNotifier(ref, state)),
        if (repo != null) subscriptionsRepositoryProvider.overrideWithValue(repo),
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

  test('desconto do cupom: percentual, fixo e nunca negativo', () {
    const pct = SubscriptionCoupon(code: 'A', name: 'A', isPercentage: true, value: 10);
    const fixed = SubscriptionCoupon(code: 'B', name: 'B', isPercentage: false, value: 5);
    const big = SubscriptionCoupon(code: 'C', name: 'C', isPercentage: false, value: 50);
    expect(pct.apply(19.9), 17.91);
    expect(fixed.apply(19.9), 14.9);
    expect(big.apply(19.9), 0);
    expect(
      SubscriptionCoupon.fromJson({'code': 'X', 'discountType': 'FixedAmount', 'discountValue': 3})!
          .isPercentage,
      isFalse,
    );
  });

  testWidgets('cupom válido mostra o desconto e vai junto na assinatura', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(const SubscriptionsState(plans: _plans), repo: repo));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Guardião'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Tenho um cupom'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'bemvindo10');
    await tester.tap(find.text('Aplicar'));
    await tester.pumpAndSettle();

    expect(find.text('Cupom Bem-vindo: 10% de desconto'), findsOneWidget);
    expect(find.textContaining(RegExp(r'^Você paga R\$\s17,91$')), findsOneWidget);

    await tester.tap(find.text('Apoiar o território'));
    await tester.pumpAndSettle();
    expect(repo.subscribed, ['p2:BEMVINDO10']);
  });

  testWidgets('cupom que não existe avisa no campo', (tester) async {
    await tester.pumpWidget(_app(const SubscriptionsState(plans: _plans), repo: _FakeRepo()));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Tenho um cupom'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'NADA');
    await tester.tap(find.text('Aplicar'));
    await tester.pumpAndSettle();
    expect(find.text('Cupom não encontrado.'), findsOneWidget);
    expect(find.text('Tenho um cupom'), findsNothing);
  });

  testWidgets('assinar fica desligado enquanto o cupom é conferido', (tester) async {
    final repo = _FakeRepo()..hold = Completer<void>();
    await tester.pumpWidget(_app(const SubscriptionsState(plans: _plans), repo: repo));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Guardião'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Tenho um cupom'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'BEMVINDO10');
    await tester.tap(find.text('Aplicar'));
    await tester.pump();

    await tester.tap(find.text('Apoiar o território'));
    await tester.pump();
    expect(repo.subscribed, isEmpty);

    repo.hold!.complete();
    await tester.pumpAndSettle();
    await tester.tap(find.text('Apoiar o território'));
    await tester.pumpAndSettle();
    expect(repo.subscribed, ['p2:BEMVINDO10']);
  });
}
