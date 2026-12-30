import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/providers/current_territory_name_provider.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/territory_founding.dart';
import 'invite_neighbors.dart';

/// Cartão do feed durante a fundação: convite para fundar, progresso "em formação" e a hora de
/// eleger a curadoria.
class FoundingBanner extends ConsumerWidget {
  const FoundingBanner({super.key, required this.founding});

  final TerritoryFounding founding;

  /// Se há algo a mostrar para quem está olhando.
  static bool shows(TerritoryFounding? f) => f != null && (f.canFound || f.isFounding || f.isElectionDue);

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final name = ref.watch(currentTerritoryNameProvider) ?? '';
    final f = founding;
    // Quem já mora aqui não tem pedido de residência a fazer: o cartão só mostra o progresso.
    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    final progress = l10n.foundingProgress('${f.residentCount}', '${f.residentGoal}');
    final until = f.endsAt == null ? '' : DateFormat.yMMMd(moneyLocaleOf(context)).format(f.endsAt!.toLocal());

    final (symbol, tone, title, subtitle, route) = switch (f) {
      TerritoryFounding(isOpen: true) => (
          'flag',
          ArahTone.event,
          l10n.foundingBannerOpenTitle(name),
          l10n.foundingBannerOpenBody,
          '/founding',
        ),
      TerritoryFounding(isFounding: true, isFounder: true) => (
          'verified_user',
          ArahTone.canopy,
          l10n.foundingBannerFounderTitle(name),
          '$progress · ${l10n.foundingBannerUntil(until)}',
          '/moderation',
        ),
      TerritoryFounding(isFounding: true) => (
          'groups',
          ArahTone.canopy,
          l10n.foundingBannerFormingTitle(name),
          f.founderName == null ? progress : '$progress · ${l10n.foundingBannerBy(f.founderName!)}',
          isResident ? null : '/residency-journey',
        ),
      _ => (
          'how_to_vote',
          ArahTone.water,
          l10n.foundingBannerElectionTitle(name),
          f.isFounder ? l10n.foundingBannerElectionFounder : l10n.foundingBannerElectionMember,
          f.isFounder ? '/governance/new?type=CuratorElection' : '/governance',
        ),
    };

    final card = ArahCard(
      tone: ArahCardTone.hi,
      padding: const EdgeInsets.all(14),
      onTap: route == null ? null : () => context.push(route),
      child: Row(
        children: [
          ArahIconTile(symbol: symbol, tone: tone, size: 38),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: context.type.itemTitle),
                const SizedBox(height: 1),
                Text(subtitle, style: context.type.small),
              ],
            ),
          ),
          if (route != null) ...[
            const SizedBox(width: ArahSpace.md),
            ArahMaterialSymbol('chevron_right', size: 20, color: context.appColors.onSurfaceSubtle),
          ],
        ],
      ),
    );
    if (!f.isFounding || !isResident || f.residentGoal <= 0) return card;

    // Faltam moradores: quem já mora aqui chama os vizinhos.
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      mainAxisSize: MainAxisSize.min,
      children: [
        card,
        const SizedBox(height: ArahSpace.sm),
        Builder(
          builder: (context) => ArahButton(
            key: const Key('invite-neighbors'),
            label: l10n.inviteNeighbors,
            symbol: 'group_add',
            size: ArahButtonSize.sm,
            kind: ArahButtonKind.secondary,
            expand: true,
            onPressed: () => inviteNeighbors(context, territoryId: f.territoryId, territoryName: name),
          ),
        ),
      ],
    );
  }
}
