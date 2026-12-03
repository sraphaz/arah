import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/geo/geo_location_provider.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/arah_map_canvas.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../territories/presentation/providers/territories_list_provider.dart';
import '../../../territories/presentation/widgets/territory_selector.dart';

/// Explorar (aba): mapa do território, ferramentas do território e troca de
/// território, como a tela Explorar do UI kit.
class ExploreScreen extends ConsumerWidget {
  const ExploreScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final hasTerritory = territoryId != null && territoryId.isNotEmpty;

    final tools = <Widget>[
      if (hasTerritory) ...[
        ArahToolTile(
          symbol: 'map',
          label: l10n.map,
          onTap: () => context.push('/map?territoryId=$territoryId'),
        ),
        ArahToolTile(
          symbol: 'event',
          label: l10n.events,
          tone: ArahTone.event,
          onTap: () => context.push('/events?territoryId=$territoryId'),
        ),
        ArahToolTile(
          symbol: 'warning',
          label: l10n.alertsTitle,
          tone: ArahTone.alert,
          onTap: () => context.push('/alerts'),
        ),
        ArahToolTile(
          symbol: 'how_to_vote',
          label: l10n.governance,
          tone: ArahTone.alert,
          onTap: () => context.push('/governance?territoryId=$territoryId'),
        ),
        ArahToolTile(
          symbol: 'storefront',
          label: l10n.marketplace,
          onTap: () => context.push('/marketplace'),
        ),
        ArahToolTile(
          symbol: 'water_drop',
          label: l10n.assetsTitle,
          tone: ArahTone.water,
          onTap: () => context.push('/assets'),
        ),
      ],
    ];

    return ListView(
      padding: const EdgeInsets.fromLTRB(
          ArahSpace.page, 0, ArahSpace.page, 120),
      children: [
        if (hasTerritory) ...[
          _MapCard(
            territoryId: territoryId,
            onTap: () => context.push('/map?territoryId=$territoryId'),
          ),
          const SizedBox(height: ArahSpace.lg),
          ArahSectionLabel(
            territoryName == null || territoryName.isEmpty
                ? l10n.exploreTools
                : l10n.exploreToolsOf(territoryName),
            symbol: 'apps',
          ),
          const SizedBox(height: 11),
          ArahGrid(children: tools),
          const SizedBox(height: 20),
        ],
        ArahSectionLabel(l10n.exploreSwitchTerritory, symbol: 'travel_explore'),
        const SizedBox(height: 11),
        Text(l10n.exploreSwitchHint, style: context.type.bodySm),
        const TerritorySelector(embedded: true),
      ],
    );
  }
}

/// Card do mapa no topo de Explorar: miniatura do mapa com título por cima.
class _MapCard extends ConsumerWidget {
  const _MapCard({required this.territoryId, required this.onTap});

  final String territoryId;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    // Centro do território escolhido; a localização do aparelho só entra
    // quando o detalhe do território ainda não chegou.
    final detail = ref.watch(territoryDetailProvider(territoryId)).valueOrNull;
    final geo = ref.watch(geoLocationStateProvider);
    return Semantics(
      button: true,
      label: '${l10n.exploreMapTitle}. ${l10n.exploreMapSubtitle}',
      onTap: onTap,
      excludeSemantics: true,
      child: ArahCard(
        tone: ArahCardTone.hi,
        padding: EdgeInsets.zero,
        onTap: onTap,
        child: ClipRRect(
          borderRadius: BorderRadius.circular(ArahRadius.card - 1),
          child: SizedBox(
            height: 116,
            child: Stack(
              fit: StackFit.expand,
              children: [
                ArahMapCanvas(
                  height: 116,
                  latitude: detail?.latitude ?? geo?.latitude,
                  longitude: detail?.longitude ?? geo?.longitude,
                  showUser: detail == null && geo != null,
                ),
                const DecoratedBox(
                  decoration: BoxDecoration(
                    gradient: LinearGradient(
                      colors: [ArahColors.scrimStrong, ArahColors.scrimSoft],
                    ),
                  ),
                ),
                Padding(
                  padding: const EdgeInsets.all(ArahSpace.lg),
                  child: Row(
                    children: [
                      const ArahIconTile(symbol: 'map'),
                      const SizedBox(width: 11),
                      Expanded(
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(l10n.exploreMapTitle, style: context.type.section),
                            Text(l10n.exploreMapSubtitle,
                                style: context.type.meta
                                    .copyWith(color: context.appColors.onSurfaceVariant)),
                          ],
                        ),
                      ),
                      ArahMaterialSymbol('arrow_forward',
                          size: 20, color: context.appColors.onSurfaceVariant),
                    ],
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
