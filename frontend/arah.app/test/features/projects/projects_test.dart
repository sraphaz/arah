import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/projects/data/territory_project.dart';
import 'package:arah_app/features/projects/presentation/project_detail_screen.dart';
import 'package:arah_app/features/projects/presentation/projects_providers.dart';
import 'package:arah_app/features/projects/presentation/projects_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

ProjectDetail _detail({
  String status = 'Active',
  String? myRole = 'Lead',
  bool canManage = true,
  bool canDecide = false,
  bool canJoin = false,
  List<ProjectContribution> contributions = const [],
}) =>
    ProjectDetail(
      id: 'p1',
      territoryId: 't1',
      title: 'Mata ciliar do Rio do Peixe (demonstração)',
      objective: 'Replantar 200 mudas nativas na margem.',
      category: 'Regeneration',
      origin: 'Community',
      status: status,
      visibility: 'Public',
      requestsTerritoryFund: status == 'Proposed',
      version: 3,
      myRole: myRole,
      canManage: canManage,
      canDecide: canDecide,
      canJoin: canJoin,
      participants: const [ProjectParticipant(userId: 'me', displayName: 'Ana', role: 'Lead')],
      steps: const [ProjectStep(id: 's1', kind: 'Task', title: 'Juntar as mudas', status: 'Open')],
      needs: const [
        ProjectNeed(id: 'n1', kind: 'Material', title: 'Mudas nativas', quantity: 200, coveredQuantity: 50, status: 'Open', unit: 'mudas'),
      ],
      contributions: contributions,
      links: const [ProjectLink(id: 'l1', kind: 'Event', targetId: 'e1', title: 'Mutirão na margem', available: true)],
      updates: [ProjectUpdate(id: 'u1', kind: 'Created', authorName: 'Ana', text: 'active', createdAt: DateTime.utc(2026, 12, 20))],
    );

class _FakeProjects extends Fake implements ProjectsRepository {
  _FakeProjects(this.detail);

  ProjectDetail detail;
  final calls = <String>[];

  @override
  Future<ProjectsPage> list(String territoryId, {String? status, String? category, int skip = 0}) async {
    calls.add('list:$status:${category ?? ''}');
    return ProjectsPage(items: [
      ProjectSummary(
        id: 'p1',
        title: detail.title,
        objective: detail.objective,
        category: 'Regeneration',
        origin: 'Community',
        status: 'Active',
        visibility: 'Public',
        requestsTerritoryFund: false,
        participantCount: 4,
        openNeedCount: 1,
        stepCount: 2,
        stepsDone: 1,
        updatedAt: DateTime.now(),
      ),
    ], total: 1);
  }

  @override
  Future<List<ProjectSummary>> mine(String territoryId) async => const [];

  @override
  Future<ProjectDetail> get(String territoryId, String projectId) async => detail;

  @override
  Future<ProjectDetail> create(String territoryId,
      {required String title,
      required String objective,
      String? justification,
      required String category,
      required String origin,
      String? organizationName,
      bool requestsTerritoryFund = false,
      String? fundRequestNote,
      String visibility = 'Public'}) async {
    calls.add('create:$title:$category:$origin:$requestsTerritoryFund');
    return detail;
  }

  @override
  Future<ProjectDetail> contribution(String territoryId, String projectId, String contributionId, String action) async {
    calls.add('contribution:$contributionId:$action');
    return detail;
  }

  @override
  Future<ProjectDetail> decide(String territoryId, String projectId, {required bool approve, String? reason}) async {
    calls.add('decide:$approve');
    return detail;
  }

  @override
  Future<ProjectDetail> complete(String territoryId, String projectId, {required String outcome, String? learnings}) async {
    calls.add('complete:$outcome:$learnings');
    return detail;
  }

  @override
  Future<ProjectDetail> join(String territoryId, String projectId) async {
    calls.add('join');
    return detail;
  }
}

Widget _app(_FakeProjects repo, {required String initial, String role = 'RESIDENT', bool curator = false}) {
  final router = GoRouter(initialLocation: initial, routes: [
    GoRoute(path: '/projects', builder: (_, __) => const ProjectsScreen()),
    GoRoute(path: '/projects/:id', builder: (_, s) => ProjectDetailScreen(projectId: s.pathParameters['id']!)),
  ]);
  return ProviderScope(
    overrides: [
      projectsRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      currentUserIdProvider.overrideWithValue('me'),
      membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(
            ref,
            MembershipInfo(id: 'm1', userId: 'me', territoryId: 't1', role: role, isCurator: curator, residencyVerification: 'GeoVerified'),
          )),
    ],
    child: MaterialApp.router(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      routerConfig: router,
    ),
  );
}

void _tallView(WidgetTester tester) {
  tester.view.physicalSize = const Size(1200, 4200);
  tester.view.devicePixelRatio = 1.5;
  addTearDown(tester.view.reset);
}

void main() {
  testWidgets('Projetos: lista com andamento e morador cria um projeto comunitário com pedido ao fundo', (tester) async {
    _tallView(tester);
    final repo = _FakeProjects(_detail());
    await tester.pumpWidget(_app(repo, initial: '/projects'));
    await tester.pumpAndSettle();

    expect(find.text('Mata ciliar do Rio do Peixe (demonstração)'), findsOneWidget);
    expect(find.text('4 pessoas'), findsOneWidget);
    expect(find.text('1 de 2 etapas'), findsOneWidget);
    expect(repo.calls, contains('list:Active:'));

    await tester.tap(find.text('Criar projeto').first);
    await tester.pumpAndSettle();
    await tester.enterText(find.widgetWithText(TextField, 'Nome do projeto'), 'Horta da escola');
    await tester.enterText(find.widgetWithText(TextField, 'Objetivo'), 'Uma horta que alimenta a merenda da escola.');
    await tester.tap(find.text('Comunitário'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Pedir recursos do fundo do território'));
    await tester.pumpAndSettle();
    expect(find.text('Propor à curadoria'), findsOneWidget);
    await tester.tap(find.text('Propor à curadoria'));
    await tester.pumpAndSettle();

    expect(repo.calls, contains('create:Horta da escola:Regeneration:Community:true'));
    // Abriu o detalhe do projeto criado.
    expect(find.text('Etapas'), findsOneWidget);
  });

  testWidgets('Visitante vê o aviso no lugar de criar', (tester) async {
    _tallView(tester);
    final repo = _FakeProjects(_detail());
    await tester.pumpWidget(_app(repo, initial: '/projects', role: 'VISITOR'));
    await tester.pumpAndSettle();

    expect(find.text('Criar projeto'), findsNothing);
    expect(find.textContaining('Só moradores verificados criam projetos'), findsOneWidget);
  });

  testWidgets('Curadoria acha os projetos que pedem o fundo na aba Decidir', (tester) async {
    _tallView(tester);
    final repo = _FakeProjects(_detail());
    await tester.pumpWidget(_app(repo, initial: '/projects', curator: true));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Decidir'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('list:Proposed:'));
  });

  testWidgets('Sem curadoria, a aba Decidir não aparece', (tester) async {
    _tallView(tester);
    final repo = _FakeProjects(_detail());
    await tester.pumpWidget(_app(repo, initial: '/projects'));
    await tester.pumpAndSettle();

    expect(find.text('Decidir'), findsNothing);
  });

  testWidgets('Detalhe: responsável vê necessidades, confirma contribuição e conclui com resultado', (tester) async {
    _tallView(tester);
    final repo = _FakeProjects(_detail(contributions: const [
      ProjectContribution(id: 'c1', userId: 'bia', displayName: 'Bia', description: 'Tenho 150 mudas de ipê', status: 'Offered', needId: 'n1'),
    ]));
    await tester.pumpWidget(_app(repo, initial: '/projects/p1'));
    await tester.pumpAndSettle();

    expect(find.text('Mudas nativas'), findsOneWidget);
    expect(find.text('50 de 200 mudas'), findsOneWidget);
    expect(find.text('Mutirão na margem'), findsOneWidget);
    expect(find.text('Projeto criado'), findsOneWidget);

    await tester.tap(find.byTooltip('Confirmar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('contribution:c1:confirm'));

    await tester.tap(find.text('Concluir projeto'));
    await tester.pumpAndSettle();
    await tester.enterText(find.widgetWithText(TextField, 'Resultado alcançado'), '180 mudas plantadas');
    await tester.enterText(find.widgetWithText(TextField, 'O que aprendemos (opcional)'), 'Plantar no começo das chuvas');
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('complete:180 mudas plantadas:Plantar no começo das chuvas'));
  });

  testWidgets('Curadoria decide o projeto que pede o fundo; membro de fora pode participar', (tester) async {
    _tallView(tester);
    final repo = _FakeProjects(_detail(status: 'Proposed', myRole: null, canManage: false, canDecide: true));
    await tester.pumpWidget(_app(repo, initial: '/projects/p1'));
    await tester.pumpAndSettle();

    expect(find.textContaining('a curadoria aprova ou recusa'), findsOneWidget);
    await tester.tap(find.text('Aprovar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('decide:true'));

    repo.detail = _detail(myRole: null, canManage: false, canJoin: true);
    await tester.pumpWidget(const SizedBox());
    await tester.pumpWidget(_app(repo, initial: '/projects/p1'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Participar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('join'));
  });
}
