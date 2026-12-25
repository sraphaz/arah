import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:latlong2/latlong.dart';

import '../../../core/design_system.dart';
import '../../../core/geo/geo_location_provider.dart';
import '../../../core/widgets/arah_map_canvas.dart';
import '../../../l10n/app_localizations.dart';
import '../../territories/presentation/providers/territories_list_provider.dart';
import '../data/stay.dart';
import 'stay_map.dart';

/// Abre o mapa para quem hospeda marcar o lugar e escolher o tamanho da região que os outros veem.
Future<StayLocation?> pickStayPlace(BuildContext context, {required String territoryId, StayLocation? initial}) =>
    Navigator.of(context, rootNavigator: true).push<StayLocation>(
      MaterialPageRoute(
        fullscreenDialog: true,
        builder: (_) => StayPlacePicker(territoryId: territoryId, initial: initial),
      ),
    );

/// O pino fica parado no meio da tela e o mapa anda por baixo dele.
class StayPlacePicker extends ConsumerStatefulWidget {
  const StayPlacePicker({super.key, required this.territoryId, this.initial});

  final String territoryId;
  final StayLocation? initial;

  @override
  ConsumerState<StayPlacePicker> createState() => _StayPlacePickerState();
}

class _StayPlacePickerState extends ConsumerState<StayPlacePicker> {
  final _controller = MapController();
  late int _radius = widget.initial?.radiusMeters ?? StayLocation.defaultRadius;
  late LatLng? _center = widget.initial == null ? null : LatLng(widget.initial!.latitude, widget.initial!.longitude);

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  void _use(LatLng center) => Navigator.of(context).pop(
        StayLocation(latitude: center.latitude, longitude: center.longitude, radiusMeters: _radius, isExact: true),
      );

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territory = ref.watch(territoryDetailProvider(widget.territoryId));
    final detail = territory.valueOrNull;
    final center = _center ?? (detail == null ? null : LatLng(detail.latitude, detail.longitude));
    final Widget body;
    if (center != null) {
      body = _map(context, center);
    } else if (territory.isLoading) {
      body = const Center(child: CircularProgressIndicator());
    } else {
      body = ArahPageMessage(
        child: ArahErrorState(
          message: l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(territoryDetailProvider(widget.territoryId)),
        ),
      );
    }
    return ArahPage(title: l10n.stayPickTitle, body: body);
  }

  Widget _map(BuildContext context, LatLng center) {
    final l10n = AppLocalizations.of(context)!;
    final geo = ref.watch(geoLocationStateProvider);
    final radiusText = stayRadiusText(context, _radius);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Expanded(
          child: Stack(
            children: [
              FlutterMap(
                mapController: _controller,
                options: MapOptions(
                  initialCenter: center,
                  initialZoom: 15,
                  minZoom: 4,
                  maxZoom: 18,
                  backgroundColor: stayMapBackground(context),
                  interactionOptions: stayMapGestures,
                  onPositionChanged: (camera, _) => setState(() => _center = camera.center),
                ),
                children: [
                  const StayTiles(),
                  stayRegionLayer(center, _radius),
                  const StayMapAttribution(),
                ],
              ),
              // A ponta do pino no meio exato do mapa.
              const IgnorePointer(
                child: Center(
                  child: Padding(
                    padding: EdgeInsets.only(bottom: 48),
                    child: ArahMapPinMarker(symbol: 'cottage', color: ArahColors.canopy),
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
                  onPressed: geo == null ? null : () => _controller.move(LatLng(geo.latitude, geo.longitude), 16),
                ),
              ),
            ],
          ),
        ),
        SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsets.all(ArahSpace.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.stayPickHint, style: context.type.body),
                const SizedBox(height: ArahSpace.md),
                Text(l10n.stayRadiusLabel(radiusText), style: context.type.cardTitle),
                Slider(
                  value: _radius.toDouble(),
                  min: StayLocation.minRadius.toDouble(),
                  max: StayLocation.maxRadius.toDouble(),
                  divisions: (StayLocation.maxRadius - StayLocation.minRadius) ~/ 100,
                  label: radiusText,
                  semanticFormatterCallback: (v) => stayRadiusText(context, v.round()),
                  onChanged: (v) => setState(() => _radius = v.round()),
                ),
                Text(l10n.stayRadiusHint, style: context.type.caption),
                const SizedBox(height: ArahSpace.md),
                ArahButton(label: l10n.stayUsePoint, symbol: 'check', expand: true, onPressed: () => _use(center)),
              ],
            ),
          ),
        ),
      ],
    );
  }
}
