import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../events/presentation/widgets/trade_fairs_section.dart';
import '../../media/data/media_item.dart';
import '../../media/presentation/media_widgets.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/demand.dart';
import 'create_demand_sheet.dart';
import 'demand_labels.dart';
import 'demands_providers.dart';

/// Trocas comunitárias (FASE20, `TradesScreen` do handoff): escambo sem dinheiro. Cada troca diz o que
/// a pessoa dá e o que quer; os vizinhos propõem e quem publicou escolhe (o mesmo fluxo das demandas).
class TradesScreen extends ConsumerStatefulWidget {
  const TradesScreen({super.key});

  @override
  ConsumerState<TradesScreen> createState() => _TradesScreenState();
}

class _TradesScreenState extends ConsumerState<TradesScreen> {
  bool _mine = false;

  Future<void> _propose(String territoryId) async {
    final created = await showCreateDemandSheet(context, territoryId: territoryId, trade: true);
    if (created == null || !mounted) return;
    ref.invalidate(demandsListProvider);
    setState(() => _mine = true);
    context.push('/demands/${created.demand.id}');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.serviceTrades,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    final key = (territoryId: territoryId, mine: _mine, direction: 'Trade', filter: noDemandsFilter);
    final state = ref.watch(demandsListProvider(key));
    final notifier = ref.read(demandsListProvider(key).notifier);
    ref.listen(demandsListProvider(key), (previous, next) {
      if (next.error != null && next.items.isNotEmpty && previous?.error == null && !next.isLoading) {
        showErrorSnackBar(context, l10n.demandRefreshFailed);
      }
    });

    final header = <Widget>[
      Text(l10n.tradesLead, style: context.type.bodySm),
      ArahSegmented<bool>(
        options: [
          (false, l10n.tradesTabOpen, 'swap_horiz', ArahTone.canopy),
          (true, l10n.tradesTabMine, 'person', ArahTone.water),
        ],
        value: _mine,
        onChanged: (v) => setState(() => _mine = v),
      ),
      if (isResident)
        ArahButton(label: l10n.tradeNew, symbol: 'add', expand: true, onPressed: () => _propose(territoryId))
      else
        ArahNotice(symbol: 'lock', tone: ArahTone.neutral, child: Text(l10n.tradeOnlyResidents, style: context.type.bodySm)),
      if (!_mine) TradeFairsSection(territoryId: territoryId),
    ];

    final Widget body;
    if (state.isLoading && state.items.isEmpty) {
      body = ArahPageList(children: [...header, const Center(child: CircularProgressIndicator())]);
    } else if (state.error != null && state.items.isEmpty) {
      body = ArahPageList(onRefresh: notifier.refresh, children: [
        ...header,
        ArahErrorState(
          message: state.error is ApiException ? (state.error as ApiException).userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      ]);
    } else {
      body = ArahPageList(
        onRefresh: notifier.refresh,
        gap: ArahSpace.md,
        children: [
          ...header,
          if (state.items.isEmpty)
            ArahEmptyState(
              symbol: 'handshake',
              title: _mine ? l10n.tradesEmptyMine : l10n.tradesEmptyOpen,
              description: _mine ? null : l10n.tradesEmptyOpenHint,
            ),
          for (final trade in state.items)
            TradeCard(trade: trade, onTap: () => context.push('/demands/${trade.id}')),
          if (state.loadMoreFailed)
            Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
          if (state.hasMore)
            Center(
              child: ArahButton(
                label: state.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: state.isLoadingMore ? null : notifier.loadMore,
              ),
            ),
        ],
      );
    }

    return ArahPage(title: l10n.serviceTrades, body: body);
  }
}

/// Uma troca na lista: o que a pessoa dá, quem é e "quer: ..." (como no handoff).
class TradeCard extends StatelessWidget {
  const TradeCard({super.key, required this.trade, this.onTap});

  final Demand trade;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (statusText, statusTone) = demandStatusLabel(l10n, trade.status);
    return ArahCard(
      onTap: onTap,
      padding: const EdgeInsets.all(ArahSpace.md),
      child: Row(
        children: [
          if (mediaCoverUrl(trade.media) case final cover?)
            MediaCover(url: cover, size: 48)
          else
            ArahIconTile(symbol: trade.isService ? 'handyman' : 'handshake', tone: ArahTone.canopy, size: 44),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(trade.title, style: context.type.cardTitle, maxLines: 2, overflow: TextOverflow.ellipsis),
                if (trade.wants case final wants?) ...[
                  const SizedBox(height: ArahSpace.xxs),
                  TradeWantsLine(wants: wants, maxLines: 2),
                ],
                const SizedBox(height: ArahSpace.xs),
                Wrap(
                  spacing: ArahSpace.xs,
                  runSpacing: ArahSpace.xs,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    if (!trade.isMine) ...[
                      ArahAvatar(name: trade.creatorName.isEmpty ? '?' : trade.creatorName, size: 18),
                      Text(trade.creatorName, style: context.type.caption),
                    ],
                    if (trade.isMine || !trade.isOpen) ArahBadge(statusText, tone: statusTone),
                    if (trade.isMine && trade.openOfferCount > 0)
                      ArahBadge('${trade.openOfferCount} · ${l10n.tradeProposalsTitle}', tone: ArahTone.neutral, symbol: 'swap_horiz'),
                  ],
                ),
              ],
            ),
          ),
          if (!trade.isMine && trade.isOpen) ...[
            const SizedBox(width: ArahSpace.sm),
            ArahButton(
              label: l10n.tradeProposeShort,
              symbol: 'swap_horiz',
              kind: ArahButtonKind.secondary,
              size: ArahButtonSize.sm,
              onPressed: onTap,
            ),
          ],
        ],
      ),
    );
  }
}

/// "quer: ..." numa linha que quebra (o valor pode ter até 200 caracteres).
class TradeWantsLine extends StatelessWidget {
  const TradeWantsLine({super.key, required this.wants, this.maxLines});

  final String wants;

  /// null: mostra tudo (detalhe); na lista, corta com reticências.
  final int? maxLines;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final color = ArahTone.canopy.color;
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Padding(
          padding: const EdgeInsets.only(top: 1),
          child: ArahMaterialSymbol('swap_horiz', size: 14, color: color),
        ),
        const SizedBox(width: ArahSpace.xs),
        Expanded(
          child: Text(
            l10n.tradeWants(wants),
            style: context.type.caption.copyWith(color: color),
            maxLines: maxLines,
            overflow: maxLines == null ? null : TextOverflow.ellipsis,
          ),
        ),
      ],
    );
  }
}
