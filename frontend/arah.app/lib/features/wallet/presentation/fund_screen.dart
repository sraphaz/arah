import 'dart:math';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/money.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/community_fund.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// Caixa comum do território: quanto há, pôr parte do saldo, apoiar alguém (curadoria) e tudo o que entrou e saiu.
class FundScreen extends ConsumerWidget {
  const FundScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final fundAsync = ref.watch(communityFundProvider(territoryId));
    final entries = ref.watch(fundEntriesProvider(territoryId));
    final entriesNotifier = ref.read(fundEntriesProvider(territoryId).notifier);
    Future<void> refresh() async {
      ref.invalidate(communityFundProvider(territoryId));
      ref.invalidate(walletSummaryProvider(territoryId));
      await entriesNotifier.refresh();
    }

    return ArahPage(
      title: l10n.fundTitle,
      body: fundAsync.when(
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
        data: (fund) => ArahPageList(
          onRefresh: refresh,
          gap: ArahSpace.md,
          children: [
            _FundCard(fund: fund, wallet: ref.watch(walletSummaryProvider(territoryId)).valueOrNull),
            Text(l10n.fundLead, style: context.type.bodySm),
            ArahEyebrow(l10n.fundMovements),
            if (entries.isLoading && entries.items.isEmpty)
              const Center(child: CircularProgressIndicator())
            else if (entries.error != null && entries.items.isEmpty)
              // Falha ao carregar não é "nada na caixa ainda".
              ArahErrorState(
                message: entries.error is ApiException ? (entries.error as ApiException).userMessage : l10n.errorLoad,
                retryLabel: l10n.tryAgain,
                onRetry: entriesNotifier.refresh,
              )
            else if (entries.items.isEmpty)
              ArahEmptyState(symbol: 'volunteer_activism', title: l10n.fundEmpty, description: l10n.fundEmptyHint)
            else
              for (final entry in entries.items) _FundEntryTile(entry: entry, symbol: fund.currencySymbol),
            if (entries.loadMoreFailed)
              Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
            if (entries.hasMore)
              Center(
                child: ArahButton(
                  label: entries.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  onPressed: entries.isLoadingMore ? null : entriesNotifier.loadMore,
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _FundCard extends StatelessWidget {
  const _FundCard({required this.fund, required this.wallet});

  final CommunityFund fund;

  /// Null enquanto a minha carteira não chega: sem o saldo não dá para dizer quanto posso pôr.
  final WalletSummary? wallet;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final mine = wallet;
    return ArahCard(
      tone: ArahCardTone.highlight,
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(l10n.fundBalance, style: context.type.label.copyWith(color: context.appColors.primary)),
          FittedBox(
            fit: BoxFit.scaleDown,
            alignment: Alignment.centerLeft,
            child: Text(formatArata(context, fund.balance, symbol: fund.currencySymbol), style: context.type.hero),
          ),
          if (mine != null)
            Text(l10n.fundMyBalance(formatArata(context, mine.balance, symbol: fund.currencySymbol)), style: context.type.caption),
          const SizedBox(height: ArahSpace.lg),
          Wrap(
            spacing: ArahSpace.sm,
            runSpacing: ArahSpace.sm,
            children: [
              ArahButton(
                label: l10n.fundContribute,
                symbol: 'add',
                size: ArahButtonSize.sm,
                onPressed: mine != null && mine.balance > 0 ? () => showFundContributeSheet(context, fund: fund, wallet: mine) : null,
              ),
              if (fund.canAllocate)
                ArahButton(
                  label: l10n.fundAllocate,
                  symbol: 'volunteer_activism',
                  size: ArahButtonSize.sm,
                  kind: ArahButtonKind.secondary,
                  onPressed: fund.balance > 0 ? () => context.push('/wallet/fund/allocate') : null,
                ),
            ],
          ),
        ],
      ),
    );
  }
}

/// Um movimento: nas saídas, para quem, para quê e quem liberou; nas entradas, só o valor e se fui eu.
class _FundEntryTile extends StatelessWidget {
  const _FundEntryTile({required this.entry, required this.symbol});

  final FundEntry entry;
  final String symbol;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    String nameOr(String? name) => name == null || name.trim().isEmpty ? l10n.someone : name.trim();
    final isIn = entry.isContribution;
    return ArahListItem(
      leading: ArahIconTile(
        symbol: isIn ? 'south_west' : 'volunteer_activism',
        tone: isIn ? ArahTone.neutral : ArahTone.canopy,
        size: 38,
      ),
      title: isIn ? (entry.mine ? l10n.fundEntryMine : l10n.fundEntryIn) : l10n.fundEntryOut(nameOr(entry.recipientName)),
      subtitle: [
        if (!isIn) ...[entry.purpose ?? '', l10n.fundEntryReleasedBy(nameOr(entry.curatorName))],
        if (entry.createdAt case final at?) DateFormat.MMMd(moneyLocaleOf(context)).format(at.toLocal()),
      ].where((part) => part.isNotEmpty).join(' · '),
      trailing: Text(
        formatArata(context, entry.amount, symbol: symbol, signed: true),
        style: context.type.stat.copyWith(color: isIn ? context.appColors.primary : context.appColors.onSurfaceVariant),
      ),
    );
  }
}

Future<void> showFundContributeSheet(BuildContext context, {required CommunityFund fund, required WalletSummary wallet}) =>
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      enableDrag: false,
      builder: (_) => FundContributeSheet(fund: fund, wallet: wallet),
    );

/// Pôr parte do saldo na caixa comum.
class FundContributeSheet extends ConsumerStatefulWidget {
  const FundContributeSheet({super.key, required this.fund, required this.wallet});

  final CommunityFund fund;
  final WalletSummary wallet;

  @override
  ConsumerState<FundContributeSheet> createState() => _FundContributeSheetState();
}

class _FundContributeSheetState extends ConsumerState<FundContributeSheet> {
  late final int _max = min(widget.wallet.balance, widget.fund.maxContribution);
  late final List<int> _presets = widget.wallet.limits.transferPresets.where((p) => p <= _max).toList();
  late int _amount = _presets.isEmpty ? 0 : _presets.first;
  bool _sending = false;

  /// Não deu para saber se foi: o valor fica preso até repetir.
  bool _unconfirmed = false;

  /// A mesma chave em novas tentativas: se a rede cair depois de confirmar, não põe duas vezes.
  final String _key = newWalletKey();

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      await ref.read(walletActionsProvider).contributeToFund(
            territoryId: widget.wallet.territoryId,
            amount: _amount,
            idempotencyKey: _key,
          );
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.fundContributed(formatArata(context, _amount, symbol: widget.fund.currencySymbol)));
      Navigator.of(context).pop();
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _sending = false;
        _unconfirmed = isWalletWriteUnconfirmed(e);
      });
      showErrorSnackBar(context, switch (e) {
        _ when _unconfirmed => l10n.walletUnconfirmed,
        ApiException(statusCode: 409) => l10n.walletInsufficient,
        ApiException(:final userMessage) => userMessage,
        _ => l10n.walletSendError,
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final symbol = widget.fund.currencySymbol;
    return PopScope(
      canPop: !_sending,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: ListView(
          shrinkWrap: true,
          padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
          children: [
            Text(l10n.fundContributeTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.xxs),
            Text(l10n.walletAvailable(formatArata(context, widget.wallet.balance, symbol: symbol)), style: context.type.caption),
            WalletAmountPicker(
              value: _amount,
              onChanged: (v) => setState(() => _amount = v),
              presets: _presets,
              max: _max,
              symbol: symbol,
              enabled: !_sending && !_unconfirmed,
            ),
            const SizedBox(height: ArahSpace.md),
            ArahNotice(symbol: 'visibility', tone: ArahTone.water, child: Text(l10n.fundContributePrivate, style: context.type.bodySm)),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: l10n.fundContribute,
              expand: true,
              loading: _sending,
              onPressed: _amount > 0 && !_sending ? _submit : null,
            ),
          ],
        ),
      ),
    );
  }
}
