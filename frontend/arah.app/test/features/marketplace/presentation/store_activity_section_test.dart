import 'package:arah_app/features/marketplace/data/models/store_activity.dart';
import 'package:arah_app/features/marketplace/data/models/store_product.dart';
import 'package:arah_app/features/marketplace/data/repositories/store_activity_repository.dart';
import 'package:arah_app/features/marketplace/presentation/widgets/store_activity_section.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeActivityRepository implements StoreActivityRepository {
  _FakeActivityRepository({this.empty = false});

  final bool empty;
  final replies = <String>[];

  @override
  Future<void> reply(String inquiryId, String message) async {
    replies.add('$inquiryId:$message');
  }

  @override
  Future<List<SellerSale>> sales(String territoryId) async => empty
      ? const []
      : [
          SellerSale(
            id: 's1',
            netAmountInCents: 2880,
            grossAmountInCents: 3200,
            currency: 'BRL',
            status: 'ReadyForPayout',
            createdAt: DateTime.now().toUtc().subtract(const Duration(hours: 2)),
          ),
        ];

  @override
  Future<List<ReceivedInquiry>> receivedInquiries(String territoryId) async => empty
      ? const []
      : [
          ReceivedInquiry(
            id: 'q1',
            listingId: 'i1',
            message: 'Entrega na Barra?',
            createdAt: DateTime.now().toUtc().subtract(const Duration(minutes: 10)),
          ),
          ReceivedInquiry(
            id: 'q2',
            listingId: 'i1',
            message: 'Aceita Pix?',
            createdAt: DateTime.now().toUtc().subtract(const Duration(hours: 3)),
            replyMessage: 'Aceito sim.',
          ),
        ];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(StoreActivityRepository repo, List<StoreProduct> products) => ProviderScope(
      overrides: [storeActivityRepositoryProvider.overrideWithValue(repo)],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(
          body: SingleChildScrollView(
            child: StoreActivitySection(territoryId: 't1', products: products),
          ),
        ),
      ),
    );

void main() {
  test('venda e pergunta vêm da API', () {
    final sale = SellerSale.fromJson({
      'id': 's1',
      'netAmountInCents': 2880,
      'grossAmountInCents': 3200,
      'currency': 'BRL',
      'status': 'Paid',
      'createdAtUtc': '2026-12-01T10:00:00Z',
    })!;
    expect(sale.netAmountInCents, 2880);
    expect(ReceivedInquiry.fromJson({'listingId': 'x'}), isNull);
  });

  testWidgets('vendas com valor líquido e status; pergunta com o produto', (tester) async {
    final product = StoreProduct.fromJson({
      'id': 'i1',
      'storeId': 'st1',
      'title': 'Peixe do dia',
      'status': 'Active',
    });
    await tester.pumpWidget(_app(_FakeActivityRepository(), [product]));
    await tester.pumpAndSettle();

    expect(find.textContaining('28,80'), findsOneWidget);
    expect(find.text('Pronta para repasse'), findsOneWidget);
    expect(find.text('Peixe do dia'), findsWidgets);
    expect(find.text('Entrega na Barra?'), findsOneWidget);
  });

  testWidgets('sem vendas nem perguntas, explica o que vai aparecer', (tester) async {
    await tester.pumpWidget(_app(_FakeActivityRepository(empty: true), const []));
    await tester.pumpAndSettle();

    expect(find.text('Nenhuma venda ainda. Quando alguém pagar, aparece aqui.'), findsOneWidget);
    expect(find.text('Nenhuma pergunta ainda.'), findsOneWidget);
  });

  testWidgets('responder uma pergunta recebida', (tester) async {
    final repo = _FakeActivityRepository();
    final product = StoreProduct.fromJson({'id': 'i1', 'storeId': 'st1', 'title': 'Peixe do dia', 'status': 'Active'});
    await tester.pumpWidget(_app(repo, [product]));
    await tester.pumpAndSettle();

    expect(find.text('Respondida'), findsOneWidget);
    await tester.tap(find.text('Entrega na Barra?'));
    await tester.pumpAndSettle();
    expect(find.text('Responder pergunta'), findsOneWidget);
    await tester.enterText(find.byType(TextField), 'Entrego sim, às sextas.');
    await tester.pump();
    await tester.ensureVisible(find.text('Enviar resposta'));
    await tester.pumpAndSettle();
    expect(find.text('Não foi possível enviar a resposta.'), findsNothing);
    await tester.tap(find.text('Enviar resposta'));
    await tester.pumpAndSettle();
    expect(find.text('Não foi possível enviar a resposta.'), findsNothing);
    expect(repo.replies, ['q1:Entrego sim, às sextas.']);
    expect(find.text('Resposta enviada.'), findsOneWidget);
  });
}
