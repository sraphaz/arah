import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/territory_project.dart';

final projectsRepositoryProvider = Provider<ProjectsRepository>(
  (ref) => ProjectsRepository(client: ref.watch(bffClientProvider)),
);

/// `mine`: projetos em que participo; senão os do território por situação e categoria. `pages`: quantas páginas juntar.
typedef ProjectsListKey = ({String territoryId, bool mine, String status, String? category, int pages});

final projectsListProvider = FutureProvider.autoDispose.family<ProjectsPage, ProjectsListKey>((ref, key) async {
  final repo = ref.watch(projectsRepositoryProvider);
  if (key.mine) {
    final mine = await repo.mine(key.territoryId);
    return ProjectsPage(items: mine, total: mine.length);
  }
  final items = <ProjectSummary>[];
  var total = 0;
  for (var page = 0; page < key.pages; page++) {
    final next = await repo.list(key.territoryId, status: key.status, category: key.category, skip: page * ProjectsRepository.pageSize);
    items.addAll(next.items);
    total = next.total;
    if (next.items.length < ProjectsRepository.pageSize) break;
  }
  return ProjectsPage(items: items, total: total);
});

final projectDetailProvider = FutureProvider.autoDispose.family<ProjectDetail, ({String territoryId, String projectId})>(
  (ref, key) => ref.watch(projectsRepositoryProvider).get(key.territoryId, key.projectId),
);
