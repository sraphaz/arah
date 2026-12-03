import 'package:flutter/material.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/theme/handoff_paint.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../l10n/app_localizations.dart';

/// Card de território sugerido no onboarding (handoff: `OnboardingScreen`,
/// lista "Próximos a você").
class OnboardingTerritoryCard extends StatelessWidget {
  const OnboardingTerritoryCard({
    super.key,
    required this.name,
    required this.subtitle,
    this.isSelected = false,
    this.isPending = false,
    this.onTap,
  });

  final String name;
  final String subtitle;
  final bool isSelected;
  final bool isPending;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final on = isSelected;
    final accent = on ? AppDesignTokens.primary : AppDesignTokens.onSurfaceSubtle;
    return HandoffCard(
      hi: on,
      borderWidth: 1.5,
      borderColor: on ? AppDesignTokens.primary : HandoffSurface.line,
      onTap: onTap,
      // CSS border-box: padding de 13 por dentro da borda de 1.5.
      padding: const EdgeInsets.all(13),
      child: Row(
        children: [
          ArahMaterialSymbol('place', size: 22, color: accent, fill: on ? 1 : 0),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  name,
                  style: hDisplay(15, weight: FontWeight.w600, color: AppDesignTokens.onSurface),
                ),
                if (isPending)
                  Padding(
                    padding: const EdgeInsets.only(top: AppConstants.spacingXs),
                    child: Chip(
                      label: Text(
                        AppLocalizations.of(context)!.territoryPendingBadge,
                        style: Theme.of(context).textTheme.labelSmall,
                      ),
                      visualDensity: VisualDensity.compact,
                      materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
                    ),
                  ),
                if (subtitle.isNotEmpty)
                  Padding(
                    padding: const EdgeInsets.only(top: 1),
                    child: Text(
                      subtitle,
                      style: hSans(12, color: AppDesignTokens.onSurfaceSubtle),
                    ),
                  ),
              ],
            ),
          ),
          if (onTap != null)
            ArahMaterialSymbol(
              on ? 'check_circle' : 'radio_button_unchecked',
              size: 21,
              color: accent,
              fill: on ? 1 : 0,
            ),
        ],
      ),
    );
  }
}
