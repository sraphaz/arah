import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/territory_project.dart';

final projectsRepositoryProvider = Provider<ProjectsRepository>(
  (ref) => ProjectsRepository(client: ref.watch(bffClientProvider)),
);

/// `mine`: projetos em que participo; senão os do território por situação e categoria.
typedef ProjectsListKey = ({String territoryId, bool mine, String status, String? category});

final projectsListProvider = FutureProvider.autoDispose.family<List<ProjectSummary>, ProjectsListKey>((ref, key) {
  final repo = ref.watch(projectsRepositoryProvider);
  return key.mine ? repo.mine(key.territoryId) : repo.list(key.territoryId, status: key.status, category: key.category);
});

final projectDetailProvider = FutureProvider.autoDispose.family<ProjectDetail, ({String territoryId, String projectId})>(
  (ref, key) => ref.watch(projectsRepositoryProvider).get(key.territoryId, key.projectId),
);
