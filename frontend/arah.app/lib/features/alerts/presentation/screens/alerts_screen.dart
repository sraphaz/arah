import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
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
      body: _buildBody(context, state, notifier),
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

  Widget _buildBody(BuildContext context, AlertsState state, AlertsNotifier notifier) {
    final l10n = AppLocalizations.of(context)!;
    if (state.isLoading && state.items.isEmpty) {
      return const ArahListSkeleton();
    }

    if (state.error != null && state.items.isEmpty) {
      final error = state.error;
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          symbol: 'lock',
          tone: ArahTone.alert,
          title: error is ApiException ? error.userMessage : l10n.errorLoadAlerts,
          description: l10n.alertsRequireResidency,
          actionLabel: l10n.tryAgain,
          onAction: notifier.refresh,
        ),
      );
    }

    if (state.items.isEmpty) {
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(symbol: 'notifications', title: l10n.noAlertsActive),
      );
    }

    final dateFormat = DateFormat('dd/MM/yyyy HH:mm');
    return ArahPageList(
      onRefresh: notifier.refresh,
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
}
