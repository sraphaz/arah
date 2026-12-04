import 'package:arah_app/features/connections/data/models/connection_user.dart';
import 'package:arah_app/features/connections/data/repositories/connections_repository.dart';
import 'package:arah_app/features/connections/presentation/providers/connection_privacy_provider.dart';
import 'package:arah_app/features/governance/data/models/voting.dart';
import 'package:arah_app/features/governance/data/repositories/governance_repository.dart';
import 'package:arah_app/features/governance/presentation/providers/governance_provider.dart';
import 'package:arah_app/features/governance/presentation/screens/create_voting_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeGovernance implements GovernanceRepository {
  final created = <({String type, List<String> options, List<VotingCandidate> candidates})>[];

  @override
  Future<List<Voting>> listVotings(String territoryId, {String? status}) async => const [];

  @override
  Future<Voting> createVoting({
    required String territoryId,
    required String type,
    required String title,
    required String description,
    required List<String> options,
    required String visibility,
    DateTime? startsAtUtc,
    DateTime? endsAtUtc,
    List<VotingCandidate> candidates = const [],
  }) async {
    created.add((type: type, options: options, candidates: candidates));
    return Voting(
      id: 'e1',
      territoryId: territoryId,
      createdByUserId: 'u0',
      type: type,
      title: title,
      description: description,
      options: options,
      visibility: visibility,
      status: 'Draft',
      createdAtUtc: DateTime(2026, 12, 4),
      updatedAtUtc: DateTime(2026, 12, 4),
      candidates: candidates,
    );
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeConnections implements ConnectionsRepository {
  final queries = <({String query, String? territoryId, String? role, bool excludeConnections})>[];

  @override
  Future<List<ConnectionUser>> searchUsers({
    required String query,
    String? territoryId,
    int limit = 20,
    String? role,
    bool excludeConnections = true,
  }) async {
    queries.add((query: query, territoryId: territoryId, role: role, excludeConnections: excludeConnections));
    return const [
      ConnectionUser(id: 'u1', displayName: 'Dona Marta'),
      ConnectionUser(id: 'u2', displayName: 'Seu Tião'),
    ];
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  testWidgets('eleição escolhe moradores como candidatos e envia a cédula', (tester) async {
    final governance = _FakeGovernance();
    final connections = _FakeConnections();
    await tester.pumpWidget(ProviderScope(
      overrides: [
        governanceRepositoryProvider.overrideWithValue(governance),
        connectionsRepositoryProvider.overrideWithValue(connections),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: CreateVotingScreen(territoryId: 't1'),
      ),
    ));
    await tester.pumpAndSettle();

    await tester.enterText(find.byType(TextFormField).first, 'Conselho de Moradores');
    await tester.tap(find.text('Política comunitária'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Eleição').last);
    await tester.pumpAndSettle();
    expect(find.text('Candidatos'), findsOneWidget);

    Future<void> pick(String name) async {
      await tester.scrollUntilVisible(find.text('Adicionar candidato'), 200,
          scrollable: find.byType(Scrollable).first);
      await tester.tap(find.text('Adicionar candidato'));
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField).last, 'ma');
      await tester.pumpAndSettle();
      await tester.tap(find.text(name).last);
      await tester.pumpAndSettle();
    }

    await pick('Dona Marta');
    await tester.enterText(find.widgetWithText(TextFormField, 'Proposta (opcional)').first, 'Pesca artesanal');
    await pick('Seu Tião');

    // O botão fica no fim da lista, que só monta o que está na tela.
    await tester.scrollUntilVisible(find.text('Criar'), 200, scrollable: find.byType(Scrollable).first);
    await tester.tap(find.text('Criar'));
    await tester.pumpAndSettle();

    expect(connections.queries.first.role, 'Resident');
    expect(connections.queries.first.territoryId, 't1');
    expect(connections.queries.first.excludeConnections, isFalse);
    final sent = governance.created.single;
    expect(sent.type, 'Election');
    expect(sent.options, ['Dona Marta', 'Seu Tião']);
    expect(sent.candidates.map((c) => c.userId), ['u1', 'u2']);
    expect(sent.candidates.first.pitch, 'Pesca artesanal');
    expect(sent.candidates.last.pitch, isNull);
  });

  testWidgets('AC-F14E-3: eleição de curadoria já vem escolhida e explica o que acontece ao fechar', (tester) async {
    final governance = _FakeGovernance();
    await tester.pumpWidget(ProviderScope(
      overrides: [
        governanceRepositoryProvider.overrideWithValue(governance),
        connectionsRepositoryProvider.overrideWithValue(_FakeConnections()),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: CreateVotingScreen(territoryId: 't1', initialType: 'CuratorElection'),
      ),
    ));
    await tester.pumpAndSettle();

    expect(find.text('Eleição de curadoria'), findsOneWidget);
    expect(find.text('Candidatos'), findsOneWidget);
    expect(find.textContaining('as pessoas mais votadas viram curadoras'), findsOneWidget);
  });
}
