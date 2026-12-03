import 'package:flutter/material.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/theme/handoff_paint.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../l10n/app_localizations.dart';

/// Card de localização do onboarding (handoff: `OnboardingScreen`).
/// Com localização: ícone + "Localização ativa" + coordenadas privadas.
/// Sem localização: botão para pedir acesso.
class OnboardingLocationCard extends StatelessWidget {
  const OnboardingLocationCard({
    super.key,
    required this.hasGeo,
    required this.latitude,
    required this.longitude,
    required this.requestingLocation,
    required this.completing,
    required this.onRequestLocation,
  });

  final bool hasGeo;
  final double? latitude;
  final double? longitude;
  final bool requestingLocation;
  final bool completing;
  final Future<void> Function() onRequestLocation;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    if (!hasGeo) {
      return HandoffCard(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            OutlinedButton.icon(
              onPressed: completing || requestingLocation
                  ? null
                  : () async => onRequestLocation(),
              icon: requestingLocation
                  ? const SizedBox(
                      width: 20,
                      height: 20,
                      child: CircularProgressIndicator(
                        strokeWidth: 2,
                        color: AppDesignTokens.primary,
                      ),
                    )
                  : const ArahMaterialSymbol(
                      'location_on',
                      size: 20,
                      color: AppDesignTokens.primary,
                    ),
              label: Text(
                requestingLocation
                    ? l10n.onboardingGettingLocation
                    : l10n.useMyLocation,
              ),
            ),
            const SizedBox(height: AppConstants.spacingSm),
            Text(
              l10n.onboardingAllowLocationToCenter,
              style: hSans(12, color: AppDesignTokens.onSurfaceMuted),
            ),
          ],
        ),
      );
    }

    final coords = latitude != null && longitude != null
        ? l10n.onboardingCoordsPrivate(
            '${latitude!.toStringAsFixed(3)}, ${longitude!.toStringAsFixed(3)}')
        : l10n.onboardingLocationPrivacy;
    return HandoffCard(
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
      child: Row(
        children: [
          const ArahMaterialSymbol(
            'my_location',
            size: 20,
            color: AppDesignTokens.primary,
            fill: 1,
          ),
          const SizedBox(width: 11),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  l10n.onboardingLocationEnabled,
                  style: hSans(13.5, weight: FontWeight.w600, color: AppDesignTokens.onSurface),
                ),
                const SizedBox(height: 1),
                Text(
                  coords,
                  style: hSans(11.5, color: AppDesignTokens.onSurfaceSubtle),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
