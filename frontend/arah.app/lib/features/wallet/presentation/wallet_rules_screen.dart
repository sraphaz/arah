import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// Regras da moeda do território, para todos os membros: o que vale hoje e o que a curadoria já mudou.
class WalletRulesScreen extends ConsumerWidget {
  const WalletRulesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final summaryAsync = ref.watch(walletSummaryProvider(territoryId));
    final history = ref.watch(rulesHistoryProvider(territoryId));
    final historyNotifier = ref.read(rulesHistoryProvider(territoryId).notifier);
    Future<void> refresh() async {
      ref.invalidate(walletSummaryProvider(territoryId));
      await historyNotifier.refresh();
    }

    return ArahPage(
      title: l10n.walletRulesTitle,
      body: summaryAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ArahPageMessage(
          child: e is ApiException && e.statusCode == 403
              ? ArahEmptyState(symbol: 'account_balance_wallet', title: l10n.walletMembersOnly, description: l10n.walletMembersOnlyHint)
              : ArahErrorState(
                  message: e is ApiException ? e.userMessage : l10n.errorLoad,
                  retryLabel: l10n.tryAgain,
                  onRetry: refresh,
                ),
        ),
        data: (summary) => ArahPageList(
          onRefresh: refresh,
          gap: ArahSpace.md,
          children: [
            ArahEyebrow(l10n.walletRulesNow),
            _CurrentRules(summary: summary),
            ArahEyebrow(l10n.walletRulesHistory),
            if (history.isLoading && history.items.isEmpty)
              const Center(child: CircularProgressIndicator())
            else if (history.error != null && history.items.isEmpty)
              // Falha ao carregar não é "nenhuma mudança".
              ArahErrorState(
                message: history.error is ApiException ? (history.error as ApiException).userMessage : l10n.errorLoad,
                retryLabel: l10n.tryAgain,
                onRetry: historyNotifier.refresh,
              )
            else if (history.items.isEmpty)
              ArahEmptyState(symbol: 'visibility', title: l10n.walletRulesNoHistory, description: l10n.walletRulesNoHistoryHint)
            else
              for (final revision in history.items) _RevisionCard(revision: revision, symbol: summary.currencySymbol),
            if (history.loadMoreFailed)
              Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
            if (history.hasMore)
              Center(
                child: ArahButton(
                  label: history.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  onPressed: history.isLoadingMore ? null : historyNotifier.loadMore,
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _CurrentRules extends StatelessWidget {
  const _CurrentRules({required this.summary});

  final WalletSummary summary;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    String amount(int value) => formatArata(context, value, symbol: summary.currencySymbol);
    return ArahCard(
      padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
      child: Column(
        children: [
          WalletReviewRow(symbol: 'volunteer_activism', label: l10n.walletSettingsMonthlyCap, value: amount(summary.monthlyCreditCap)),
          WalletReviewRow(symbol: 'payments', label: l10n.walletSettingsMaxCredit, value: amount(summary.limits.maxCredit)),
          WalletReviewRow(symbol: 'north_east', label: l10n.walletSettingsMaxTransfer, value: amount(summary.limits.maxTransfer)),
        ],
      ),
    );
  }
}

/// Um ajuste: quem mudou, quando, e cada regra "de X para Y".
class _RevisionCard extends StatelessWidget {
  const _RevisionCard({required this.revision, required this.symbol});

  final CurrencyRulesRevision revision;
  final String symbol;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final name = revision.curatorName?.trim() ?? '';
    return ArahCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(name.isEmpty ? l10n.someone : name, style: context.type.cardTitle),
          if (revision.changedAt case final at?)
            Text(DateFormat.yMMMd(moneyLocaleOf(context)).format(at.toLocal()), style: context.type.caption),
          const SizedBox(height: ArahSpace.xs),
          for (final change in revision.changes)
            if (_describe(context, l10n, change) case final text?) Text(text, style: context.type.bodySm),
        ],
      ),
    );
  }

  /// Null para uma regra que esta versão do app não conhece.
  String? _describe(BuildContext context, AppLocalizations l10n, CurrencyRuleChange change) {
    String text(String value) => value;
    String amount(String value) => formatArata(context, walletInt(value), symbol: symbol);
    String presets(String value) => value.isEmpty ? l10n.walletRulesNoPresets : value.split(',').join(', ');
    final (String, String Function(String))? rule = switch (change.rule) {
      'CurrencyName' => (l10n.walletSettingsName, text),
      'CurrencySymbol' => (l10n.walletSettingsSymbol, text),
      'MonthlyCreditCap' => (l10n.walletSettingsMonthlyCap, amount),
      'MaxTransfer' => (l10n.walletSettingsMaxTransfer, amount),
      'MaxCredit' => (l10n.walletSettingsMaxCredit, amount),
      'TransferPresets' => (l10n.walletSettingsTransferPresets, presets),
      'CreditPresets' => (l10n.walletSettingsCreditPresets, presets),
      _ => null,
    };
    if (rule == null) return null;
    final (label, format) = rule;
    return l10n.walletRulesChange(label, format(change.from), format(change.to));
  }
}
