import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/wellness.dart';
import 'wellness_forms.dart';
import 'wellness_providers.dart';
import 'wellness_widgets.dart';

/// Para quem atende: recebimentos (agendado, liberado, taxa), próximos horários, meus serviços e meus
/// espaços. Moradores cadastram espaço e oferecem serviço daqui.
class WellnessProviderScreen extends ConsumerWidget {
  const WellnessProviderScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.wellnessProviderArea,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }
    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    final receivables = ref.watch(wellnessReceivablesProvider(territoryId));
    final sessions = ref.watch(wellnessMySessionsProvider(territoryId));
    final offerings = ref.watch(wellnessOfferingsProvider((territoryId: territoryId, mine: true, category: null)));
    final spaces = ref.watch(wellnessSpacesProvider((territoryId: territoryId, mine: true)));

    Future<void> refresh() async {
      ref.invalidate(wellnessReceivablesProvider(territoryId));
      ref.invalidate(wellnessMySessionsProvider(territoryId));
      await Future.wait([
        ref.read(wellnessOfferingsProvider((territoryId: territoryId, mine: true, category: null)).notifier).refresh(),
        ref.read(wellnessSpacesProvider((territoryId: territoryId, mine: true)).notifier).refresh(),
      ]);
    }

    return ArahPage(
      title: l10n.wellnessProviderArea,
      body: ArahPageList(
        onRefresh: refresh,
        gap: ArahSpace.md,
        children: [
          Text(l10n.wellnessProviderLead, style: context.type.bodySm),
          if (isResident)
            Row(
              children: [
                Expanded(
                  child: ArahButton(
                    label: l10n.wellnessNewService,
                    symbol: 'add',
                    onPressed: () async {
                      final created = await showWellnessOfferingSheet(context, territoryId: territoryId);
                      if (created != null && context.mounted) context.push('/wellness/offerings/${created.id}');
                    },
                  ),
                ),
                const SizedBox(width: ArahSpace.sm),
                Expanded(
                  child: ArahButton(
                    label: l10n.wellnessNewSpace,
                    symbol: 'spa',
                    kind: ArahButtonKind.secondary,
                    onPressed: () async {
                      final created = await showWellnessSpaceSheet(context, territoryId: territoryId);
                      if (created != null && context.mounted) context.push('/wellness/spaces/${created.id}');
                    },
                  ),
                ),
              ],
            )
          else
            ArahNotice(symbol: 'lock', tone: ArahTone.neutral, child: Text(l10n.wellnessOnlyResidents, style: context.type.bodySm)),
          receivables.when(
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (e, _) => ArahErrorState(
              message: e is ApiException ? e.userMessage : l10n.errorLoad,
              retryLabel: l10n.tryAgain,
              onRetry: () => ref.invalidate(wellnessReceivablesProvider(territoryId)),
            ),
            data: (r) => _Receivables(receivables: r),
          ),
          ArahEyebrow(l10n.wellnessMyNextSlots),
          sessions.when(
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (e, _) => Text(e is ApiException ? e.userMessage : l10n.errorLoad, style: context.type.bodySm),
            data: (list) => list.isEmpty
                ? Text(l10n.wellnessNoMySlots, style: context.type.bodySm)
                : Column(
                    children: [
                      for (final s in list.take(10))
                        Padding(
                          padding: const EdgeInsets.only(bottom: ArahSpace.sm),
                          child: WellnessSessionTile(session: s, onTap: () => context.push('/wellness/offerings/${s.offeringId}')),
                        ),
                    ],
                  ),
          ),
          ArahEyebrow(l10n.wellnessMyServices),
          if (offerings.items.isEmpty && !offerings.isLoading) Text(l10n.wellnessNoMyServices, style: context.type.bodySm),
          for (final o in offerings.items)
            WellnessOfferingCard(offering: o, onTap: () => context.push('/wellness/offerings/${o.id}')),
          if (spaces.items.isNotEmpty) ...[
            ArahEyebrow(l10n.wellnessMySpaces),
            for (final s in spaces.items) WellnessSpaceCard(space: s, onTap: () => context.push('/wellness/spaces/${s.id}')),
          ],
        ],
      ),
    );
  }
}

class _Receivables extends StatelessWidget {
  const _Receivables({required this.receivables});

  final WellnessReceivables receivables;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahEyebrow(l10n.wellnessReceivables),
        const SizedBox(height: ArahSpace.sm),
        Row(
          children: [
            Expanded(
              child: ArahStatCard(
                label: l10n.wellnessAvailable,
                value: wellnessPrice(context, receivables.availableCents),
              ),
            ),
            const SizedBox(width: ArahSpace.sm),
            Expanded(
              child: ArahStatCard(
                label: l10n.wellnessScheduled,
                value: wellnessPrice(context, receivables.scheduledCents),
              ),
            ),
          ],
        ),
        const SizedBox(height: ArahSpace.sm),
        Text(l10n.wellnessReceivablesHint(wellnessPrice(context, receivables.feesCents)), style: context.type.caption),
        if (!receivables.hasReceivingAccount) ...[
          const SizedBox(height: ArahSpace.sm),
          ArahNotice(
            symbol: 'account_balance',
            tone: ArahTone.alert,
            child: Row(
              children: [
                Expanded(child: Text(l10n.wellnessNeedsReceivingAccount, style: context.type.bodySm)),
                ArahButton(
                  label: l10n.wellnessSetUp,
                  size: ArahButtonSize.sm,
                  kind: ArahButtonKind.ghost,
                  onPressed: () => context.push('/receiving-account'),
                ),
              ],
            ),
          ),
        ],
        for (final item in receivables.items.take(20)) ...[
          const SizedBox(height: ArahSpace.sm),
          ArahCard(
            padding: const EdgeInsets.all(ArahSpace.md),
            child: Row(
              children: [
                ArahIconTile(symbol: 'payments', tone: item.available ? ArahTone.canopy : ArahTone.water),
                const SizedBox(width: ArahSpace.md),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(item.offeringTitle, style: context.type.cardTitle),
                      Text('${item.participantName} · ${wellnessWhen(context, item.startsAt)}', style: context.type.caption),
                      Text(
                        item.available ? l10n.wellnessReleased : l10n.wellnessReleaseOn(wellnessWhen(context, item.releaseAt)),
                        style: context.type.caption,
                      ),
                    ],
                  ),
                ),
                Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    Text(wellnessPrice(context, item.netCents), style: context.type.cardTitle),
                    Text(l10n.wellnessFeeShort(wellnessPrice(context, item.feeCents)), style: context.type.caption),
                  ],
                ),
              ],
            ),
          ),
        ],
      ],
    );
  }
}
