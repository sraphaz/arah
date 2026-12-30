import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/current_territory_name_provider.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// Carteira territorial (FASE22), no visual do `WalletScreen` do handoff: saldo em Aratá, Enviar,
/// Receber e Adicionar (em breve), créditos da curadoria e as movimentações.
class WalletScreen extends ConsumerWidget {
  const WalletScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.walletTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final summaryAsync = ref.watch(walletSummaryProvider(territoryId));
    final entries = ref.watch(walletEntriesProvider(territoryId));
    final entriesNotifier = ref.read(walletEntriesProvider(territoryId).notifier);
    Future<void> refresh() async {
      ref.invalidate(walletSummaryProvider(territoryId));
      await entriesNotifier.refresh();
    }

    final Widget body = summaryAsync.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => ArahPageMessage(
        child: e is ApiException && e.statusCode == 403
            ? ArahEmptyState(symbol: 'account_balance_wallet', title: l10n.walletMembersOnly, description: l10n.walletMembersOnlyHint)
            : ArahErrorState(
                message: e is ApiException ? e.userMessage : l10n.errorLoad,
                retryLabel: l10n.tryAgain,
                onRetry: () => ref.invalidate(walletSummaryProvider(territoryId)),
              ),
      ),
      data: (summary) => ArahPageList(
        onRefresh: refresh,
        gap: ArahSpace.md,
        children: [
          _BalanceCard(summary: summary),
          if (summary.canCredit)
            ArahCard(
              onTap: () => context.push('/wallet/credits?give=1'),
              child: Row(
                children: [
                  const ArahIconTile(symbol: 'volunteer_activism', tone: ArahTone.canopy),
                  const SizedBox(width: ArahSpace.md),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(l10n.walletGiveCredits, style: context.type.cardTitle),
                        Text(
                          l10n.walletCreditLeft(formatArata(context, summary.creditLeftThisMonth, symbol: summary.currencySymbol)),
                          style: context.type.caption,
                        ),
                      ],
                    ),
                  ),
                  ArahMaterialSymbol('chevron_right', size: 22, color: context.appColors.onSurfaceSubtle),
                ],
              ),
            ),
          _TransparencyCard(summary: summary),
          ArahCard(
            onTap: () => context.push('/wallet/fund'),
            child: Row(
              children: [
                const ArahIconTile(symbol: 'groups', tone: ArahTone.event),
                const SizedBox(width: ArahSpace.md),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(l10n.fundTitle, style: context.type.cardTitle),
                      Text(l10n.fundSee, style: context.type.caption),
                    ],
                  ),
                ),
                ArahMaterialSymbol('chevron_right', size: 22, color: context.appColors.onSurfaceSubtle),
              ],
            ),
          ),
          ArahEyebrow(l10n.walletMovements),
          if (entries.isLoading && entries.items.isEmpty)
            const Center(child: CircularProgressIndicator())
          else if (entries.items.isEmpty)
            ArahEmptyState(symbol: 'receipt_long', title: l10n.walletNoMovements, description: l10n.walletNoMovementsHint)
          else
            for (final entry in entries.items) WalletEntryTile(entry: entry, symbol: summary.currencySymbol),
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
    );

    return ArahPage(title: l10n.walletTitle, body: body);
  }
}

class _BalanceCard extends ConsumerWidget {
  const _BalanceCard({required this.summary});

  final WalletSummary summary;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryName = ref.watch(currentTerritoryNameProvider) ?? '';
    return ArahCard(
      tone: ArahCardTone.highlight,
      glow: true,
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              const ArahIconTile(symbol: 'account_balance_wallet', tone: ArahTone.canopy, size: 32),
              const SizedBox(width: ArahSpace.sm),
              Expanded(
                child: Text(
                  territoryName.isEmpty
                      ? summary.currencyName
                      : l10n.walletCurrencyOf(summary.currencyName, territoryName),
                  style: context.type.label.copyWith(color: context.appColors.primary),
                ),
              ),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          FittedBox(
            fit: BoxFit.scaleDown,
            alignment: Alignment.centerLeft,
            child: Text(formatArata(context, summary.balance, symbol: summary.currencySymbol), style: context.type.hero),
          ),
          Text('≈ ${formatArataInReais(context, summary.balance)}', style: context.type.caption),
          const SizedBox(height: ArahSpace.lg),
          // Botões no tamanho do texto (como no handoff): em telas estreitas descem de linha em vez de cortar.
          Wrap(
            spacing: ArahSpace.sm,
            runSpacing: ArahSpace.sm,
            children: [
              ArahButton(
                label: l10n.walletSend,
                symbol: 'north_east',
                size: ArahButtonSize.sm,
                // Sem saldo não há o que enviar: o botão fica desligado (antes abria e dizia "passa do saldo").
                onPressed: summary.balance > 0 ? () => context.push('/wallet/send') : null,
              ),
              ArahButton(
                label: l10n.walletReceive,
                symbol: 'south_west',
                size: ArahButtonSize.sm,
                kind: ArahButtonKind.secondary,
                onPressed: () => context.push('/wallet/receive'),
              ),
              ArahButton(
                label: l10n.walletTopUp,
                symbol: 'add',
                size: ArahButtonSize.sm,
                kind: ArahButtonKind.secondary,
                onPressed: () => _showTopUpSoon(context),
              ),
            ],
          ),
        ],
      ),
    );
  }

  void _showTopUpSoon(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    showModalBottomSheet<void>(
      context: context,
      useSafeArea: true,
      builder: (ctx) => Padding(
        padding: const EdgeInsets.all(ArahSpace.xl),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            const ArahIconTile(symbol: 'schedule', tone: ArahTone.event),
            const SizedBox(height: ArahSpace.md),
            Text(l10n.walletTopUpSoonTitle, style: context.type.title),
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.walletTopUpSoonBody, style: context.type.bodySm),
            const SizedBox(height: ArahSpace.lg),
            ArahButton(label: l10n.understood, expand: true, onPressed: () => Navigator.of(ctx).pop()),
          ],
        ),
      ),
    );
  }
}

/// Quanto existe de Aratá no território e o caminho para a lista pública de créditos.
class _TransparencyCard extends StatelessWidget {
  const _TransparencyCard({required this.summary});

  final WalletSummary summary;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final symbol = summary.currencySymbol;
    return ArahCard(
      onTap: () => context.push('/wallet/credits'),
      child: Row(
        children: [
          const ArahIconTile(symbol: 'visibility', tone: ArahTone.water),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(l10n.walletInCirculation(formatArata(context, summary.inCirculation, symbol: symbol)), style: context.type.cardTitle),
                Text(
                  l10n.walletCreditedThisMonth(
                    formatArata(context, summary.creditedThisMonth, symbol: symbol),
                    formatArata(context, summary.monthlyCreditCap, symbol: symbol),
                  ),
                  style: context.type.caption,
                ),
                const SizedBox(height: ArahSpace.xxs),
                Text(l10n.walletSeeCredits, style: context.type.caption.copyWith(color: context.appColors.primary)),
              ],
            ),
          ),
          ArahMaterialSymbol('chevron_right', size: 22, color: context.appColors.onSurfaceSubtle),
        ],
      ),
    );
  }
}
