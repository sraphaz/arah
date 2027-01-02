import 'dart:typed_data';

import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/map/data/models/map_pin.dart';
import 'package:arah_app/features/map/presentation/providers/map_pins_provider.dart';
import 'package:arah_app/features/media/data/media_item.dart';
import 'package:arah_app/features/media/data/repositories/media_repository.dart';
import 'package:arah_app/features/media/presentation/media_draft.dart';
import 'package:arah_app/features/media/presentation/media_providers.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/features/projects/data/project.dart';
import 'package:arah_app/features/projects/data/projects_repository.dart';
import 'package:arah_app/features/projects/presentation/project_detail_screen.dart';
import 'package:arah_app/features/projects/presentation/project_sheets.dart';
import 'package:arah_app/features/projects/presentation/projects_providers.dart';
import 'package:arah_app/features/projects/presentation/projects_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

class _FakeMedia implements MediaRepository {
  final calls = <String>[];

  @override
  Future<String> uploadFile({required String fileName, required String mimeType, String? filePath, List<int>? bytes}) async {
    calls.add('upload:$fileName');
    return 'm-$fileName';
  }

  @override
  Future<List<MediaItem>> replaceOwnerMedia(String owner, String ownerId, List<String> mediaIds) async {
    calls.add('put:$owner:$ownerId:${mediaIds.join(',')}');
    return [for (final id in mediaIds) MediaItem(id: id, url: _png)];
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeProjects implements ProjectsRepository {
  _FakeProjects({this.near = const [], this.mine = const [], this.detail, this.commitmentsList = const [], this.commitError});

  final List<Project> near;
  final List<Project> mine;
  ProjectDetail? detail;
  final List<ProjectCommitment> commitmentsList;
  final Object? commitError;
  final calls = <String>[];

  @override
  Future<ProjectPage> list(String territoryId, {String filter = 'near', int page = 1}) async {
    calls.add('list:$filter');
    return ProjectPage(items: filter == 'mine' ? mine : near);
  }

  var gets = 0;

  @override
  Future<ProjectDetail> get(String projectId) async {
    gets++;
    return detail!;
  }

  @override
  Future<ProjectDetail> setLocation(String projectId, ProjectLocation? location) async {
    calls.add('location:$projectId:${location?.label ?? '-'}:${location?.latitude ?? ''}');
    return detail!;
  }

  @override
  Future<ProjectDetail> setPublic(String projectId, bool isPublic) async {
    calls.add('public:$projectId:$isPublic');
    return detail!;
  }

  @override
  Future<ProjectDetail> join(String projectId) async {
    calls.add('join:$projectId');
    return detail!;
  }

  @override
  Future<ProjectCommitment> commit(String projectId, String needId, {required int quantity, String? note}) async {
    calls.add('commit:$needId:$quantity:${note ?? ''}');
    if (commitError != null) throw commitError!;
    return ProjectCommitment(id: 'c9', needId: needId, userName: 'Eu', quantity: quantity, status: 'Offered', isMine: true);
  }

  @override
  Future<List<ProjectCommitment>> commitments(String projectId) async => commitmentsList;

  @override
  Future<ProjectCommitment> confirm(String projectId, String commitmentId) async {
    calls.add('confirm:$commitmentId');
    return commitmentsList.first;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

const _png =
    'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==';

Project _project({
  List<MediaItem> media = const [],
  String id = 'p1',
  String status = 'Active',
  int people = 4,
  int openNeeds = 1,
  bool participant = false,
  bool organizer = false,
}) =>
    Project(
      id: id,
      territoryId: 't1',
      title: 'Mata ciliar do Rio do Peixe',
      goal: 'Replantar 200 mudas na margem das Lavras',
      area: 'Regeneration',
      status: status,
      creatorName: 'Joana Prado',
      participantCount: people,
      openNeedCount: openNeeds,
      progressPercent: 33,
      isParticipant: participant,
      isOrganizer: organizer,
      media: media,
      steps: const [
        ProjectStep(title: 'Limpeza da margem', status: 'Done'),
        ProjectStep(title: 'Plantio', status: 'Now'),
        ProjectStep(title: 'Cuidado das mudas', status: 'Planned'),
      ],
    );

const _need = ProjectNeed(id: 'n1', title: 'Mudas nativas', kind: 'Material', requested: 200, committed: 136, unit: 'mudas');

Widget _app(_FakeProjects repo, Widget home, {String role = 'RESIDENT'}) => ProviderScope(
      overrides: [
        mapPinsProvider.overrideWith((ref, query) async => const [
              MapPin(pinType: 'entity', latitude: -22.59, longitude: -46.53, title: 'Ponte das Lavras', entityId: 'e1'),
            ]),
        projectsRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(
              ref,
              MembershipInfo(id: 'm1', userId: 'me', territoryId: 't1', role: role),
            )),
      ],
      child: MaterialApp(
        theme: AppTheme.dark,
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: home,
      ),
    );

void _tall(WidgetTester tester) {
  tester.view.physicalSize = const Size(780, 2400);
  tester.view.devicePixelRatio = 2;
  addTearDown(tester.view.reset);
}

void main() {
  test('detalhe, necessidades e compromissos vêm da API', () {
    final detail = ProjectDetail.fromJson({
      'project': {
        'id': 'p1',
        'territoryId': 't1',
        'title': 'Horta da escola',
        'goal': 'Alimento para a merenda',
        'area': 'Food',
        'status': 'Forming',
        'createdBy': {'userId': 'u1', 'displayName': 'Ana'},
        'participantCount': 1,
        'openNeedCount': 1,
        'progressPercent': 0,
        'isOrganizer': true,
        'steps': [
          {'title': 'Preparar canteiros', 'status': 'Now'},
          {'title': '', 'status': 'Planned'},
        ],
      },
      'needs': [
        {'id': 'n1', 'title': 'Enxadas', 'kind': 'Tool', 'requested': 4, 'committed': 1, 'unit': 'unidades'},
      ],
      'participants': [
        {'userId': 'u1', 'displayName': 'Ana', 'role': 'Organizer'},
      ],
      'myCommitments': [
        {'id': 'c1', 'needId': 'n1', 'user': {'displayName': 'Ana'}, 'quantity': 1, 'status': 'Confirmed', 'isMine': true},
      ],
      'history': [
        {'change': 'Projeto proposto', 'atUtc': '2026-12-20T10:00:00Z'},
      ],
      'participantsToActivate': 3,
    })!;

    expect(detail.project.creatorName, 'Ana');
    expect(detail.project.isForming, isTrue);
    expect(detail.project.steps, hasLength(1), reason: 'etapa sem título é descartada');
    expect(detail.missingParticipants, 2);
    expect(detail.needs.single.missing, 3);
    expect(detail.participants.single.isOrganizer, isTrue);
    expect(detail.myOpenCommitmentFor('n1')?.id, 'c1');
    expect(detail.history.single.change, 'Projeto proposto');
    expect(ProjectPage.fromJson({'items': [{'id': 'x'}], 'hasMore': true}).items, isEmpty);
    expect(ProjectDetail.fromJson({'project': null}), isNull);
  });

  testWidgets('morador vê projetos por perto, os seus e pode propor', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(near: [_project()], mine: [_project(id: 'p2', participant: true)]);
    await tester.pumpWidget(_app(repo, const ProjectsScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Mata ciliar do Rio do Peixe'), findsOneWidget);
    expect(find.text('Regeneração · 4 pessoas'), findsOneWidget);
    expect(find.text('Agora: Plantio'), findsOneWidget);
    expect(find.text('1 necessidade em aberto'), findsOneWidget);
    expect(find.byKey(const ValueKey('projects-propose')), findsOneWidget);

    await tester.tap(find.text('Participo'));
    await tester.pumpAndSettle();
    expect(find.text('Você participa'), findsOneWidget);
    expect(repo.calls, containsAll(['list:near', 'list:mine']));
  });

  test('AC-F65-8: aviso de projeto abre o projeto; sem ele, a lista', () {
    String? route(String? dataJson) => NotificationItem.fromJson({
          'id': 'n1',
          'kind': 'project.match',
          'title': 'Um projeto precisa do que você oferece',
          'dataJson': dataJson,
          'createdAtUtc': '2027-01-01T10:00:00Z',
        }).route;

    expect(route('{"projectId":"p1","territoryId":"t1"}'), '/projects/p1');
    expect(route(null), '/projects');
  });

  testWidgets('visitante não propõe, mas vê o aviso', (tester) async {
    _tall(tester);
    await tester.pumpWidget(_app(_FakeProjects(), const ProjectsScreen(), role: 'VISITOR'));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('projects-propose')), findsNothing);
    expect(find.textContaining('Só moradores propõem'), findsOneWidget);
    expect(find.text('Nenhum projeto por aqui ainda.'), findsOneWidget);
  });

  testWidgets('projeto em formação diz quantas pessoas faltam e o morador participa', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(
      detail: ProjectDetail(project: _project(status: 'Forming', people: 1), needs: const [_need]),
    );
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();

    expect(find.text('Faltam 2 pessoas para o projeto começar.'), findsOneWidget);
    expect(find.text('136 de 200 mudas'), findsOneWidget);
    expect(find.text('1 de 3 etapas concluídas'), findsOneWidget);

    await tester.tap(find.byKey(const ValueKey('project-join')));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('join:p1'));
  });

  testWidgets('visitante não participa, mas oferece ajuda a uma necessidade', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(detail: ProjectDetail(project: _project(), needs: const [_need]));
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1'), role: 'VISITOR'));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('project-join')), findsNothing);
    await tester.tap(find.byKey(const ValueKey('project-offer-n1')));
    await tester.pumpAndSettle();
    expect(find.text('Faltam 64 mudas'), findsOneWidget);
    expect(find.text('Só você e a organização veem o que você ofereceu.'), findsOneWidget);

    await tester.enterText(find.byKey(const ValueKey('offer-quantity')), '10');
    await tester.enterText(find.byKey(const ValueKey('offer-note')), 'Levo no sábado');
    await tester.tap(find.byKey(const ValueKey('offer-submit')));
    await tester.pumpAndSettle();

    expect(repo.calls, contains('commit:n1:10:Levo no sábado'));
    expect(find.byKey(const ValueKey('offer-submit')), findsNothing);
  });

  testWidgets('oferta repetida na mesma necessidade avisa em português', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(
      detail: ProjectDetail(project: _project(), needs: const [_need]),
      commitError: ApiException('HTTP 409', statusCode: 409),
    );
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('project-offer-n1')));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('offer-submit')));
    await tester.pumpAndSettle();

    expect(find.text('Você já ofereceu ajuda nessa necessidade.'), findsOneWidget);
  });

  testWidgets('a organização vê a ajuda oferecida e confirma', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(
      detail: ProjectDetail(project: _project(participant: true, organizer: true), needs: const [_need]),
      commitmentsList: const [
        ProjectCommitment(id: 'c1', needId: 'n1', userName: 'Seu Antônio', quantity: 20, status: 'Offered'),
      ],
    );
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('project-add-need')), findsOneWidget);
    expect(find.text('Seu Antônio: 20 mudas · Mudas nativas'), findsOneWidget);
    await tester.tap(find.text('Confirmar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('confirm:c1'));
  });

  test('fotos do projeto: a capa é a primeira foto, não o vídeo', () {
    final p = Project.fromJson({
      'id': 'p1',
      'title': 'Horta',
      'media': [
        {'id': 'v', 'url': 'https://x/v.mp4', 'type': 'Video'},
        {'id': 'f', 'url': 'https://x/f.jpg', 'type': 'Image'},
      ],
    })!;
    expect(p.media, hasLength(2));
    expect(p.coverUrl, 'https://x/f.jpg');
    expect(Project.fromJson({'id': 'p2', 'title': 'Sem foto'})!.coverUrl, isNull);
  });

  testWidgets('com fotos, a lista mostra a capa e o detalhe o carrossel', (tester) async {
    _tall(tester);
    const photos = [MediaItem(id: 'm1', url: _png), MediaItem(id: 'm2', url: _png)];
    final repo = _FakeProjects(
      near: [_project(media: photos)],
      detail: ProjectDetail(project: _project(media: photos), needs: const [_need]),
    );
    await tester.pumpWidget(_app(repo, const ProjectsScreen()));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('project-cover-p1')), findsOneWidget);

    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('project-gallery')), findsOneWidget);
    expect(find.byKey(const ValueKey('project-photos')), findsNothing, reason: 'só a organização troca as fotos');
  });

  testWidgets('a organização põe fotos no projeto', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(detail: ProjectDetail(project: _project(participant: true, organizer: true)));
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('project-gallery')), findsNothing);
    expect(find.text('Pôr fotos'), findsOneWidget);
    await tester.tap(find.byKey(const ValueKey('project-photos')));
    await tester.pumpAndSettle();
    expect(find.byType(BottomSheet), findsOneWidget);
  });

  test('fotos do projeto vão para o dono "project" e o detalhe recarrega', () async {
    final repo = _FakeProjects(detail: ProjectDetail(project: _project(organizer: true)));
    final media = _FakeMedia();
    final container = ProviderContainer(overrides: [
      projectsRepositoryProvider.overrideWithValue(repo),
      mediaRepositoryProvider.overrideWithValue(media),
    ]);
    addTearDown(container.dispose);
    final sub = container.listen(projectDetailProvider('p1'), (_, __) {});
    addTearDown(sub.close);
    await container.read(projectDetailProvider('p1').future);
    final draft = MediaDraft()
      ..add(MediaDraftItem.local(fileName: 'margem.jpg', mimeType: 'image/jpeg', bytes: Uint8List(4)));

    await container.read(projectsActionsProvider).saveMedia('p1', draft);
    await container.read(projectDetailProvider('p1').future);

    expect(media.calls, ['upload:margem.jpg', 'put:project:p1:m-margem.jpg']);
    expect(repo.gets, 2, reason: 'o detalhe é lido de novo com as fotos');

    media.calls.clear();
    await container.read(projectsActionsProvider).saveMedia('p1', draft);
    expect(media.calls, isEmpty, reason: 'sem mudança, não chama a API');
  });

  test('local do projeto vem da API (e sem coordenadas não há local)', () {
    final p = Project.fromJson({
      'id': 'p1',
      'title': 'Horta',
      'location': {'latitude': -22.59, 'longitude': -46.53, 'label': 'Escola'},
    })!;
    expect(p.location!.label, 'Escola');
    expect(p.location!.toJson(), {'latitude': -22.59, 'longitude': -46.53, 'label': 'Escola'});
    expect(Project.fromJson({'id': 'p2', 'title': 'X', 'location': {'label': 'sem'}})!.location, isNull);
  });

  testWidgets('a organização escolhe onde o projeto acontece', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(detail: ProjectDetail(project: _project(participant: true, organizer: true)));
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();

    expect(find.text('Escolher o lugar'), findsOneWidget);
    await tester.tap(find.byKey(const ValueKey('project-place')));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Ponte das Lavras'));
    await tester.pumpAndSettle();

    expect(repo.calls, contains('location:p1:Ponte das Lavras:-22.59'));
  });

  testWidgets('visitante vê o lugar, sem trocar', (tester) async {
    _tall(tester);
    final located = Project(
      id: 'p1',
      territoryId: 't1',
      title: 'Mata ciliar',
      goal: 'Replantar',
      area: 'Regeneration',
      status: 'Active',
      creatorName: 'Joana',
      location: const ProjectLocation(latitude: -22.59, longitude: -46.53, label: 'Margem nas Lavras'),
    );
    final repo = _FakeProjects(detail: ProjectDetail(project: located));
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1'), role: 'VISITOR'));
    await tester.pumpAndSettle();

    expect(find.text('Margem nas Lavras'), findsOneWidget);
    expect(find.text('Aparece no mapa'), findsOneWidget);
    expect(find.byKey(const ValueKey('project-place-clear')), findsNothing);
  });

  testWidgets('AC-F67-9: a organização confirma antes de abrir a página pública', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(detail: ProjectDetail(project: _project(participant: true, organizer: true)));
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Mostrar para quem não tem conta'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Nomes de participantes, ofertas e o local não aparecem'), findsOneWidget);
    expect(repo.calls.where((c) => c.startsWith('public:')), isEmpty);
    await tester.tap(find.text('Abrir página'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('public:p1:true'));
  });

  testWidgets('quem não organiza não vê a opção de página pública', (tester) async {
    _tall(tester);
    await tester.pumpWidget(_app(_FakeProjects(detail: ProjectDetail(project: _project())), const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('project-public')), findsNothing);
  });

  test('nome de lugar longo cabe no limite do projeto', () {
    expect(projectPlaceLabel('  Praça  '), 'Praça');
    expect(projectPlaceLabel(''), isNull);
    final long = projectPlaceLabel('a' * 200)!;
    expect(long.characters.length, kProjectPlaceLabelMax);
    expect(long.endsWith('…'), isTrue);
  });

  testWidgets('quem colabora e o que falta aparecem antes das etapas', (tester) async {
    _tall(tester);
    final repo = _FakeProjects(
      detail: ProjectDetail(
        project: _project(),
        needs: const [_need],
        participants: const [
          ProjectParticipant(userId: 'u1', displayName: 'Joana Prado', isOrganizer: true),
          ProjectParticipant(userId: 'u2', displayName: 'Seu Antônio', isOrganizer: false),
          ProjectParticipant(userId: 'u3', displayName: 'Ana Ribeiro', isOrganizer: false),
        ],
      ),
    );
    await tester.pumpWidget(_app(repo, const ProjectDetailScreen(projectId: 'p1')));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('project-collaborators')), findsOneWidget);
    expect(find.text('3 pessoas colaboram'), findsOneWidget);
    expect(find.text('0 de 1 atendidas'), findsOneWidget);
    final needsY = tester.getTopLeft(find.text('O que falta')).dy;
    final stepsY = tester.getTopLeft(find.text('Etapas')).dy;
    expect(needsY, lessThan(stepsY));
  });
}
