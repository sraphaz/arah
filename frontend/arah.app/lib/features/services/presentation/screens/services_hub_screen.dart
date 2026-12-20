import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../territory_finance/presentation/territory_finance_screen.dart';
import '../../../../l10n/app_localizations.dart';

/// Hub de Serviços: diretório categorizado (live → rota; soon → SnackBar).
class ServicesHubScreen extends ConsumerWidget {
  const ServicesHubScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    // Finanças do território aparecem só para a curadoria e a gestão financeira.
    final financeTeam = (territoryId == null || territoryId.isEmpty)
        ? null
        : ref.watch(territoryFinanceTeamProvider(territoryId)).valueOrNull;
    final categories = _buildCategories(l10n, showFinance: financeTeam != null);
    final territoryName = ref.watch(currentTerritoryNameProvider);

    return ListView(
      padding: const EdgeInsets.fromLTRB(
          ArahSpace.page, 0, ArahSpace.page, 120),
      children: [
        if (territoryName != null && territoryName.isNotEmpty)
          ArahContextLine(
            text: l10n.servicesIntroPrefix,
            highlight: territoryName,
            suffix: l10n.servicesIntroSuffix,
          )
        else
          Text(l10n.servicesHubSubtitle, style: context.type.bodySm),
        const SizedBox(height: 18),
        for (final category in categories) ...[
          _CategoryHeader(title: category.title, symbol: category.symbol),
          const SizedBox(height: 13),
          ArahGrid(
            children: [
              for (final item in category.items)
                ArahServiceTile(
                  symbol: item.symbol,
                  label: item.title,
                  live: item.isLive,
                  statusLabel: item.isLive ? l10n.statusLive : l10n.statusSoon,
                  phase: item.isLive ? null : item.phase,
                  onTap: () => _onItemTap(context, item, l10n),
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.xl),
        ],
      ],
    );
  }

  void _onItemTap(
    BuildContext context,
    _ServiceItem item,
    AppLocalizations l10n,
  ) {
    final route = item.route;
    if (route != null) {
      context.push(route);
      return;
    }
    final params = <String, String>{
      'title': item.title,
      if (item.phase != null) 'phase': item.phase!,
    };
    final query = Uri(queryParameters: params).query;
    context.push('/coming-soon?$query');
  }

  List<_ServiceCategory> _buildCategories(AppLocalizations l10n, {bool showFinance = false}) {
    return [
      // Ciclo territorial (FASE63+): perceber, decidir, realizar e aprender juntos, num lugar só.
      _ServiceCategory(
        title: l10n.servicesCategoryYourTerritory,
        symbol: 'forest',
        items: [
          _ServiceItem(
            title: l10n.insightsTitle,
            symbol: 'eco',
            route: '/insights',
          ),
          _ServiceItem(
            title: l10n.projectsTitle,
            symbol: 'forest',
            route: '/projects',
          ),
        ],
      ),
      _ServiceCategory(
        title: l10n.servicesCategoryTools,
        symbol: 'handyman',
        items: [
          _ServiceItem(
            title: l10n.chat,
            symbol: 'forum',
            route: '/chat',
          ),
          _ServiceItem(
            title: l10n.events,
            symbol: 'event',
            route: '/events',
          ),
          _ServiceItem(
            title: l10n.map,
            symbol: 'map',
            route: '/map',
          ),
          _ServiceItem(
            title: l10n.alertsTitle,
            symbol: 'warning',
            route: '/alerts',
          ),
        ],
      ),
      _ServiceCategory(
        title: l10n.servicesCategoryEconomy,
        symbol: 'payments',
        items: [
          _ServiceItem(
            title: l10n.marketplace,
            symbol: 'storefront',
            route: '/marketplace',
          ),
          _ServiceItem(
            title: l10n.serviceGroupBuy,
            symbol: 'groups',
            phase: 'F17',
            route: '/group-buys',
          ),
          _ServiceItem(
            title: l10n.serviceHosting,
            symbol: 'cottage',
            phase: 'F18',
            route: '/stays',
          ),
          _ServiceItem(
            title: l10n.serviceDemands,
            symbol: 'swap_horiz',
            phase: 'F19',
            route: '/demands',
          ),
          _ServiceItem(
            title: l10n.serviceTrades,
            symbol: 'handshake',
            phase: 'F20',
            route: '/trades',
          ),
          _ServiceItem(
            title: l10n.serviceDeliveries,
            symbol: 'local_shipping',
            phase: 'F21',
            route: '/deliveries',
          ),
          _ServiceItem(
            title: l10n.serviceWallet,
            symbol: 'account_balance_wallet',
            phase: 'F22',
            route: '/wallet',
          ),
        ],
      ),
      _ServiceCategory(
        title: l10n.servicesCategoryTerritoryServices,
        symbol: 'concierge',
        items: [
          _ServiceItem(
            title: l10n.serviceBabysitters,
            symbol: 'child_care',
            phase: 'E10',
          ),
          _ServiceItem(
            title: l10n.serviceWellness,
            symbol: 'self_improvement',
            phase: 'F51',
            route: '/wellness',
          ),
          _ServiceItem(
            title: l10n.serviceRentals,
            symbol: 'category',
            phase: 'F46',
          ),
          _ServiceItem(
            title: l10n.serviceDigitalHub,
            symbol: 'apps',
            phase: 'F26',
          ),
        ],
      ),
      _ServiceCategory(
        title: l10n.servicesCategoryGovernance,
        symbol: 'how_to_vote',
        items: [
          _ServiceItem(
            title: l10n.governance,
            symbol: 'how_to_vote',
            route: '/governance',
          ),
          _ServiceItem(
            title: l10n.moderation,
            symbol: 'gavel',
            route: '/moderation',
          ),
          _ServiceItem(
            title: l10n.subscriptions,
            symbol: 'card_membership',
            route: '/subscriptions',
          ),
          if (showFinance)
            _ServiceItem(
              title: l10n.territoryFinance,
              symbol: 'account_balance',
              route: '/territory-finance',
            ),
        ],
      ),
      _ServiceCategory(
        title: l10n.servicesCategoryLife,
        symbol: 'eco',
        items: [
          _ServiceItem(
            title: l10n.serviceTerritoryHealth,
            symbol: 'water_drop',
            phase: 'F24',
          ),
          _ServiceItem(
            title: l10n.serviceMetrics,
            symbol: 'monitoring',
            phase: 'F25',
            route: '/metrics',
          ),
          _ServiceItem(
            title: l10n.serviceSeeds,
            symbol: 'potted_plant',
            phase: 'F48',
          ),
          _ServiceItem(
            title: l10n.serviceLearning,
            symbol: 'school',
            phase: 'F45',
          ),
          _ServiceItem(
            title: l10n.serviceAiAssistant,
            symbol: 'auto_awesome',
            phase: 'F27',
          ),
          _ServiceItem(
            title: l10n.serviceAchievements,
            symbol: 'workspace_premium',
            phase: 'F42',
          ),
        ],
      ),
    ];
  }
}

class _ServiceCategory {
  const _ServiceCategory({
    required this.title,
    required this.symbol,
    required this.items,
  });

  final String title;
  final String symbol;
  final List<_ServiceItem> items;
}

class _ServiceItem {
  const _ServiceItem({
    required this.title,
    required this.symbol,
    this.route,
    this.phase,
  });

  final String title;
  final String symbol;
  final String? route;
  final String? phase;

  bool get isLive => route != null;
}

class _CategoryHeader extends StatelessWidget {
  const _CategoryHeader({required this.title, required this.symbol});

  final String title;
  final String symbol;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      header: true,
      child: Row(
        children: [
          ArahIconTile(symbol: symbol, size: 34),
          const SizedBox(width: 10),
          Expanded(child: Text(title, style: context.type.section)),
        ],
      ),
    );
  }
}
