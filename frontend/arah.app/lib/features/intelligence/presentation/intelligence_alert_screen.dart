import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_loading_indicator.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../../moderation/presentation/widgets/signal_decision_sheet.dart';
import '../data/intelligence_repository.dart';

/// Alerta pelo id ou pelo post do feed que o publicou.
final intelligenceAlertProvider =
    FutureProvider.autoDispose.family<TerritorialAlert?, ({String territoryId, String? alertId, String? postId})>((ref, key) {
  final repo = ref.watch(intelligenceRepositoryProvider);
  if (key.alertId != null) return repo.get(key.territoryId, key.alertId!);
  if (key.postId != null) return repo.byPost(key.territoryId, key.postId!);
  return Future.value(null);
});

/// Detalhe do alerta da inteligência territorial: gravidade, validade, resumo, o bloco de fonte
/// (sempre) e a linha do tempo. A curadoria acrescenta atualizações e encerra.
class IntelligenceAlertScreen extends ConsumerWidget {
  const IntelligenceAlertScreen({super.key, this.alertId, this.postId});

  final String? alertId;
  final String? postId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final key = (territoryId: territoryId, alertId: alertId, postId: postId);
    final async = ref.watch(intelligenceAlertProvider(key));
    final role = ref.watch(membershipProvider).membership?.role ?? 'VISITOR';
    final isCurator = ArahRoleBadge.kindFrom(role) == ArahRoleKind.curator;

    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'warning',
          title: e is ApiException ? e.userMessage : l10n.intelligenceAlertLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(intelligenceAlertProvider(key)),
        ),
      ),
      data: (alert) => alert == null
          ? ArahPageMessage(child: ArahEmptyState(symbol: 'warning', title: l10n.intelligenceAlertNotFound))
          : _AlertBody(
              alert: alert,
              canUpdate: isCurator && alert.isActive,
              onUpdate: (text, resolved) async {
                try {
                  await ref.read(intelligenceRepositoryProvider).addUpdate(territoryId, alert.id, text, resolved: resolved);
                  ref.invalidate(intelligenceAlertProvider(key));
                  if (context.mounted) showSuccessSnackBar(context, l10n.intelligenceUpdateAdded);
                } catch (e) {
                  if (context.mounted) {
                    showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.intelligenceAlertLoadError);
                  }
                }
              },
            ),
    );
    return ArahPage(title: l10n.intelligenceAlertTitle, body: body);
  }
}

class _AlertBody extends StatelessWidget {
  const _AlertBody({required this.alert, required this.canUpdate, required this.onUpdate});

  final TerritorialAlert alert;
  final bool canUpdate;
  final Future<void> Function(String text, bool resolved) onUpdate;

  Future<void> _askUpdate(BuildContext context) async {
    final l10n = AppLocalizations.of(context)!;
    final text = TextEditingController();
    var resolved = false;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setState) => AlertDialog(
          title: Text(l10n.intelligenceAddUpdate),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextField(
                key: const Key('alert-update-text'),
                controller: text,
                maxLength: 1000,
                maxLines: 3,
                decoration: InputDecoration(hintText: l10n.intelligenceUpdateHint, border: const OutlineInputBorder()),
              ),
              CheckboxListTile(
                key: const Key('alert-update-resolved'),
                contentPadding: EdgeInsets.zero,
                value: resolved,
                onChanged: (v) => setState(() => resolved = v ?? false),
                title: Text(l10n.intelligenceResolve),
              ),
            ],
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
            TextButton(onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.intelligenceAddUpdate)),
          ],
        ),
      ),
    );
    final value = text.text.trim();
    text.dispose();
    if (ok == true && value.isNotEmpty) await onUpdate(value, resolved);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final format = DateFormat('dd/MM HH:mm');
    final valid = alert.validUntil;
    return ListView(
      padding: const EdgeInsets.all(ArahSpace.page),
      children: [
        Wrap(
          spacing: ArahSpace.sm,
          runSpacing: ArahSpace.xs,
          children: [
            ArahBadge(signalSeverityLabel(l10n, alert.severity), tone: ArahTone.alert, symbol: 'warning'),
            ArahBadge(alert.isActive ? l10n.intelligenceActive : l10n.intelligenceEnded,
                tone: alert.isActive ? ArahTone.canopy : ArahTone.neutral),
            if (alert.autoPublished) ArahBadge(l10n.intelligenceAutoPublished, tone: ArahTone.neutral),
          ],
        ),
        const SizedBox(height: ArahSpace.md),
        Text(alert.title, style: context.type.cardTitle),
        if (valid != null) ...[
          const SizedBox(height: ArahSpace.xs),
          Text(l10n.signalValidUntil(format.format(valid)), style: context.type.small),
        ],
        if (alert.summary != null) ...[
          const SizedBox(height: ArahSpace.md),
          Text(alert.summary!, style: context.type.bodySm),
        ],
        const SizedBox(height: ArahSpace.md),
        // Bloco de fonte: sempre presente nos alertas vindos de provedor.
        ArahNotice(
          key: const Key('alert-source-block'),
          symbol: 'verified',
          tone: ArahTone.water,
          child: Text(alert.sourceBlock),
        ),
        const SizedBox(height: ArahSpace.lg),
        Text(l10n.intelligenceTimeline, style: context.type.tag),
        const SizedBox(height: ArahSpace.sm),
        for (final e in alert.timeline)
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                ArahMaterialSymbol('schedule', size: 18, color: context.appColors.onSurface),
                const SizedBox(width: ArahSpace.sm),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('${_kindLabel(l10n, e.kind)} · ${format.format(e.createdAt)}', style: context.type.small),
                      Text(e.text, style: context.type.bodySm),
                    ],
                  ),
                ),
              ],
            ),
          ),
        if (canUpdate) ...[
          const SizedBox(height: ArahSpace.md),
          ArahButton(
            key: const Key('alert-add-update'),
            label: l10n.intelligenceAddUpdate,
            symbol: 'edit',
            kind: ArahButtonKind.ghost,
            expand: true,
            onPressed: () => _askUpdate(context),
          ),
        ],
      ],
    );
  }

  static String _kindLabel(AppLocalizations l10n, String kind) => switch (kind) {
        'Published' => l10n.intelligenceKindPublished,
        'Resolved' => l10n.intelligenceKindResolved,
        'Expired' => l10n.intelligenceKindExpired,
        _ => l10n.intelligenceKindUpdate,
      };
}
