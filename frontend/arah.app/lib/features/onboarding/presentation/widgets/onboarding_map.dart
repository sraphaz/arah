import 'package:flutter/material.dart';

import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/theme/handoff_paint.dart';
import '../../../../core/widgets/arah_map_canvas.dart';

/// Altura do mapa na tela de onboarding (handoff: `MapCanvas height={180}`).
const double _onboardingMapHeight = 180.0;

/// Pins de exemplo do preview: o handoff mostra as 3 primeiras entidades do
/// território antes de a pessoa entrar nele.
const _previewPins = [
  ArahMapPin(x: 38, y: 38, icon: 'storefront', color: AppDesignTokens.primary),
  ArahMapPin(x: 60, y: 30, icon: 'event', color: AppDesignTokens.link),
  ArahMapPin(x: 30, y: 62, icon: 'warning', color: AppDesignTokens.warning),
];

/// Preview do território no onboarding: tiles OSM reais com o estilo escuro do
/// handoff, contorno do território e posição da pessoa.
class OnboardingMap extends StatelessWidget {
  const OnboardingMap({
    super.key,
    required this.centerLat,
    required this.centerLng,
    required this.showUserMarker,
    this.displayedTerritoryId,
  });

  final double centerLat;
  final double centerLng;
  final bool showUserMarker;

  /// ID do território exibido (seleção do usuário ou mais próximo).
  final String? displayedTerritoryId;

  @override
  Widget build(BuildContext context) {
    return Container(
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: HandoffSurface.line),
      ),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(17),
        child: ArahMapCanvas(
          height: _onboardingMapHeight,
          latitude: centerLat,
          longitude: centerLng,
          showUser: showUserMarker,
          pins: _previewPins,
        ),
      ),
    );
  }
}
