import 'package:arah_app/features/payments/data/receiving_account.dart';
import 'package:arah_app/features/payments/presentation/receiving_account_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeRepo implements ReceivingAccountRepository {
  _FakeRepo([this.current]);

  ReceivingAccount? current;
  final calls = <String>[];

  @override
  Future<ReceivingAccount?> get() async => current;

  @override
  Future<ReceivingAccount> save({
    required String holderName,
    required ReceivingDocumentType documentType,
    required String document,
    required PixKeyType pixKeyType,
    required String pixKey,
  }) async {
    calls.add('save:$holderName:${documentType.api}:$document:${pixKeyType.api}:$pixKey');
    return current = ReceivingAccount(
      holderName: holderName,
      documentType: documentType,
      documentMasked: '***.982.247-**',
      pixKeyType: pixKeyType,
      pixKey: pixKey,
      status: 'Active',
      canReceive: true,
    );
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_FakeRepo repo) => ProviderScope(
      overrides: [receivingAccountRepositoryProvider.overrideWithValue(repo)],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ReceivingAccountScreen(),
      ),
    );

void main() {
  test('CPF, CNPJ e chave Pix seguem as mesmas regras da API', () {
    expect(isValidCpf('529.982.247-25'), isTrue);
    expect(isValidCpf('529.982.247-24'), isFalse);
    expect(isValidCpf('111.111.111-11'), isFalse);
    expect(isValidCnpj('11.222.333/0001-81'), isTrue);
    expect(isValidCnpj('11.222.333/0001-82'), isFalse);
    expect(isValidPixKey(PixKeyType.phone, '(11) 98765-4321'), isTrue);
    expect(isValidPixKey(PixKeyType.phone, '1234'), isFalse);
    expect(isValidPixKey(PixKeyType.email, 'ana@exemplo.com'), isTrue);
    expect(isValidPixKey(PixKeyType.random, '1f0e2c3a-1b2c-4d5e-8f90-123456789abc'), isTrue);
  });

  testWidgets('cadastra com CPF e usa o CPF como chave quando ela fica em branco', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('Receber pelo Arah'), findsOneWidget);
    await tester.enterText(find.widgetWithText(TextField, 'Nome do titular'), 'Dona Marta');
    await tester.enterText(find.widgetWithText(TextField, 'CPF'), '529.982.247-24');
    await tester.tap(find.text('Salvar'));
    await tester.pump();
    expect(find.text('CPF inválido.'), findsOneWidget);
    expect(repo.calls, isEmpty);

    await tester.enterText(find.widgetWithText(TextField, 'CPF'), '529.982.247-25');
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();
    expect(repo.calls, ['save:Dona Marta:Cpf:52998224725:Cpf:52998224725']);
    expect(find.text('Pronto para receber'), findsOneWidget);
  });

  testWidgets('conta em análise avisa que os dados estão guardados', (tester) async {
    final repo = _FakeRepo(const ReceivingAccount(
      holderName: 'Dona Marta',
      documentType: ReceivingDocumentType.cpf,
      documentMasked: '***.982.247-**',
      pixKeyType: PixKeyType.email,
      pixKey: 'marta@exemplo.com',
      status: 'Pending',
    ));
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();
    expect(find.text('Em análise'), findsOneWidget);
    expect(find.textContaining('Seus dados estão guardados'), findsOneWidget);
  });
}
