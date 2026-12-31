import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';
import 'package:latlong2/latlong.dart';

import '../../../core/config/constants.dart';
import '../../../core/design_system.dart';
import '../../../core/widgets/arah_map_canvas.dart';
import '../../../l10n/app_localizations.dart';
import '../data/stay.dart';

/// De onde vêm as imagens do mapa; nulo usa a rede. Os testes trocam por imagens locais.
final stayTileProvider = Provider<TileProvider?>((ref) => null);

/// Sem girar: a área visível do mapa é a área da busca, e girado ela ficaria maior que a tela.
const stayMapGestures = InteractionOptions(flags: InteractiveFlag.all & ~InteractiveFlag.rotate);

Color stayMapBackground(BuildContext context) =>
    Theme.of(context).brightness == Brightness.dark ? ArahColors.mapBase : context.appColors.surface;

/// Fundo dos mapas de hospedagem, igual ao mapa do território.
class StayTiles extends ConsumerWidget {
  const StayTiles({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    return TileLayer(
      urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
      userAgentPackageName: AppConstants.mapUserAgentPackage,
      tileProvider: ref.watch(stayTileProvider),
      tileBuilder: isDark ? (context, tile, _) => ArahMapStyle.darken(tile) : null,
    );
  }
}

/// Atribuição visível, como pede a política de uso dos mapas do OpenStreetMap.
class StayMapAttribution extends StatelessWidget {
  const StayMapAttribution({super.key});

  @override
  Widget build(BuildContext context) => Align(
        alignment: Alignment.bottomRight,
        child: ColoredBox(
          color: context.appColors.surface.withValues(alpha: 0.8),
          child: Padding(
            padding: const EdgeInsets.all(3),
            // Com letra grande num mapa pequeno, o texto é cortado em vez de estourar a linha.
            child: Text(
              AppLocalizations.of(context)!.openStreetMapAttribution,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: context.type.caption,
            ),
          ),
        ),
      );
}

/// A região aproximada, em metros de verdade no mapa.
CircleLayer stayRegionLayer(LatLng center, int radiusMeters) => CircleLayer(
      circles: [
        CircleMarker(
          point: center,
          radius: radiusMeters.toDouble(),
          useRadiusInMeter: true,
          color: ArahColors.canopy.withValues(alpha: 0.18),
          borderColor: ArahColors.canopy,
          borderStrokeWidth: 2,
        ),
      ],
    );

/// Aproximação em que um círculo de [radiusMeters] ocupa pouco mais da metade de [height].
double stayZoomFor(double latitude, int radiusMeters, double height) {
  final metersPerPixel = radiusMeters * 2 / (height * 0.6);
  final zoom = math.log(156543.03 * math.cos(latitude * math.pi / 180) / metersPerPixel) / math.ln2;
  return zoom.clamp(9.0, 17.0).toDouble();
}

/// "500 m" ou "1,2 km".
String stayRadiusText(BuildContext context, int meters) {
  if (meters < 1000) return '$meters m';
  final locale = Localizations.localeOf(context).toLanguageTag();
  return '${NumberFormat('0.#', locale).format(meters / 1000)} km';
}

/// Mapa pequeno e parado: o pino no ponto exato, ou só a região para quem ainda não pode ver o ponto.
class StayLocationMap extends StatelessWidget {
  const StayLocationMap({super.key, required this.location, this.height = 170, this.symbol = 'cottage'});

  final StayLocation location;
  final double height;

  /// O desenho do pino, quando o ponto é exato.
  final String symbol;

  @override
  Widget build(BuildContext context) {
    final center = LatLng(location.latitude, location.longitude);
    return IgnorePointer(
      child: ClipRRect(
        borderRadius: BorderRadius.circular(ArahRadius.tile),
        child: SizedBox(
          height: height,
          child: FlutterMap(
            // O centro só vale na criação: outro lugar, outro mapa.
            key: ValueKey('${location.latitude},${location.longitude},${location.radiusMeters}'),
            options: MapOptions(
              initialCenter: center,
              initialZoom: location.isExact ? 15 : stayZoomFor(location.latitude, location.radiusMeters, height),
              backgroundColor: stayMapBackground(context),
              interactionOptions: const InteractionOptions(flags: InteractiveFlag.none),
            ),
            children: [
              const StayTiles(),
              if (location.isExact)
                MarkerLayer(
                  markers: [
                    Marker(
                      point: center,
                      width: 34,
                      height: 34,
                      alignment: Alignment.topCenter,
                      child: ArahMapPinMarker(symbol: symbol, color: ArahColors.canopy),
                    ),
                  ],
                )
              else
                stayRegionLayer(center, location.radiusMeters),
              const StayMapAttribution(),
            ],
          ),
        ),
      ),
    );
  }
}
