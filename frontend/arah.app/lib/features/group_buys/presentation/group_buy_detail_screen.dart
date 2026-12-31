import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../safety/presentation/widgets/safety_sheets.dart';
import '../../marketplace/presentation/screens/product_link_screen.dart' show productPathFor;
import '../../media/presentation/media_widgets.dart';
import '../data/group_buy.dart';
import '../../deliveries/presentation/deliveries_screen.dart' show showDeliveryRequestSheet;
import 'group_buy_next_items.dart';
import 'group_buy_pickup.dart';
import 'group_buy_widgets.dart';
import 'group_buys_providers.dart';

/// Detalhe da compra coletiva no visual do `GroupBuyScreen` do handoff: progresso,
/// faixas, economia e entrar com a quantidade. Quem organizou vê quem entrou, fecha
/// ou cancela.
class GroupBuyDetailScreen extends ConsumerStatefulWidget {
  const GroupBuyDetailScreen({super.key, required this.groupBuyId});

  final String groupBuyId;

  @override
  ConsumerState<GroupBuyDetailScreen> createState() => _GroupBuyDetailScreenState();
}

class _GroupBuyDetailScreenState extends ConsumerState<GroupBuyDetailScreen> {
  bool _busy = false;
  int? _quantity;

  Future<void> _run(Future<GroupBuyDetail> Function() action, String successMessage) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      // As ações atualizam detalhe e listas mesmo que a tela feche antes da resposta.
      await action();
      if (!mounted) return;
      showSuccessSnackBar(context, successMessage);
      setState(() => _quantity = null);
    } catch (e) {
      if (!mounted) return;
      // A compra mudou enquanto a tela estava aberta (fechou, a lista da votação é outra): mostra como está agora.
      if (e is ApiException && e.statusCode == 409) ref.invalidate(groupBuyDetailProvider(widget.groupBuyId));
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.groupBuyActionError);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  /// Pede a um vizinho que traga a parte de quem entrou. O pedido aberto aparece para todo o território, e o local
  /// da retirada é só de quem está na compra: vai com quem buscar, e a pessoa passa o local a quem aceitar.
  Future<void> _requestDelivery(GroupBuy g) async {
    final l10n = AppLocalizations.of(context)!;
    final created = await showDeliveryRequestSheet(
      context,
      territoryId: g.territoryId,
      pickup: l10n.groupBuyDeliveryPickup(g.organizerName),
      description: '${g.title}: ${g.myQuantity} ${g.unit}',
      notice: l10n.groupBuyDeliveryNotice,
    );
    if (created != null && mounted) await context.push('/deliveries/${created.id}');
  }

  Future<bool> _ask(String title, String message, String confirm) async {
    final l10n = AppLocalizations.of(context)!;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(title),
        content: Text(message),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: Text(confirm)),
        ],
      ),
    );
    return ok == true && mounted;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(groupBuyDetailProvider(widget.groupBuyId));
    final actions = ref.read(groupBuysActionsProvider);

    final body = async.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(groupBuyDetailProvider(widget.groupBuyId)),
        ),
      ),
      data: (detail) {
        final g = detail.groupBuy;
        final quantity = _quantity ?? g.myQuantity ?? 1;
        final saving = g.savingPerUnitCents;
        final next = g.nextTier;
        return ArahPageList(
          onRefresh: () => ref.refresh(groupBuyDetailProvider(widget.groupBuyId).future),
          gap: ArahSpace.md,
          children: [
            _Hero(groupBuy: g),
            if (g.product case final product?)
              ArahListItem(
                leading: const ArahIconTile(symbol: 'eco', size: 36),
                title: product.title,
                subtitle: l10n.groupBuyProductFrom(product.storeName),
                trailing: const ArahChevron(),
                onTap: () => context.push(productPathFor(product.id, product.title)),
              ),
            if (saving != null)
              ArahNotice(
                symbol: 'savings',
                child: Text(l10n.groupBuySaving(groupBuyPrice(context, saving)), style: context.type.bodySm),
              ),
            if (next != null && g.isJoinable)
              Text(
                l10n.groupBuyNextTier('${next.minQuantity - g.totalQuantity}', groupBuyPrice(context, next.priceCents)),
                style: context.type.caption,
              ),
            if (g.isJoinable) ...[
              _QuantityStepper(
                label: l10n.groupBuyQuantity,
                unit: g.unit,
                value: quantity,
                enabled: !_busy,
                onChanged: (v) => setState(() => _quantity = v),
              ),
              ArahButton(
                label: !g.joined
                    ? l10n.groupBuyJoin
                    : (quantity == g.myQuantity ? l10n.groupBuyJoined : l10n.groupBuyUpdate('$quantity')),
                symbol: g.joined && quantity == g.myQuantity ? 'check_circle' : 'group_add',
                expand: true,
                loading: _busy,
                onPressed: _busy || (g.joined && quantity == g.myQuantity)
                    ? null
                    : () => _run(() => actions.join(g.id, quantity), l10n.groupBuyJoinedMsg),
              ),
              if (g.joined)
                ArahButton(
                  label: l10n.groupBuyLeave,
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  expand: true,
                  onPressed: _busy ? null : () => _run(() => actions.leave(g.id), l10n.groupBuyLeftMsg),
                ),
            ] else
              ArahNotice(
                symbol: 'lock',
                tone: ArahTone.neutral,
                child: Text(
                  g.joined ? '${l10n.groupBuyClosedNotice} ${l10n.groupBuyMine('${g.myQuantity}')}.' : l10n.groupBuyClosedNotice,
                  style: context.type.bodySm,
                ),
              ),
            if (g.pickup case final pickup?)
              ArahNotice(symbol: 'location_on', child: Text(l10n.groupBuyPickup(pickup), style: context.type.bodySm)),
            if (g.isConfirmed && g.joined)
              ArahButton(
                label: l10n.groupBuyRequestDelivery,
                symbol: 'local_shipping',
                kind: ArahButtonKind.secondary,
                expand: true,
                onPressed: () => _requestDelivery(g),
              ),
            if (g.nextItems case final vote? when g.repeats)
              GroupBuyNextItemsVote(
                groupBuy: g,
                vote: vote,
                // O voto troca a escolha inteira: espera a tela ter a última antes de aceitar outro toque.
                onVote: _busy || async.isLoading || !g.joined || !g.isJoinable
                    ? null
                    : (items) => _run(() => actions.voteNextItems(g.id, items), l10n.groupBuyNextItemsVotedMsg),
              ),
            if (g.nextRoundId case final next?)
              ArahButton(
                label: l10n.groupBuyNextRound,
                symbol: 'groups',
                expand: true,
                onPressed: () => context.push('/group-buys/$next'),
              ),
            if (!g.isOrganizer && g.joined)
              ArahButton(
                label: l10n.demandTalk,
                symbol: 'forum',
                kind: ArahButtonKind.secondary,
                size: ArahButtonSize.sm,
                expand: true,
                onPressed: () => openDirectMessage(context, ref, userId: g.organizerId, displayName: g.organizerName),
              ),
            if (g.isOrganizer) ...[
              if (g.isOpen || g.isConfirmed)
                ArahButton(
                  label: g.pickup == null ? l10n.groupBuyPickupAdd : l10n.groupBuyPickupChange,
                  symbol: 'location_on',
                  kind: ArahButtonKind.secondary,
                  size: ArahButtonSize.sm,
                  expand: true,
                  onPressed: _busy ? null : () => showPickupSheet(context, g),
                ),
              if (g.isOpen) ...[
                GroupBuyRecurrenceField(
                  value: g.recurrence,
                  onChanged: _busy ? null : (v) => _run(() => actions.setRecurrence(g.id, v), l10n.groupBuyRepeatChangedMsg),
                ),
                if (g.repeats)
                  ArahButton(
                    label: g.nextItems == null ? l10n.groupBuyNextItemsAsk : l10n.groupBuyNextItemsChange,
                    symbol: 'how_to_vote',
                    kind: ArahButtonKind.secondary,
                    size: ArahButtonSize.sm,
                    expand: true,
                    onPressed: _busy ? null : () => showNextItemsSheet(context, g),
                  ),
                ArahButton(
                  label: l10n.mediaEdit,
                  symbol: 'add_a_photo',
                  kind: ArahButtonKind.secondary,
                  size: ArahButtonSize.sm,
                  expand: true,
                  onPressed: _busy
                      ? null
                      : () => showEditMediaSheet(
                            context,
                            initial: g.media,
                            onSave: (draft) => actions.saveMedia(g.id, draft),
                          ),
                ),
                ArahButton(
                  label: l10n.groupBuyConfirm,
                  symbol: 'event_available',
                  kind: ArahButtonKind.secondary,
                  expand: true,
                  onPressed: _busy || g.participantCount == 0
                      ? null
                      : () async {
                          final message = g.repeats ? '${l10n.groupBuyConfirmAsk} ${l10n.groupBuyRepeatHint}' : l10n.groupBuyConfirmAsk;
                          if (await _ask(l10n.groupBuyConfirm, message, l10n.groupBuyConfirm)) {
                            await _run(() => actions.confirm(g.id), l10n.groupBuyConfirmedMsg);
                          }
                        },
                ),
                ArahButton(
                  label: l10n.groupBuyCancel,
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  expand: true,
                  onPressed: _busy
                      ? null
                      : () async {
                          if (await _ask(l10n.groupBuyCancel, l10n.groupBuyCancelAsk, l10n.groupBuyCancel)) {
                            await _run(() => actions.cancel(g.id), l10n.groupBuyCancelledMsg);
                          }
                        },
                ),
              ],
              ArahEyebrow(l10n.groupBuyParticipants),
              if (detail.participants.isEmpty)
                Text(l10n.groupBuyNoParticipants, style: context.type.bodySm)
              else
                for (final p in detail.participants)
                  ArahListItem(
                    leading: ArahAvatar(name: p.displayName.isEmpty ? '?' : p.displayName, size: 36),
                    title: p.displayName,
                    subtitle: '${p.quantity} ${g.unit}',
                    trailing: IconButton(
                      tooltip: l10n.demandTalk,
                      icon: ArahMaterialSymbol('forum', size: 20, color: Theme.of(context).colorScheme.onSurface),
                      onPressed: () => openDirectMessage(context, ref, userId: p.userId, displayName: p.displayName),
                    ),
                  ),
            ],
          ],
        );
      },
    );

    final loaded = async.valueOrNull?.groupBuy;
    return ArahPage(
      title: l10n.serviceGroupBuy,
      actions: [
        if (loaded != null)
          ContentMoreButton(
            report: ContentReportTarget(kind: 'group-buy', id: loaded.id, label: l10n.reportGroupBuy),
            authorId: loaded.organizerId,
            authorName: loaded.organizerName,
            onBlocked: () => Navigator.of(context).maybePop(),
          ),
      ],
      body: body,
    );
  }
}

class _Hero extends StatelessWidget {
  const _Hero({required this.groupBuy});

  final GroupBuy groupBuy;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final g = groupBuy;
    final (statusText, statusTone) = groupBuyStatus(l10n, g);
    return ArahCard(
      glow: g.isJoinable,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (g.media.isNotEmpty) ...[
            MediaGallery(media: g.media),
            const SizedBox(height: ArahSpace.lg),
          ],
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const ArahIconTile(symbol: 'shopping_basket', tone: ArahTone.canopy, size: 52),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(g.title, style: context.type.title),
                    const SizedBox(height: ArahSpace.xxs),
                    Text(
                      [
                        l10n.groupBuyOrganizedBy(g.organizerName),
                        if (g.deadline != null) l10n.groupBuyUntil(groupBuyDate(context, g.deadline!)),
                      ].join(' · '),
                      style: context.type.caption,
                    ),
                  ],
                ),
              ),
              ArahBadge(statusText, tone: statusTone),
            ],
          ),
          if (g.repeats) ...[
            const SizedBox(height: ArahSpace.sm),
            Align(alignment: Alignment.centerLeft, child: GroupBuyRecurrenceBadge(recurrence: g.recurrence)),
          ],
          if (g.description.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.md),
            Text(g.description, style: context.type.body),
          ],
          if (g.items.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.md),
            Text(l10n.groupBuyItems(g.items.join(', ')), style: context.type.body),
          ],
          const SizedBox(height: ArahSpace.lg),
          GroupBuyProgress(groupBuy: g),
          if (g.tiers.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.lg),
            GroupBuyTiersRow(groupBuy: g),
          ],
        ],
      ),
    );
  }
}

/// − quantidade + (com o nome da unidade).
class _QuantityStepper extends StatelessWidget {
  const _QuantityStepper({
    required this.label,
    required this.unit,
    required this.value,
    required this.enabled,
    required this.onChanged,
  });

  final String label;
  final String unit;
  final int value;
  final bool enabled;
  final ValueChanged<int> onChanged;

  static const _max = 1000;

  @override
  Widget build(BuildContext context) {
    return ArahCard(
      padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.sm),
      child: Row(
        children: [
          Expanded(child: Text(label, style: context.type.body)),
          IconButton(
            tooltip: AppLocalizations.of(context)!.groupBuyDecrease,
            onPressed: enabled && value > 1 ? () => onChanged(value - 1) : null,
            icon: ArahMaterialSymbol('remove', size: 20, color: Theme.of(context).colorScheme.onSurface),
          ),
          Semantics(
            liveRegion: true,
            child: Text('$value $unit', style: context.type.cardTitle),
          ),
          IconButton(
            tooltip: AppLocalizations.of(context)!.groupBuyIncrease,
            onPressed: enabled && value < _max ? () => onChanged(value + 1) : null,
            icon: ArahMaterialSymbol('add', size: 20, color: Theme.of(context).colorScheme.onSurface),
          ),
        ],
      ),
    );
  }
}
