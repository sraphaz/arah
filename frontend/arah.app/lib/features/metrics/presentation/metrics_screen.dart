import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/app_providers.dart';
import '../../../core/providers/current_territory_name_provider.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/territory_metrics.dart';

final territoryMetricsRepositoryProvider = Provider<TerritoryMetricsRepository>(
  (ref) => TerritoryMetricsRepository(client: ref.watch(bffClientProvider)),
);

/// Números do território escolhido nos últimos 30 dias.
final territoryMetricsProvider =
    FutureProvider.autoDispose.family<TerritoryMetrics, String>((ref, territoryId) {
  final since = DateTime.now().toUtc().subtract(const Duration(days: 30));
  return ref.watch(territoryMetricsRepositoryProvider).load(territoryId, since: since);
});

/// Métricas (`MetricsScreen` do UI kit): o pulso do território em números.
class MetricsScreen extends ConsumerWidget {
  const MetricsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);

    final Widget body;
    if (territoryId == null || territoryId.isEmpty) {
      body = ArahPageMessage(
        child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory),
      );
    } else {
      final async = ref.watch(territoryMetricsProvider(territoryId));
      Future<void> refresh() => ref.refresh(territoryMetricsProvider(territoryId).future);
      body = async.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, _) => ArahPageMessage(
          onRefresh: refresh,
          child: ArahErrorState(
            message: error is ApiException ? error.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(territoryMetricsProvider(territoryId)),
          ),
        ),
        data: (m) => _MetricsBody(metrics: m, territoryName: territoryName, onRefresh: refresh),
      );
    }

    return ArahPage(title: l10n.serviceMetrics, body: body);
  }
}

class _MetricsBody extends StatelessWidget {
  const _MetricsBody({required this.metrics, required this.territoryName, required this.onRefresh});

  final TerritoryMetrics metrics;
  final String? territoryName;
  final Future<void> Function() onRefresh;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final tiles = <(String, String, String, ArahTone)>[
      ('group', '${metrics.members}', l10n.metricsMembers, ArahTone.canopy),
      ('group_add', '+${metrics.newMembers}', l10n.metricsNewMembers, ArahTone.canopy),
      ('article', '${metrics.posts}', l10n.metricsPosts, ArahTone.water),
      ('event', '${metrics.events}', l10n.metricsEvents, ArahTone.event),
    ];
    return ArahPageList(
      onRefresh: onRefresh,
      gap: ArahSpace.md,
      children: [
        Text(
          (territoryName?.isNotEmpty ?? false)
              ? l10n.metricsLeadNamed(territoryName!)
              : l10n.metricsLead,
          style: context.type.bodySm,
        ),
        for (var i = 0; i < tiles.length; i += 2)
          Row(
            children: [
              for (final (j, t) in [(0, tiles[i]), (1, tiles[i + 1])]) ...[
                if (j == 1) const SizedBox(width: 10),
                Expanded(child: _MetricTile(symbol: t.$1, value: t.$2, label: t.$3, tone: t.$4)),
              ],
            ],
          ),
        ArahCard(
          padding: const EdgeInsets.all(15),
          child: Row(
            children: [
              const ArahIconTile(symbol: 'storefront', tone: ArahTone.event, size: 40),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(l10n.metricsMarket, style: context.type.cardTitle),
                    Text(
                      l10n.metricsSales(
                        '${metrics.salesCount}',
                        formatMoney(metrics.salesAmount, locale: moneyLocaleOf(context)),
                      ),
                      style: context.type.bodySm,
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ],
    );
  }
}

class _MetricTile extends StatelessWidget {
  const _MetricTile({
    required this.symbol,
    required this.value,
    required this.label,
    required this.tone,
  });

  final String symbol;
  final String value;
  final String label;
  final ArahTone tone;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: '$label: $value',
      excludeSemantics: true,
      child: ArahCard(
        padding: const EdgeInsets.all(15),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            ArahMaterialSymbol(symbol, size: 20, fill: 1, color: tone.color),
            const SizedBox(height: ArahSpace.sm),
            Text(value, style: context.type.displayMd),
            Text(label, style: context.type.caption),
          ],
        ),
      ),
    );
  }
}
