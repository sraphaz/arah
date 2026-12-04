import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/theme/handoff_paint.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../founding/presentation/founding_banner.dart';
import '../../../founding/presentation/founding_providers.dart';
import '../../../membership/data/models/membership_info.dart';
import '../../../membership/presentation/providers/membership_provider.dart';

/// Banner-convite para visitantes (spec handoff): não esconde recurso; convida a confirmar residência.
class VisitorBanner extends ConsumerWidget {
  const VisitorBanner({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(membershipProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final membership = state.membership;
    // Território em fundação: o cartão da fundação (convite para fundar, progresso, eleição).
    final founding = ref.watch(currentTerritoryFoundingProvider);
    if (FoundingBanner.shows(founding)) {
      return FoundingBanner(founding: founding!);
    }
    if (membership == null || membership.isResident || _isCurator(membership)) {
      return const SizedBox.shrink();
    }

    // Handoff: cartão de visitante do FeedScreen (screens1.jsx) — Card com
    // cardHiGrad, padding 14, gap 12.
    return HandoffCard(
      hi: true,
      padding: const EdgeInsets.all(14),
      onTap: () => context.push('/residency-journey'),
      child: Row(
        children: [
          Container(
            width: 38,
            height: 38,
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(11),
              color: ArahColors.canopyDim, // T.greenDim
            ),
            alignment: Alignment.center,
            child: const ArahMaterialSymbol(
              'cottage',
              size: 20,
              fill: 1,
              color: AppDesignTokens.primary,
            ),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  territoryName != null && territoryName.isNotEmpty
                      ? l10n.visitorBannerTitleWithTerritory(territoryName)
                      : l10n.visitorBannerTitle,
                  style: ArahType.itemTitle,
                ),
                const SizedBox(height: 1),
                Text(
                  l10n.visitorBannerSubtitle,
                  style: ArahType.small,
                ),
              ],
            ),
          ),
          const SizedBox(width: 12),
          const ArahMaterialSymbol(
            'chevron_right',
            size: 20,
            color: AppDesignTokens.onSurfaceSubtle,
          ),
        ],
      ),
    );
  }

  bool _isCurator(MembershipInfo m) {
    final role = m.role.toUpperCase();
    return role == 'CURATOR' || role == 'CURADOR' || role == 'MODERATOR';
  }
}
