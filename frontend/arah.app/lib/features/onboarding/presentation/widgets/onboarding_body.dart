import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/onboarding_models.dart';
import 'onboarding_all_territories_list.dart';
import 'onboarding_continue_button.dart';
import 'onboarding_location_card.dart';
import 'onboarding_map.dart';
import 'onboarding_suggested_list.dart';

/// Centro padrão do mapa quando ainda não há localização (Camburi).
const double _defaultCenterLat = -23.76281;
const double _defaultCenterLng = -45.63691;
const double _screenHorizontalPadding = 18.0;

/// Corpo rolável do onboarding: localização → mapa → botão Continuar → lista de
/// territórios próximos. Recebe estado e callbacks do [OnboardingScreen]; não guarda estado.
class OnboardingBody extends StatelessWidget {
  const OnboardingBody({
    super.key,
    required this.latitude,
    required this.longitude,
    required this.suggestedAsync,
    required this.nearestSuggestion,
    required this.selectedTerritoryId,
    required this.provisionedTerritory,
    required this.completing,
    required this.requestingLocation,
    required this.onRequestLocation,
    required this.onCompleteWith,
    required this.onSelectTerritory,
    required this.onTerritoryProvisioned,
  });

  /// Latitude/longitude atuais; null quando ainda não há localização.
  final double? latitude;
  final double? longitude;
  final AsyncValue<List<TerritorySuggestion>> suggestedAsync;
  final TerritorySuggestion? nearestSuggestion;
  final String? selectedTerritoryId;
  final TerritorySuggestion? provisionedTerritory;
  final bool completing;
  final bool requestingLocation;
  final Future<void> Function() onRequestLocation;
  final void Function(TerritorySuggestion) onCompleteWith;
  final void Function(TerritorySuggestion) onSelectTerritory;
  final void Function(TerritorySuggestion) onTerritoryProvisioned;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final hasGeo = latitude != null && longitude != null;

    return SingleChildScrollView(
      padding: const EdgeInsets.fromLTRB(
        _screenHorizontalPadding,
        0,
        _screenHorizontalPadding,
        16,
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          // h1: margin 4px 0 6px; Sora 700 25, letter-spacing -0.5.
          const SizedBox(height: 4),
          Text(
            l10n.onboardingTitle,
            style: ArahType.hero,
          ),
          const SizedBox(height: 6),
          Text(
            l10n.onboardingDescription,
            style: ArahType.body.copyWith(color: AppDesignTokens.onSurfaceMuted),
          ),
          const SizedBox(height: 16),
          OnboardingLocationCard(
            hasGeo: hasGeo,
            latitude: latitude,
            longitude: longitude,
            requestingLocation: requestingLocation,
            completing: completing,
            onRequestLocation: onRequestLocation,
          ),
          const SizedBox(height: 14),
          OnboardingMap(
            centerLat: hasGeo ? latitude! : _defaultCenterLat,
            centerLng: hasGeo ? longitude! : _defaultCenterLng,
            showUserMarker: hasGeo,
            displayedTerritoryId: selectedTerritoryId ?? nearestSuggestion?.id,
          ),
          const SizedBox(height: 16),
          if (hasGeo) ...[
            // Eyebrow: Geist 600 11, letter-spacing 1.4, maiúsculas.
            Text(
              l10n.onboardingNearbyTitle.toUpperCase(),
              style: ArahType.eyebrow,
            ),
            const SizedBox(height: 10),
            OnboardingSuggestedList(
              latitude: latitude!,
              longitude: longitude!,
              selectedTerritoryId: selectedTerritoryId,
              provisionedTerritory: provisionedTerritory,
              onSelectTerritory: onSelectTerritory,
              onTerritoryProvisioned: onTerritoryProvisioned,
              completing: completing,
            ),
            const SizedBox(height: 18),
            Text(
              l10n.onboardingVisitorOnContinue,
              style: ArahType.small.copyWith(height: 1.5),
            ),
            const SizedBox(height: 12),
            OnboardingContinueButton(
              suggestedAsync: suggestedAsync,
              nearestSuggestion: nearestSuggestion,
              selectedTerritoryId: selectedTerritoryId,
              provisionedTerritory: provisionedTerritory,
              completing: completing,
              onCompleteWith: onCompleteWith,
              l10n: l10n,
            ),
            if (provisionedTerritory?.isPending == true) ...[
              const SizedBox(height: AppConstants.spacingSm),
              Text(
                l10n.onboardingPendingTerritoryHint,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: Theme.of(context).colorScheme.tertiary,
                    ),
              ),
            ],
            const SizedBox(height: AppConstants.spacingLg),
          ] else ...[
            Padding(
              padding: const EdgeInsets.only(bottom: AppConstants.spacingMd),
              child: Text(
                l10n.enableLocationHint,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: Theme.of(context).colorScheme.onSurfaceVariant,
                    ),
              ),
            ),
            // Sem localização (negada, indisponível ou ainda não dada) a pessoa escolhe na lista.
            OnboardingAllTerritoriesList(
              selectedTerritoryId: selectedTerritoryId,
              completing: completing,
              onSelectTerritory: onSelectTerritory,
              onCompleteWith: onCompleteWith,
            ),
            const SizedBox(height: AppConstants.spacingLg),
          ],
        ],
      ),
    );
  }
}
