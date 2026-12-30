import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/links/app_links.dart';
import '../../../core/links/share_link.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../media/presentation/media_widgets.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/project.dart';
import 'project_labels.dart';
import 'project_sheets.dart';
import 'projects_providers.dart';
import 'projects_screen.dart';

/// Detalhe de um projeto (FASE63): objetivo, etapas, o que falta e quem está junto.
class ProjectDetailScreen extends ConsumerStatefulWidget {
  const ProjectDetailScreen({super.key, required this.projectId});

  final String projectId;

  @override
  ConsumerState<ProjectDetailScreen> createState() => _ProjectDetailScreenState();
}

class _ProjectDetailScreenState extends ConsumerState<ProjectDetailScreen> {
  bool _busy = false;

  Future<void> _run(Future<Object?> Function(ProjectsActions a) action, {String? success, String? conflict}) async {
    if (_busy) return;
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      await action(ref.read(projectsActionsProvider));
      if (mounted && success != null) showSuccessSnackBar(context, success);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, projectErrorMessage(l10n, e, conflict: conflict));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(projectDetailProvider(widget.projectId));
    final body = async.when(
      loading: () => const ArahPageMessage(child: Center(child: CircularProgressIndicator())),
      error: (e, _) => ArahPageMessage(
        child: ArahErrorState(
          message: e is ApiException && e.statusCode == 404 ? l10n.projectNotFound : (e is ApiException ? e.userMessage : l10n.errorLoad),
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(projectDetailProvider(widget.projectId)),
        ),
      ),
      data: (detail) => _content(context, l10n, detail),
    );
    final project = async.valueOrNull?.project;
    return ArahPage(
      title: l10n.projectTitle,
      actions: [
        if (project != null)
          ShareLinkButton(
            text: project.title,
            link: project.isPublic
                ? publicProjectLink(project.id)
                : territoryLink(project.territoryId, to: '/projects/${project.id}'),
          ),
      ],
      body: body,
    );
  }

  /// Abrir pede confirmação: o texto e a foto passam a ser vistos fora do território. Desligar é na hora.
  Future<void> _togglePublic(AppLocalizations l10n, Project project) async {
    if (!project.isPublic) {
      final open = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: Text(l10n.projectPublicConfirmTitle),
          content: Text(l10n.projectPublicConfirmBody),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
            FilledButton(onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.projectPublicConfirmAction)),
          ],
        ),
      );
      if (open != true || !mounted) return;
    }
    await _run((a) => a.setPublic(project.id, !project.isPublic));
  }

  Widget _content(BuildContext context, AppLocalizations l10n, ProjectDetail detail) {
    final p = detail.project;
    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    final (statusText, statusTone) = projectStatusLabel(l10n, p.status);
    final doneSteps = p.steps.where((s) => s.isDone).length;

    return ArahPageList(
      onRefresh: () => ref.refresh(projectDetailProvider(widget.projectId).future),
      gap: ArahSpace.md,
      children: [
        if (p.media.isNotEmpty) MediaGallery(key: const ValueKey('project-gallery'), media: p.media),
        Row(
          children: [
            ArahIconTile(symbol: projectAreaSymbol(p.area), tone: projectAreaTone(p.area)),
            const SizedBox(width: ArahSpace.md),
            Expanded(child: Text(projectAreaLabel(l10n, p.area), style: context.type.caption)),
            ArahBadge(statusText, tone: statusTone),
          ],
        ),
        Text(p.title, style: context.type.title),
        if (p.goal.isNotEmpty) Text(p.goal, style: context.type.body),
        if (p.creatorName.isNotEmpty)
          Row(
            key: const ValueKey('project-creator'),
            children: [
              ArahAvatar(name: p.creatorName, size: 28),
              const SizedBox(width: ArahSpace.sm),
              Expanded(child: Text(l10n.projectProposedBy(p.creatorName), style: context.type.bodySm)),
            ],
          ),
        if (detail.participants.length > 1) _Collaborators(people: detail.participants.map((x) => x.displayName).toList()),
        if (p.location != null || (p.isOrganizer && p.isOpen))
          ProjectPlaceField(
            location: p.location,
            enabled: p.isOrganizer && p.isOpen && !_busy,
            onPick: () async {
              final picked = await showProjectPlaceSheet(context);
              if (picked != null) await _run((a) => a.setLocation(p.id, picked), success: l10n.projectPlaceSaved);
            },
            onClear: p.isOrganizer && p.isOpen ? () => _run((a) => a.setLocation(p.id, null)) : null,
          ),
        if (p.isOrganizer)
          ArahListItem(
            key: const ValueKey('project-public'),
            leading: ArahIconTile(symbol: 'public', tone: p.isPublic ? ArahTone.canopy : ArahTone.neutral),
            title: p.isPublic ? l10n.projectPublicOn : l10n.projectPublicOff,
            subtitle: p.isPublic ? l10n.projectPublicOnHint : l10n.projectPublicOffHint,
            onTap: _busy ? null : () => _togglePublic(l10n, p),
          ),
        if (detail.missingParticipants > 0)
          ArahNotice(
            key: const ValueKey('project-forming'),
            symbol: 'groups',
            tone: ArahTone.event,
            child: Text(l10n.projectMissingPeople(detail.missingParticipants), style: context.type.bodySm),
          ),
        _actions(l10n, detail, isResident),
        // O que falta vem antes das etapas: é onde a pessoa pode ajudar agora.
        ArahSectionLabel(l10n.projectNeedsTitle, symbol: 'volunteer_activism'),
        if (detail.needs.isNotEmpty)
          Text(
            l10n.projectNeedsSummary(detail.needs.where((n) => n.isCovered).length, detail.needs.length),
            key: const ValueKey('project-needs-summary'),
            style: context.type.caption,
          ),
        if (detail.needs.isEmpty)
          Text(p.isOrganizer ? l10n.projectNeedsEmptyOrganizer : l10n.projectNeedsEmpty, style: context.type.bodySm)
        else
          for (final need in detail.needs) _needCard(l10n, detail, need),
        if (p.isOrganizer && p.isOpen)
          ArahButton(
            key: const ValueKey('project-add-need'),
            label: l10n.projectAddNeed,
            symbol: 'add',
            kind: ArahButtonKind.secondary,
            expand: true,
            onPressed: () => showAddNeedSheet(context, projectId: p.id),
          ),
        if (p.isOrganizer) _OrganizerCommitments(projectId: p.id, needs: detail.needs, busy: _busy, run: _run),
        if (p.steps.isNotEmpty) ...[
          ArahSectionLabel(l10n.projectStepsTitle, symbol: 'flag'),
          ProjectProgressBar(value: p.progressPercent / 100, label: l10n.projectProgress(p.progressPercent)),
          Text(l10n.projectStepsDone(doneSteps, p.steps.length), style: context.type.caption),
          for (final step in p.steps) _StepRow(step: step),
        ],
        ArahSectionLabel(l10n.projectPeopleTitle, symbol: 'groups'),
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final person in detail.participants)
              ArahChip(
                label: person.isOrganizer ? l10n.projectOrganizerName(person.displayName) : person.displayName,
                symbol: person.isOrganizer ? 'flag' : 'person',
                tone: person.isOrganizer ? ArahTone.canopy : ArahTone.neutral,
              ),
          ],
        ),
        if (detail.history.isNotEmpty) ...[
          ArahSectionLabel(l10n.projectHistoryTitle, symbol: 'schedule'),
          for (final h in detail.history.take(8))
            Text(
              [h.change, if (h.at != null) relativeTimeLabel(context, h.at)].join(' · '),
              style: context.type.bodySm,
            ),
        ],
        const SizedBox(height: ArahSpace.xl),
      ],
    );
  }

  Widget _actions(AppLocalizations l10n, ProjectDetail detail, bool isResident) {
    final p = detail.project;
    if (!p.isOpen) return const SizedBox.shrink();
    return Wrap(
      spacing: ArahSpace.sm,
      runSpacing: ArahSpace.sm,
      children: [
        if (!p.isParticipant && isResident)
          ArahButton(
            key: const ValueKey('project-join'),
            label: l10n.projectJoin,
            symbol: 'handshake',
            size: ArahButtonSize.sm,
            loading: _busy,
            onPressed: () => _run((a) => a.join(p.id), success: l10n.projectJoined),
          ),
        if (p.isParticipant)
          ArahButton(
            key: const ValueKey('project-leave'),
            label: l10n.projectLeave,
            symbol: 'logout',
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: _busy
                ? null
                : () => _run((a) => a.leave(p.id), conflict: l10n.projectLastOrganizer),
          ),
        if (p.isOrganizer)
          ArahButton(
            key: const ValueKey('project-photos'),
            label: p.media.isEmpty ? l10n.projectAddPhotos : l10n.mediaEdit,
            symbol: 'add_a_photo',
            kind: ArahButtonKind.secondary,
            size: ArahButtonSize.sm,
            onPressed: _busy
                ? null
                : () => showEditMediaSheet(
                      context,
                      initial: p.media,
                      onSave: (draft) => ref.read(projectsActionsProvider).saveMedia(p.id, draft),
                    ),
          ),
        ArahButton(
          key: const ValueKey('project-follow'),
          label: p.isFollowing ? l10n.projectFollowing : l10n.projectFollow,
          symbol: p.isFollowing ? 'notifications' : 'bookmark',
          kind: ArahButtonKind.secondary,
          size: ArahButtonSize.sm,
          onPressed: _busy ? null : () => _run((a) => p.isFollowing ? a.unfollow(p.id) : a.follow(p.id)),
        ),
      ],
    );
  }

  Widget _needCard(AppLocalizations l10n, ProjectDetail detail, ProjectNeed need) {
    final p = detail.project;
    final mine = detail.myOpenCommitmentFor(need.id);
    return ArahCard(
      key: ValueKey('project-need-${need.id}'),
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              ArahIconTile(symbol: projectNeedSymbol(need.kind), tone: ArahTone.alert),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(need.title, style: context.type.cardTitle),
                    Text(projectNeedKindLabel(l10n, need.kind), style: context.type.caption),
                  ],
                ),
              ),
            ],
          ),
          if (need.requested > 0) ...[
            const SizedBox(height: ArahSpace.sm),
            ProjectProgressBar(value: need.progress, height: 6),
            const SizedBox(height: ArahSpace.xs),
            Text(
              need.isCovered
                  ? l10n.projectNeedCovered
                  : l10n.projectNeedProgress('${need.committed}', '${need.requested}', need.unit),
              style: context.type.bodySm,
            ),
          ],
          if (mine != null) ...[
            const SizedBox(height: ArahSpace.sm),
            Row(
              children: [
                Expanded(
                  child: Text(
                    l10n.projectYouOffered('${mine.quantity}', need.unit, projectCommitmentStatusLabel(l10n, mine.status).$1),
                    style: context.type.bodySm,
                  ),
                ),
                ArahButton(
                  label: l10n.projectWithdraw,
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  onPressed: _busy ? null : () => _run((a) => a.withdraw(p.id, mine.id), success: l10n.projectWithdrawn),
                ),
              ],
            ),
          ] else if (p.isOpen && !need.isCovered) ...[
            const SizedBox(height: ArahSpace.sm),
            ArahButton(
              key: ValueKey('project-offer-${need.id}'),
              label: l10n.projectOfferHelp,
              symbol: 'volunteer_activism',
              size: ArahButtonSize.sm,
              onPressed: () => showOfferHelpSheet(context, projectId: p.id, need: need),
            ),
          ],
        ],
      ),
    );
  }
}

/// Quem colabora, logo abaixo de quem propôs: até cinco rostos e quantas pessoas.
class _Collaborators extends StatelessWidget {
  const _Collaborators({required this.people});

  final List<String> people;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final shown = people.take(5).toList();
    const size = 26.0;
    const step = 18.0;
    return Row(
      key: const ValueKey('project-collaborators'),
      children: [
        SizedBox(
          width: size + step * (shown.length - 1),
          height: size,
          child: Stack(
            children: [
              for (var i = 0; i < shown.length; i++)
                Positioned(left: step * i, child: ArahAvatar(name: shown[i], size: size)),
            ],
          ),
        ),
        const SizedBox(width: ArahSpace.sm),
        Expanded(child: Text(l10n.projectCollaborators(people.length), style: context.type.bodySm)),
      ],
    );
  }
}

class _StepRow extends StatelessWidget {
  const _StepRow({required this.step});

  final ProjectStep step;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final symbol = step.isDone ? 'check_circle' : (step.isNow ? 'radio_button_checked' : 'radio_button_unchecked');
    final tone = step.isDone ? ArahTone.canopy : (step.isNow ? ArahTone.event : ArahTone.neutral);
    return ArahListItem(
      leading: ArahIconTile(symbol: symbol, tone: tone),
      title: step.title,
      subtitle: step.isDone ? l10n.projectStepDone : (step.isNow ? l10n.projectStepNow : l10n.projectStepPlanned),
    );
  }
}

/// Para a organização: a ajuda oferecida, para confirmar e marcar como cumprida.
class _OrganizerCommitments extends ConsumerWidget {
  const _OrganizerCommitments({required this.projectId, required this.needs, required this.busy, required this.run});

  final String projectId;
  final List<ProjectNeed> needs;
  final bool busy;
  final Future<void> Function(Future<Object?> Function(ProjectsActions a) action, {String? success, String? conflict}) run;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final items = (ref.watch(projectCommitmentsProvider(projectId)).valueOrNull ?? const <ProjectCommitment>[])
        .where((c) => c.isOpen)
        .toList();
    if (items.isEmpty) return const SizedBox.shrink();
    final needTitles = {for (final n in needs) n.id: n};
    return Column(
      key: const ValueKey('project-organizer-commitments'),
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahSectionLabel(l10n.projectHelpOfferedTitle, symbol: 'task_alt'),
        const SizedBox(height: ArahSpace.sm),
        for (final c in items)
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahCard(
              padding: const EdgeInsets.all(ArahSpace.md),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    l10n.projectCommitmentLine(c.userName, '${c.quantity}', needTitles[c.needId]?.unit ?? '', needTitles[c.needId]?.title ?? ''),
                    style: context.type.body,
                  ),
                  if (c.note != null) Text(c.note!, style: context.type.caption),
                  const SizedBox(height: ArahSpace.xs),
                  Row(
                    children: [
                      ArahBadge(projectCommitmentStatusLabel(l10n, c.status).$1, tone: projectCommitmentStatusLabel(l10n, c.status).$2),
                      const Spacer(),
                      if (c.status == 'Offered')
                        ArahButton(
                          label: l10n.projectConfirm,
                          size: ArahButtonSize.sm,
                          onPressed: busy ? null : () => run((a) => a.confirm(projectId, c.id)),
                        )
                      else if (c.status == 'Confirmed')
                        ArahButton(
                          label: l10n.projectMarkFulfilled,
                          symbol: 'done_all',
                          size: ArahButtonSize.sm,
                          onPressed: busy ? null : () => run((a) => a.fulfill(projectId, c.id), success: l10n.projectThanked),
                        ),
                    ],
                  ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}
