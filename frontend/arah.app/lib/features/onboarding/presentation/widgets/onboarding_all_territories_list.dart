import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/widgets/handoff_button.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../territories/presentation/providers/territories_list_provider.dart';
import '../../data/models/onboarding_models.dart';
import 'onboarding_territory_card.dart';

/// Lista de todos os territórios ativos, para quem não deu (ou não pode dar) a localização.
/// Sem ela, o onboarding sem GPS não tinha como escolher território.
class OnboardingAllTerritoriesList extends ConsumerWidget {
  const OnboardingAllTerritoriesList({
    super.key,
    required this.selectedTerritoryId,
    required this.completing,
    required this.onSelectTerritory,
    required this.onCompleteWith,
  });

  final String? selectedTerritoryId;
  final bool completing;
  final void Function(TerritorySuggestion) onSelectTerritory;
  final void Function(TerritorySuggestion) onCompleteWith;

  static TerritorySuggestion _asSuggestion(TerritoryItem t) => TerritorySuggestion(
        id: t.id,
        name: t.name,
        description: t.description,
        distanceKm: 0,
        latitude: 0,
        longitude: 0,
      );

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoriesAsync = ref.watch(territoriesListProvider);
    final territories = territoriesAsync.valueOrNull ?? const <TerritoryItem>[];
    TerritoryItem? selected;
    for (final t in territories) {
      if (t.id == selectedTerritoryId) selected = t;
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.onboardingAllTerritoriesTitle.toUpperCase(), style: ArahType.eyebrow),
        const SizedBox(height: 10),
        if (territoriesAsync.isLoading)
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 12),
            child: Text(l10n.onboardingLoadingTerritories, style: ArahType.small),
          )
        else if (territoriesAsync.hasError)
          TextButton(
            onPressed: () => ref.invalidate(territoriesListProvider),
            child: Text(l10n.tryAgain),
          )
        else
          for (final t in territories)
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: OnboardingTerritoryCard(
                name: t.name,
                subtitle: t.region ?? t.description ?? '',
                isSelected: t.id == selectedTerritoryId,
                onTap: completing ? null : () => onSelectTerritory(_asSuggestion(t)),
              ),
            ),
        const SizedBox(height: 12),
        HandoffButton(
          label: selected != null ? l10n.onboardingContinueWith(selected.name) : l10n.continueButton,
          icon: 'arrow_forward',
          kind: HandoffButtonKind.primary,
          size: HandoffButtonSize.lg,
          full: true,
          onPressed: selected != null && !completing ? () => onCompleteWith(_asSuggestion(selected!)) : null,
        ),
      ],
    );
  }
}
