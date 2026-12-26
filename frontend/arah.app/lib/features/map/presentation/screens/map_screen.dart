import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:latlong2/latlong.dart';

import '../../../marketplace/presentation/widgets/place_store_badge.dart';
import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/design_system.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/main_shell_tab_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/arah_map_canvas.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../../core/geo/geo_location_provider.dart';
import '../../../territories/data/repositories/territories_repository.dart';
import '../../../territories/presentation/providers/territories_list_provider.dart';
import '../providers/map_pins_provider.dart';
import '../../data/models/map_pin.dart';
import '../../domain/map_auto_center.dart';
import '../../domain/map_categories.dart';
import '../../domain/map_clusters.dart';
import '../widgets/map_place_details_view.dart';
import '../../domain/territory_geo.dart';
import '../../../assets/data/models/asset_item.dart';
import 'map_deep_link.dart';

/// Centro padrão do mapa (Brasil) quando não há geo nem pins.
const LatLng _defaultCenter = LatLng(-14.2, -51.9);
const double _defaultZoom = 4.0;
const double _territoryZoom = 13.0;

/// Tela de mapa com pins do território (entidades, posts, eventos, etc.).
/// Usa flutter_map + OpenStreetMap; opcionalmente configurável para tiles Mapbox.
class MapScreen extends ConsumerStatefulWidget {
  const MapScreen({super.key, this.territoryId, this.focus});

  /// Território a exibir; se null, usa o território selecionado.
  final String? territoryId;

  /// Ponto para abrir centralizado (ex.: "Ver no mapa" de um alerta); sem ele, o território.
  final LatLng? focus;

  @override
  ConsumerState<MapScreen> createState() => _MapScreenState();
}

class _MapScreenState extends ConsumerState<MapScreen> {
  final MapController _mapController = MapController();

  /// Esperando o toque que marca onde fica o lugar sugerido.
  bool _picking = false;

  /// Câmera no território quando os dados chegam, sem passar por cima da pessoa.
  final MapAutoCenter _autoCenter = MapAutoCenter();

  /// O detalhe do território falhou uma vez (ex.: sessão ainda carregando ao abrir direto no mapa).
  String? _detailRetriedFor;

  void _centerWhenDataArrives(String? territoryId, GeoPosition? geo, List<MapPin>? pins, TerritoryDetail? detail) {
    final hasPins = pins != null && pins.isNotEmpty;
    if (!_autoCenter.shouldCenter(territoryId: territoryId, hasDetail: detail != null, hasPins: hasPins)) return;
    final center = _initialCenter(geo, pins, detail);
    final zoom = _initialZoom(geo, pins, detail);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted || _autoCenter.hasUserMoved) return;
      try {
        _mapController.move(center, zoom);
      } catch (_) {
        // Mapa ainda não montado: o centro inicial da próxima construção resolve.
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    // Sempre priorizar o território atualmente selecionado para que a alternância no Explorar
    // reflita no mapa e apenas um contorno seja exibido por vez.
    // Aberto num ponto (ex.: alerta de um território), o mapa carrega aquele território, não o selecionado.
    final focusTerritory = widget.focus != null ? widget.territoryId : null;
    final territoryId = focusTerritory ?? ref.watch(selectedTerritoryIdValueProvider) ?? widget.territoryId;
    final geo = ref.watch(geoLocationStateProvider);
    final pinsFilter = ref.watch(mapPinsFilterProvider);
    final pinsAsync = ref.watch(mapPinsProvider(MapPinsQuery(
      territoryId: territoryId,
      filter: pinsFilter,
    )));
    final territoryDetailAsync = ref.watch(territoryDetailProvider(territoryId ?? ''));

    final hasTerritory = territoryId != null && territoryId.isNotEmpty;
    final territoryDetail = territoryDetailAsync.valueOrNull;
    final initialCenter = _initialCenter(geo, pinsAsync.valueOrNull, territoryDetail);
    final initialZoom = _initialZoom(geo, pinsAsync.valueOrNull, territoryDetail);
    if (territoryDetailAsync.hasError && territoryId != null && _detailRetriedFor != territoryId) {
      _detailRetriedFor = territoryId;
      Future<void>.delayed(const Duration(seconds: 2), () {
        if (mounted) ref.invalidate(territoryDetailProvider(territoryId));
      });
    }
    _centerWhenDataArrives(territoryId, geo, pinsAsync.valueOrNull, territoryDetail);

    final isDark = Theme.of(context).brightness == Brightness.dark;
    // Sugestões feitas agora são entidades: só entram quando o filtro mostra tudo.
    final suggested = hasTerritoryId(territoryId) && pinsFilter == MapPinsFilter.all
        ? ref.watch(suggestedPinsProvider(territoryId!))
        : const <MapPin>[];
    final allPins = [
      ...pinsAsync.valueOrNull ?? const <MapPin>[],
      ...suggested.where((p) => !(pinsAsync.valueOrNull ?? const <MapPin>[])
          .any((q) => q.entityId != null && q.entityId == p.entityId)),
    ];
    // Chips do topo (estilo Google Maps): filtram no aparelho, sem nova consulta.
    final category = pinsFilter == MapPinsFilter.all ? ref.watch(mapCategoryFilterProvider) : null;
    final pins = filterPinsByCategory(allPins, category);

    return ArahPage(
      title: l10n.map,
      body: !hasTerritory
          ? ArahPageMessage(
              child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory),
            )
          : Stack(
              children: [
                FlutterMap(
                  // O centro inicial só vale na criação do mapa: recriar quando o território (ou o
                  // seu contorno) chega faz o mapa abrir no lugar certo em vez de onde estava antes.
                  key: ValueKey('map-$territoryId-${territoryDetail != null}'),
                  mapController: _mapController,
                  options: MapOptions(
                    initialCenter: initialCenter,
                    initialZoom: initialZoom,
                    backgroundColor: isDark ? ArahColors.mapBase : context.appColors.surface,
                    interactionOptions: const InteractionOptions(
                      flags: InteractiveFlag.all,
                    ),
                    onPositionChanged: (_, hasGesture) {
                      if (hasGesture) _autoCenter.userMoved();
                    },
                    onTap: (_, point) => _picking
                        ? _onPickedPoint(context, point, territoryId)
                        : _handleMapTap(context, point, pins, territoryId),
                  ),
                  children: [
                    TileLayer(
                      urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
                      userAgentPackageName: AppConstants.mapUserAgentPackage,
                      // Mesmo filtro escuro do MapCanvas do handoff.
                      tileBuilder: isDark
                          ? (context, tile, _) => ArahMapStyle.darken(tile)
                          : null,
                    ),
                    if (isDark) const SizedBox.expand(child: ArahMapVignette()),
                    territoryDetailAsync.when(
                      data: (detail) {
                        if (detail == null) return const SizedBox.shrink();
                        // Key garante que apenas o contorno do território atual seja exibido ao alternar.
                        return KeyedSubtree(
                          key: ValueKey('boundary-$territoryId'),
                          child: _buildTerritoryBoundaryLayer(context, detail),
                        );
                      },
                      loading: () => const SizedBox.shrink(),
                      error: (_, __) => const SizedBox.shrink(),
                    ),
                    if (geo != null)
                      MarkerLayer(
                        markers: [
                          Marker(
                            point: LatLng(geo.latitude, geo.longitude),
                            width: 32,
                            height: 32,
                            child: const Center(child: ArahMapUserDot()),
                          ),
                        ],
                      ),
                    // Observa a câmera: os grupos se refazem ao aproximar e afastar.
                    Builder(builder: (context) => _buildPinsLayer(context, pins)),
                    SimpleAttributionWidget(
                      source: Text(l10n.openStreetMapAttribution),
                    ),
                  ],
                ),
                Positioned(
                  top: ArahSpace.md,
                  left: ArahSpace.lg,
                  right: ArahSpace.lg + ArahSpace.touch + ArahSpace.sm,
                  child: SingleChildScrollView(
                    scrollDirection: Axis.horizontal,
                    child: Row(
                      children: [
                        ArahChip(
                          key: const ValueKey('map-filter-all'),
                          label: l10n.mapFilterAll,
                          active: pinsFilter == MapPinsFilter.all && category == null,
                          onTap: () {
                            ref.read(mapPinsFilterProvider.notifier).state = MapPinsFilter.all;
                            ref.read(mapCategoryFilterProvider.notifier).state = null;
                          },
                        ),
                        for (final style in mapCategoryStyles) ...[
                          const SizedBox(width: ArahSpace.sm),
                          ArahChip(
                            key: ValueKey('map-filter-${style.category.name}'),
                            label: style.label(l10n),
                            symbol: style.symbol,
                            tone: style.tone,
                            symbolColor: style.pinColor,
                            active: category == style.category,
                            onTap: () {
                              ref.read(mapPinsFilterProvider.notifier).state = MapPinsFilter.all;
                              // Tocar no chip ativo volta para "Todos".
                              ref.read(mapCategoryFilterProvider.notifier).state =
                                  category == style.category ? null : style.category;
                            },
                          ),
                        ],
                        const SizedBox(width: ArahSpace.sm),
                        ArahChip(
                          key: const ValueKey('map-filter-water'),
                          label: l10n.mapFilterWaterBodies,
                          symbol: 'water_drop',
                          tone: ArahTone.water,
                          symbolColor: ArahColors.mapWater,
                          active: pinsFilter == MapPinsFilter.waterBodies,
                          onTap: () {
                            ref.read(mapCategoryFilterProvider.notifier).state = null;
                            ref.read(mapPinsFilterProvider.notifier).state = MapPinsFilter.waterBodies;
                          },
                        ),
                      ],
                    ),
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
                            // Escolha da pessoa: os dados que chegarem depois não tiram a câmera daqui.
                            _autoCenter.userMoved();
                            _mapController.move(LatLng(geo.latitude, geo.longitude), _territoryZoom);
                          },
                  ),
                ),
                Positioned(
                  top: ArahSpace.md + ArahSpace.touch + ArahSpace.sm,
                  right: ArahSpace.lg,
                  child: ArahMapControl(
                    symbol: _picking ? 'close' : 'add',
                    tooltip: _picking ? l10n.cancel : l10n.mapSuggestPlace,
                    active: _picking,
                    onPressed: hasTerritoryId(territoryId)
                        ? () => setState(() => _picking = !_picking)
                        : null,
                  ),
                ),
                if (_picking)
                  Positioned(
                    left: ArahSpace.lg,
                    right: ArahSpace.lg,
                    bottom: ArahSpace.lg + ArahSpace.page,
                    child: ArahNotice(
                      symbol: 'place',
                      child: Text(l10n.mapPickHint),
                    ),
                  )
                else
                Positioned(
                  left: ArahSpace.lg,
                  right: ArahSpace.lg,
                  bottom: ArahSpace.lg + ArahSpace.page,
                  child: _MapLegend(
                    territoryName: (territoryDetail?.name.isNotEmpty ?? false)
                        ? territoryDetail!.name
                        : ref.watch(currentTerritoryNameProvider),
                    pointsLabel: pinsAsync.when(
                      data: (_) => pins.length == 1
                          ? l10n.mapPointsOne
                          : l10n.mapPointsCount('${pins.length}'),
                      // Falha ao carregar não é "0 pontos".
                      error: (_, __) => l10n.mapPointsUnavailable,
                      loading: () => '',
                    ),
                  ),
                ),
              ],
            ),
    );
  }

  /// O mapa abre no território escolhido. A posição do usuário só manda quando ele está dentro do
  /// território: antes o mapa abria onde a pessoa estava, longe do território que ela foi ver, sem
  /// contorno nem pontos à vista.
  LatLng _initialCenter(GeoPosition? geo, List<MapPin>? pins, TerritoryDetail? territoryDetail) {
    if (widget.focus != null) return widget.focus!;
    if (territoryDetail != null) {
      if (geo != null && isInsideTerritory(territoryDetail, geo.latitude, geo.longitude)) {
        return LatLng(geo.latitude, geo.longitude);
      }
      return LatLng(territoryDetail.latitude, territoryDetail.longitude);
    }
    if (pins != null && pins.isNotEmpty) {
      final lat = pins.map((p) => p.latitude).reduce((a, b) => a + b) / pins.length;
      final lng = pins.map((p) => p.longitude).reduce((a, b) => a + b) / pins.length;
      return LatLng(lat, lng);
    }
    if (geo != null) return LatLng(geo.latitude, geo.longitude);
    return _defaultCenter;
  }

  Widget _buildTerritoryBoundaryLayer(BuildContext context, TerritoryDetail detail) {
    // Contorno do território como no MapCanvas do handoff.
    const color = ArahColors.canopy;
    const fill = ArahColors.territoryFill;
    if (detail.boundaryPolygon != null && detail.boundaryPolygon!.length >= 3) {
      final points = detail.boundaryPolygon!.map((p) => LatLng(p.lat, p.lng)).toList();
      return PolygonLayer(
        polygons: [
          Polygon(
            points: points,
            color: fill,
            borderStrokeWidth: 2,
            borderColor: color,
          ),
        ],
      );
    }
    if (detail.radiusKm != null && detail.radiusKm! > 0) {
      return CircleLayer(
        circles: [
          CircleMarker(
            point: LatLng(detail.latitude, detail.longitude),
            radius: detail.radiusKm! * 1000,
            useRadiusInMeter: true,
            color: fill,
            borderStrokeWidth: 2,
            borderColor: color,
          ),
        ],
      );
    }
    return const SizedBox.shrink();
  }

  double _initialZoom(GeoPosition? geo, List<MapPin>? pins, TerritoryDetail? territoryDetail) {
    if (widget.focus != null) return 15; // ponto de um alerta: mais perto
    if (territoryDetail != null) return _territoryZoom;
    if (pins != null && pins.isNotEmpty) return _territoryZoom;
    if (geo != null) return _territoryZoom;
    return _defaultZoom;
  }

  static List<MapPinGroup> _groups(MapCamera camera, List<MapPin> pins) => clusterPins(
        pins,
        (pin) => camera.latLngToScreenOffset(LatLng(pin.latitude, pin.longitude)),
        zoom: camera.zoom,
      );

  Widget _buildPinsLayer(BuildContext context, List<MapPin> pins) {
    final l10n = AppLocalizations.of(context)!;
    return MarkerLayer(
      markers: _groups(MapCamera.of(context), pins).map((group) {
        if (group.isCluster) {
          return Marker(
            point: LatLng(group.latitude, group.longitude),
            width: _clusterSize,
            height: _clusterSize,
            child: _ClusterMarker(
              count: group.pins.length,
              label: l10n.mapClusterLabel('${group.pins.length}'),
            ),
          );
        }
        final pin = group.pins.single;
        final visualType = pin.visualType;
        return Marker(
          point: LatLng(pin.latitude, pin.longitude),
          width: _pinSize,
          height: _pinSize,
          // A ponta da gota fica no ponto; o toque é tratado no nível do mapa
          // (MapOptions.onTap), mais confiável na web.
          alignment: Alignment.topCenter,
          child: ArahMapPinMarker(
            symbol: mapPinSymbol(visualType),
            color: AppDesignTokens.pinColorForType(visualType),
          ),
        );
      }).toList(),
    );
  }

  /// Distância máxima (px) entre o toque e o pin para considerar um acerto.
  /// Generosa o suficiente para toques de dedo próximos ao marcador.
  static const double _pinTapTolerancePx = 48;

  /// Lado do pin em gota (`ArahMapPinMarker`).
  static const double _pinSize = 34;

  /// Lado do círculo do grupo.
  static const double _clusterSize = 42;

  /// Trata o toque no mapa: localiza o pin mais próximo (em pixels) do ponto
  /// tocado e, se dentro da tolerância, abre a folha de detalhes.
  void _handleMapTap(
    BuildContext context,
    LatLng tapPoint,
    List<MapPin>? pins,
    String? territoryId,
  ) {
    if (pins == null || pins.isEmpty) return;
    final camera = _mapController.camera;
    final tapPx = camera.latLngToScreenOffset(tapPoint);

    MapPin? nearest;
    MapPinGroup? nearestCluster;
    double nearestDistance = double.infinity;
    for (final group in _groups(camera, pins)) {
      if (group.isCluster) {
        final at = camera.latLngToScreenOffset(LatLng(group.latitude, group.longitude));
        final distance = (at - tapPx).distance;
        if (distance < nearestDistance) {
          nearestDistance = distance;
          nearestCluster = group;
          nearest = null;
        }
        continue;
      }
      final pin = group.pins.single;
      // O pin é desenhado acima do ponto (Alignment.topCenter): mede até o
      // centro da gota, não até a coordenada.
      final pinPx = camera.latLngToScreenOffset(LatLng(pin.latitude, pin.longitude)) -
          const Offset(0, _pinSize / 2);
      final dx = pinPx.dx - tapPx.dx;
      final dy = pinPx.dy - tapPx.dy;
      final distance = math.sqrt(dx * dx + dy * dy);
      if (distance < nearestDistance) {
        nearestDistance = distance;
        nearest = pin;
        nearestCluster = null;
      }
    }

    if (nearestCluster != null && nearestDistance <= _pinTapTolerancePx) {
      _autoCenter.userMoved();
      _mapController.move(
        LatLng(nearestCluster.latitude, nearestCluster.longitude),
        math.min(camera.zoom + 2, kClusterMaxZoom),
      );
      return;
    }
    if (nearest != null && nearestDistance <= _pinTapTolerancePx) {
      _onPinTap(context, nearest, territoryId);
    }
  }

  void _onPinTap(BuildContext context, MapPin pin, String? territoryId) {
    final l10n = AppLocalizations.of(context)!;
    final target = mapPinDeepLink(pin, territoryId: territoryId);
    final hasTarget = target != null;
    final color = AppDesignTokens.pinColorForType(pin.visualType);
    final showsDetails = pin.pinType.toLowerCase() == 'entity' && pin.entityId != null && territoryId != null;
    showModalBottomSheet(
      context: context,
      // Com foto e descrição a folha pode passar da metade da tela: rola.
      isScrollControlled: showsDetails,
      builder: (ctx) => SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.fromLTRB(
              ArahSpace.lg, ArahSpace.lg, ArahSpace.lg, ArahSpace.lg),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  SizedBox.square(
                    dimension: ArahSpace.touch,
                    child: DecoratedBox(
                      decoration: BoxDecoration(
                        color: color.withValues(alpha: 0.13),
                        borderRadius: BorderRadius.circular(ArahRadius.icon),
                      ),
                      child: Center(
                        child: ArahMaterialSymbol(
                          mapPinSymbol(pin.visualType),
                          size: 23,
                          color: color,
                          fill: 1,
                        ),
                      ),
                    ),
                  ),
                  const SizedBox(width: ArahSpace.md),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          pin.title.isNotEmpty ? pin.title : l10n.mapPin,
                          style: ctx.type.name,
                        ),
                        const SizedBox(height: ArahSpace.xxs),
                        Text(_subtitleForPinType(ctx, pin), style: ctx.type.bodySm),
                      ],
                    ),
                  ),
                ],
              ),
              if (showsDetails)
                MapPlaceDetailsView(territoryId: territoryId, entityId: pin.entityId!),
              if (showsDetails)
                PlaceStoreBadge(territoryId: territoryId, entityId: pin.entityId!, placeName: pin.title),
              if (_canConfirm(pin) && territoryId != null) ...[
                const SizedBox(height: ArahSpace.lg),
                ArahButton(
                  label: l10n.mapConfirmPlace,
                  symbol: 'check',
                  kind: ArahButtonKind.secondary,
                  expand: true,
                  onPressed: () async {
                    Navigator.pop(ctx);
                    await _confirmPlace(context, pin, territoryId);
                  },
                ),
              ],
              const SizedBox(height: ArahSpace.lg),
              ArahButton(
                label: hasTarget ? l10n.viewDetails : l10n.close,
                kind: hasTarget ? ArahButtonKind.primary : ArahButtonKind.dark,
                onPressed: () {
                  Navigator.pop(ctx);
                  if (target != null) {
                    _navigateToPinTarget(context, target);
                  }
                },
                expand: true,
              ),
            ],
          ),
        ),
      ),
    );
  }

  /// Lugar sugerido (ainda não validado) pode ser confirmado por moradores.
  static bool _canConfirm(MapPin pin) =>
      pin.pinType.toLowerCase() == 'entity' &&
      pin.entityId != null &&
      (pin.status ?? '').toUpperCase() == 'SUGGESTED';

  Future<void> _confirmPlace(BuildContext context, MapPin pin, String territoryId) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      await ref
          .read(mapRepositoryProvider)
          .confirmPlace(territoryId: territoryId, entityId: pin.entityId!);
      if (context.mounted) showSuccessSnackBar(context, l10n.mapPlaceConfirmed);
    } catch (e) {
      if (!context.mounted) return;
      final server = e is ApiException ? e.serverError ?? '' : '';
      showErrorSnackBar(
        context,
        server.contains('residents') ? l10n.mapConfirmResidentsOnly : l10n.mapConfirmError,
      );
    }
  }

  Future<void> _onPickedPoint(BuildContext context, LatLng point, String territoryId) async {
    final territory = ref.read(territoryDetailProvider(territoryId)).valueOrNull;
    if (territory != null && !isInsideTerritory(territory, point.latitude, point.longitude)) {
      // Continua escolhendo: o ponto precisa cair dentro do contorno.
      showErrorSnackBar(context, AppLocalizations.of(context)!.mapPickOutside);
      return;
    }
    setState(() => _picking = false);
    final created = await showModalBottomSheet<MapPin>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => SuggestPlaceSheet(territoryId: territoryId, point: point),
    );
    if (created == null || !mounted) return;
    final notifier = ref.read(suggestedPinsProvider(territoryId).notifier);
    notifier.state = [...notifier.state, created];
    if (context.mounted) {
      showSuccessSnackBar(context, AppLocalizations.of(context)!.mapPlaceSuggested);
    }
  }

  /// Navega para a rota de detalhe correspondente ao pin (deep-link).
  void _navigateToPinTarget(BuildContext context, String route) {
    if (route == '/home') {
      // Não há rota de detalhe de post; seleciona a aba do feed e volta ao shell.
      ref.read(mainShellTabProvider.notifier).state = 0;
      context.go('/home');
    } else {
      context.push(route);
    }
  }

  String _subtitleForPinType(BuildContext context, MapPin pin) {
    final l10n = AppLocalizations.of(context)!;
    switch (pin.pinType.toLowerCase()) {
      case 'entity':
        return mapEntitySubtitle(l10n, pin);
      case 'post':
        return l10n.mapPost;
      case 'event':
        return l10n.mapEvent;
      case 'project':
        return l10n.mapProject;
      case 'asset':
        final subtype = pin.assetSubtype?.trim().toLowerCase();
        final type = pin.assetType?.trim().toLowerCase();
        final kind =
            (subtype != null && kWaterBodySubtypeValues.contains(subtype))
                ? subtype
                : (type != null && kWaterBodySubtypeValues.contains(type)
                    ? type
                    : null);
        if (kind != null) {
          return l10n.mapWaterBodyPin(_waterKindLabel(l10n, kind));
        }
        return l10n.mapAsset;
      case 'alert':
        return l10n.mapAlert;
      default:
        return l10n.mapPin;
    }
  }
}

String _waterKindLabel(AppLocalizations l10n, String kind) {
  switch (kind.toLowerCase()) {
    case 'river':
      return l10n.waterBodyRiver;
    case 'stream':
      return l10n.waterBodyStream;
    case 'spring':
      return l10n.waterBodySpring;
    case 'waterfall':
      return l10n.waterBodyWaterfall;
    case 'well':
      return l10n.waterBodyWell;
    case 'potable_water':
      return l10n.waterBodyPotableWater;
    default:
      return l10n.mapFilterWaterBodies;
  }
}

/// Vários pontos juntos: neutro, para a cor continuar dizendo o tipo só no ponto individual.
class _ClusterMarker extends StatelessWidget {
  const _ClusterMarker({required this.count, required this.label});

  final int count;
  final String label;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: label,
      excludeSemantics: true,
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: ArahColors.cardHi,
          shape: BoxShape.circle,
          border: Border.all(color: ArahColors.fg2, width: 1.5),
        ),
        child: Center(child: Text(count > 99 ? '99+' : '$count', style: ArahType.name)),
      ),
    );
  }
}

/// Ícone (Material Symbols) do pin por tipo, no estilo do handoff.
String mapPinSymbol(String type) {
  switch (type.toLowerCase()) {
    case 'post':
      return 'article';
    case 'event':
      return 'event';
    case 'project':
      return 'handshake';
    case 'asset':
      return 'inventory_2';
    case 'media':
      return 'image';
    case 'alert':
      return 'warning';
    case 'viewpoint':
    case 'peak':
      return 'landscape';
    case 'beach':
      return 'beach_access';
    case 'nature':
      return 'eco';
    case 'park':
      return 'park';
    case 'camping':
      return 'camping';
    case 'lodging':
      return 'bedroom_parent';
    case 'food':
      return 'lunch_dining';
    case 'shop':
      return 'shopping_basket';
    case 'health':
      return 'volunteer_activism';
    case 'school':
      return 'school';
    case 'worship':
      return 'church';
    case 'government':
      return 'account_balance';
    case 'bank':
      return 'payments';
    case 'fuel':
      return 'directions_car';
    case 'attraction':
      return 'star';
    case 'sport':
      return 'emoji_events';
    case 'service':
      return 'storefront';
    case 'river':
    case 'stream':
    case 'spring':
    case 'waterfall':
    case 'well':
    case 'potable_water':
      return 'water_drop';
    default:
      return 'place';
  }
}

/// Resumo do território no pé do mapa: nome, quantos pontos e a legenda.
class _MapLegend extends StatelessWidget {
  const _MapLegend({required this.territoryName, required this.pointsLabel});

  final String? territoryName;

  /// "6 pontos", "Pontos indisponíveis" ou vazio enquanto carrega.
  final String pointsLabel;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final items = <(String, String, String)>[
      ('entity', 'place', l10n.mapLegendPlaces),
      ('river', 'water_drop', l10n.mapLegendWater),
      ('event', 'event', l10n.mapLegendEvents),
      ('alert', 'warning', l10n.mapLegendAlerts),
      ('post', 'article', l10n.mapLegendPosts),
      ('project', 'handshake', l10n.mapFilterProjects),
    ];
    return ArahMapGlass(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              const ArahMaterialSymbol('eco', size: 18, color: ArahColors.canopy, fill: 1),
              const SizedBox(width: ArahSpace.sm),
              Expanded(
                child: Text(
                  territoryName ?? l10n.map,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: ArahType.name,
                ),
              ),
              Text(pointsLabel, style: ArahType.small),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          Wrap(
            spacing: ArahSpace.md,
            runSpacing: ArahSpace.sm,
            children: [
              for (final (type, symbol, label) in items)
                Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    ArahMaterialSymbol(
                      symbol,
                      size: 16,
                      color: AppDesignTokens.pinColorForType(type),
                      fill: 1,
                    ),
                    const SizedBox(width: ArahSpace.xs),
                    Text(label, style: ArahType.bodySm),
                  ],
                ),
            ],
          ),
        ],
      ),
    );
  }
}


bool hasTerritoryId(String? id) => id != null && id.isNotEmpty;

/// Rótulo da categoria de lugar no idioma do app.
String placeCategoryLabel(AppLocalizations l10n, String category) =>
    switch (category) {
      'estabelecimento' => l10n.placeCategoryBusiness,
      'órgão do governo' => l10n.placeCategoryGovernment,
      'espaço público' => l10n.placeCategoryPublic,
      'espaço natural' => l10n.placeCategoryNature,
      _ => category,
    };

/// Sugerir um lugar no ponto tocado: nome e categoria. Devolve o pin criado.
class SuggestPlaceSheet extends ConsumerStatefulWidget {
  const SuggestPlaceSheet({super.key, required this.territoryId, required this.point});

  final String territoryId;
  final LatLng point;

  @override
  ConsumerState<SuggestPlaceSheet> createState() => _SuggestPlaceSheetState();
}

class _SuggestPlaceSheetState extends ConsumerState<SuggestPlaceSheet> {
  final _name = TextEditingController();
  String _category = kPlaceCategories.first;
  bool _sending = false;

  @override
  void dispose() {
    _name.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      final pin = await ref.read(mapRepositoryProvider).suggestPlace(
            territoryId: widget.territoryId,
            name: _name.text,
            category: _category,
            latitude: widget.point.latitude,
            longitude: widget.point.longitude,
          );
      if (mounted) Navigator.of(context).pop(pin);
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.mapSuggestError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.mapSuggestPlace, style: context.type.displaySm),
          const SizedBox(height: ArahSpace.xs),
          Text(l10n.mapSuggestHint, style: context.type.bodySm),
          const SizedBox(height: ArahSpace.lg),
          TextField(
            controller: _name,
            enabled: !_sending,
            maxLength: 120,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(labelText: l10n.mapPlaceName, counterText: ''),
            onChanged: (_) => setState(() {}),
          ),
          const SizedBox(height: ArahSpace.md),
          Wrap(
            spacing: ArahSpace.sm,
            runSpacing: ArahSpace.sm,
            children: [
              for (final category in kPlaceCategories)
                ArahChip(
                  label: placeCategoryLabel(l10n, category),
                  active: _category == category,
                  onTap: _sending ? null : () => setState(() => _category = category),
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.lg),
          ArahButton(
            label: l10n.mapSendSuggestion,
            symbol: 'place',
            expand: true,
            loading: _sending,
            onPressed: _name.text.trim().isEmpty || _sending ? null : _send,
          ),
        ],
      ),
    );
  }
}
