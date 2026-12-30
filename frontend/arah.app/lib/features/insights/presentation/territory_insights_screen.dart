import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/territory_insights.dart';

/// Visão do território (FASE64): o que os módulos sabem, por dimensão, e o que dá para fazer — cada sugestão com
/// a regra, as evidências, a confiança e a limitação à vista. Número indisponível aparece como "—", não como zero.
class TerritoryInsightsScreen extends ConsumerWidget {
  const TerritoryInsightsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.insightsTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }
    final async = ref.watch(territoryInsightsProvider(territoryId));
    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: CircularProgressIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(territoryInsightsProvider(territoryId)),
        ),
      ),
      data: (view) => ArahPageList(
        gap: ArahSpace.lg,
        onRefresh: () async {
          ref.invalidate(territoryInsightsProvider(territoryId));
          // As regras também: se a leitura delas falhou antes, os controles da curadoria voltam.
          ref.invalidate(insightRulesProvider(territoryId));
          await ref.read(territoryInsightsProvider(territoryId).future);
        },
        children: [
          Text(l10n.insightsLead, style: context.type.bodySm),
          Text(l10n.insightsUpdated(relativeTimeLabel(context, view.generatedAt)), style: context.type.small),
          ArahSectionHeader(title: l10n.insightsSuggestions),
          if (view.insights.isEmpty)
            ArahEmptyState(symbol: 'eco', title: l10n.insightsNone, description: l10n.insightsNoneHint)
          else
            for (final insight in view.insights) _InsightCard(insight: insight, territoryId: territoryId),
          if (view.measuringSince case final since? when !view.hasComparison)
            Text(
              l10n.insightsMeasuringSince(DateFormat.yMMMM(Localizations.localeOf(context).toLanguageTag()).format(since)),
              key: const ValueKey('insights-measuring-since'),
              style: context.type.small,
            ),
          for (final dimension in view.dimensions) _DimensionCard(dimension: dimension),
          ArahNotice(symbol: 'rule', tone: ArahTone.neutral, child: Text(l10n.insightsMethod, style: context.type.small)),
          if (ref.watch(insightRulesProvider(territoryId)).valueOrNull case final rules? when rules.canEdit)
            _RulesCard(territoryId: territoryId, rules: rules),
        ],
      ),
    );
    return ArahPage(title: l10n.insightsTitle, body: body);
  }
}

String? _change(AppLocalizations l10n, InsightIndicator indicator) {
  final (now, before) = (indicator.value, indicator.previous);
  if (now == null || before == null) return null;
  final diff = now - before;
  if (diff == 0) return l10n.insightsSameAsBefore;
  return diff > 0 ? l10n.insightsUpBy('$diff') : l10n.insightsDownBy('${-diff}');
}

String _dimensionTitle(AppLocalizations l10n, String key) => switch (key) {
      'economy' => l10n.insightsDimEconomy,
      'community' => l10n.insightsDimCommunity,
      'nature' => l10n.insightsDimNature,
      _ => l10n.insightsDimGovernance,
    };

String _dimensionSymbol(String key) => switch (key) {
      'economy' => 'storefront',
      'community' => 'groups',
      'nature' => 'eco',
      _ => 'how_to_vote',
    };

ArahTone _dimensionTone(String key) => switch (key) {
      'economy' => ArahTone.alert,
      'community' => ArahTone.event,
      'nature' => ArahTone.canopy,
      _ => ArahTone.water,
    };

String _indicatorLabel(AppLocalizations l10n, String key) => switch (key) {
      'open_needs' => l10n.insightsOpenNeeds,
      'open_offers' => l10n.insightsOpenOffers,
      'open_trades' => l10n.insightsOpenTrades,
      'open_group_buys' => l10n.insightsOpenGroupBuys,
      'active_stores' => l10n.insightsActiveStores,
      'active_projects' => l10n.insightsActiveProjects,
      'completed_projects' => l10n.insightsCompletedProjects,
      'open_project_needs' => l10n.insightsOpenProjectNeeds,
      'upcoming_events' => l10n.insightsUpcomingEvents,
      'natural_assets' => l10n.insightsNaturalAssets,
      'active_alerts' => l10n.insightsActiveAlerts,
      'care_projects' => l10n.insightsCareProjects,
      'open_votings' => l10n.insightsOpenVotings,
      'proposed_projects' => l10n.insightsProposedProjects,
      _ => key,
    };

class _DimensionCard extends StatelessWidget {
  const _DimensionCard({required this.dimension});

  final InsightDimension dimension;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              ArahIconTile(symbol: _dimensionSymbol(dimension.key), tone: _dimensionTone(dimension.key)),
              const SizedBox(width: ArahSpace.md),
              Expanded(child: Text(_dimensionTitle(l10n, dimension.key), style: context.type.itemTitle)),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          for (final indicator in dimension.indicators)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: ArahSpace.xxs),
              child: Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(_indicatorLabel(l10n, indicator.key), style: context.type.bodySm),
                        // Só a diferença, sem dizer se é bom ou ruim.
                        if (_change(l10n, indicator) case final change?) Text(change, style: context.type.small),
                      ],
                    ),
                  ),
                  Text(
                    indicator.value == null
                        ? l10n.insightsUnavailable
                        : '${indicator.value}${indicator.capped ? '+' : ''}',
                    style: context.type.itemTitle,
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}

class _InsightCard extends ConsumerWidget {
  const _InsightCard({required this.insight, required this.territoryId});

  final TerritoryInsight insight;
  final String territoryId;

  (String, String) _texts(AppLocalizations l10n) => switch (insight.rule) {
        'similar-needs' => (
            l10n.insightSimilarNeeds(insight.fact('count'), insight.fact('keyword')),
            l10n.insightSimilarNeedsWhy,
          ),
        'need-meets-offer' => (l10n.insightNeedMeetsOffer(insight.fact('keyword')), l10n.insightNeedMeetsOfferWhy),
        'project-needs-help' => (
            l10n.insightProjectNeedsHelp(insight.fact('project'), insight.fact('needs')),
            l10n.insightProjectNeedsHelpWhy,
          ),
        'project-need-meets-offer' => (
            l10n.insightProjectNeedMeetsOffer(insight.fact('need'), insight.fact('offer')),
            l10n.insightProjectNeedMeetsOfferWhy(insight.fact('project')),
          ),
        'alerts-call-for-care' => (l10n.insightAlerts(insight.fact('count')), l10n.insightAlertsWhy),
        'open-decision' => (insight.fact('count') == '1' ? l10n.insightOpenDecisionOne : l10n.insightOpenDecision(insight.fact('count')), l10n.insightOpenDecisionWhy),
        'pending-project-approval' => (l10n.insightPendingApproval(insight.fact('count')), l10n.insightPendingApprovalWhy),
        _ => (insight.rule, ''),
      };

  (String, String?) _action(AppLocalizations l10n) {
    final target = insight.actionTarget;
    return switch (insight.action) {
      'create_group_buy' => (l10n.insightActionGroupBuy, '/group-buys'),
      'create_project' => (l10n.insightActionCreateProject, '/projects'),
      'answer_demand' => (l10n.insightActionAnswer, target == null ? '/demands' : '/demands/${target.id}'),
      'contribute_project' => (l10n.insightActionContribute, target == null ? '/projects' : '/projects/${target.id}'),
      'connect_offer' => (l10n.insightActionConnect, target == null ? '/projects' : '/projects/${target.id}'),
      'decide_project' => (l10n.insightActionDecide, target == null ? '/projects' : '/projects/${target.id}'),
      'join_voting' => (l10n.insightActionVote, '/governance'),
      _ => (l10n.insightActionOpen, null),
    };
  }

  static String? _referenceRoute(InsightReference r) => switch (r.kind) {
        'Demand' => '/demands/${r.id}',
        'Project' => '/projects/${r.id}',
        'Alert' => '/alerts',
        'Voting' => '/governance',
        _ => null,
      };

  String? _limitation(AppLocalizations l10n) => switch (insight.limitation) {
        'text_similarity' => l10n.insightLimitText,
        'alerts_not_grouped_by_place' => l10n.insightLimitAlerts,
        null => null,
        _ => insight.limitation,
      };

  Future<void> _dismiss(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      await ref.read(insightsRepositoryProvider).dismiss(territoryId, insight.key);
      ref.invalidate(territoryInsightsProvider(territoryId));
      if (context.mounted) showSuccessSnackBar(context, l10n.insightDismissed);
    } catch (e) {
      if (context.mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final (title, why) = _texts(l10n);
    final (actionLabel, route) = _action(l10n);
    final limitation = _limitation(l10n);
    return ArahCard(
      tone: ArahCardTone.hi,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              ArahIconTile(symbol: _dimensionSymbol(insight.dimension), tone: _dimensionTone(insight.dimension)),
              const SizedBox(width: ArahSpace.md),
              Expanded(child: Text(title, style: context.type.itemTitle)),
            ],
          ),
          if (why.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.sm),
            Text(why, style: context.type.bodySm),
          ],
          if (insight.evidence.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.insightEvidence, style: context.type.label),
            const SizedBox(height: ArahSpace.xxs),
            Wrap(
              spacing: ArahSpace.xs,
              runSpacing: ArahSpace.xs,
              children: [
                for (final ref in insight.evidence)
                  ArahChip(
                    // Títulos longos (alertas têm até 200 letras) não podem estourar o cartão no celular.
                    label: ref.title.characters.length > 40 ? '${ref.title.characters.take(39)}…' : ref.title,
                    onTap: _referenceRoute(ref) == null ? null : () => context.push(_referenceRoute(ref)!),
                  ),
              ],
            ),
          ],
          const SizedBox(height: ArahSpace.sm),
          Text(
            insight.confidence == 'high' ? l10n.insightConfidenceHigh : l10n.insightConfidenceMedium,
            style: context.type.small,
          ),
          if (limitation != null) Text(limitation, style: context.type.small),
          if (route != null) ...[
            const SizedBox(height: ArahSpace.md),
            ArahButton(label: actionLabel, symbol: 'arrow_forward', expand: true, onPressed: () => context.push(route)),
          ],
          if (insight.key.isNotEmpty)
            Align(
              alignment: Alignment.centerRight,
              child: ArahButton(
                label: l10n.insightDismiss,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: () => _dismiss(context, ref),
              ),
            ),
        ],
      ),
    );
  }
}

String _ruleLabel(AppLocalizations l10n, String rule) => switch (rule) {
      'similar-needs' => l10n.insightRuleSimilarNeeds,
      'need-meets-offer' => l10n.insightRuleNeedMeetsOffer,
      'project-needs-help' => l10n.insightRuleProjectNeedsHelp,
      'project-need-meets-offer' => l10n.insightRuleProjectNeedMeetsOffer,
      'alerts-call-for-care' => l10n.insightRuleAlerts,
      'open-decision' => l10n.insightRuleOpenDecision,
      'pending-project-approval' => l10n.insightRulePendingApproval,
      _ => rule,
    };

/// Curadoria: liga ou desliga cada regra de sugestão no território.
class _RulesCard extends ConsumerWidget {
  const _RulesCard({required this.territoryId, required this.rules});

  final String territoryId;
  final InsightRules rules;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.insightRulesTitle, style: context.type.itemTitle),
          const SizedBox(height: ArahSpace.xxs),
          Text(l10n.insightRulesLead, style: context.type.small),
          for (final entry in rules.rules.entries)
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              value: entry.value,
              title: Text(_ruleLabel(l10n, entry.key), style: context.type.bodySm),
              onChanged: (enabled) async {
                try {
                  await ref.read(insightsRepositoryProvider).setRule(territoryId, entry.key, enabled: enabled);
                  ref.invalidate(insightRulesProvider(territoryId));
                  ref.invalidate(territoryInsightsProvider(territoryId));
                } catch (e) {
                  if (context.mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
                }
              },
            ),
        ],
      ),
    );
  }
}
