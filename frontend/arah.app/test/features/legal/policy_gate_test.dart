import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/features/legal/data/models/policy_document.dart';
import 'package:arah_app/features/legal/data/repositories/legal_repository.dart';
import 'package:arah_app/features/legal/presentation/providers/legal_providers.dart';
import 'package:arah_app/features/legal/presentation/widgets/account_data_actions.dart';
import 'package:arah_app/features/legal/presentation/widgets/policy_gate.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

/// Repositório em memória: [pending] some conforme os aceites chegam.
class _FakeLegalRepository implements LegalRepository {
  _FakeLegalRepository(this.pending, {this.failure});

  final List<PolicyDocument> pending;
  final Object? failure;
  final accepted = <String>[];

  @override
  Future<List<PolicyDocument>> getPending(PolicyKind kind) async {
    final error = failure;
    if (error != null) throw error;
    return pending.where((d) => d.kind == kind && !accepted.contains(d.id)).toList();
  }

  @override
  Future<void> accept(PolicyDocument doc) async => accepted.add(doc.id);

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

const _terms = PolicyDocument(
  kind: PolicyKind.terms,
  id: 't1',
  version: '2.0',
  title: 'Termos de uso do Arah',
  content: 'Texto dos termos.',
);

const _privacy = PolicyDocument(
  kind: PolicyKind.privacy,
  id: 'p1',
  version: '1.1',
  title: '',
  content: 'Texto da política.',
);

Widget _app(LegalRepository repo, Widget home) => ProviderScope(
      overrides: [legalRepositoryProvider.overrideWithValue(repo)],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: home,
      ),
    );

void main() {
  testWidgets('sem pendência, mostra o app direto', (tester) async {
    await tester.pumpWidget(_app(
      _FakeLegalRepository(const []),
      const PolicyGate(child: Text('APP')),
    ));
    await tester.pumpAndSettle();
    expect(find.text('APP'), findsOneWidget);
  });

  testWidgets('sem rede segue para o app',
      (tester) async {
    await tester.pumpWidget(_app(
      _FakeLegalRepository(const [], failure: ApiException('offline')),
      const PolicyGate(child: Text('APP')),
    ));
    await tester.pumpAndSettle();
    expect(find.text('APP'), findsOneWidget);
  });

  testWidgets('erro do servidor não deixa entrar sem o aceite', (tester) async {
    await tester.pumpWidget(_app(
      _FakeLegalRepository(const [],
          failure: ApiException('boom', statusCode: 500)),
      const PolicyGate(child: Text('APP')),
    ));
    await tester.pumpAndSettle();
    expect(find.text('APP'), findsNothing);
    expect(find.text('Não foi possível carregar o documento.'), findsOneWidget);
  });

  testWidgets('com termos pendentes, pede o aceite e libera depois',
      (tester) async {
    final repo = _FakeLegalRepository([_terms, _privacy]);
    await tester.pumpWidget(_app(repo, const PolicyGate(child: Text('APP'))));
    await tester.pumpAndSettle();

    expect(find.text('APP'), findsNothing);
    expect(find.text('Antes de continuar'), findsOneWidget);
    expect(find.text('Termos de uso do Arah'), findsOneWidget);
    // Sem título, usa o nome do documento.
    expect(find.text('Política de privacidade'), findsOneWidget);

    // Ler abre o texto inteiro.
    await tester.tap(find.text('Termos de uso do Arah'));
    await tester.pumpAndSettle();
    expect(find.text('Texto dos termos.'), findsOneWidget);
    Navigator.of(tester.element(find.text('Texto dos termos.'))).pop();
    await tester.pumpAndSettle();

    await tester.tap(find.text('Li e aceito'));
    await tester.pumpAndSettle();

    expect(repo.accepted, ['t1', 'p1']);
    expect(find.text('APP'), findsOneWidget);
  });

  testWidgets('excluir conta só habilita com a palavra digitada',
      (tester) async {
    await tester.pumpWidget(_app(
      _FakeLegalRepository(const []),
      const Scaffold(body: DeleteAccountDialog()),
    ));
    await tester.pumpAndSettle();

    FilledButton button() =>
        tester.widget<FilledButton>(find.byType(FilledButton));
    expect(button().onPressed, isNull);

    await tester.enterText(find.byType(TextField), 'excluir');
    await tester.pump();
    expect(button().onPressed, isNotNull);
  });
}
