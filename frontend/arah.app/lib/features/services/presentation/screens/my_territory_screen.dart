import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../home/presentation/providers/territory_attention_providers.dart';
import '../../../projects/presentation/projects_providers.dart';

/// Aba "Meu Território" (redesign B, ADR-026): substitui o hub de Serviços.
///
/// Ordem: o que precisa de você agora (dados reais do território), as
/// intenções (cooperar, trocar, cuidar, participar) e, no fim, o diretório
/// completo de funcionalidades — que deixa de ser o protagonista.
class MyTerritoryScreen extends ConsumerWidget {
  const MyTerritoryScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final hasTerritory = territoryId != null && territoryId.isNotEmpty;
    final tq = hasTerritory ? '?territoryId=$territoryId' : '';

    final intents = <_Intent>[
      _Intent(l10n.intentCooperate, 'volunteer_activism', ArahTone.water, [
        _Item(l10n.serviceDemands, 'swap_horiz', '/demands'),
        _Item(l10n.serviceTrades, 'handshake', '/trades'),
        _Item(l10n.serviceDeliveries, 'local_shipping', '/deliveries'),
        _Item(l10n.chat, 'forum', '/chat'),
      ]),
      _Intent(l10n.intentTrade, 'storefront', ArahTone.alert, [
        _Item(l10n.marketplace, 'storefront', '/marketplace'),
        _Item(l10n.serviceGroupBuy, 'groups', '/group-buys'),
        _Item(l10n.serviceHosting, 'cottage', '/stays'),
        _Item(l10n.serviceWallet, 'account_balance_wallet', '/wallet'),
      ]),
      _Intent(l10n.intentCare, 'water_drop', ArahTone.canopy, [
        _Item(l10n.assetsTitle, 'water_drop', '/assets'),
        _Item(l10n.alertsTitle, 'warning', '/alerts'),
        _Item(l10n.map, 'map', '/map$tq'),
        _Item(l10n.serviceWellness, 'self_improvement', '/wellness'),
      ]),
      _Intent(l10n.intentParticipate, 'how_to_vote', ArahTone.event, [
        _Item(l10n.projectsTitle, 'forest', '/projects'),
        _Item(l10n.governance, 'how_to_vote', '/governance$tq'),
        _Item(l10n.events, 'event', '/events$tq'),
        _Item(l10n.serviceMetrics, 'monitoring', '/metrics'),
        _Item(l10n.moderation, 'gavel', '/moderation'),
      ]),
    ];

    return ListView(
      key: const ValueKey('my-territory-list'),
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, 120),
      children: [
        if (territoryName != null && territoryName.isNotEmpty)
          ArahContextLine(
            text: l10n.myTerritoryIntroPrefix,
            highlight: territoryName,
            suffix: l10n.myTerritoryIntroSuffix,
          )
        else
          Text(l10n.myTerritoryIntro, style: context.type.bodySm),
        const SizedBox(height: ArahSpace.md),
        SingleChildScrollView(
          scrollDirection: Axis.horizontal,
          child: Row(
            children: [
              for (final intent in intents) ...[
                ArahChip(
                  label: intent.title,
                  symbol: intent.symbol,
                  tone: intent.tone,
                  onTap: () => context.push(intent.items.first.route),
                ),
                const SizedBox(width: ArahSpace.sm),
              ],
            ],
          ),
        ),
        const SizedBox(height: ArahSpace.xl),
        ArahSectionLabel(l10n.needsYouTitle, symbol: 'volunteer_activism'),
        const SizedBox(height: 11),
        if (hasTerritory)
          _NeedsYou(territoryId: territoryId, tq: tq)
        else
          _NeedsYouEmpty(onAction: () => context.push('/demands')),
        for (final intent in intents) ...[
          const SizedBox(height: ArahSpace.xl),
          ArahSectionLabel(intent.title, symbol: intent.symbol),
          const SizedBox(height: 11),
          ArahGrid(
            children: [
              for (final item in intent.items)
                ArahToolTile(
                  symbol: item.symbol,
                  label: item.label,
                  tone: intent.tone,
                  onTap: () => context.push(item.route),
                ),
            ],
          ),
        ],
        const SizedBox(height: ArahSpace.xl),
        ArahListItem(
          key: const ValueKey('my-territory-all-features'),
          leading: const ArahIconTile(symbol: 'apps'),
          title: l10n.allFeaturesTitle,
          subtitle: l10n.allFeaturesHint,
          trailing: const ArahChevron(),
          onTap: () => context.push('/services'),
        ),
      ],
    );
  }
}

/// "Precisa de você": projetos com necessidades em aberto, próximos eventos e
/// votações abertas do território.
/// Mostra o que carregou mesmo se uma das fontes falhar; o vazio só aparece
/// quando as duas responderam sem nada.
class _NeedsYou extends ConsumerWidget {
  const _NeedsYou({required this.territoryId, required this.tq});

  final String territoryId;
  final String tq;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final eventsAsync = ref.watch(upcomingEventsProvider(territoryId));
    final votingsAsync = ref.watch(openVotingsProvider(territoryId));
    final projectsAsync = ref.watch(projectsNeedingHelpProvider(territoryId));
    final events = (eventsAsync.valueOrNull ?? const []).take(2).toList();
    final votings = (votingsAsync.valueOrNull ?? const []).take(2).toList();
    final projects = (projectsAsync.valueOrNull ?? const []).take(1).toList();

    if (events.isEmpty && votings.isEmpty && projects.isEmpty) {
      if (eventsAsync.isLoading || votingsAsync.isLoading || projectsAsync.isLoading) {
        return const SizedBox(
          key: ValueKey('needs-you-loading'),
          height: 2 * 72,
          child: ArahListSkeleton(itemCount: 2),
        );
      }
      if (eventsAsync.hasError || votingsAsync.hasError) {
        return ArahErrorState(
          key: const ValueKey('needs-you-error'),
          message: l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () {
            ref.invalidate(upcomingEventsProvider(territoryId));
            ref.invalidate(openVotingsProvider(territoryId));
          },
        );
      }
      return _NeedsYouEmpty(onAction: () => context.push('/demands'));
    }
    return Column(
      children: [
        for (final p in projects)
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahListItem(
              key: ValueKey('needs-you-project-${p.id}'),
              leading: const ArahIconTile(symbol: 'forest', tone: ArahTone.canopy),
              title: p.title,
              subtitle: l10n.needsYouProjectMeta(p.openNeedCount),
              trailing: const ArahChevron(),
              onTap: () => context.push('/projects/${p.id}'),
            ),
          ),
        for (final e in events)
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahListItem(
              leading: const ArahIconTile(symbol: 'event', tone: ArahTone.event),
              title: e.title,
              subtitle: e.locationLabel?.isNotEmpty == true
                  ? '${l10n.needsYouEventMeta} · ${e.locationLabel}'
                  : l10n.needsYouEventMeta,
              trailing: const ArahChevron(),
              onTap: () => context.push('/events/${e.id}$tq'),
            ),
          ),
        for (final v in votings)
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahListItem(
              leading: const ArahIconTile(symbol: 'how_to_vote', tone: ArahTone.alert),
              title: v.title,
              subtitle: l10n.needsYouVotingMeta,
              trailing: const ArahChevron(),
              onTap: () => context.push('/governance/votings/${v.id}$tq'),
            ),
          ),
      ],
    );
  }
}

class _NeedsYouEmpty extends StatelessWidget {
  const _NeedsYouEmpty({required this.onAction});

  final VoidCallback onAction;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      child: ArahEmptyState(
        symbol: 'volunteer_activism',
        title: l10n.needsYouEmptyTitle,
        description: l10n.needsYouEmptyText,
        actionLabel: l10n.needsYouAskOrOffer,
        onAction: onAction,
      ),
    );
  }
}

class _Intent {
  const _Intent(this.title, this.symbol, this.tone, this.items);

  final String title;
  final String symbol;
  final ArahTone tone;
  final List<_Item> items;
}

class _Item {
  const _Item(this.label, this.symbol, this.route);

  final String label;
  final String symbol;
  final String route;
}
