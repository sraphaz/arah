import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../founding/presentation/founding_providers.dart';
import '../../../membership/presentation/providers/residency_requests_provider.dart';
import '../../data/models/work_item.dart';
import '../providers/moderation_provider.dart';
import '../widgets/signal_decision_sheet.dart';

/// Gestão do território (`ManageScreen` do UI kit): quem é curador, números
/// do território, a fila de curadoria com aprovar/recusar e o atalho para
/// abrir uma votação.
class ModerationScreen extends ConsumerWidget {
  const ModerationScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final state = ref.watch(moderationProvider);
    final notifier = ref.read(moderationProvider.notifier);
    final residencyRequests = ref.watch(pendingResidencyRequestsCountProvider);
    final residencyRequestsFailed = ref.watch(residencyRequestsProvider.select((s) => s.error != null && s.items.isEmpty));

    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.moderation,
        body: ArahPageMessage(
          child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritoryFirst),
        ),
      );
    }

    final territory = ref.watch(currentTerritoryItemProvider);
    final territoryName = territory?.name ?? ref.watch(currentTerritoryNameProvider) ?? '';
    // Números do território inteiro, não da aba selecionada.
    final summary = state.summaryItems;
    final pending = summary?.where((i) => i.isPending).length;
    final decided = summary?.where((i) => i.isDecided).length;
    final numberFormat = NumberFormat.decimalPattern(
        Localizations.localeOf(context).toLanguageTag());

    final children = <Widget>[
      ArahCard(
        tone: ArahCardTone.hi,
        padding: const EdgeInsets.all(ArahSpace.md),
        child: Row(
          children: [
            const ArahIconTile(symbol: 'shield_person', tone: ArahTone.alert, size: 40),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(l10n.curatorOf(territoryName),
                      style: context.type.itemTitle
                          .copyWith(color: context.appColors.onSurface)),
                  const SizedBox(height: ArahSpace.xxs),
                  Text(l10n.curatorLead, style: context.type.small),
                ],
              ),
            ),
          ],
        ),
      ),
      // Curadoria provisória da fundação: até a eleição, decisões que afetam outras pessoas
      // (moradores, moderação, créditos, equipe financeira, taxas) ficam com a administração.
      if (ref.watch(currentTerritoryFoundingProvider) case final founding?
          when founding.isFounder && (founding.isFounding || founding.isElectionDue)) ...[
        const SizedBox(height: ArahSpace.sm),
        ArahCard(
          key: const ValueKey('provisional-curator-note'),
          padding: const EdgeInsets.all(ArahSpace.md),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const ArahIconTile(symbol: 'how_to_vote', tone: ArahTone.neutral, size: 32),
              const SizedBox(width: ArahSpace.md),
              Expanded(child: Text(l10n.provisionalCuratorNote, style: context.type.small)),
            ],
          ),
        ),
      ],
      const SizedBox(height: ArahSpace.lg),
      Row(
        children: [
          if (territory?.memberCount != null) ...[
            Expanded(
              child: ArahStatCard(
                value: numberFormat.format(territory!.memberCount),
                label: l10n.curationStatResidents,
              ),
            ),
            const SizedBox(width: ArahSpace.sm),
          ],
          Expanded(
            child: ArahStatCard(
              value: pending == null ? '—' : '$pending',
              label: l10n.curationStatPending,
            ),
          ),
          const SizedBox(width: ArahSpace.sm),
          Expanded(
            child: ArahStatCard(
              value: decided == null ? '—' : '$decided',
              label: l10n.curationStatDecided,
            ),
          ),
        ],
      ),
      // Sempre visível na Gestão (mesmo com zero), para conferir e recarregar.
      const SizedBox(height: ArahSpace.lg),
      ArahListItem(
        leading: const ArahIconTile(symbol: 'how_to_reg', tone: ArahTone.event, size: 38),
        title: l10n.residencyRequestsTitle,
        // Falha ao carregar não vira "nenhum pedido": a curadoria acharia que não há ninguém esperando.
        subtitle: residencyRequestsFailed
            ? l10n.residencyRequestsLoadFailed
            : residencyRequests > 0
                ? l10n.residencyRequestsWaiting('$residencyRequests')
                : l10n.residencyRequestsEmpty,
        unread: residencyRequests > 0,
        trailing: const ArahChevron(),
        onTap: () => context.push('/residency-requests'),
      ),
      const SizedBox(height: ArahSpace.sm),
      ArahListItem(
        leading: const ArahIconTile(symbol: 'tune', tone: ArahTone.canopy, size: 38),
        title: l10n.featuresTitle,
        subtitle: l10n.featuresManageHint,
        trailing: const ArahChevron(),
        onTap: () => context.push('/territory-features'),
      ),
      const SizedBox(height: ArahSpace.sm),
      ArahListItem(
        leading: const ArahIconTile(symbol: 'place', tone: ArahTone.canopy, size: 38),
        title: l10n.validationsTitle,
        subtitle: l10n.validationsManageHint,
        trailing: const ArahChevron(),
        onTap: () => context.push('/curation-validations'),
      ),
      const SizedBox(height: ArahSpace.xl),
      ArahSectionLabel(l10n.curationQueueTitle, symbol: 'rule'),
      const SizedBox(height: ArahSpace.md),
      Wrap(
        spacing: ArahSpace.sm,
        children: [
          for (final (tab, label) in [
            (ModerationTab.queue, l10n.moderationQueueTab),
            (ModerationTab.cases, l10n.moderationCasesTab),
            (ModerationTab.evidences, l10n.moderationEvidencesTab),
          ])
            ArahChip(
              label: label,
              active: state.tab == tab,
              onTap: () => notifier.setTab(tab),
            ),
        ],
      ),
      const SizedBox(height: ArahSpace.md),
      ..._queue(context, state, notifier),
      const SizedBox(height: ArahSpace.xl),
      ArahSectionLabel(l10n.curationVotingsTitle, symbol: 'how_to_vote'),
      const SizedBox(height: ArahSpace.md),
      ArahListItem(
        leading: const ArahIconTile(symbol: 'add', tone: ArahTone.alert, size: 38),
        title: l10n.curationOpenVoting,
        subtitle: l10n.curationOpenVotingHint,
        trailing: const ArahChevron(),
        onTap: () => context.push('/governance'),
      ),
      // Fontes de dados abertos: no fim, para não empurrar a fila de curadoria para baixo.
      const SizedBox(height: ArahSpace.xl),
      ArahSectionLabel(l10n.dataSourcesTitle, symbol: 'travel_explore'),
      const SizedBox(height: ArahSpace.md),
      ArahListItem(
        key: const ValueKey('curation-data-sources'),
        leading: const ArahIconTile(symbol: 'travel_explore', tone: ArahTone.water, size: 38),
        title: l10n.dataSourcesTitle,
        subtitle: l10n.dataSourcesManageHint,
        trailing: const ArahChevron(),
        onTap: () => context.push('/territory-data-sources'),
      ),
    ];

    return ArahPage(
      title: l10n.moderation,
      body: RefreshIndicator(
        onRefresh: () async {
          await Future.wait([
            notifier.refresh(),
            ref.read(residencyRequestsProvider.notifier).refresh(),
          ]);
        },
        child: ListView(
          physics: const AlwaysScrollableScrollPhysics(),
          padding: const EdgeInsets.fromLTRB(
              ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
          children: children,
        ),
      ),
    );
  }

  List<Widget> _queue(
    BuildContext context,
    ModerationState state,
    ModerationNotifier notifier,
  ) {
    final l10n = AppLocalizations.of(context)!;
    if (state.isLoading && state.items.isEmpty) {
      // Dentro da lista da página: nada de ListView aninhada (skeleton).
      return const [
        Padding(
          padding: EdgeInsets.symmetric(vertical: ArahSpace.xl),
          child: Center(child: CircularProgressIndicator()),
        ),
      ];
    }
    if (state.error != null && state.items.isEmpty) {
      final error = state.error;
      return [
        ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.noPermissionOrError,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      ];
    }
    if (state.items.isEmpty) {
      return [
        ArahCard(
          padding: const EdgeInsets.all(ArahSpace.xl),
          child: Column(
            children: [
              const ArahMaterialSymbol('task_alt',
                  size: 28, color: ArahColors.canopy, fill: 1),
              const SizedBox(height: ArahSpace.sm),
              Text(
                state.tab == ModerationTab.queue
                    ? l10n.curationQueueEmpty
                    : l10n.noQueueItems,
                textAlign: TextAlign.center,
                style: context.type.bodySm,
              ),
            ],
          ),
        ),
      ];
    }
    final dateFormat = DateFormat.yMd(Localizations.localeOf(context).toLanguageTag())
        .add_Hm();
    return [
      for (final item in state.items) ...[
        _WorkItemCard(
          item: item,
          dateLabel: dateFormat.format(item.createdAtUtc.toLocal()),
          onApprove: item.isPending && _canDecide(item)
              ? () => item.isSignalReview
                  ? _decideSignal(context, notifier, item, 'APPROVE')
                  : _decide(context, notifier, item, 'APPROVED')
              : null,
          onReject: item.isPending && _canDecide(item)
              ? () => item.isSignalReview
                  ? _decideSignal(context, notifier, item, 'REJECT')
                  : _decide(context, notifier, item, 'REJECTED')
              : null,
          onDownload: item.isPending &&
                  item.isResidencyVerification &&
                  item.evidenceId != null
              ? () => _downloadEvidence(context, notifier, item)
              : null,
        ),
        const SizedBox(height: ArahSpace.sm),
      ],
    ];
  }

  bool _canDecide(WorkItem item) =>
      item.isModerationCase || item.isResidencyVerification || item.isTerritoryProposal || item.isSignalReview;

  /// Sinal externo: a folha pede ajuste, justificativa e validade; aprovar publica no território.
  Future<void> _decideSignal(
    BuildContext context,
    ModerationNotifier notifier,
    WorkItem item,
    String preset,
  ) async {
    final l10n = AppLocalizations.of(context)!;
    final decision = await SignalDecisionSheet.show(context, item, preset);
    if (decision == null || !context.mounted) return;
    try {
      await notifier.decideSignal(
        item,
        outcome: decision.outcome,
        notes: decision.notes,
        title: decision.title,
        summary: decision.summary,
        severity: decision.severity,
        validUntilUtc: decision.validUntilUtc,
      );
      if (context.mounted) {
        showSuccessSnackBar(context, decision.outcome == 'REJECT' ? l10n.decisionRegistered : l10n.signalPublished);
      }
    } catch (e) {
      if (!context.mounted) return;
      final message = e is ApiException && e.statusCode == 409
          ? l10n.signalAlreadyReviewed
          : e is ApiException ? e.userMessage : l10n.errorDecideItem;
      showErrorSnackBar(context, message);
    }
  }

  Future<void> _decide(
    BuildContext context,
    ModerationNotifier notifier,
    WorkItem item,
    String outcome,
  ) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      await notifier.decideItem(item, outcome);
      if (context.mounted) showSuccessSnackBar(context, l10n.decisionRegistered);
    } catch (e) {
      if (context.mounted) {
        showErrorSnackBar(
            context, e is ApiException ? e.userMessage : l10n.errorDecideItem);
      }
    }
  }

  Future<void> _downloadEvidence(
    BuildContext context,
    ModerationNotifier notifier,
    WorkItem item,
  ) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      final size = await notifier.downloadEvidence(item);
      if (context.mounted) showSuccessSnackBar(context, l10n.evidenceDownloaded(size));
    } catch (e) {
      if (context.mounted) {
        showErrorSnackBar(
            context, e is ApiException ? e.userMessage : l10n.errorDownloadEvidence);
      }
    }
  }
}

/// Item da fila de curadoria do UI kit: ícone do tipo, tipo em maiúsculas,
/// título, data, situação e as ações de aprovar e recusar.
class _WorkItemCard extends StatelessWidget {
  const _WorkItemCard({
    required this.item,
    required this.dateLabel,
    this.onApprove,
    this.onReject,
    this.onDownload,
  });

  final WorkItem item;
  final String dateLabel;
  final VoidCallback? onApprove;
  final VoidCallback? onReject;
  final VoidCallback? onDownload;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final tone = item.isModerationCase || item.isSignalReview
        ? ArahTone.alert
        : item.isResidencyVerification
            ? ArahTone.event
            : item.isTerritoryProposal
                ? ArahTone.water
                : ArahTone.canopy;
    final symbol = item.isModerationCase
        ? 'flag'
        : item.isSignalReview
            ? 'warning'
            : item.isResidencyVerification
            ? 'how_to_reg'
            : item.isTerritoryProposal
                ? 'map'
                : 'rule';
    final kind = _typeLabel(l10n, item);
    final target = _reportTargetLabel(l10n, item.reportTargetType);
    final label = item.reportTargetLabel;
    final title = item.isSignalReview
        ? (item.signalTitle ?? kind)
        : item.isTerritoryProposal
        ? l10n.territoryProposalTitle(label ?? '')
        : target != null && label != null
            ? l10n.moderationReportTitle(target, label)
            : target ?? (item.subjectType.isNotEmpty ? item.subjectType : kind);
    final reason = item.reportReason;
    final validUntil = item.signalExpiresAtUtc;
    // Sinal: gravidade, até quando vale ("hoje 20:27") e há quanto tempo chegou ("há 20 min").
    final sub = [
      if (item.isSignalReview) signalSeverityLabel(l10n, item.signalSeverity),
      if (item.isSignalReview)
        validUntil == null ? l10n.signalNoValidity : l10n.intelligenceValidUntil(dayTimeLabel(context, validUntil)),
      if (item.isTerritoryProposal && item.proposalPlace != null) l10n.territoryProposalPlace(item.proposalPlace!),
      if (reason != null) l10n.moderationReportReason(_reasonLabel(l10n, reason)),
      if (item.evidenceId != null) l10n.moderationEvidenceSuffix,
      item.isSignalReview ? relativeAgoLabel(context, item.createdAtUtc) : dateLabel,
    ].join(' · ');

    return ArahCard(
      padding: const EdgeInsets.all(ArahSpace.md),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              ArahIconTile(symbol: symbol, tone: tone, size: 38),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(kind.toUpperCase(),
                        style: context.type.tag.copyWith(color: tone.color)),
                    const SizedBox(height: ArahSpace.xxs),
                    Text(title, style: context.type.pollOption.copyWith(
                      color: context.appColors.onSurface,
                    )),
                    const SizedBox(height: ArahSpace.xxs),
                    Text(sub, style: context.type.small),
                    if (item.isSignalReview && item.signalAttribution != null) ...[
                      const SizedBox(height: ArahSpace.xxs),
                      Text(l10n.signalSource(item.signalAttribution!), style: context.type.small),
                    ],
                    if (item.isSignalReview && item.signalScoreParts.isNotEmpty) ...[
                      const SizedBox(height: ArahSpace.xxs),
                      _ScoreParts(key: ValueKey('score-${item.id}'), parts: item.signalScoreParts),
                    ],
                  ],
                ),
              ),
              if (item.isSignalReview && item.isPending && item.signalScore != null)
                ArahBadge(
                  l10n.intelligenceScoreBadge('${item.signalScore}'),
                  key: const Key('signal-score-badge'),
                  tone: ArahTone.alert,
                ),
              if (!item.isPending)
                ArahBadge(
                  _statusLabel(l10n, item.status),
                  tone: const {'APPROVED', 'COMPLETED'}
                          .contains(item.status.toUpperCase())
                      ? ArahTone.canopy
                      : ArahTone.neutral,
                ),
            ],
          ),
          if (onApprove != null || onReject != null || onDownload != null) ...[
            const SizedBox(height: ArahSpace.md),
            if (onDownload != null) ...[
              ArahButton(
                label: l10n.downloadEvidenceTooltip,
                symbol: 'upload_file',
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                expand: true,
                onPressed: onDownload,
              ),
              const SizedBox(height: ArahSpace.sm),
            ],
            Row(
              children: [
                if (onApprove != null)
                  Expanded(
                    child: ArahButton(
                      label: l10n.approveTooltip,
                      symbol: 'check',
                      size: ArahButtonSize.sm,
                      expand: true,
                      onPressed: onApprove,
                    ),
                  ),
                if (onApprove != null && onReject != null)
                  const SizedBox(width: ArahSpace.sm),
                if (onReject != null)
                  Expanded(
                    child: ArahButton(
                      label: l10n.rejectTooltip,
                      symbol: 'close',
                      kind: ArahButtonKind.dark,
                      size: ArahButtonSize.sm,
                      expand: true,
                      onPressed: onReject,
                    ),
                  ),
              ],
            ),
          ],
        ],
      ),
    );
  }

  static String? _reportTargetLabel(AppLocalizations l10n, String? type) => switch (type) {
        'POST' => l10n.reportTargetPost,
        'USER' => l10n.reportTargetUser,
        'DEMAND' => l10n.reportTargetDemand,
        'STAYLISTING' => l10n.reportTargetStay,
        'GROUPBUY' => l10n.reportTargetGroupBuy,
        'DELIVERY' => l10n.reportTargetDelivery,
        _ => null,
      };

  /// Código do motivo (o mesmo que o app manda) no idioma de quem lê; outro texto passa como veio.
  static String _reasonLabel(AppLocalizations l10n, String code) => switch (code) {
        'SPAM' => l10n.reportReasonSpam,
        'HARASSMENT' => l10n.reportReasonHarassment,
        'HATE_SPEECH' => l10n.reportReasonHate,
        'MISINFORMATION' => l10n.reportReasonMisinformation,
        'INAPPROPRIATE' => l10n.reportReasonInappropriate,
        'OTHER' => l10n.reportReasonOther,
        _ => code,
      };

  static String _typeLabel(AppLocalizations l10n, WorkItem item) {
    if (item.isModerationCase) return l10n.moderationCaseTypeLabel;
    if (item.isResidencyVerification) return l10n.residencyVerificationTypeLabel;
    if (item.isTerritoryProposal) return l10n.territoryProposalTypeLabel;
    if (item.isSignalReview) return l10n.signalReviewTypeLabel;
    return item.type;
  }

  static String _statusLabel(AppLocalizations l10n, String status) {
    switch (status.toUpperCase().replaceAll('_', '')) {
      case 'PENDING':
      case 'REQUIRESHUMANREVIEW':
        return l10n.moderationStatusPending;
      case 'APPROVED':
        return l10n.moderationStatusApproved;
      case 'REJECTED':
        return l10n.moderationStatusRejected;
      case 'COMPLETED':
        return l10n.moderationStatusDone;
      case 'CANCELLED':
        return l10n.moderationStatusCancelled;
      case 'AUTOPROCESSED':
        return l10n.moderationStatusAuto;
      default:
        return status;
    }
  }
}

/// Parcelas da nota do sinal, abertas só quando a curadoria quer ver o cálculo.
class _ScoreParts extends StatefulWidget {
  const _ScoreParts({super.key, required this.parts});

  final List<(String, int)> parts;

  @override
  State<_ScoreParts> createState() => _ScorePartsState();
}

class _ScorePartsState extends State<_ScoreParts> {
  bool _open = false;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        InkWell(
          key: const Key('signal-score-toggle'),
          onTap: () => setState(() => _open = !_open),
          child: ConstrainedBox(
            // Alvo de toque de 44 px.
            constraints: const BoxConstraints(minHeight: ArahSpace.touch),
            child: Align(
              alignment: Alignment.centerLeft,
              widthFactor: 1,
              child: Text(l10n.intelligenceScoreHow, style: context.type.small.copyWith(fontWeight: FontWeight.w600)),
            ),
          ),
        ),
        if (_open)
          Text(
            widget.parts.map((p) => '${p.$1} ${p.$2}').join(' · '),
            key: const Key('signal-score-parts'),
            style: context.type.small,
          ),
      ],
    );
  }
}
