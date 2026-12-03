import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/widgets/handoff_button.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/onboarding_models.dart';

/// Botão Continuar: usa o território selecionado na lista (ou o mais próximo). Só completa ao tocar aqui.
class OnboardingContinueButton extends StatelessWidget {
  const OnboardingContinueButton({
    super.key,
    required this.suggestedAsync,
    required this.nearestSuggestion,
    required this.selectedTerritoryId,
    required this.provisionedTerritory,
    required this.completing,
    required this.onCompleteWith,
    required this.l10n,
  });

  final AsyncValue<List<TerritorySuggestion>> suggestedAsync;
  final TerritorySuggestion? nearestSuggestion;
  final String? selectedTerritoryId;
  final TerritorySuggestion? provisionedTerritory;
  final bool completing;
  final void Function(TerritorySuggestion) onCompleteWith;
  final AppLocalizations l10n;

  @override
  Widget build(BuildContext context) {
    final isLoading = suggestedAsync.isLoading;
    final list = suggestedAsync.valueOrNull ?? [];
    TerritorySuggestion? effective = nearestSuggestion;
    if (selectedTerritoryId != null) {
      for (final t in list) {
        if (t.id == selectedTerritoryId) {
          effective = t;
          break;
        }
      }
      if (effective == null || effective.id != selectedTerritoryId) {
        effective = provisionedTerritory?.id == selectedTerritoryId
            ? provisionedTerritory
            : effective;
      }
    }
    final canContinue = effective != null &&
        !completing &&
        !isLoading &&
        !suggestedAsync.hasError;

    final label = isLoading
        ? l10n.onboardingLoadingTerritories
        : (effective != null
            ? l10n.onboardingContinueWith(effective.name)
            : l10n.continueButton);

    // Sem onPressed o HandoffButton fica com opacidade 0.65 (desabilitado).
    return HandoffButton(
      label: label,
      icon: isLoading ? null : 'arrow_forward',
      kind: HandoffButtonKind.primary,
      size: HandoffButtonSize.lg,
      full: true,
      onPressed: canContinue ? () => onCompleteWith(effective!) : null,
    );
  }
}
