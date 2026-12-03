import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/widgets/arah_role_badge.dart';
import '../../../../core/widgets/arah_tiles.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../membership/presentation/providers/membership_provider.dart';
import '../../data/models/me_profile.dart';

/// Linha de 3 estatísticas sob o header do perfil (APP-DS-09).
///
/// Usa contagens do JSON quando presentes; senão placeholders com papel,
/// presença no território e quantidade de interesses.
class ProfileStatsRow extends ConsumerWidget {
  const ProfileStatsRow({super.key, required this.profile, this.interestsCount});

  final MeProfile profile;

  /// Contagem viva de interesses (lista de me/interests), quando a tela tem.
  final int? interestsCount;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final membership = ref.watch(membershipProvider).membership;
    final role = membership?.role ?? 'VISITOR';
    final roleKind = ArahRoleBadge.kindFrom(role);
    final roleLabel = switch (roleKind) {
      ArahRoleKind.resident => l10n.resident,
      ArahRoleKind.curator => l10n.curator,
      ArahRoleKind.visitor => l10n.visitor,
    };
    // Curador é presença residente com papel elevado — não marcar como visitante.
    final presenceLabel = switch (roleKind) {
      ArahRoleKind.visitor => l10n.visitor,
      ArahRoleKind.resident || ArahRoleKind.curator => l10n.resident,
    };
    final interestsValue = interestsCount ??
        profile.interestsCount ??
        (profile.interests.isEmpty ? null : profile.interests.length);
    final dash = l10n.profileStatUnavailable;

    final List<_StatItem> items;
    if (profile.hasStatCounts) {
      items = [
        _StatItem(
          value: profile.postsCount?.toString() ?? dash,
          label: l10n.profileStatPosts,
        ),
        _StatItem(
          value: profile.connectionsCount?.toString() ?? dash,
          label: l10n.profileStatConnections,
        ),
        _StatItem(
          value: interestsValue?.toString() ?? dash,
          label: l10n.profileStatInterests,
        ),
      ];
    } else {
      items = [
        _StatItem(value: roleLabel, label: l10n.profileStatRole),
        _StatItem(value: presenceLabel, label: l10n.profileStatPresence),
        _StatItem(
          value: interestsValue?.toString() ?? dash,
          label: l10n.profileStatInterests,
        ),
      ];
    }

    // Três cards lado a lado, como as estatísticas do perfil no UI kit.
    return Row(
      children: [
        for (var i = 0; i < items.length; i++) ...[
          if (i > 0) const SizedBox(width: 10),
          Expanded(
            child: ArahStatCard(value: items[i].value, label: items[i].label),
          ),
        ],
      ],
    );
  }
}

class _StatItem {
  const _StatItem({required this.value, required this.label});

  final String value;
  final String label;
}
