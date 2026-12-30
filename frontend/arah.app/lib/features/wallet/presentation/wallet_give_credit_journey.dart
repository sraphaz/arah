import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/territory_provider.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_grant_journey.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// A curadoria dá um crédito comunitário, que entra na lista pública e respeita o teto do mês do território.
class WalletGiveCreditJourney extends ConsumerWidget {
  const WalletGiveCreditJourney({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final summary = ref.watch(walletSummaryProvider(territoryId)).valueOrNull ?? WalletSummary(territoryId: territoryId);
    final max = summary.limits.maxCredit < summary.creditLeftThisMonth || summary.monthlyCreditCap == 0
        ? summary.limits.maxCredit
        : summary.creditLeftThisMonth;
    return WalletGrantJourney(
      territoryId: territoryId,
      symbol: summary.currencySymbol,
      max: max,
      presets: summary.limits.creditPresets,
      backRoute: '/wallet/credits',
      texts: (
        title: l10n.walletGiveCredit,
        toWhom: l10n.walletCreditToWhom,
        howMuch: l10n.walletCreditHowMuch,
        available: l10n.walletCreditLeft(formatArata(context, summary.creditLeftThisMonth, symbol: summary.currencySymbol)),
        reason: l10n.walletCreditReason,
        reasonHint: l10n.walletCreditReasonHint,
        isPublic: l10n.walletCreditIsPublic,
        confirm: l10n.walletConfirmCredit,
        conflict: l10n.walletCapReached,
      ),
      onConfirm: (grant) => ref.read(walletActionsProvider).credit(
            territoryId: territoryId,
            toUserId: grant.toUserId,
            amount: grant.amount,
            reason: grant.reason,
            idempotencyKey: grant.idempotencyKey,
          ),
    );
  }
}
