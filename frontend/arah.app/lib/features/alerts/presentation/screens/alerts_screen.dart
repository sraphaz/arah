import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../intelligence/data/intelligence_repository.dart';
import '../../../moderation/presentation/widgets/signal_decision_sheet.dart';
import '../providers/alerts_provider.dart';

/// Alertas de saúde/comunidade do território (requer morador ou curador na API).
class AlertsScreen extends ConsumerStatefulWidget {
  const AlertsScreen({super.key});

  @override
  ConsumerState<AlertsScreen> createState() => _AlertsScreenState();
}

class _AlertsScreenState extends ConsumerState<AlertsScreen> {
  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final state = ref.watch(alertsProvider);
    final notifier = ref.read(alertsProvider.notifier);

    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.alertsTitle,
        body: ArahEmptyState(symbol: 'warning', title: l10n.chooseTerritoryForAlerts),
      );
    }

    return ArahPage(
      title: l10n.alertsTitle,
      floatingActionButton: FloatingActionButton(
        onPressed: () => _showCreateDialog(context),
        tooltip: l10n.reportAlert,
        child: const Icon(Icons.add),
      ),
      body: _buildBody(context, state, notifier, territoryId),
    );
  }

  Future<void> _showCreateDialog(BuildContext context) async {
    final l10n = AppLocalizations.of(context)!;
    final titleController = TextEditingController();
    final descController = TextEditingController();
    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.reportAlert),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: titleController,
              decoration: InputDecoration(labelText: l10n.title),
            ),
            TextField(
              controller: descController,
              decoration: InputDecoration(labelText: l10n.descriptionLabel),
              maxLines: 3,
            ),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: Text(l10n.cancel)),
          FilledButton(
            onPressed: () async {
              try {
                await ref.read(alertsProvider.notifier).createAlert(
                      title: titleController.text.trim(),
                      description: descController.text.trim(),
                    );
                if (ctx.mounted) {
                  Navigator.pop(ctx);
                  showSuccessSnackBar(ctx, l10n.alertCreated);
                }
              } catch (e) {
                if (ctx.mounted) {
                  showErrorSnackBar(
                    ctx,
                    e is ApiException ? e.userMessage : l10n.errorCreateAlert,
                  );
                }
              }
            },
            child: Text(l10n.send),
          ),
        ],
      ),
    );
  }

  Widget _buildBody(BuildContext context, AlertsState state, AlertsNotifier notifier, String territoryId) {
    final l10n = AppLocalizations.of(context)!;
    Future<void> refresh() async {
      ref.invalidate(territoryIntelligenceAlertsProvider(territoryId));
      await notifier.refresh();
    }

    final dateFormat = DateFormat.yMd(Localizations.localeOf(context).toLanguageTag()).add_Hm();
    final Widget community;
    if (state.isLoading && state.items.isEmpty) {
      community = const Padding(padding: EdgeInsets.all(ArahSpace.lg), child: Center(child: ArahLoadingIndicator()));
    } else if (state.error != null && state.items.isEmpty) {
      final error = state.error;
      community = ArahEmptyState(
        symbol: 'lock',
        tone: ArahTone.alert,
        title: error is ApiException ? error.userMessage : l10n.errorLoadAlerts,
        description: l10n.alertsRequireResidency,
        actionLabel: l10n.tryAgain,
        onAction: notifier.refresh,
      );
    } else if (state.items.isEmpty) {
      community = ArahEmptyState(symbol: 'notifications', title: l10n.noAlertsActive);
    } else {
      community = Column(
        children: [
          for (final alert in state.items)
            ArahListItem(
              leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
              title: alert.title,
              subtitle: alert.description,
              meta: dateFormat.format(alert.createdAtUtc.toLocal()),
            ),
        ],
      );
    }

    return ArahPageList(
      onRefresh: refresh,
      children: [
        // Alertas verificados (inteligência territorial): aparecem para todo mundo, mesmo quem não é morador.
        _VerifiedAlerts(territoryId: territoryId),
        community,
      ],
    );
  }
}

/// Alertas de fontes externas aprovados pela curadoria (os encerrados aparecem apagados).
final territoryIntelligenceAlertsProvider = FutureProvider.autoDispose.family<List<TerritorialAlert>, String>(
    (ref, territoryId) => ref.watch(intelligenceRepositoryProvider).list(territoryId));

class _VerifiedAlerts extends ConsumerWidget {
  const _VerifiedAlerts({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(territoryIntelligenceAlertsProvider(territoryId));
    // Falha ao carregar: diz e deixa tentar de novo (não confunde com "nenhum alerta").
    if (async.hasError && !async.hasValue) {
      return Padding(
        padding: const EdgeInsets.only(bottom: ArahSpace.lg),
        child: ArahListItem(
          key: const Key('verified-alerts-error'),
          leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
          title: l10n.intelligenceVerifiedAlerts,
          subtitle: l10n.intelligenceVerifiedAlertsLoadError,
          onTap: () => ref.invalidate(territoryIntelligenceAlertsProvider(territoryId)),
        ),
      );
    }

    final alerts = async.valueOrNull ?? const [];
    // Carregando, ou sem alertas verificados (ou função desligada): a seção não aparece.
    if (alerts.isEmpty) return const SizedBox.shrink();
    return Column(
      key: const Key('verified-alerts'),
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.intelligenceVerifiedAlerts, style: context.type.title),
        Text(l10n.intelligenceVerifiedAlertsHint, style: context.type.small),
        const SizedBox(height: ArahSpace.sm),
        for (final a in alerts)
          Opacity(
            opacity: a.isActive ? 1 : 0.55,
            child: ArahListItem(
              key: ValueKey('verified-alert-${a.id}'),
              leading: ArahIconTile(symbol: 'verified', tone: a.isActive ? ArahTone.alert : ArahTone.neutral),
              title: a.title,
              subtitle: '${signalSeverityLabel(l10n, a.severity)} · ${a.isActive ? l10n.intelligenceActive : l10n.intelligenceEnded}',
              meta: a.sourceBlock,
              onTap: () => context.push(Uri(
                path: '/intelligence/alert',
                queryParameters: {'id': a.id, 'territoryId': territoryId},
              ).toString()),
            ),
          ),
        const SizedBox(height: ArahSpace.lg),
      ],
    );
  }
}
