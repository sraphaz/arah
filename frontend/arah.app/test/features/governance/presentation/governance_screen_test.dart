import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/features/governance/data/models/voting.dart';
import 'package:arah_app/features/governance/data/repositories/governance_repository.dart';
import 'package:arah_app/features/governance/presentation/providers/governance_provider.dart';
import 'package:arah_app/features/governance/presentation/screens/governance_screen.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Fake que devolve uma lista controlada de votações, sem rede.
class _FakeGovernanceRepository implements GovernanceRepository {
  _FakeGovernanceRepository(this.votings);

  final List<Voting> votings;

  @override
  Future<List<Voting>> listVotings(String territoryId, {String? status}) async {
    return votings;
  }

  @override
  Future<VotingResults> getResults({
    required String territoryId,
    required String votingId,
  }) async {
    return VotingResults(votingId: votingId, counts: const {'22h': 3, '23h': 1});
  }

  @override
  Future<void> vote({
    required String territoryId,
    required String votingId,
    required String selectedOption,
  }) async {}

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
    throw UnimplementedError();
  }

  @override
  Future<void> closeVoting({
    required String territoryId,
    required String votingId,
  }) async {}
}

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

Voting _voting({String status = 'Open', String visibility = 'AllMembers', String id = 'v1', String title = 'Horário do silêncio'}) =>
    Voting(
      id: id,
      territoryId: 't1',
      createdByUserId: 'u1',
      type: 'CommunityPolicy',
      title: title,
      description: 'Definir horário.',
      options: const ['22h', '23h'],
      visibility: visibility,
      status: status,
      createdAtUtc: DateTime(2026, 1, 1),
      updatedAtUtc: DateTime(2026, 1, 1),
    );

void main() {
  Widget buildApp(List<Voting> votings, {String role = 'RESIDENT', String? focus}) {
    return ProviderScope(
      overrides: [
        governanceRepositoryProvider
            .overrideWithValue(_FakeGovernanceRepository(votings)),
        currentTerritoryNameProvider.overrideWithValue('Camburi'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(
              ref,
              MembershipInfo(id: 'm1', userId: 'u1', territoryId: 't1', role: role),
            )),
      ],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: GovernanceScreen(territoryId: 't1', focusVotingId: focus),
      ),
    );
  }

  testWidgets('GovernanceScreen shows empty state when there are no votings',
      (WidgetTester tester) async {
    await tester.pumpWidget(buildApp(const []));
    await tester.pumpAndSettle();

    expect(find.text('Votações'), findsWidgets);
    expect(find.text('Nenhuma votação no momento.'), findsOneWidget);
  });

  testWidgets('GovernanceScreen lists a voting with vote action',
      (WidgetTester tester) async {
    await tester.pumpWidget(buildApp([_voting()]));
    await tester.pumpAndSettle();

    expect(find.text('Horário do silêncio'), findsOneWidget);
    expect(find.text('22h'), findsOneWidget);
    // Antes de votar, diz quem vê a escolha.
    expect(find.textContaining('Ninguém vê sua escolha no app'), findsOneWidget);
    // Opções como no UI kit: escolher antes de confirmar.
    expect(find.text('Escolha uma opção'), findsOneWidget);
    await tester.tap(find.text('22h'));
    await tester.pumpAndSettle();
    expect(find.text('Confirmar voto'), findsOneWidget);
  });

  testWidgets('quem já votou em outra sessão vê o andamento em Ver resultados',
      (WidgetTester tester) async {
    await tester.pumpWidget(buildApp([_voting()]));
    await tester.pumpAndSettle();

    expect(find.text('75%'), findsNothing);
    await tester.tap(find.text('Ver resultados'));
    await tester.pumpAndSettle();
    expect(find.text('75%'), findsOneWidget);
    expect(find.text('Ver resultados'), findsNothing);
  });

  testWidgets('votação encerrada mostra porcentagens e vencedora',
      (WidgetTester tester) async {
    final semantics = tester.ensureSemantics();
    await tester.pumpWidget(buildApp([_voting(status: 'Closed')]));
    await tester.pumpAndSettle();

    expect(find.text('75%'), findsOneWidget);
    expect(find.text('25%'), findsOneWidget);
    expect(find.textContaining('4 votos'), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp('22h, vencedora')), findsOneWidget);
    semantics.dispose();
    expect(find.text('Escolha uma opção'), findsNothing);
  });

  testWidgets('visitante não vota em votação só de moradores',
      (WidgetTester tester) async {
    await tester.pumpWidget(
        buildApp([_voting(visibility: 'ResidentsOnly')], role: 'VISITOR'));
    await tester.pumpAndSettle();

    expect(find.textContaining('Só moradores votam'), findsOneWidget);
    expect(find.text('Escolha uma opção'), findsNothing);
  });

  testWidgets('eleição mostra cada candidato com a proposta', (WidgetTester tester) async {
    final election = Voting.fromJson({
      'id': 'e1',
      'territoryId': 't1',
      'createdByUserId': 'u1',
      'type': 'Election',
      'title': 'Conselho de Moradores',
      'description': 'Escolha 1 representante.',
      'options': ['22h', '23h'],
      'visibility': 'ResidentsOnly',
      'status': 'Open',
      'createdAtUtc': '2026-12-01T10:00:00Z',
      'updatedAtUtc': '2026-12-01T10:00:00Z',
      'candidates': [
        {'name': '22h', 'userId': 'c1', 'pitch': 'Pesca artesanal e feira'},
        {'name': '23h', 'userId': 'c2'},
      ],
    });
    await tester.pumpWidget(buildApp([election]));
    await tester.pumpAndSettle();

    expect(find.text('Pesca artesanal e feira'), findsOneWidget);
    expect(find.textContaining('Eleição'), findsOneWidget);
  });

  testWidgets('vinda de um cartão, mostra só a votação e o atalho para as outras', (tester) async {
    await tester.pumpWidget(buildApp(
      [_voting(), _voting(id: 'v2', title: 'Iluminação da praça')],
      focus: 'v2',
    ));
    await tester.pumpAndSettle();

    expect(find.text('Iluminação da praça'), findsOneWidget);
    expect(find.text('Horário do silêncio'), findsNothing);
    expect(find.byKey(const ValueKey('governance-see-all')), findsOneWidget);

    await tester.tap(find.byKey(const ValueKey('governance-see-all')));
    await tester.pumpAndSettle();
    expect(find.text('Horário do silêncio'), findsOneWidget);
  });

  testWidgets('votação do cartão que sumiu: mostra todas', (tester) async {
    await tester.pumpWidget(buildApp([_voting()], focus: 'nao-existe'));
    await tester.pumpAndSettle();

    expect(find.text('Horário do silêncio'), findsOneWidget);
    expect(find.byKey(const ValueKey('governance-see-all')), findsNothing);
  });
}
