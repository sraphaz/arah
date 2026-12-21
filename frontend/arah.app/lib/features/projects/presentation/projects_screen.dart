import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../l10n/app_localizations.dart';
import '../../media/presentation/media_widgets.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/project.dart';
import 'project_labels.dart';
import 'project_sheets.dart';
import 'projects_providers.dart';

/// Projetos do território (FASE63): o que os vizinhos estão construindo juntos.
class ProjectsScreen extends ConsumerStatefulWidget {
  const ProjectsScreen({super.key, this.openCreate = false});

  /// Aberto pela folha Criar → Projeto: já abre o formulário.
  final bool openCreate;

  @override
  ConsumerState<ProjectsScreen> createState() => _ProjectsScreenState();
}

class _ProjectsScreenState extends ConsumerState<ProjectsScreen> {
  bool _mine = false;
  bool _createOpened = false;

  Future<void> _propose(String territoryId) async {
    final created = await showCreateProjectSheet(context, territoryId: territoryId);
    if (created == null || !mounted) return;
    setState(() => _mine = true);
    context.push('/projects/${created.project.id}');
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

    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    if (widget.openCreate && !_createOpened && isResident) {
      _createOpened = true;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) _propose(territoryId);
      });
    }

    final key = (territoryId: territoryId, filter: _mine ? 'mine' : 'near');
    final async = ref.watch(projectsListProvider(key));
    Future<void> refresh() => ref.refresh(projectsListProvider(key).future);

    final header = <Widget>[
      Text(l10n.projectsLead, style: context.type.bodySm),
      ArahSegmented<bool>(
        options: [
          (false, l10n.projectsTabNear, 'forest', ArahTone.canopy),
          (true, l10n.projectsTabMine, 'handshake', ArahTone.water),
        ],
        value: _mine,
        onChanged: (v) => setState(() => _mine = v),
      ),
      if (isResident)
        ArahButton(
          key: const ValueKey('projects-propose'),
          label: l10n.projectPropose,
          symbol: 'add',
          expand: true,
          onPressed: () => _propose(territoryId),
        )
      else
        ArahNotice(
          symbol: 'lock',
          tone: ArahTone.neutral,
          child: Text(l10n.projectOnlyResidentsPropose, style: context.type.bodySm),
        ),
    ];

    final Widget body = async.when(
      loading: () => ArahPageList(children: [...header, const Center(child: CircularProgressIndicator())]),
      error: (e, _) => ArahPageList(onRefresh: refresh, children: [
        ...header,
        ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(projectsListProvider(key)),
        ),
      ]),
      data: (page) => ArahPageList(
        onRefresh: refresh,
        gap: ArahSpace.md,
        children: [
          ...header,
          if (page.items.isEmpty)
            ArahEmptyState(
              symbol: 'forest',
              title: _mine ? l10n.projectsEmptyMine : l10n.projectsEmptyNear,
              description: _mine ? null : l10n.projectsEmptyNearHint,
              actionLabel: !_mine && isResident ? l10n.projectProposeFirst : null,
              onAction: !_mine && isResident ? () => _propose(territoryId) : null,
            ),
          for (final project in page.items)
            ProjectCard(project: project, onTap: () => context.push('/projects/${project.id}')),
        ],
      ),
    );

    return ArahPage(title: l10n.projectsTitle, body: body);
  }
}

/// Faixa de progresso das etapas.
class ProjectProgressBar extends StatelessWidget {
  const ProjectProgressBar({super.key, required this.value, this.height = 8, this.label});

  final double value;
  final double height;
  final String? label;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Semantics(
      label: label,
      child: ClipRRect(
        borderRadius: BorderRadius.circular(ArahRadius.pill),
        child: LinearProgressIndicator(
          value: value.clamp(0, 1).toDouble(),
          minHeight: height,
          backgroundColor: colors.surfaceContainer,
          color: colors.primary,
        ),
      ),
    );
  }
}

/// Um projeto na lista: área, título, situação, gente e necessidades em aberto.
class ProjectCard extends StatelessWidget {
  const ProjectCard({super.key, required this.project, this.onTap});

  final Project project;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (statusText, statusTone) = projectStatusLabel(l10n, project.status);
    final current = project.currentStep;
    final cover = project.coverUrl;
    return ArahCard(
      onTap: onTap,
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (cover != null)
            MediaCover(key: ValueKey('project-cover-${project.id}'), url: cover, size: 56)
          else
            ArahIconTile(symbol: projectAreaSymbol(project.area), tone: projectAreaTone(project.area)),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(project.title, style: context.type.cardTitle),
                const SizedBox(height: ArahSpace.xxs),
                Text(
                  '${projectAreaLabel(l10n, project.area)} · ${l10n.projectPeopleCount(project.participantCount)}',
                  style: context.type.caption,
                ),
                if (current != null) ...[
                  const SizedBox(height: ArahSpace.xs),
                  Text(l10n.projectNowStep(current.title), style: context.type.bodySm),
                ],
                if (project.steps.isNotEmpty) ...[
                  const SizedBox(height: ArahSpace.sm),
                  ProjectProgressBar(
                    value: project.progressPercent / 100,
                    height: 6,
                    label: l10n.projectProgress(project.progressPercent),
                  ),
                ],
                const SizedBox(height: ArahSpace.sm),
                Wrap(
                  spacing: ArahSpace.xs,
                  runSpacing: ArahSpace.xs,
                  children: [
                    ArahBadge(statusText, tone: statusTone),
                    if (project.openNeedCount > 0)
                      ArahBadge(l10n.projectOpenNeeds(project.openNeedCount), tone: ArahTone.alert, symbol: 'volunteer_activism'),
                    if (project.isParticipant) ArahBadge(l10n.projectYouParticipate, tone: ArahTone.water, symbol: 'handshake'),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
