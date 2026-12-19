import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/marketplace/data/models/item_feedback.dart';
import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:arah_app/features/marketplace/data/saved_items.dart';
import 'package:arah_app/features/marketplace/data/repositories/item_feedback_repository.dart';
import 'package:arah_app/features/marketplace/presentation/screens/product_detail_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeFeedbackRepository implements ItemFeedbackRepository {
  final rated = <String>[];
  final asked = <String>[];

  @override
  Future<ItemRatings> ratings(String itemId) async => ItemRatings(items: [
        ItemRating(
          id: 'r1',
          userId: 'u2',
          rating: 5,
          comment: 'Peixe fresquinho!',
          createdAt: DateTime.now().toUtc().subtract(const Duration(hours: 3)),
        ),
        ItemRating(
          id: 'r2',
          userId: 'u3',
          rating: 4,
          createdAt: DateTime.now().toUtc().subtract(const Duration(days: 2)),
        ),
      ]);

  @override
  Future<ItemRating?> rate(String itemId, {required int rating, String? comment}) async {
    rated.add('$rating:${comment ?? ''}');
    return null;
  }

  @override
  Future<StoreContact?> ask(String itemId, String message) async {
    asked.add(message);
    return const StoreContact(whatsapp: '+55 12 99999-0000');
  }

  @override
  Future<List<ItemQuestion>> myQuestions(String itemId) async => [
        ItemQuestion.fromJson({
          'id': 'q1',
          'listingId': itemId,
          'message': 'Tem entrega na Barra?',
          'replyMessage': 'Tem sim, às sextas.',
          'createdAtUtc': DateTime.now().toUtc().subtract(const Duration(days: 1)).toIso8601String(),
        })!,
        ItemQuestion.fromJson({
          'id': 'q2',
          'listingId': itemId,
          'message': 'Aceita Pix?',
          'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
        })!,
      ];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeSavedItems implements SavedItemsRepository {
  final saved = <String>[];
  final removed = <String>[];

  @override
  Future<List<SavedMarketItem>> list() async => const [];

  @override
  Future<void> save(String itemId) async => saved.add(itemId);

  @override
  Future<void> remove(String itemId) async => removed.add(itemId);

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

final _savedItems = _FakeSavedItems();

const _item = MarketplaceSearchItem(
  id: 'i1',
  title: 'Peixe do dia',
  description: 'Pescado hoje cedo.',
  priceAmount: 32,
  currency: 'BRL',
  storeName: 'Peixaria da Marta',
);

Future<_FakeFeedbackRepository> _pump(WidgetTester tester) async {
  final repo = _FakeFeedbackRepository();
  tester.view.physicalSize = const Size(800, 2400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  await tester.pumpWidget(ProviderScope(
    overrides: [
      itemFeedbackRepositoryProvider.overrideWithValue(repo),
      savedItemsRepositoryProvider.overrideWithValue(_savedItems),
      currentUserIdProvider.overrideWithValue('me'),
    ],
    child: const MaterialApp(
      locale: Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: ProductDetailScreen(item: _item),
    ),
  ));
  await tester.pumpAndSettle();
  return repo;
}

void main() {
  test('média pelas avaliações quando a API não manda', () {
    final r = ItemRatings(items: [
      ItemRating(id: 'a', userId: 'u', rating: 5, createdAt: DateTime(2026)),
      ItemRating(id: 'b', userId: 'u', rating: 4, createdAt: DateTime(2026)),
    ]);
    expect(r.effectiveAverage, 4.5);
    expect(const ItemRatings(average: 3.2).effectiveAverage, 3.2);
    expect(const ItemRatings().effectiveAverage, isNull);
  });

  test('rótulos no singular quando é um', () async {
    final l10n = await AppLocalizations.delegate.load(const Locale('pt'));
    expect(starsLabel(l10n, 1), '1 estrela');
    expect(starsLabel(l10n, 3), '3 estrelas');
    expect(ratingSummaryLabel(l10n, '5,0', 1), '5,0 · 1 avaliação');
  });

  test('contato da loja: whatsapp primeiro; vazio vira null', () {
    expect(StoreContact.fromJson({'phone': '1', 'whatsapp': '2'})!.best, '2');
    expect(StoreContact.fromJson({'phone': ' '}), isNull);
    expect(StoreContact.fromJson({'website': 'peixaria.com.br'})!.best, 'peixaria.com.br');
  });

  testWidgets('mostra produto, média e avaliações', (tester) async {
    await _pump(tester);
    expect(find.text('Peixe do dia'), findsOneWidget);
    expect(find.text('Peixaria da Marta'), findsOneWidget);
    expect(find.text('4,5 · 2 avaliações'), findsOneWidget);
    expect(find.text('Peixe fresquinho!'), findsOneWidget);
    final semantics = tester.ensureSemantics();
    await tester.pump();
    expect(find.bySemanticsLabel(RegExp('5 estrelas')), findsWidgets);
    semantics.dispose();
  });

  testWidgets('avaliar só envia depois de escolher as estrelas', (tester) async {
    final repo = await _pump(tester);
    await tester.tap(find.text('Avaliar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Enviar avaliação'), warnIfMissed: false);
    await tester.pump();
    expect(repo.rated, isEmpty);

    await tester.tap(find.byTooltip('4 estrelas'));
    await tester.enterText(find.byType(TextField), 'Muito bom');
    await tester.tap(find.text('Enviar avaliação'));
    await tester.pumpAndSettle();
    expect(repo.rated, ['4:Muito bom']);
  });

  testWidgets('perguntar ao vendedor mostra o contato liberado', (tester) async {
    final repo = await _pump(tester);
    await tester.tap(find.text('Perguntar ao vendedor'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'Entrega na Barra?');
    await tester.pump();
    await tester.tap(find.text('Enviar'));
    await tester.pumpAndSettle();
    expect(repo.asked, ['Entrega na Barra?']);
    expect(find.text('+55 12 99999-0000'), findsOneWidget);
  });

  testWidgets('minhas perguntas mostram a resposta da loja ou que falta responder', (tester) async {
    await _pump(tester);
    expect(find.text('SUAS PERGUNTAS'), findsOneWidget);
    expect(find.text('Tem entrega na Barra?'), findsOneWidget);
    expect(find.text('A loja respondeu: Tem sim, às sextas.'), findsOneWidget);
    expect(find.text('Esperando a resposta da loja.'), findsOneWidget);
  });

  testWidgets('marcador salva e tira o produto dos salvos', (tester) async {
    await _pump(tester);

    await tester.tap(find.byTooltip('Salvar'));
    await tester.pumpAndSettle();
    expect(_savedItems.saved, contains('i1'));
    expect(find.byTooltip('Tirar dos salvos'), findsOneWidget);

    await tester.tap(find.byTooltip('Tirar dos salvos'));
    await tester.pumpAndSettle();
    expect(_savedItems.removed, contains('i1'));
    expect(find.byTooltip('Salvar'), findsOneWidget);
  });
}
