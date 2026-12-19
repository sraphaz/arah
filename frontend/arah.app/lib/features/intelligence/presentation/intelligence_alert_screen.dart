import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:latlong2/latlong.dart';

import '../../../core/config/constants.dart';
import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/arah_loading_indicator.dart';
import '../../../core/widgets/arah_map_canvas.dart';
import '../../../l10n/app_localizations.dart';
import '../../moderation/presentation/widgets/signal_decision_sheet.dart';
import '../data/intelligence_repository.dart';
import 'widgets/intelligence_alert_panel.dart';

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
  const IntelligenceAlertScreen({super.key, this.alertId, this.postId, this.territoryId});

  final String? alertId;
  final String? postId;

  /// Território do alerta (do post ou da notificação); sem ele, o território selecionado.
  final String? territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = this.territoryId ?? ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final key = (territoryId: territoryId, alertId: alertId, postId: postId);
    final async = ref.watch(intelligenceAlertProvider(key));

    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'warning',
          tone: ArahTone.alert,
          title: e is ApiException ? e.userMessage : l10n.intelligenceAlertLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(intelligenceAlertProvider(key)),
        ),
      ),
      data: (alert) => alert == null
          ? ArahPageMessage(child: ArahEmptyState(symbol: 'warning', title: l10n.intelligenceAlertNotFound))
          : _AlertBody(
              alert: alert,
              territoryId: territoryId,
              canUpdate: alert.viewerCanUpdate && alert.isActive,
              onUpdate: (text, resolved) async {
                try {
                  await ref.read(intelligenceRepositoryProvider).addUpdate(territoryId, alert.id, text, resolved: resolved);
                  ref.invalidate(intelligenceAlertProvider(key));
                  ref.invalidate(territoryIntelligenceAlertsProvider(territoryId));
                  if (context.mounted) {
                    showSuccessSnackBar(context, resolved ? l10n.intelligenceAlertEnded : l10n.intelligenceUpdateAdded);
                  }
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
  const _AlertBody({required this.alert, required this.territoryId, required this.canUpdate, required this.onUpdate});

  final TerritorialAlert alert;
  final String territoryId;
  final bool canUpdate;
  final Future<void> Function(String text, bool resolved) onUpdate;

  /// Atualização: só o texto. Encerrar é outra ação (com confirmação).
  Future<void> _askUpdate(BuildContext context) async {
    final l10n = AppLocalizations.of(context)!;
    final text = TextEditingController();
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.intelligenceAddUpdate),
        content: TextField(
          key: const Key('alert-update-text'),
          controller: text,
          maxLength: 1000,
          maxLines: 3,
          autofocus: true,
          decoration: InputDecoration(hintText: l10n.intelligenceUpdateHint, border: const OutlineInputBorder()),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          TextButton(
            key: const Key('alert-update-send'),
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.intelligenceAddUpdate),
          ),
        ],
      ),
    );
    final value = text.text.trim();
    text.dispose();
    if (ok == true && value.isNotEmpty) await onUpdate(value, false);
  }

  /// Encerrar tira o alerta do feed e do mapa: pede confirmação.
  Future<void> _askEnd(BuildContext context) async {
    final l10n = AppLocalizations.of(context)!;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.intelligenceEndConfirmTitle),
        content: Text(l10n.intelligenceEndConfirmBody),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          TextButton(
            key: const Key('alert-end-confirm'),
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.intelligenceEndConfirm),
          ),
        ],
      ),
    );
    if (ok == true) await onUpdate(l10n.intelligenceEndNote, true);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final area = alert.area;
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
        const SizedBox(height: ArahSpace.xs),
        Text(alertValidityLabel(context, alert), key: const Key('alert-validity'), style: context.type.small),
        if (alert.summary != null) ...[
          const SizedBox(height: ArahSpace.md),
          Text(alert.summary!, style: context.type.bodySm),
        ],
        // Onde o alerta vale: o retângulo do sinal num mapa pequeno, e o mapa inteiro a um toque.
        if (area != null) ...[
          const SizedBox(height: ArahSpace.md),
          _AreaMap(area: area),
          const SizedBox(height: ArahSpace.xs),
          ArahButton(
            key: const Key('alert-see-on-map'),
            label: l10n.intelligenceSeeOnMap,
            symbol: 'map',
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            expand: true,
            onPressed: () => context.push(Uri(path: '/map', queryParameters: {
              'territoryId': territoryId,
              'lat': '${area.centerLatitude}',
              'lon': '${area.centerLongitude}',
            }).toString()),
          ),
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
                      Text('${_kindLabel(l10n, e.kind)} · ${relativeAgoLabel(context, e.createdAt)}', style: context.type.small),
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
            kind: ArahButtonKind.secondary,
            expand: true,
            onPressed: () => _askUpdate(context),
          ),
          const SizedBox(height: ArahSpace.sm),
          ArahButton(
            key: const Key('alert-end'),
            label: l10n.intelligenceEndAlert,
            symbol: 'block',
            kind: ArahButtonKind.ghost,
            expand: true,
            onPressed: () => _askEnd(context),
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

/// Mapa pequeno, parado, com a área do alerta desenhada.
class _AreaMap extends StatelessWidget {
  const _AreaMap({required this.area});

  final AlertArea area;

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final corners = [
      LatLng(area.north, area.west),
      LatLng(area.north, area.east),
      LatLng(area.south, area.east),
      LatLng(area.south, area.west),
    ];
    return ClipRRect(
      key: const Key('alert-area-map'),
      borderRadius: BorderRadius.circular(ArahRadius.tile),
      child: SizedBox(
        height: 170,
        child: FlutterMap(
          options: MapOptions(
            initialCameraFit: CameraFit.bounds(
              bounds: LatLngBounds.fromPoints(corners),
              padding: const EdgeInsets.all(28),
            ),
            backgroundColor: isDark ? ArahColors.mapBase : context.appColors.surface,
            interactionOptions: const InteractionOptions(flags: InteractiveFlag.none),
          ),
          children: [
            TileLayer(
              urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
              userAgentPackageName: AppConstants.mapUserAgentPackage,
              tileBuilder: isDark ? (context, tile, _) => ArahMapStyle.darken(tile) : null,
            ),
            PolygonLayer(
              polygons: [
                Polygon(
                  points: corners,
                  color: ArahTone.alert.color.withValues(alpha: 0.18),
                  borderColor: ArahTone.alert.color,
                  borderStrokeWidth: 2,
                ),
              ],
            ),
            // Atribuição visível, como pede a política de uso dos mapas do OpenStreetMap.
            SimpleAttributionWidget(source: Text(AppLocalizations.of(context)!.openStreetMapAttribution)),
          ],
        ),
      ),
    );
  }
}
