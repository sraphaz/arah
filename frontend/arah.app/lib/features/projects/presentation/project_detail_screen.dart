import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../auth/presentation/providers/auth_state_provider.dart';
import '../../demands/presentation/demands_providers.dart';
import '../../demands/data/demand.dart';
import '../../events/data/models/event_item.dart';
import '../../events/presentation/providers/territory_events_provider.dart';
import '../data/territory_project.dart';
import 'project_labels.dart';
import 'projects_providers.dart';

/// Detalhe do projeto: objetivo, pessoas, etapas, necessidades e contribuições, vínculos e linha do tempo.
/// O que aparece para fazer depende do papel de quem vê (o servidor diz: canManage, canJoin, canDecide).
class ProjectDetailScreen extends ConsumerStatefulWidget {
  const ProjectDetailScreen({super.key, required this.projectId});

  final String projectId;

  @override
  ConsumerState<ProjectDetailScreen> createState() => _ProjectDetailScreenState();
}

class _ProjectDetailScreenState extends ConsumerState<ProjectDetailScreen> {
  bool _busy = false;

  ({String territoryId, String projectId})? _key() {
    final territoryId = ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return null;
    return (territoryId: territoryId, projectId: widget.projectId);
  }

  /// Roda a ação e recarrega o projeto; erro vira aviso com a mensagem do servidor quando houver.
  Future<void> _run(Future<ProjectDetail> Function(String territoryId) action, {String? success}) async {
    final key = _key();
    if (key == null || _busy) return;
    final l10n = AppLocalizations.of(context)!;
    // O container vive além da tela: se a pessoa sair antes da resposta, as listas ainda se atualizam.
    final container = ProviderScope.containerOf(context, listen: false);
    setState(() => _busy = true);
    try {
      await action(key.territoryId);
      container.invalidate(projectDetailProvider(key));
      container.invalidate(projectsListProvider);
      if (mounted && success != null) showSuccessSnackBar(context, success);
    } catch (e) {
      // Outra pessoa mudou o projeto agora: recarrega para a próxima tentativa partir do estado novo.
      if (e is ApiException && (e.code == 'stale_version' || e.code == 'busy')) {
        container.invalidate(projectDetailProvider(key));
      }
      if (mounted) showErrorSnackBar(context, _errorMessage(l10n, e));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  String _errorMessage(AppLocalizations l10n, Object e) {
    if (e is! ApiException) return l10n.projectActionError;
    return switch (e.code) {
      'dependency_open' => l10n.projectErrorDependency,
      'last_lead' => l10n.projectErrorLastLead,
      'stale_version' || 'busy' => l10n.projectErrorStale,
      'already_offered' => l10n.projectErrorAlreadyOffered,
      'target_other_territory' => l10n.projectErrorOtherTerritory,
      _ => e.isForbidden ? l10n.projectErrorForbidden : e.userMessage,
    };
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
    final key = (territoryId: territoryId, projectId: widget.projectId);
    final async = ref.watch(projectDetailProvider(key));
    return async.when(
      loading: () => ArahPage(title: l10n.projectsTitle, body: const ArahPageMessage(child: CircularProgressIndicator())),
      error: (e, _) => ArahPage(
        title: l10n.projectsTitle,
        body: ArahPageMessage(
          child: ArahErrorState(
            message: e is ApiException && e.statusCode == 404 ? l10n.projectNotFound : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(projectDetailProvider(key)),
          ),
        ),
      ),
      data: (project) => ArahPage(
        title: l10n.projectsTitle,
        body: ArahPageList(
          gap: ArahSpace.lg,
          onRefresh: () async {
            ref.invalidate(projectDetailProvider(key));
            await ref.read(projectDetailProvider(key).future);
          },
          children: [
            _Header(project: project),
            ..._actions(context, l10n, project),
            _StepsSection(project: project, busy: _busy, onRun: _run),
            _NeedsSection(project: project, busy: _busy, onRun: _run),
            _PeopleSection(project: project),
            _LinksSection(project: project, busy: _busy, onRun: _run),
            _TimelineSection(project: project, busy: _busy, onRun: _run),
            if (project.canManage) _CloseSection(project: project, busy: _busy, onRun: _run),
          ],
        ),
      ),
    );
  }

  List<Widget> _actions(BuildContext context, AppLocalizations l10n, ProjectDetail project) {
    final repo = ref.read(projectsRepositoryProvider);
    return [
      if (project.status == 'Proposed')
        ArahNotice(
          symbol: 'how_to_vote',
          tone: ArahTone.alert,
          child: Text(project.canDecide ? l10n.projectProposedCurator : l10n.projectProposedNotice, style: context.type.bodySm),
        ),
      if (project.canDecide)
        Row(
          children: [
            Expanded(
              child: ArahButton(
                label: l10n.projectReject,
                kind: ArahButtonKind.secondary,
                expand: true,
                onPressed: _busy
                    ? null
                    : () async {
                        final values = await _askText(context, title: l10n.projectReject, fields: [l10n.projectReasonLabel]);
                        if (values == null) return;
                        await _run((t) => repo.decide(t, project.id, approve: false, reason: values[0]), success: l10n.projectDecided);
                      },
              ),
            ),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: ArahButton(
                label: l10n.projectApprove,
                symbol: 'check',
                expand: true,
                loading: _busy,
                onPressed: _busy ? null : () => _run((t) => repo.decide(t, project.id, approve: true), success: l10n.projectDecided),
              ),
            ),
          ],
        ),
      if (project.canJoin)
        ArahButton(
          label: l10n.projectJoin,
          symbol: 'group_add',
          expand: true,
          loading: _busy,
          onPressed: _busy ? null : () => _run((t) => repo.join(t, project.id), success: l10n.projectJoined),
        ),
      if (project.isParticipant && !project.isClosed && (!project.isLead || project.participants.where((p) => p.role == 'Lead').length > 1))
        ArahButton(
          label: l10n.projectLeave,
          symbol: 'logout',
          kind: ArahButtonKind.ghost,
          onPressed: _busy ? null : () => _run((t) => repo.leave(t, project.id)),
        ),
    ];
  }
}

typedef _Runner = Future<void> Function(Future<ProjectDetail> Function(String territoryId) action, {String? success});

/// Pede um ou mais textos (o primeiro obrigatório). Devolve null se a pessoa fechar.
Future<List<String>?> _askText(
  BuildContext context, {
  required String title,
  required List<String> fields,
  List<bool>? numeric,
  String? confirmLabel,
}) {
  return showModalBottomSheet<List<String>>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    builder: (_) => _TextSheet(title: title, fields: fields, numeric: numeric, confirmLabel: confirmLabel),
  );
}

class _TextSheet extends StatefulWidget {
  const _TextSheet({required this.title, required this.fields, this.numeric, this.confirmLabel});

  final String title;
  final List<String> fields;
  final List<bool>? numeric;
  final String? confirmLabel;

  @override
  State<_TextSheet> createState() => _TextSheetState();
}

class _TextSheetState extends State<_TextSheet> {
  late final List<TextEditingController> _controllers = [for (final _ in widget.fields) TextEditingController()];

  @override
  void dispose() {
    for (final c in _controllers) {
      c.dispose();
    }
    super.dispose();
  }

  bool _isNumeric(int i) => widget.numeric != null && widget.numeric![i];

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(widget.title, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.md),
          for (var i = 0; i < widget.fields.length; i++)
            TextField(
              controller: _controllers[i],
              autofocus: i == 0,
              minLines: 1,
              maxLines: _isNumeric(i) ? 1 : 4,
              keyboardType: _isNumeric(i) ? const TextInputType.numberWithOptions(decimal: true) : TextInputType.multiline,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: widget.fields[i]),
            ),
          const SizedBox(height: ArahSpace.md),
          ArahButton(
            label: widget.confirmLabel ?? l10n.projectSave,
            expand: true,
            onPressed: () {
              if (_controllers[0].text.trim().isEmpty) return;
              Navigator.of(context).pop([for (final c in _controllers) c.text.trim()]);
            },
          ),
        ],
      ),
    );
  }
}

double? _parseQuantity(String text) => double.tryParse(text.replaceAll(',', '.').trim());

class _Header extends StatelessWidget {
  const _Header({required this.project});

  final ProjectDetail project;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final done = project.steps.where((s) => s.isDone).length;
    final active = project.steps.where((s) => s.status != 'Cancelled').length;
    return ArahCard(
      tone: ArahCardTone.hi,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              ArahIconTile(symbol: projectCategorySymbol(project.category), tone: projectCategoryTone(project.category)),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Text(
                  '${projectCategoryLabel(l10n, project.category)} · '
                  '${project.organizationName ?? projectOriginLabel(l10n, project.origin)}',
                  style: context.type.small,
                ),
              ),
              ArahBadge(projectStatusLabel(l10n, project.status), tone: projectStatusTone(project.status)),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          Text(project.title, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.sm),
          Text(project.objective, style: context.type.body),
          if (project.justification != null) ...[
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.projectWhy(project.justification!), style: context.type.bodySm),
          ],
          if (project.requestsTerritoryFund) ...[
            const SizedBox(height: ArahSpace.sm),
            ArahNotice(
              symbol: 'savings',
              tone: ArahTone.water,
              child: Text(
                project.fundRequestNote == null ? l10n.projectFundRequested : l10n.projectFundRequestedNote(project.fundRequestNote!),
                style: context.type.bodySm,
              ),
            ),
          ],
          if (active > 0) ...[
            const SizedBox(height: ArahSpace.md),
            LinearProgressIndicator(value: done / active),
            const SizedBox(height: ArahSpace.xxs),
            Text(l10n.projectStepsProgress('$done', '$active'), style: context.type.small),
          ],
          if (project.outcomeSummary != null) ...[
            const SizedBox(height: ArahSpace.md),
            ArahNotice(
              symbol: 'task_alt',
              tone: ArahTone.canopy,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(l10n.projectOutcome(project.outcomeSummary!), style: context.type.bodySm),
                  if (project.learnings != null) Text(l10n.projectLearnings(project.learnings!), style: context.type.bodySm),
                ],
              ),
            ),
          ],
          if (project.closeReason != null && project.status == 'Cancelled') ...[
            const SizedBox(height: ArahSpace.md),
            ArahNotice(symbol: 'flag', tone: ArahTone.neutral, child: Text(l10n.projectClosedReason(project.closeReason!), style: context.type.bodySm)),
          ],
        ],
      ),
    );
  }
}

class _Section extends StatelessWidget {
  const _Section({required this.title, required this.children, this.actionLabel, this.onAction});

  final String title;
  final List<Widget> children;
  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahSectionHeader(title: title, actionLabel: actionLabel, onAction: onAction),
        const SizedBox(height: ArahSpace.sm),
        ...children,
      ],
    );
  }
}

class _StepsSection extends ConsumerWidget {
  const _StepsSection({required this.project, required this.busy, required this.onRun});

  final ProjectDetail project;
  final bool busy;
  final _Runner onRun;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final repo = ref.read(projectsRepositoryProvider);
    final myUserId = ref.watch(currentUserIdProvider);
    return _Section(
      title: l10n.projectSteps,
      actionLabel: project.canManage ? l10n.projectAddStep : null,
      onAction: project.canManage && !busy
          ? () async {
              final values = await _askText(context, title: l10n.projectAddStep, fields: [l10n.projectStepTitleLabel]);
              if (values == null) return;
              await onRun((t) => repo.addStep(t, project.id, title: values[0]), success: l10n.projectSaved);
            }
          : null,
      children: [
        if (project.steps.isEmpty) Text(l10n.projectStepsEmpty, style: context.type.bodySm),
        for (final step in project.steps)
          ArahListItem(
            leading: ArahIconTile(
              symbol: step.isDone ? 'check_circle' : 'radio_button_unchecked',
              tone: step.isDone ? ArahTone.canopy : ArahTone.neutral,
            ),
            title: step.title,
            subtitle: step.kind == 'Milestone' ? l10n.projectMilestone : null,
            onTap: project.isActive && !step.isDone && !busy && (project.canManage || (myUserId != null && step.assigneeUserId == myUserId))
                ? () => onRun((t) => repo.setStepStatus(t, project.id, step.id, 'Done'), success: l10n.projectStepDone)
                : null,
          ),
      ],
    );
  }
}

class _NeedsSection extends ConsumerWidget {
  const _NeedsSection({required this.project, required this.busy, required this.onRun});

  final ProjectDetail project;
  final bool busy;
  final _Runner onRun;

  Future<void> _addNeed(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    final kind = await showModalBottomSheet<String>(
      context: context,
      useSafeArea: true,
      builder: (sheet) => ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.all(ArahSpace.page),
        children: [
          Text(l10n.projectNeedKindQuestion, style: sheet.type.cardTitle),
          const SizedBox(height: ArahSpace.sm),
          for (final k in projectNeedKinds)
            ArahListItem(
              leading: ArahIconTile(symbol: projectNeedKindSymbol(k), tone: ArahTone.water),
              title: projectNeedKindLabel(l10n, k),
              onTap: () => Navigator.of(sheet).pop(k),
            ),
        ],
      ),
    );
    if (kind == null || !context.mounted) return;
    final values = await _askText(context,
        title: projectNeedKindLabel(l10n, kind),
        fields: [l10n.projectNeedTitleLabel, l10n.projectNeedQuantityLabel, l10n.projectNeedUnitLabel],
        numeric: [false, true, false]);
    if (values == null) return;
    final quantity = _parseQuantity(values[1]) ?? 1;
    await onRun(
      (t) => ref.read(projectsRepositoryProvider).addNeed(t, project.id, kind: kind, title: values[0], quantity: quantity, unit: values[2]),
      success: l10n.projectSaved,
    );
  }

  Future<void> _offer(BuildContext context, WidgetRef ref, ProjectNeed? need) async {
    final l10n = AppLocalizations.of(context)!;
    final values = await _askText(context,
        title: need == null ? l10n.projectOfferGeneral : l10n.projectOfferFor(need.title),
        fields: [l10n.projectOfferDescriptionLabel, if (need != null) l10n.projectNeedQuantityLabel],
        numeric: [false, if (need != null) true],
        confirmLabel: l10n.projectOfferSend);
    if (values == null) return;
    await onRun(
      (t) => ref.read(projectsRepositoryProvider).offer(t, project.id,
          needId: need?.id, description: values[0], quantity: values.length > 1 ? _parseQuantity(values[1]) : null),
      success: l10n.projectOfferSent,
    );
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final repo = ref.read(projectsRepositoryProvider);
    final myUserId = ref.watch(currentUserIdProvider);
    final canOffer = project.isActive && (project.isParticipant || project.canJoin);
    return _Section(
      title: l10n.projectNeeds,
      actionLabel: project.canManage ? l10n.projectAddNeed : null,
      onAction: project.canManage && !busy ? () => _addNeed(context, ref) : null,
      children: [
        if (project.needs.isEmpty) Text(l10n.projectNeedsEmpty, style: context.type.bodySm),
        for (final need in project.needs.where((n) => n.status != 'Cancelled'))
          ArahCard(
            tone: ArahCardTone.flat,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    ArahIconTile(symbol: projectNeedKindSymbol(need.kind), tone: need.isOpen ? ArahTone.alert : ArahTone.canopy),
                    const SizedBox(width: ArahSpace.md),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(need.title, style: context.type.itemTitle),
                          Text(
                            l10n.projectNeedProgress(projectQuantity(need.coveredQuantity, l10n.localeName), projectQuantity(need.quantity, l10n.localeName), need.unit ?? ''),
                            style: context.type.small,
                          ),
                        ],
                      ),
                    ),
                    if (!need.isOpen) ArahBadge(l10n.projectNeedCovered, tone: ArahTone.canopy),
                  ],
                ),
                const SizedBox(height: ArahSpace.xs),
                LinearProgressIndicator(value: need.quantity <= 0 ? 0 : (need.coveredQuantity / need.quantity).clamp(0, 1).toDouble()),
                if (need.isOpen && (canOffer || project.canManage))
                  Row(
                    mainAxisAlignment: MainAxisAlignment.end,
                    children: [
                      if (project.canManage)
                        ArahButton(
                          label: l10n.projectNeedCancel,
                          kind: ArahButtonKind.ghost,
                          size: ArahButtonSize.sm,
                          onPressed: busy ? null : () => onRun((t) => repo.cancelNeed(t, project.id, need.id)),
                        ),
                      if (canOffer)
                        ArahButton(
                          label: l10n.projectOffer,
                          symbol: 'volunteer_activism',
                          size: ArahButtonSize.sm,
                          onPressed: busy ? null : () => _offer(context, ref, need),
                        ),
                    ],
                  ),
              ],
            ),
          ),
        if (canOffer)
          ArahButton(
            label: l10n.projectOfferGeneral,
            kind: ArahButtonKind.secondary,
            symbol: 'volunteer_activism',
            onPressed: busy ? null : () => _offer(context, ref, null),
          ),
        if (project.contributions.isNotEmpty) ...[
          const SizedBox(height: ArahSpace.sm),
          Text(l10n.projectContributions, style: context.type.label),
          for (final c in project.contributions)
            ArahListItem(
              leading: const ArahIconTile(symbol: 'volunteer_activism', tone: ArahTone.canopy),
              title: c.description,
              subtitle: '${c.displayName} · ${_contributionStatus(l10n, c.status)}',
              trailing: c.isOffered && project.canManage && c.userId != myUserId
                  ? Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        ArahIconButton(
                          symbol: 'close',
                          tooltip: l10n.projectDecline,
                          onPressed: busy ? null : () => onRun((t) => repo.contribution(t, project.id, c.id, 'decline')),
                        ),
                        ArahIconButton(
                          symbol: 'check',
                          tooltip: l10n.projectConfirm,
                          onPressed: busy
                              ? null
                              : () => onRun((t) => repo.contribution(t, project.id, c.id, 'confirm'), success: l10n.projectConfirmed),
                        ),
                      ],
                    )
                  : (c.isOffered && c.userId == myUserId
                      ? ArahButton(
                          label: l10n.projectWithdraw,
                          kind: ArahButtonKind.ghost,
                          size: ArahButtonSize.sm,
                          onPressed: busy ? null : () => onRun((t) => repo.contribution(t, project.id, c.id, 'withdraw')),
                        )
                      : null),
            ),
        ],
      ],
    );
  }

  static String _contributionStatus(AppLocalizations l10n, String status) => switch (status) {
        'Confirmed' => l10n.projectContributionConfirmed,
        'Declined' => l10n.projectContributionDeclined,
        'Withdrawn' => l10n.projectContributionWithdrawn,
        _ => l10n.projectContributionOffered,
      };
}

class _PeopleSection extends StatelessWidget {
  const _PeopleSection({required this.project});

  final ProjectDetail project;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return _Section(
      title: l10n.projectPeople,
      children: [
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final p in project.participants)
              ArahChip(
                label: '${p.displayName} · ${projectRoleLabel(l10n, p.role)}',
                symbol: p.role == 'Lead' ? 'star' : 'person',
                onTap: () => context.push('/people/${p.userId}?name=${Uri.encodeComponent(p.displayName)}'),
              ),
          ],
        ),
      ],
    );
  }
}

class _LinksSection extends ConsumerWidget {
  const _LinksSection({required this.project, required this.busy, required this.onRun});

  final ProjectDetail project;
  final bool busy;
  final _Runner onRun;

  /// Escolhe um evento próximo ou um pedido/oferta aberto do território para vincular.
  Future<void> _add(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = project.territoryId;
    // Falha ao buscar uma das listas não impede vincular da outra.
    var events = const <EventItem>[];
    var demands = const <Demand>[];
    try {
      events = (await ref.read(eventsRepositoryProvider).getTerritoryEvents(territoryId: territoryId)).items;
    } catch (_) {
      // Segue com a outra lista.
    }
    try {
      demands = (await ref.read(demandsRepositoryProvider).list(territoryId)).items;
    } catch (_) {
      // Segue com a outra lista.
    }
    if (!context.mounted) return;
    final linked = project.links.map((l) => l.targetId).toSet();
    final choice = await showModalBottomSheet<(String, String)>(
      context: context,
      useSafeArea: true,
      isScrollControlled: true,
      builder: (sheet) => ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.all(ArahSpace.page),
        children: [
          Text(l10n.projectAddLink, style: sheet.type.cardTitle),
          const SizedBox(height: ArahSpace.xs),
          Text(l10n.projectAddLinkLead, style: sheet.type.bodySm),
          const SizedBox(height: ArahSpace.md),
          if (events.isEmpty && demands.isEmpty) Text(l10n.projectAddLinkEmpty, style: sheet.type.bodySm),
          for (final e in events.where((e) => !linked.contains(e.id)))
            ArahListItem(
              leading: const ArahIconTile(symbol: 'event', tone: ArahTone.event),
              title: e.title,
              subtitle: l10n.projectLinkEvent,
              onTap: () => Navigator.of(sheet).pop(('Event', e.id)),
            ),
          for (final d in demands.where((d) => !linked.contains(d.id)))
            ArahListItem(
              leading: const ArahIconTile(symbol: 'campaign', tone: ArahTone.alert),
              title: d.title,
              subtitle: l10n.projectLinkDemand,
              onTap: () => Navigator.of(sheet).pop(('Demand', d.id)),
            ),
        ],
      ),
    );
    if (choice == null) return;
    await onRun((t) => ref.read(projectsRepositoryProvider).addLink(t, project.id, kind: choice.$1, targetId: choice.$2),
        success: l10n.projectSaved);
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    return _Section(
      title: l10n.projectLinks,
      actionLabel: project.canManage ? l10n.projectAddLink : null,
      onAction: project.canManage && !busy ? () => _add(context, ref) : null,
      children: [
        if (project.links.isEmpty) Text(l10n.projectLinksEmpty, style: context.type.bodySm),
        for (final link in project.links)
          ArahListItem(
            leading: ArahIconTile(symbol: projectLinkKindSymbol(link.kind), tone: link.available ? ArahTone.water : ArahTone.neutral),
            title: link.available ? (link.title ?? projectLinkKindLabel(l10n, link.kind)) : l10n.projectLinkUnavailable,
            subtitle: projectLinkKindLabel(l10n, link.kind),
            onTap: link.available && projectLinkRoute(link.kind, link.targetId) != null
                ? () => context.push(projectLinkRoute(link.kind, link.targetId)!)
                : null,
          ),
      ],
    );
  }
}

class _TimelineSection extends ConsumerStatefulWidget {
  const _TimelineSection({required this.project, required this.busy, required this.onRun});

  final ProjectDetail project;
  final bool busy;
  final _Runner onRun;

  @override
  ConsumerState<_TimelineSection> createState() => _TimelineSectionState();
}

class _TimelineSectionState extends ConsumerState<_TimelineSection> {
  static const _firstPage = 30;
  bool _all = false;

  @override
  Widget build(BuildContext context) {
    final project = widget.project;
    final busy = widget.busy;
    final onRun = widget.onRun;
    final l10n = AppLocalizations.of(context)!;
    final canWrite = project.isParticipant && (project.isActive || project.status == 'Completed');
    return _Section(
      title: l10n.projectTimeline,
      actionLabel: canWrite ? l10n.projectAddUpdate : null,
      onAction: canWrite && !busy
          ? () async {
              final values = await _askText(context,
                  title: l10n.projectAddUpdate, fields: [l10n.projectUpdateTextLabel, l10n.projectEvidenceLinkLabel]);
              if (values == null) return;
              final evidence = values[1].isEmpty ? null : values[1];
              await onRun(
                (t) => ref.read(projectsRepositoryProvider).addUpdate(t, project.id,
                    text: values[0], kind: evidence == null ? 'Note' : 'Evidence', evidenceUrl: evidence),
                success: l10n.projectSaved,
              );
            }
          : null,
      children: [
        for (final u in _all ? project.updates : project.updates.take(_firstPage))
          ArahListItem(
            leading: ArahIconTile(symbol: projectUpdateSymbol(u.kind), tone: u.kind == 'Evidence' ? ArahTone.water : ArahTone.neutral),
            title: projectUpdateText(l10n, u.kind, u.text),
            subtitle: '${u.authorName} · ${relativeTimeLabel(context, u.createdAt)}'
                '${u.evidenceUrl != null ? ' · ${u.evidenceUrl}' : ''}',
          ),
        if (!_all && project.updates.length > _firstPage)
          ArahButton(
            label: l10n.projectTimelineAll('${project.updates.length}'),
            kind: ArahButtonKind.ghost,
            onPressed: () => setState(() => _all = true),
          ),
      ],
    );
  }
}

class _CloseSection extends ConsumerWidget {
  const _CloseSection({required this.project, required this.busy, required this.onRun});

  final ProjectDetail project;
  final bool busy;
  final _Runner onRun;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final repo = ref.read(projectsRepositoryProvider);
    return _Section(
      title: l10n.projectClose,
      children: [
        Text(l10n.projectCloseLead, style: context.type.bodySm),
        if (project.isActive)
          ArahButton(
            label: l10n.projectComplete,
            symbol: 'task_alt',
            expand: true,
            onPressed: busy
                ? null
                : () async {
                    final values = await _askText(context,
                        title: l10n.projectComplete, fields: [l10n.projectOutcomeLabel, l10n.projectLearningsLabel]);
                    if (values == null) return;
                    await onRun((t) => repo.complete(t, project.id, outcome: values[0], learnings: values[1]),
                        success: l10n.projectCompleted);
                  },
          ),
        ArahButton(
          label: l10n.projectCancel,
          kind: ArahButtonKind.ghost,
          onPressed: busy
              ? null
              : () async {
                  final values = await _askText(context, title: l10n.projectCancel, fields: [l10n.projectReasonLabel]);
                  if (values == null) return;
                  await onRun((t) => repo.cancel(t, project.id, reason: values[0]), success: l10n.projectCancelled);
                },
        ),
      ],
    );
  }
}
