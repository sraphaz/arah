import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../../media/presentation/media_draft.dart';
import '../../map/presentation/providers/map_pins_provider.dart';
import '../../media/presentation/media_providers.dart';
import '../data/project.dart';
import '../data/projects_repository.dart';

final projectsRepositoryProvider = Provider<ProjectsRepository>(
  (ref) => ProjectsRepository(client: ref.watch(bffClientProvider)),
);

/// `filter`: `near` (todos do território), `featured` ou `mine`.
typedef ProjectsListKey = ({String territoryId, String filter});

/// Primeira página da lista (FASE63 abre com poucos projetos por território;
/// a paginação entra quando houver volume).
final projectsListProvider = FutureProvider.autoDispose.family<ProjectPage, ProjectsListKey>(
  (ref, key) => ref.watch(projectsRepositoryProvider).list(key.territoryId, filter: key.filter),
);

/// Detalhe do projeto: etapas, necessidades, participantes, meus compromissos e histórico.
final projectDetailProvider = FutureProvider.autoDispose.family<ProjectDetail, String>(
  (ref, projectId) => ref.watch(projectsRepositoryProvider).get(projectId),
);

/// Compromissos que a pessoa pode ver: todos, para a organização.
final projectCommitmentsProvider = FutureProvider.autoDispose.family<List<ProjectCommitment>, String>(
  (ref, projectId) => ref.watch(projectsRepositoryProvider).commitments(projectId),
);

/// Projetos em andamento com necessidades em aberto, para "Precisa de você".
/// Falha vira lista vazia: a seção mostra o resto do território mesmo assim.
final projectsNeedingHelpProvider = FutureProvider.autoDispose.family<List<Project>, String>((ref, territoryId) async {
  try {
    final page = await ref.watch(projectsRepositoryProvider).list(territoryId, filter: 'near');
    return page.items.where((p) => p.isOpen && p.openNeedCount > 0).toList();
  } catch (_) {
    return const [];
  }
});

/// Ações que sobrevivem à tela: a resposta pode chegar depois que a folha fechou,
/// e listas e detalhe ainda assim se atualizam.
class ProjectsActions {
  ProjectsActions(this._ref);

  final Ref _ref;

  ProjectsRepository get _repo => _ref.read(projectsRepositoryProvider);

  Future<ProjectDetail> create({
    required String territoryId,
    required String title,
    required String goal,
    String area = 'Other',
    List<ProjectStep> steps = const [],
    ProjectLocation? location,
  }) =>
      _after(_repo.create(territoryId: territoryId, title: title, goal: goal, area: area, steps: steps, location: location));

  Future<ProjectDetail> setPublic(String projectId, bool isPublic) => _after(_repo.setPublic(projectId, isPublic));

  Future<ProjectDetail> setLocation(String projectId, ProjectLocation? location) =>
      _after(_repo.setLocation(projectId, location));

  Future<ProjectDetail> join(String projectId) => _after(_repo.join(projectId));

  Future<ProjectDetail> leave(String projectId) => _after(_repo.leave(projectId));

  Future<ProjectDetail> follow(String projectId) => _after(_repo.follow(projectId));

  Future<ProjectDetail> unfollow(String projectId) => _after(_repo.unfollow(projectId));

  Future<ProjectDetail> addNeed(String projectId, {required String title, required String kind, required int requested, String? unit}) =>
      _after(_repo.addNeed(projectId, title: title, kind: kind, requested: requested, unit: unit));

  Future<ProjectCommitment> commit(String projectId, String needId, {required int quantity, String? note}) =>
      _afterCommitment(projectId, _repo.commit(projectId, needId, quantity: quantity, note: note));

  Future<ProjectCommitment> confirm(String projectId, String commitmentId) =>
      _afterCommitment(projectId, _repo.confirm(projectId, commitmentId));

  Future<ProjectCommitment> fulfill(String projectId, String commitmentId) =>
      _afterCommitment(projectId, _repo.fulfill(projectId, commitmentId));

  Future<ProjectCommitment> withdraw(String projectId, String commitmentId) =>
      _afterCommitment(projectId, _repo.withdraw(projectId, commitmentId));

  /// Envia as fotos novas do projeto (só a organização) e atualiza detalhe e listas.
  Future<void> saveMedia(String projectId, MediaDraft draft) async {
    if (!draft.changed) return;
    final saved = await draft.save(_ref.read(mediaRepositoryProvider), 'project', projectId);
    if (saved != null) _refresh(projectId);
  }

  Future<ProjectDetail> _after(Future<ProjectDetail> action) async {
    final detail = await action;
    _refresh(detail.project.id);
    return detail;
  }

  Future<ProjectCommitment> _afterCommitment(String projectId, Future<ProjectCommitment> action) async {
    final commitment = await action;
    _refresh(projectId);
    return commitment;
  }

  void _refresh(String projectId) {
    _ref.invalidate(projectDetailProvider(projectId));
    _ref.invalidate(projectCommitmentsProvider(projectId));
    _ref.invalidate(projectsListProvider);
    _ref.invalidate(projectsNeedingHelpProvider);
    // Local novo ou retirado: o mapa mostra o projeto no lugar certo.
    _ref.invalidate(mapPinsProvider);
  }
}

final projectsActionsProvider = Provider<ProjectsActions>((ref) => ProjectsActions(ref));
