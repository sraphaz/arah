import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/relative_time.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/territory_project.dart';
import 'create_project_sheet.dart';
import 'project_labels.dart';
import 'projects_providers.dart';

/// Projetos do Território (FASE63): iniciativas em andamento, concluídas e as minhas.
class ProjectsScreen extends ConsumerStatefulWidget {
  const ProjectsScreen({super.key});

  @override
  ConsumerState<ProjectsScreen> createState() => _ProjectsScreenState();
}

class _ProjectsScreenState extends ConsumerState<ProjectsScreen> {
  /// `Active` | `Completed` | `mine`
  String _tab = 'Active';
  String? _category;

  Future<void> _create(String territoryId) async {
    final created = await showCreateProjectSheet(context, territoryId: territoryId);
    if (created == null || !mounted) return;
    ref.invalidate(projectsListProvider);
    context.push('/projects/${created.id}');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.projectsTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final membership = ref.watch(membershipProvider).membership;
    final isResident = membership?.isResident ?? false;
    // A curadoria precisa achar os comunitários que pedem o fundo para decidir.
    final isCurator = membership?.isCurator ?? false;
    final tab = !isCurator && _tab == 'Proposed' ? 'Active' : _tab;
    final key = (territoryId: territoryId, mine: tab == 'mine', status: tab == 'mine' ? 'Active' : tab, category: _category);
    final async = ref.watch(projectsListProvider(key));

    final header = <Widget>[
      Text(l10n.projectsLead, style: context.type.bodySm),
      ArahSegmented<String>(
        options: [
          ('Active', l10n.projectsTabActive, 'forest', ArahTone.canopy),
          ('Completed', l10n.projectsTabDone, 'task_alt', ArahTone.water),
          ('mine', l10n.projectsTabMine, 'person', ArahTone.event),
          if (isCurator) ('Proposed', l10n.projectsTabPending, 'how_to_vote', ArahTone.alert),
        ],
        value: tab,
        onChanged: (v) => setState(() => _tab = v),
      ),
      if (tab != 'mine')
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            ChoiceChip(
              label: Text(l10n.projectFilterAll),
              selected: _category == null,
              onSelected: (_) => setState(() => _category = null),
            ),
            for (final category in projectCategories)
              ChoiceChip(
                label: Text(projectCategoryLabel(l10n, category)),
                selected: _category == category,
                onSelected: (_) => setState(() => _category = category),
              ),
          ],
        ),
      if (isResident)
        ArahButton(
          label: l10n.projectCreate,
          symbol: 'add',
          expand: true,
          onPressed: () => _create(territoryId),
        )
      else
        ArahNotice(symbol: 'lock', tone: ArahTone.neutral, child: Text(l10n.projectOnlyResidents, style: context.type.bodySm)),
    ];

    final Widget body = async.when(
      loading: () => ArahPageList(children: [...header, const Center(child: CircularProgressIndicator())]),
      error: (e, _) => ArahPageList(
        onRefresh: () async => ref.invalidate(projectsListProvider(key)),
        children: [
          ...header,
          ArahErrorState(
            message: e is ApiException ? e.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(projectsListProvider(key)),
          ),
        ],
      ),
      data: (items) => ArahPageList(
        onRefresh: () async {
          ref.invalidate(projectsListProvider(key));
          await ref.read(projectsListProvider(key).future);
        },
        children: [
          ...header,
          if (items.isEmpty)
            ArahEmptyState(
              symbol: 'forest',
              title: tab == 'mine' ? l10n.projectsEmptyMine : l10n.projectsEmpty,
              description: isResident && tab != 'mine' ? l10n.projectsEmptyHint : null,
            )
          else
            for (final project in items) ProjectCard(project: project),
        ],
      ),
    );
    return ArahPage(title: l10n.projectsTitle, body: body);
  }
}

/// Cartão do projeto na lista: categoria, situação, objetivo e andamento.
class ProjectCard extends StatelessWidget {
  const ProjectCard({super.key, required this.project});

  final ProjectSummary project;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      onTap: () => context.push('/projects/${project.id}'),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              ArahIconTile(symbol: projectCategorySymbol(project.category), tone: projectCategoryTone(project.category)),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(project.title, style: context.type.itemTitle),
                    const SizedBox(height: ArahSpace.xxs),
                    Text(
                      '${projectCategoryLabel(l10n, project.category)} · ${projectOriginLabel(l10n, project.origin)}',
                      style: context.type.small,
                    ),
                  ],
                ),
              ),
              ArahBadge(projectStatusLabel(l10n, project.status), tone: projectStatusTone(project.status)),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          Text(project.objective, style: context.type.bodySm, maxLines: 2, overflow: TextOverflow.ellipsis),
          const SizedBox(height: ArahSpace.sm),
          Wrap(
            spacing: ArahSpace.md,
            runSpacing: ArahSpace.xxs,
            children: [
              Text(l10n.projectPeopleCount('${project.participantCount}'), style: context.type.small),
              if (project.stepCount > 0) Text(l10n.projectStepsProgress('${project.stepsDone}', '${project.stepCount}'), style: context.type.small),
              if (project.openNeedCount > 0) Text(l10n.projectOpenNeeds('${project.openNeedCount}'), style: context.type.small),
              if (project.myRole != null) Text(projectRoleLabel(l10n, project.myRole!), style: context.type.small),
              Text(relativeTimeLabel(context, project.updatedAt), style: context.type.small),
            ],
          ),
        ],
      ),
    );
  }
}
