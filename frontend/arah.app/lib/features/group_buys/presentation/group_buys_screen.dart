import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../../media/data/media_item.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/group_buy.dart';
import 'create_group_buy_sheet.dart';
import 'group_buy_widgets.dart';
import 'group_buys_providers.dart';

/// Compra coletiva (FASE17): as abertas do território e as minhas.
class GroupBuysScreen extends ConsumerStatefulWidget {
  const GroupBuysScreen({super.key, this.openCreate = false});

  /// Aberto pela folha Criar: moradores já veem o formulário; visitantes veem o que falta.
  final bool openCreate;

  @override
  ConsumerState<GroupBuysScreen> createState() => _GroupBuysScreenState();
}

class _GroupBuysScreenState extends ConsumerState<GroupBuysScreen> {
  bool _mine = false;

  bool _createOpened = false;

  Future<void> _organize(String territoryId) async {
    final created = await showCreateGroupBuySheet(context, territoryId: territoryId);
    if (created == null || !mounted) return;
    context.push('/group-buys/${created.groupBuy.id}');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.serviceGroupBuy,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    if (widget.openCreate && !_createOpened && isResident) {
      _createOpened = true;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) _organize(territoryId);
      });
    }
    final key = (territoryId: territoryId, mine: _mine);
    final state = ref.watch(groupBuysListProvider(key));
    final notifier = ref.read(groupBuysListProvider(key).notifier);
    ref.listen(groupBuysListProvider(key), (previous, next) {
      if (next.error != null && next.items.isNotEmpty && previous?.error == null && !next.isLoading) {
        showErrorSnackBar(context, l10n.demandRefreshFailed);
      }
    });

    final header = <Widget>[
      Text(l10n.groupBuysLead, style: context.type.bodySm),
      ArahSegmented<bool>(
        options: [
          (false, l10n.groupBuysTabOpen, 'groups', ArahTone.canopy),
          (true, l10n.groupBuysTabMine, 'person', ArahTone.water),
        ],
        value: _mine,
        onChanged: (v) => setState(() => _mine = v),
      ),
      if (isResident)
        ArahButton(label: l10n.groupBuyOrganize, symbol: 'add', expand: true, onPressed: () => _organize(territoryId))
      else
        ArahNotice(
          symbol: 'lock',
          tone: ArahTone.neutral,
          child: Text(l10n.groupBuyOnlyResidents, style: context.type.bodySm),
        ),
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
              symbol: 'groups',
              title: _mine ? l10n.groupBuysEmptyMine : l10n.groupBuysEmptyOpen,
              description: _mine ? null : l10n.groupBuysEmptyOpenHint,
            ),
          for (final groupBuy in state.items)
            GroupBuyCard(groupBuy: groupBuy, onTap: () => context.push('/group-buys/${groupBuy.id}')),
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
          ArahListItem(
            leading: const ArahIconTile(symbol: 'eco', size: 36),
            title: l10n.producersTitle,
            subtitle: l10n.producersLead,
            trailing: const ArahChevron(),
            onTap: () => context.push('/producers'),
          ),
        ],
      );
    }

    return ArahPage(title: l10n.serviceGroupBuy, body: body);
  }
}

/// Uma compra coletiva na lista: título, quem organiza, prazo, progresso e preço atual.
class GroupBuyCard extends StatelessWidget {
  const GroupBuyCard({super.key, required this.groupBuy, this.onTap});

  final GroupBuy groupBuy;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (statusText, statusTone) = groupBuyStatus(l10n, groupBuy);
    final price = groupBuy.reachedTier ?? (groupBuy.tiers.isEmpty ? null : groupBuy.tiers.first);
    return ArahCard(
      onTap: onTap,
      glow: groupBuy.isJoinable,
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (mediaCoverUrl(groupBuy.media) case final cover?)
                MediaCover(url: cover, size: 56)
              else
                const ArahIconTile(symbol: 'shopping_basket', tone: ArahTone.canopy),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(groupBuy.title, style: context.type.cardTitle),
                    const SizedBox(height: ArahSpace.xxs),
                    Text(
                      [
                        l10n.groupBuyOrganizedBy(groupBuy.organizerName),
                        if (groupBuy.deadline != null) l10n.groupBuyUntil(groupBuyDate(context, groupBuy.deadline!)),
                      ].join(' · '),
                      style: context.type.caption,
                    ),
                  ],
                ),
              ),
              const SizedBox(width: ArahSpace.sm),
              ArahBadge(statusText, tone: statusTone),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          GroupBuyProgress(groupBuy: groupBuy, barHeight: 8),
          const SizedBox(height: ArahSpace.sm),
          Wrap(
            spacing: ArahSpace.xs,
            runSpacing: ArahSpace.xs,
            children: [
              if (price != null) ArahBadge(l10n.groupBuyEach(groupBuyShortPrice(context, price.priceCents)), tone: ArahTone.event, symbol: 'sell'),
              if (groupBuy.repeats) GroupBuyRecurrenceBadge(recurrence: groupBuy.recurrence),
              if (groupBuy.joined) ArahBadge(l10n.groupBuyMine('${groupBuy.myQuantity}'), tone: ArahTone.canopy, symbol: 'check_circle'),
            ],
          ),
        ],
      ),
    );
  }
}
