import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/features/fiscal/data/merchant_fiscal.dart';
import 'package:arah_app/features/fiscal/presentation/merchant_fiscal_providers.dart';
import 'package:arah_app/features/fiscal/presentation/merchant_fiscal_screen.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeRepo implements MerchantFiscalRepository {
  _FakeRepo(this.current);

  MerchantFiscalStatus current;
  final calls = <String>[];

  int statusCalls = 0;

  @override
  Future<MerchantFiscalStatus> status(String storeId) async {
    statusCalls++;
    return current;
  }

  @override
  Future<MerchantFiscalStatus> submit(
    String storeId, {
    required String taxIdType,
    required String taxId,
    required String legalName,
    required String municipalityIbge,
    required String taxRegime,
    String? cnae,
  }) async {
    calls.add('submit:$storeId:$taxIdType:${BrazilianDocument.digits(taxId)}:$legalName:$municipalityIbge:$taxRegime');
    if (taxId.contains('9')) throw ApiException('HTTP 400', statusCode: 400);
    return current;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_FakeRepo repo) => ProviderScope(
      overrides: [merchantFiscalRepositoryProvider.overrideWithValue(repo)],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: GoRouter(routes: [
          GoRoute(path: '/', builder: (_, __) => const MerchantFiscalScreen(storeId: 's1')),
        ]),
      ),
    );

void _tall(WidgetTester tester) {
  tester.view.physicalSize = const Size(1080, 2600);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
}

void main() {
  test('AC-62a-5: CPF e CNPJ conferem os dígitos; avisos abrem o cadastro', () {
    expect(BrazilianDocument.isValidCpf('52998224725'), isTrue);
    expect(BrazilianDocument.isValidCpf('52998224726'), isFalse);
    expect(BrazilianDocument.isValidCpf('11111111111'), isFalse);
    expect(BrazilianDocument.isValidCnpj('11222333000181'), isTrue);
    expect(BrazilianDocument.isValidCnpj('11222333000180'), isFalse);
    final at = DateTime.utc(2026, 12, 4);
    expect(
      NotificationItem(id: 'n', kind: 'merchant.kyc.approved', title: '', dataJson: '{"storeId":"s1"}', createdAtUtc: at).route,
      '/store-fiscal?storeId=s1',
    );
  });

  testWidgets('AC-62a-5: território que exige o cadastro; CPF inválido não sai; o válido vai com o município do território',
      (tester) async {
    _tall(tester);
    final repo = _FakeRepo(const MerchantFiscalStatus(storeId: 's1', required: true, canSell: false, defaultMunicipalityIbge: '3550308'));
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.textContaining('Este território pede o cadastro fiscal'), findsOneWidget);
    expect(find.text('3550308'), findsOneWidget);

    await tester.enterText(find.widgetWithText(TextField, 'CPF'), '529.982.247-26');
    await tester.enterText(find.widgetWithText(TextField, 'Nome completo'), 'Marta Souza');
    await tester.tap(find.text('Enviar para conferência'));
    await tester.pumpAndSettle();
    expect(repo.calls, isEmpty);
    expect(find.text('Confira o CPF: os dígitos não batem.'), findsOneWidget);

    await tester.enterText(find.widgetWithText(TextField, 'CPF'), '111.444.777-35');
    await tester.tap(find.text('Enviar para conferência'));
    await tester.pumpAndSettle();
    expect(repo.calls, ['submit:s1:Cpf:11144477735:Marta Souza:3550308:PessoaFisica']);
  });

  testWidgets('AC-62a-5: com CNPJ o regime passa a ser de empresa; recusa mostra o motivo', (tester) async {
    _tall(tester);
    final repo = _FakeRepo(const MerchantFiscalStatus(
      storeId: 's1',
      required: true,
      canSell: false,
      profile: MerchantFiscalProfile(
        taxIdType: 'Cpf',
        taxId: '11144477735',
        legalName: 'Marta Souza',
        municipalityIbge: '3550308',
        taxRegime: 'PessoaFisica',
        kycStatus: 'Rejected',
        reviewNote: 'Nome diferente do CPF',
      ),
    ));
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.textContaining('Nome diferente do CPF'), findsOneWidget);
    // Ao abrir, a tela busca a situação de novo (o cache de Minha loja pode estar antigo).
    expect(repo.statusCalls, greaterThanOrEqualTo(2));
    await tester.tap(find.text('CNPJ'));
    await tester.pumpAndSettle();
    expect(find.text('MEI'), findsOneWidget);
    expect(find.text('Razão social'), findsOneWidget);
  });
}
