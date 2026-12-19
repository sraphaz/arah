import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_loading_indicator.dart';
import '../../../l10n/app_localizations.dart';
import '../../feed/presentation/providers/feed_provider.dart' show feedProvider;
import '../../map/presentation/screens/map_screen.dart' show placeCategoryLabel;
import '../data/curation_repository.dart';

/// Curadoria: aprovar ou recusar lugares sugeridos no mapa e alertas do território.
/// Antes não havia tela: os lugares ficavam para sempre como sugestão (invisíveis para visitantes) e os
/// alertas nunca chegavam ao feed.
class CurationValidationsScreen extends ConsumerStatefulWidget {
  const CurationValidationsScreen({super.key});

  @override
  ConsumerState<CurationValidationsScreen> createState() => _CurationValidationsScreenState();
}

class _CurationValidationsScreenState extends ConsumerState<CurationValidationsScreen> {
  final Set<String> _busy = {};

  /// Decididos nesta tela: somem na hora, sem esperar a fila recarregar (evita decidir duas vezes).
  final Set<String> _decided = {};

  Future<void> _decide(String territoryId, PendingValidation item, bool approve) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy.add(item.id));
    try {
      await ref.read(curationRepositoryProvider).decide(territoryId, item, approve: approve);
      if (mounted) setState(() => _decided.add(item.id));
      ref.invalidate(pendingValidationsProvider(territoryId));
      // Alerta aprovado pode virar post: o feed fica montado no início e precisa recarregar.
      if (approve && item.kind == PendingKind.alert) ref.invalidate(feedProvider(territoryId));
      if (!mounted) return;
      showSuccessSnackBar(context, approve ? l10n.validationApproved : l10n.validationRejected);
    } catch (e) {
      if (!mounted) return;
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.validationError);
    } finally {
      if (mounted) setState(() => _busy.remove(item.id));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.validationsTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritoryFirst)),
      );
    }

    final async = ref.watch(pendingValidationsProvider(territoryId));
    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'warning',
          tone: ArahTone.alert,
          title: e is ApiException ? e.userMessage : l10n.validationsLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(pendingValidationsProvider(territoryId)),
        ),
      ),
      data: (all) {
        final items = all.where((i) => !_decided.contains(i.id)).toList();
        if (items.isEmpty) {
          return RefreshIndicator(
            onRefresh: () => ref.refresh(pendingValidationsProvider(territoryId).future),
            child: LayoutBuilder(
              builder: (context, constraints) => SingleChildScrollView(
                physics: const AlwaysScrollableScrollPhysics(),
                child: SizedBox(
                  height: constraints.maxHeight,
                  child: ArahPageMessage(
                    child: ArahEmptyState(
                      symbol: 'check_circle',
                      title: l10n.validationsEmpty,
                      description: l10n.validationsLead,
                      // Lista vazia não é erro: "Atualizar", não "Tentar de novo" (puxar para baixo também atualiza).
                      actionLabel: l10n.validationsRefresh,
                      onAction: () => ref.invalidate(pendingValidationsProvider(territoryId)),
                    ),
                  ),
                ),
              ),
            ),
          );
        }
        final places = items.where((i) => i.kind == PendingKind.place).toList();
        final alerts = items.where((i) => i.kind == PendingKind.alert).toList();
        return RefreshIndicator(
          onRefresh: () => ref.refresh(pendingValidationsProvider(territoryId).future),
          child: ListView(
            padding: const EdgeInsets.all(ArahSpace.page),
            children: [
              Text(l10n.validationsLead, style: context.type.bodySm),
              if (places.isNotEmpty) ...[
                const SizedBox(height: ArahSpace.lg),
                ArahSectionLabel(l10n.validationsPlaces, symbol: 'place'),
                const SizedBox(height: ArahSpace.md),
                for (final item in places) _card(context, territoryId, item),
              ],
              if (alerts.isNotEmpty) ...[
                const SizedBox(height: ArahSpace.lg),
                ArahSectionLabel(l10n.validationsAlerts, symbol: 'warning'),
                const SizedBox(height: ArahSpace.md),
                for (final item in alerts) _card(context, territoryId, item),
              ],
            ],
          ),
        );
      },
    );

    return ArahPage(title: l10n.validationsTitle, body: body);
  }

  Widget _card(BuildContext context, String territoryId, PendingValidation item) {
    final l10n = AppLocalizations.of(context)!;
    final busy = _busy.contains(item.id);
    final isPlace = item.kind == PendingKind.place;
    final meta = [
      if (isPlace) placeCategoryLabel(l10n, item.detail),
      relativeTimeLabel(context, item.createdAtUtc),
      if (isPlace) l10n.validationConfirmations(item.confirmations),
    ].join(' · ');
    return Padding(
      padding: const EdgeInsets.only(bottom: ArahSpace.md),
      child: ArahCard(
        key: ValueKey('validation-${item.id}'),
        padding: const EdgeInsets.all(ArahSpace.md),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                ArahIconTile(
                  symbol: isPlace ? 'place' : 'warning',
                  tone: isPlace ? ArahTone.canopy : ArahTone.alert,
                  size: 38,
                ),
                const SizedBox(width: ArahSpace.md),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(item.title, style: context.type.itemTitle),
                      const SizedBox(height: ArahSpace.xxs),
                      Text(meta, style: context.type.small),
                    ],
                  ),
                ),
              ],
            ),
            if (!isPlace && item.detail.isNotEmpty) ...[
              const SizedBox(height: ArahSpace.sm),
              Text(item.detail, style: context.type.bodySm),
            ],
            const SizedBox(height: ArahSpace.md),
            Row(
              children: [
                Expanded(
                  child: ArahButton(
                    label: l10n.validationReject,
                    kind: ArahButtonKind.secondary,
                    size: ArahButtonSize.sm,
                    onPressed: busy ? null : () => _decide(territoryId, item, false),
                  ),
                ),
                const SizedBox(width: ArahSpace.sm),
                Expanded(
                  child: ArahButton(
                    label: l10n.validationApprove,
                    size: ArahButtonSize.sm,
                    loading: busy,
                    onPressed: busy ? null : () => _decide(territoryId, item, true),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
