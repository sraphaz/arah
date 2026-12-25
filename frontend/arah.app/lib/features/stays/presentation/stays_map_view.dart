import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:latlong2/latlong.dart';

import '../../../core/design_system.dart';
import '../../../core/geo/geo_location_provider.dart';
import '../../../core/theme/handoff_paint.dart' show ArahTextWeight;
import '../../../core/widgets/arah_map_canvas.dart';
import '../../../l10n/app_localizations.dart';
import '../../media/data/media_item.dart';
import '../../media/presentation/media_widgets.dart';
import '../../territories/data/repositories/territories_repository.dart';
import '../../territories/presentation/providers/territories_list_provider.dart';
import '../data/stay.dart';
import 'stay_map.dart';
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// A área visível do mapa, com 5 casas (cerca de 1 m) e dentro dos limites que a API aceita.
StayArea stayAreaOf(LatLngBounds bounds) {
  double side(double value, double limit) => double.parse(value.clamp(-limit, limit).toStringAsFixed(5));
  return (
    south: side(bounds.south, 90),
    west: side(bounds.west, 180),
    north: side(bounds.north, 90),
    east: side(bounds.east, 180),
  );
}

/// Hospedagens no mapa: cada uma com o preço da noite. Mover o mapa oferece "Buscar nesta área", que procura
/// só no pedaço que está na tela.
class StaysMapView extends ConsumerStatefulWidget {
  const StaysMapView({super.key, required this.territoryId, required this.onShowList, required this.onBook});

  final String territoryId;
  final VoidCallback onShowList;
  final void Function(StayListing) onBook;

  @override
  ConsumerState<StaysMapView> createState() => _StaysMapViewState();
}

class _StaysMapViewState extends ConsumerState<StaysMapView> {
  final _controller = MapController();

  /// A área da última busca; nula até o mapa abrir.
  StayArea? _area;

  /// A última resposta, para os preços não sumirem enquanto a próxima busca carrega.
  StayPage<StayListing>? _last;

  /// A pessoa mexeu no mapa depois da última busca.
  bool _moved = false;
  String? _selectedId;

  static const _markerSize = Size(92, 36);

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  void _search() => setState(() {
        _area = stayAreaOf(_controller.camera.visibleBounds);
        _moved = false;
      });

  /// O toque é tratado no mapa, como no mapa do território: mais confiável na web e com folga para o dedo.
  void _tap(LatLng point, List<StayListing> listings) {
    final camera = _controller.camera;
    final tap = camera.latLngToScreenOffset(point);
    String? hit;
    var nearest = double.infinity;
    for (final listing in listings) {
      final location = listing.location!;
      final delta = camera.latLngToScreenOffset(LatLng(location.latitude, location.longitude)) - tap;
      if (delta.dx.abs() > _markerSize.width / 2 || delta.dy.abs() > 24 || delta.distance >= nearest) continue;
      nearest = delta.distance;
      hit = listing.id;
    }
    setState(() => _selectedId = hit);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territory = ref.watch(territoryDetailProvider(widget.territoryId));
    final detail = territory.valueOrNull;
    if (detail != null) return _map(context, detail);
    if (territory.isLoading) return const Center(child: CircularProgressIndicator());
    return ArahPageMessage(
      child: ArahErrorState(
        message: l10n.errorLoad,
        retryLabel: l10n.tryAgain,
        onRetry: () => ref.invalidate(territoryDetailProvider(widget.territoryId)),
      ),
    );
  }

  Widget _map(BuildContext context, TerritoryDetail territory) {
    final l10n = AppLocalizations.of(context)!;
    final geo = ref.watch(geoLocationStateProvider);
    final area = _area;
    final results = area == null
        ? const AsyncValue<StayPage<StayListing>>.loading()
        : ref.watch(stayMapProvider((territoryId: widget.territoryId, area: area)));
    if (results.hasValue) _last = results.requireValue;
    final page = _last;
    final listings = [
      for (final listing in page?.items ?? const <StayListing>[])
        if (listing.location != null) listing,
    ];
    final selected = listings.where((l) => l.id == _selectedId).firstOrNull;
    final region = selected?.location;

    return Stack(
      children: [
        FlutterMap(
          mapController: _controller,
          options: MapOptions(
            initialCenter: LatLng(territory.latitude, territory.longitude),
            initialZoom: 13,
            minZoom: 4,
            maxZoom: 18,
            backgroundColor: stayMapBackground(context),
            interactionOptions: stayMapGestures,
            onMapReady: _search,
            onPositionChanged: (_, hasGesture) {
              if (hasGesture && !_moved) setState(() => _moved = true);
            },
            onTap: (_, point) => _tap(point, listings),
          ),
          children: [
            const StayTiles(),
            if (region != null && !region.isExact) stayRegionLayer(LatLng(region.latitude, region.longitude), region.radiusMeters),
            MarkerLayer(
              markers: [
                // A escolhida por último, para ficar por cima das outras.
                for (final listing in [...listings.where((l) => l != selected), if (selected != null) selected])
                  Marker(
                    point: LatLng(listing.location!.latitude, listing.location!.longitude),
                    width: _markerSize.width,
                    height: _markerSize.height,
                    child: _PriceMarker(
                      listing: listing,
                      selected: listing == selected,
                      onSelect: () => setState(() => _selectedId = listing.id),
                    ),
                  ),
              ],
            ),
            const StayMapAttribution(),
          ],
        ),
        if (_moved)
          Positioned(
            top: ArahSpace.md,
            left: ArahSpace.lg + ArahSpace.touch,
            right: ArahSpace.lg + ArahSpace.touch,
            child: Center(
              child: ArahButton(label: l10n.staySearchHere, symbol: 'search', size: ArahButtonSize.sm, onPressed: _search),
            ),
          ),
        Positioned(
          top: ArahSpace.md,
          right: ArahSpace.lg,
          child: ArahMapControl(
            symbol: 'my_location',
            tooltip: l10n.mapLocate,
            active: geo != null,
            onPressed: geo == null
                ? null
                : () {
                    _controller.move(LatLng(geo.latitude, geo.longitude), 14);
                    _search();
                  },
          ),
        ),
        Positioned(
          left: ArahSpace.lg,
          right: ArahSpace.lg,
          // Acima da atribuição do mapa.
          bottom: ArahSpace.lg + ArahSpace.page,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            mainAxisSize: MainAxisSize.min,
            children: [
              Align(
                alignment: Alignment.centerRight,
                child: _Surface(
                  child: ArahButton(
                    label: l10n.stayListView,
                    symbol: 'grid_view',
                    kind: ArahButtonKind.secondary,
                    size: ArahButtonSize.sm,
                    onPressed: widget.onShowList,
                  ),
                ),
              ),
              const SizedBox(height: ArahSpace.sm),
              if (selected != null)
                _SelectedStay(
                  listing: selected,
                  onClose: () => setState(() => _selectedId = null),
                  onBook: selected.isHost ? null : () => widget.onBook(selected),
                )
              else
                _status(context, results, listings.length, page?.hasMore ?? false),
            ],
          ),
        ),
      ],
    );
  }

  Widget _status(BuildContext context, AsyncValue<StayPage<StayListing>> results, int count, bool hasMore) {
    final l10n = AppLocalizations.of(context)!;
    final Widget content;
    if (results.isLoading) {
      content = const Center(child: SizedBox.square(dimension: 20, child: CircularProgressIndicator(strokeWidth: 2)));
    } else if (results.hasError) {
      content = Row(
        children: [
          Expanded(child: Text(l10n.errorLoad, style: context.type.bodySm)),
          ArahButton(
            label: l10n.tryAgain,
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: () => ref.invalidate(stayMapProvider),
          ),
        ],
      );
    } else {
      final text = hasMore
          ? l10n.stayMapMore
          : switch (count) {
              0 => ref.watch(staySearchProvider) == noStaySearch ? l10n.stayMapEmpty : l10n.stayMapEmptySearch,
              1 => l10n.stayMapOne,
              _ => l10n.stayMapCount('$count'),
            };
      content = Semantics(liveRegion: true, child: Text(text, style: context.type.bodySm, textAlign: TextAlign.center));
    }
    return _Surface(child: Padding(padding: const EdgeInsets.all(ArahSpace.md), child: content));
  }
}

/// Fundo sólido sobre o mapa, legível nos dois temas.
class _Surface extends StatelessWidget {
  const _Surface({required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Material(
      color: colors.surfaceContainer,
      elevation: 6,
      clipBehavior: Clip.antiAlias,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(ArahRadius.button),
        side: BorderSide(color: colors.outline),
      ),
      child: child,
    );
  }
}

/// O preço da noite no lugar da hospedagem.
class _PriceMarker extends StatelessWidget {
  const _PriceMarker({required this.listing, required this.selected, required this.onSelect});

  final StayListing listing;
  final bool selected;
  final VoidCallback onSelect;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final price = stayPrice(context, listing.nightlyPriceCents);
    return Semantics(
      button: true,
      selected: selected,
      label: '${listing.title}, $price / ${l10n.stayNight}',
      onTap: onSelect,
      excludeSemantics: true,
      child: Center(
        child: FittedBox(
          fit: BoxFit.scaleDown,
          child: DecoratedBox(
            decoration: BoxDecoration(
              color: selected ? ArahColors.canopy : colors.surfaceContainer,
              borderRadius: BorderRadius.circular(ArahRadius.pill),
              border: Border.all(color: selected ? ArahColors.canopy : colors.outline),
              boxShadow: const [BoxShadow(color: ArahColors.pinShadow, offset: Offset(0, 4), blurRadius: 10)],
            ),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: ArahSpace.md, vertical: ArahSpace.xs),
              child: Text(
                price,
                style: context.type.bodySm.withWeight(FontWeight.w600).copyWith(
                      color: selected ? ArahColors.onAccent : colors.onSurface,
                    ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// A hospedagem tocada no mapa: resumo, preço e reservar, sem sair do mapa.
class _SelectedStay extends StatelessWidget {
  const _SelectedStay({required this.listing, required this.onClose, this.onBook});

  final StayListing listing;
  final VoidCallback onClose;
  final VoidCallback? onBook;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final cover = mediaCoverUrl(listing.media);
    return _Surface(
      child: InkWell(
        onTap: () => context.push('/stays/${listing.id}'),
        child: Padding(
          padding: const EdgeInsets.fromLTRB(ArahSpace.lg, ArahSpace.sm, ArahSpace.sm, ArahSpace.md),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  if (cover != null)
                    MediaCover(url: cover, size: 48)
                  else
                    ArahIconTile(symbol: stayKindSymbol(listing.kind), tone: stayKindTone(listing.kind)),
                  const SizedBox(width: ArahSpace.md),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(listing.title, style: context.type.cardTitle, maxLines: 2, overflow: TextOverflow.ellipsis),
                        const SizedBox(height: ArahSpace.xxs),
                        Text(
                          '${stayKindLabel(l10n, listing.kind)} · ${stayGuestsUpToText(l10n, listing.maxGuests)}',
                          style: context.type.caption,
                        ),
                      ],
                    ),
                  ),
                  IconButton(
                    tooltip: l10n.close,
                    onPressed: onClose,
                    icon: ArahMaterialSymbol('close', size: 20, color: context.appColors.onSurfaceVariant),
                  ),
                ],
              ),
              const SizedBox(height: ArahSpace.sm),
              Padding(
                padding: const EdgeInsets.only(right: ArahSpace.sm),
                child: Row(
                  children: [
                    Expanded(
                      child: Text.rich(
                        TextSpan(children: [
                          TextSpan(text: stayPrice(context, listing.nightlyPriceCents), style: context.type.title),
                          TextSpan(text: ' / ${l10n.stayNight}', style: context.type.caption),
                        ]),
                      ),
                    ),
                    if (onBook != null)
                      ArahButton(label: l10n.stayBook, symbol: 'calendar_month', size: ArahButtonSize.sm, onPressed: onBook),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
