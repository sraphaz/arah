import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// Lista pública dos créditos comunitários do território: para quem, quanto, por quê e quem deu.
/// A curadoria vê também "Dar crédito" e "Ajustes da moeda".
class WalletCreditsScreen extends ConsumerWidget {
  const WalletCreditsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final summaryAsync = ref.watch(walletSummaryProvider(territoryId));
    final summary = summaryAsync.valueOrNull ?? WalletSummary(territoryId: territoryId);
    final credits = ref.watch(walletCreditsProvider(territoryId));
    final notifier = ref.read(walletCreditsProvider(territoryId).notifier);
    final symbol = summary.currencySymbol;

    return ArahPage(
      title: l10n.walletCreditsTitle,
      actions: [
        if (summary.canCredit)
          IconButton(
            tooltip: l10n.walletSettingsTitle,
            icon: ArahMaterialSymbol('tune', size: 22, color: context.appColors.onSurfaceVariant),
            onPressed: () => context.push('/wallet/settings'),
          ),
      ],
      body: ArahPageList(
        onRefresh: notifier.refresh,
        gap: ArahSpace.md,
        children: [
          Text(l10n.walletCreditsLead(summary.currencyName), style: context.type.bodySm),
          if (summaryAsync.hasValue)
          ArahCard(
            child: Row(
              children: [
                const ArahIconTile(symbol: 'visibility', tone: ArahTone.water),
                const SizedBox(width: ArahSpace.md),
                Expanded(
                  child: Text(
                    l10n.walletCreditedThisMonth(
                      formatArata(context, summary.creditedThisMonth, symbol: symbol),
                      formatArata(context, summary.monthlyCreditCap, symbol: symbol),
                    ),
                    style: context.type.bodySm,
                  ),
                ),
              ],
            ),
          ),
          if (summaryAsync.hasValue)
            ArahButton(
              label: l10n.walletRulesSee,
              kind: ArahButtonKind.ghost,
              size: ArahButtonSize.sm,
              onPressed: () => context.push('/wallet/rules'),
            ),
          if (summary.canCredit)
            ArahButton(
              label: l10n.walletGiveCredit,
              symbol: 'volunteer_activism',
              expand: true,
              onPressed: summary.creditLeftThisMonth > 0 ? () => context.push('/wallet/credits/give') : null,
            ),
          if (summary.canCredit && summary.creditLeftThisMonth <= 0)
            Text(l10n.walletCapReached, style: context.type.caption, textAlign: TextAlign.center),
          if (credits.isLoading && credits.items.isEmpty)
            const Center(child: CircularProgressIndicator())
          else if (credits.error != null && credits.items.isEmpty)
            // Falha ao carregar não é "nenhum crédito ainda".
            ArahErrorState(
              message: credits.error is ApiException ? (credits.error as ApiException).userMessage : l10n.errorLoad,
              retryLabel: l10n.tryAgain,
              onRetry: notifier.refresh,
            )
          else if (credits.items.isEmpty)
            ArahEmptyState(symbol: 'volunteer_activism', title: l10n.walletNoCredits, description: l10n.walletNoCreditsHint)
          else
            for (final credit in credits.items) _CreditTile(credit: credit, symbol: symbol),
          if (credits.loadMoreFailed)
            Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
          if (credits.hasMore)
            Center(
              child: ArahButton(
                label: credits.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: credits.isLoadingMore ? null : notifier.loadMore,
              ),
            ),
        ],
      ),
    );
  }
}

class _CreditTile extends StatelessWidget {
  const _CreditTile({required this.credit, required this.symbol});

  final WalletCredit credit;
  final String symbol;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final when = credit.createdAt == null ? null : DateFormat.MMMd(moneyLocaleOf(context)).format(credit.createdAt!.toLocal());
    return ArahListItem(
      leading: ArahAvatar(name: credit.recipientName.isEmpty ? '?' : credit.recipientName, size: 38),
      title: credit.recipientName.isEmpty ? l10n.someone : credit.recipientName,
      subtitle: [
        credit.reason,
        l10n.walletEntryCreditBy(credit.curatorName.isEmpty ? l10n.someone : credit.curatorName),
        if (when != null) when,
      ].join(' · '),
      trailing: Text(
        formatArata(context, credit.amount, symbol: symbol, signed: true),
        style: context.type.stat.copyWith(color: context.appColors.primary),
      ),
    );
  }
}
