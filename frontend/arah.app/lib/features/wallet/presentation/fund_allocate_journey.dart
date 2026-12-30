import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/territory_provider.dart';
import '../../../l10n/app_localizations.dart';
import '../data/community_fund.dart';
import 'wallet_grant_journey.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// A curadoria usa a caixa comum para apoiar alguém do território, dizendo para quê.
class FundAllocateJourney extends ConsumerWidget {
  const FundAllocateJourney({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final fund = ref.watch(communityFundProvider(territoryId)).valueOrNull ?? const CommunityFund();
    final presets = ref.watch(walletSummaryProvider(territoryId)).valueOrNull?.limits.creditPresets ?? const <int>[];
    return WalletGrantJourney(
      territoryId: territoryId,
      symbol: fund.currencySymbol,
      max: fund.balance,
      presets: presets,
      backRoute: '/wallet/fund',
      texts: (
        title: l10n.fundAllocate,
        toWhom: l10n.fundToWhom,
        howMuch: l10n.fundHowMuch,
        available: l10n.fundAvailable(formatArata(context, fund.balance, symbol: fund.currencySymbol)),
        reason: l10n.fundPurpose,
        reasonHint: l10n.fundPurposeHint,
        isPublic: l10n.fundIsPublic,
        confirm: l10n.fundConfirm,
        conflict: l10n.fundNotEnough,
      ),
      onConfirm: (grant) => ref.read(walletActionsProvider).allocateFund(
            territoryId: territoryId,
            toUserId: grant.toUserId,
            amount: grant.amount,
            purpose: grant.reason,
            idempotencyKey: grant.idempotencyKey,
          ),
    );
  }
}
