import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/membership/data/models/residency_request.dart';
import 'package:arah_app/features/membership/data/repositories/residency_requests_repository.dart';
import 'package:arah_app/features/membership/presentation/providers/residency_requests_provider.dart';
import 'package:arah_app/features/membership/presentation/screens/residency_requests_screen.dart';
import 'package:arah_app/features/territories/data/repositories/territories_repository.dart';
import 'package:arah_app/features/territories/presentation/providers/territories_list_provider.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeRequests implements ResidencyRequestsRepository {
  _FakeRequests(this.items, {this.decideError});


  List<ResidencyRequest> items;
  final Object? decideError;
  final approved = <String>[];
  final downloaded = <String>[];
  final rejected = <String>[];

  @override
  Future<List<ResidencyRequest>> listIncoming({int pageSize = 50}) async => items;

  @override
  Future<void> approve(String id) async {
    if (decideError != null) throw decideError!;
    approved.add(id);
  }

  @override
  Future<List<int>> downloadProof({required String territoryId, required String evidenceId}) async {
    downloaded.add('$territoryId/$evidenceId');
    return _png;
  }

  @override
  Future<void> reject(String id) async {
    if (decideError != null) throw decideError!;
    rejected.add(id);
  }
}

// PNG 1x1 transparente.
const _png = <int>[
  0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
  0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
  0x89, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
  0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
  0x42, 0x60, 0x82,
];

ResidencyRequest _request(String id, String name, {String? message}) => ResidencyRequest.fromJson({
      'joinRequestId': id,
      'territoryId': 't1',
      'requesterUserId': 'u-$id',
      'requesterDisplayName': name,
      'message': message,
      'createdAtUtc': DateTime.now().toUtc().subtract(const Duration(hours: 2)).toIso8601String(),
    })!;

Widget _app(ResidencyRequestsRepository repo) => ProviderScope(
      overrides: [
        residencyRequestsRepositoryProvider.overrideWithValue(repo),
        currentUserIdProvider.overrideWithValue('me'),
        territoryDetailProvider.overrideWith(
          (ref, id) async => TerritoryDetail(id: id, name: 'Camburi', latitude: 0, longitude: 0),
        ),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ResidencyRequestsScreen(),
      ),
    );

void main() {
  test('pedido vem da API (campos da IncomingJoinRequestResponse)', () {
    final r = _request('j1', 'Seu Zé', message: '  Moro na rua da praia  ');
    expect(r.requesterUserId, 'u-j1');
    expect(r.message, 'Moro na rua da praia');
    expect(ResidencyRequest.fromJson({'joinRequestId': 'x'}), isNull);
  });

  testWidgets('aprovar torna morador e tira da lista', (tester) async {
    final repo = _FakeRequests([
      _request('j1', 'Seu Zé', message: 'Moro na rua da praia há 10 anos.'),
      _request('j2', 'Ana'),
    ]);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('Seu Zé'), findsOneWidget);
    expect(find.text('“Moro na rua da praia há 10 anos.”'), findsOneWidget);
    expect(find.text('pedido · 2h'), findsWidgets);
    expect(find.text('para morar em Camburi'), findsWidgets);

    await tester.tap(find.text('Aprovar').first);
    await tester.pumpAndSettle();
    expect(repo.approved, ['j1']);
    expect(find.text('Seu Zé'), findsNothing);
    expect(find.text('Seu Zé agora é morador.'), findsOneWidget);
  });

  testWidgets('recusar pede confirmação', (tester) async {
    final repo = _FakeRequests([_request('j1', 'Seu Zé')]);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Recusar'));
    await tester.pumpAndSettle();
    expect(find.text('Recusar o pedido de Seu Zé?'), findsOneWidget);
    await tester.tap(find.text('Cancelar'));
    await tester.pumpAndSettle();
    expect(repo.rejected, isEmpty);

    await tester.tap(find.text('Recusar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Recusar').last);
    await tester.pumpAndSettle();
    expect(repo.rejected, ['j1']);
    expect(find.text('Nenhum pedido esperando.'), findsOneWidget);
  });

  testWidgets('pedido que já não é seu avisa e continua na lista', (tester) async {
    final repo = _FakeRequests(
      [_request('j1', 'Seu Zé')],
      decideError: ApiException('Forbidden', statusCode: 403),
    );
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Aprovar'));
    await tester.pumpAndSettle();
    expect(find.text('Esse pedido não está mais com você.'), findsOneWidget);
    expect(find.text('Seu Zé'), findsOneWidget);
  });

  testWidgets('sem pedidos explica o que aparece aqui', (tester) async {
    await tester.pumpWidget(_app(_FakeRequests(const [])));
    await tester.pumpAndSettle();
    expect(find.text('Nenhum pedido esperando.'), findsOneWidget);
  });

  testWidgets('pedido já respondido por outra pessoa sai da lista e avisa', (tester) async {
    final repo = _FakeRequests(
      [_request('j1', 'Seu Zé')],
      decideError: const AlreadyDecidedException('REJECTED'),
    );
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Aprovar'));
    await tester.pumpAndSettle();
    expect(find.text('Esse pedido já foi respondido por outra pessoa.'), findsOneWidget);
    expect(find.text('Seu Zé'), findsNothing);
  });

  test('a marca do comprovante sai da mensagem e vira o id da evidência', () {
    const evidence = '3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90';
    final r = _request('j1', 'Seu Zé', message: 'Moro aqui.\n${residencyProofMarker(evidence)}');
    expect(r.message, 'Moro aqui.');
    expect(r.proofEvidenceId, evidence);

    final onlyProof = _request('j2', 'Ana', message: residencyProofMarker(evidence));
    expect(onlyProof.message, isNull);
    expect(onlyProof.proofEvidenceId, evidence);

    expect(_request('j3', 'Bia', message: 'Sem anexo').proofEvidenceId, isNull);
  });

  testWidgets('comprovante privado abre baixado na hora', (tester) async {
    const evidence = '3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90';
    final repo = _FakeRequests([
      _request('j1', 'Seu Zé', message: residencyProofMarker(evidence)),
    ]);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.textContaining('evidence:'), findsNothing);
    await tester.tap(find.text('Ver comprovante'));
    await tester.pumpAndSettle();
    expect(repo.downloaded, ['t1/$evidence']);
    expect(find.byType(Image), findsOneWidget);
  });
}
