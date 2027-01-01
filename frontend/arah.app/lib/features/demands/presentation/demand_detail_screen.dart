import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../safety/presentation/widgets/safety_sheets.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/demand.dart';
import '../data/weekly_slot.dart';
import 'demand_counter_sheet.dart';
import 'demand_labels.dart';
import 'demands_providers.dart';
import 'trade_matches_section.dart';
import 'trades_screen.dart' show TradeWantsLine;
import 'weekly_slots.dart';

/// Quantas fotos cabem numa oferta (o mesmo limite da API).
const int kMaxOfferPhotos = 3;

/// Detalhe de um pedido. Quem pediu vê todas as ofertas e escolhe uma;
/// quem não pediu oferece ou acompanha a própria oferta.
class DemandDetailScreen extends ConsumerStatefulWidget {
  const DemandDetailScreen({super.key, required this.demandId});

  final String demandId;

  @override
  ConsumerState<DemandDetailScreen> createState() => _DemandDetailScreenState();
}

class _DemandDetailScreenState extends ConsumerState<DemandDetailScreen> {
  bool _busy = false;

  /// Fotos escolhidas no formulário de oferta.
  MediaDraft _offerPhotos = MediaDraft();

  @override
  void dispose() {
    // Com uma oferta sendo enviada, quem descarta as fotos é o envio, que continua sem a tela.
    if (!_busy) _offerPhotos.dispose();
    super.dispose();
  }

  /// Roda uma ação e atualiza o detalhe e as listas.
  Future<void> _run(Future<DemandDetail> Function() action, String successMessage) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      // As ações atualizam detalhe e listas mesmo que a tela feche antes da resposta.
      await action();
      if (!mounted) return;
      showSuccessSnackBar(context, successMessage);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.demandActionError);
      // Alguém mudou o pedido antes (409): mostra como ele está agora.
      if (mounted && e is ApiException && e.statusCode == 409) ref.invalidate(demandDetailProvider(widget.demandId));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _cancel(Demand demand) async {
    final l10n = AppLocalizations.of(context)!;
    final label = demand.isTrade ? l10n.tradeCancel : (demand.isOffer ? l10n.demandCancelOffer : l10n.demandCancel);
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(label),
        content: Text(l10n.demandCancelConfirm),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: Text(label)),
        ],
      ),
    );
    if (ok != true || !mounted) return;
    await _run(() => ref.read(demandsActionsProvider).cancel(demand.id), l10n.demandCancelledMsg);
  }

  /// As fotos sobem depois da oferta criada; se falharem, a oferta fica e a pessoa é avisada.
  Future<void> _sendOffer(Demand demand, String message, int? priceCents, String? availability) async {
    final l10n = AppLocalizations.of(context)!;
    final actions = ref.read(demandsActionsProvider);
    DemandDetail? sent;
    await _run(
      () async => sent = await actions.offer(demand.id, message: message, priceCents: priceCents, availability: availability),
      demand.isTrade ? l10n.tradeProposalSent : (demand.isOffer ? l10n.demandInterestSent : l10n.demandOfferSent),
    );
    if (sent == null || _offerPhotos.items.isEmpty) return;
    final offer = sent?.myOpenOffer;
    if (offer == null) {
      // A oferta já foi respondida antes de as fotos subirem.
      if (mounted) showErrorSnackBar(context, l10n.mediaSaveFailed);
      return;
    }

    // Uma oferta nova na mesma tela começa sem fotos.
    final photos = _offerPhotos;
    _offerPhotos = MediaDraft();
    try {
      await actions.saveOfferMedia(demand.id, offer.id, photos);
    } catch (_) {
      if (mounted) showErrorSnackBar(context, l10n.mediaSaveFailed);
    } finally {
      photos.dispose();
    }
  }

  Future<void> _counter(Demand demand, DemandOffer offer) async {
    final l10n = AppLocalizations.of(context)!;
    final counter = await showDemandCounterSheet(context, offer: offer, withPrice: demand.direction == 'Need');
    if (counter == null || !mounted) return;
    await _run(
      () => ref.read(demandsActionsProvider).proposeCounter(demand.id, offer.id, counter),
      l10n.demandCounterSentMsg,
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(demandDetailProvider(widget.demandId));
    final repo = ref.read(demandsActionsProvider);
    final sendingPhotos = ref.watch(offerPhotosSendingProvider);

    final body = async.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(demandDetailProvider(widget.demandId)),
        ),
      ),
      data: (detail) {
        final demand = detail.demand;
        final myOffer = detail.myOpenOffer;
        return ArahPageList(
          onRefresh: () {
            ref.invalidate(tradeMatchesProvider(widget.demandId));
            return ref.refresh(demandDetailProvider(widget.demandId).future);
          },
          gap: ArahSpace.md,
          children: [
            _DemandHeader(demand: demand),
            if (demand.isMine) ...[
              if (demand.status == 'Accepted')
                ArahButton(
                  label: l10n.demandFulfill,
                  symbol: 'check_circle',
                  expand: true,
                  onPressed: _busy ? null : () => _run(() => repo.fulfill(demand.id), l10n.demandFulfilledMsg),
                ),
              if (demand.isOpen)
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
                            initial: demand.media,
                            onSave: (draft) => repo.saveMedia(demand.id, draft),
                          ),
                ),
              if (demand.isOpen && demand.hasSchedule)
                ArahButton(
                  label: l10n.weeklySlotsEdit,
                  symbol: 'schedule',
                  kind: ArahButtonKind.secondary,
                  size: ArahButtonSize.sm,
                  expand: true,
                  onPressed: _busy
                      ? null
                      : () => showEditWeeklySlotsSheet(
                            context,
                            initial: demand.weeklySlots,
                            onSave: (slots) => repo.setWeeklySlots(demand.id, slots),
                          ),
                ),
              if (demand.status == 'Active' || demand.status == 'Accepted')
                ArahButton(
                  label: demand.isTrade
                      ? l10n.tradeCancel
                      : (demand.isOffer ? l10n.demandCancelOffer : l10n.demandCancel),
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  expand: true,
                  onPressed: _busy ? null : () => _cancel(demand),
                ),
              ArahEyebrow(demand.isTrade
                  ? l10n.tradeProposalsTitle
                  : (demand.isOffer ? l10n.demandInterestedTitle : l10n.demandOffersTitle)),
              if (detail.offers.isEmpty)
                Text(l10n.demandNoOffersForYou, style: context.type.bodySm)
              else
                for (final offer in detail.offers)
                  _OfferCard(
                    offer: offer,
                    showPrice: !demand.isTrade,
                    actions: [
                      if (demand.isOpen && offer.isPending) ...[
                        ArahButton(
                          label: l10n.demandAccept,
                          symbol: 'handshake',
                          size: ArahButtonSize.sm,
                          onPressed: _busy
                              ? null
                              : () => _run(() => repo.accept(demand.id, offer.id), l10n.demandAcceptedMsg),
                        ),
                        if (offer.counter == null)
                          ArahButton(
                            label: l10n.demandCounter,
                            symbol: 'edit',
                            kind: ArahButtonKind.secondary,
                            size: ArahButtonSize.sm,
                            onPressed: _busy ? null : () => _counter(demand, offer),
                          ),
                        ArahButton(
                          label: l10n.demandDecline,
                          kind: ArahButtonKind.ghost,
                          size: ArahButtonSize.sm,
                          onPressed: _busy
                              ? null
                              : () => _run(() => repo.decline(demand.id, offer.id), l10n.demandDeclinedMsg),
                        ),
                      ],
                      if (offer.isPending || offer.status == 'Accepted')
                        ArahButton(
                          label: l10n.demandTalk,
                          symbol: 'forum',
                          kind: ArahButtonKind.secondary,
                          size: ArahButtonSize.sm,
                          onPressed: () => openDirectMessage(context, ref,
                              userId: offer.offererId, displayName: offer.offererName),
                        ),
                    ],
                  ),
              if (demand.isTrade && demand.isOpen) TradeMatchesSection(tradeId: demand.id),
            ] else ...[
              if (myOffer != null) ...[
                ArahEyebrow(demand.isTrade
                    ? l10n.tradeYourProposal
                    : (demand.isOffer ? l10n.demandYourInterest : l10n.demandYourOffer)),
                _OfferCard(
                  offer: myOffer,
                  showPrice: !demand.isTrade,
                  counterFrom: demand.creatorName,
                  actions: [
                    if (myOffer.counter case final counter? when demand.isOpen) ...[
                      ArahButton(
                        label: l10n.demandCounterAccept,
                        symbol: 'handshake',
                        size: ArahButtonSize.sm,
                        onPressed: _busy
                            ? null
                            : () => _run(() => repo.acceptCounter(demand.id, myOffer.id, counter.id), l10n.demandCounterAcceptedMsg),
                      ),
                      ArahButton(
                        label: l10n.demandCounterDecline,
                        kind: ArahButtonKind.secondary,
                        size: ArahButtonSize.sm,
                        onPressed: _busy
                            ? null
                            : () => _run(() => repo.declineCounter(demand.id, myOffer.id, counter.id), l10n.demandCounterDeclinedMsg),
                      ),
                    ],
                    if (demand.isOpen && myOffer.isPending)
                      ArahButton(
                        label: l10n.mediaPhotosTitle,
                        symbol: 'add_a_photo',
                        kind: ArahButtonKind.secondary,
                        size: ArahButtonSize.sm,
                        onPressed: _busy || sendingPhotos.contains(myOffer.id)
                            ? null
                            : () => showEditMediaSheet(
                                  context,
                                  initial: myOffer.media,
                                  maxPhotos: kMaxOfferPhotos,
                                  onSave: (draft) => repo.saveOfferMedia(demand.id, myOffer.id, draft),
                                ),
                      ),
                    if (myOffer.isPending)
                      ArahButton(
                        label: l10n.demandWithdraw,
                        kind: ArahButtonKind.ghost,
                        size: ArahButtonSize.sm,
                        onPressed: _busy
                            ? null
                            : () => _run(() => repo.withdraw(demand.id, myOffer.id), l10n.demandWithdrawnMsg),
                      ),
                    ArahButton(
                      label: l10n.demandTalk,
                      symbol: 'forum',
                      kind: ArahButtonKind.secondary,
                      size: ArahButtonSize.sm,
                      onPressed: () => openDirectMessage(context, ref,
                          userId: demand.creatorId, displayName: demand.creatorName),
                    ),
                  ],
                ),
              ] else if (demand.isOpen)
                _OfferForm(
                  busy: _busy,
                  interest: demand.isOffer,
                  trade: demand.isTrade,
                  photos: _offerPhotos,
                  slots: demand.weeklySlots,
                  onSend: (message, priceCents, availability) => _sendOffer(demand, message, priceCents, availability),
                )
              else
                ArahNotice(
                  symbol: 'lock',
                  tone: ArahTone.neutral,
                  child: Text(l10n.demandClosedForOffers, style: context.type.bodySm),
                ),
              // Ofertas anteriores (recusadas ou desistidas) ficam como histórico.
              for (final old in detail.offers.where((o) => o.id != myOffer?.id))
                _OfferCard(offer: old, showPrice: !demand.isTrade, actions: const []),
            ],
          ],
        );
      },
    );

    final isTrade = async.valueOrNull?.demand.isTrade ?? false;
    final loaded = async.valueOrNull?.demand;
    return ArahPage(
      title: isTrade ? l10n.serviceTrades : l10n.serviceDemands,
      actions: [
        if (loaded != null)
          ContentMoreButton(
            report: ContentReportTarget(
              kind: 'demand',
              id: loaded.id,
              label: loaded.isTrade
                  ? l10n.reportTrade
                  : loaded.direction == 'Offer'
                      ? l10n.reportOffer
                      : l10n.reportDemand,
            ),
            authorId: loaded.creatorId,
            authorName: loaded.creatorName,
            onBlocked: () => Navigator.of(context).maybePop(),
          ),
      ],
      body: body,
    );
  }
}

class _DemandHeader extends StatelessWidget {
  const _DemandHeader({required this.demand});

  final Demand demand;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (statusText, statusTone) = demandStatusLabel(l10n, demand.status);
    final terms = demandTermsLine(context, demand);
    return ArahCard(
      glow: demand.isOpen,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (demand.media.isNotEmpty) ...[
            MediaGallery(media: demand.media),
            const SizedBox(height: ArahSpace.lg),
          ],
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              ArahIconTile(
                symbol: demandKindSymbol(demand.kind),
                tone: demand.isService ? ArahTone.water : ArahTone.event,
              ),
              const SizedBox(width: ArahSpace.md),
              Expanded(child: Text(demand.title, style: context.type.cardTitle)),
              const SizedBox(width: ArahSpace.sm),
              ArahBadge(statusText, tone: statusTone),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          Text(
            [
              demandKindLabel(l10n, demand.kind),
              if (!demand.isMine) (demand.direction == 'Need' ? l10n.demandBy(demand.creatorName) : l10n.demandPostedBy(demand.creatorName)),
              relativeTimeLabel(context, demand.createdAt),
              if (demand.visibility == 'ResidentsOnly') l10n.demandResidentsOnly,
            ].where((s) => s.isNotEmpty).join(' · '),
            style: context.type.caption,
          ),
          if (terms.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.xs),
            Text(terms, style: context.type.bodySm),
          ],
          if (demand.wants case final wants?) ...[
            const SizedBox(height: ArahSpace.sm),
            TradeWantsLine(wants: wants),
          ],
          if (demand.isOffer && (demand.offerMode != null || demand.conditions != null)) ...[
            const SizedBox(height: ArahSpace.sm),
            ArahNotice(
              symbol: 'volunteer_activism',
              tone: ArahTone.canopy,
              child: Text(
                [
                  if (demand.offerMode != null) demandOfferModeLabel(l10n, demand.offerMode!),
                  if (demand.conditions != null) l10n.offerConditionsLine(demand.conditions!),
                ].join(' · '),
                style: context.type.bodySm,
              ),
            ),
          ],
          if (demand.weeklySlots.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.sm),
            ArahNotice(
              symbol: 'schedule',
              tone: ArahTone.water,
              child: Text(
                [for (final slot in demand.weeklySlots) weeklySlotLabel(context, slot)].join('\n'),
                style: context.type.bodySm,
              ),
            ),
          ],
          if (demand.description.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.md),
            Text(demand.description, style: context.type.body),
          ],
        ],
      ),
    );
  }
}

class _OfferCard extends StatelessWidget {
  const _OfferCard({required this.offer, required this.actions, this.showPrice = true, this.counterFrom});

  final DemandOffer offer;

  /// Em trocas não há preço.
  final bool showPrice;

  /// Quem fez a contraproposta, para quem ofereceu; null quando quem vê é quem propôs.
  final String? counterFrom;
  final List<Widget> actions;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (statusText, statusTone) = offerStatusLabel(l10n, offer.status, mine: offer.isMine);
    final price = offer.priceCents == null ? l10n.demandOfferFree : centsLabel(context, offer.priceCents!);
    return ArahCard(
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              ArahAvatar(name: offer.offererName, size: 34),
              const SizedBox(width: ArahSpace.sm),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(offer.offererName, style: context.type.cardTitle),
                    Text(
                      [if (showPrice) price, if (offer.availability != null) offer.availability!].join(' · '),
                      style: context.type.caption,
                    ),
                  ],
                ),
              ),
              ArahBadge(statusText, tone: statusTone),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          Text(offer.message, style: context.type.bodySm),
          if (offer.media.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.md),
            MediaGallery(media: offer.media, height: 160),
          ],
          if (offer.counter case final counter?) ...[
            const SizedBox(height: ArahSpace.md),
            ArahNotice(
              symbol: 'swap_horiz',
              tone: ArahTone.water,
              child: Text(
                counterFrom == null
                    ? l10n.demandCounterWaiting(demandCounterTerms(context, counter))
                    : l10n.demandCounterReceived(counterFrom!, demandCounterTerms(context, counter)),
                style: context.type.bodySm,
              ),
            ),
          ],
          if (actions.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.md),
            Wrap(spacing: ArahSpace.sm, runSpacing: ArahSpace.sm, children: actions),
          ],
        ],
      ),
    );
  }
}

/// Formulário de oferta: o que oferece, preço (opcional) e quando consegue.
class _OfferForm extends StatefulWidget {
  const _OfferForm({
    required this.busy,
    required this.photos,
    required this.onSend,
    this.interest = false,
    this.trade = false,
    this.slots = const [],
  });

  final bool busy;
  final MediaDraft photos;

  /// Resposta a uma oferta ("tenho interesse"): sem preço, só o recado e quando pode.
  final bool interest;

  /// Proposta de troca: o que a pessoa dá em troca, sem preço.
  final bool trade;

  /// Os horários da oferta: tocar num deles preenche o "quando".
  final List<WeeklySlot> slots;
  final Future<void> Function(String message, int? priceCents, String? availability) onSend;

  @override
  State<_OfferForm> createState() => _OfferFormState();
}

class _OfferFormState extends State<_OfferForm> {
  final _message = TextEditingController();
  final _price = TextEditingController();
  final _availability = TextEditingController();

  @override
  void dispose() {
    _message.dispose();
    _price.dispose();
    _availability.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(widget.trade ? l10n.tradePropose : (widget.interest ? l10n.demandInterest : l10n.demandMakeOffer),
              style: context.type.cardTitle),
          Text(widget.trade ? l10n.tradeProposeHint : (widget.interest ? l10n.demandInterestHint : l10n.demandOfferHint),
              style: context.type.caption),
          const SizedBox(height: ArahSpace.sm),
          TextField(
            controller: _message,
            enabled: !widget.busy,
            minLines: 2,
            maxLines: 5,
            maxLength: 1000,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(
              labelText: widget.trade
                  ? l10n.tradeProposalMessageLabel
                  : (widget.interest ? l10n.demandInterestMessageLabel : l10n.demandOfferMessageLabel),
              alignLabelWithHint: true,
            ),
          ),
          if (!widget.interest && !widget.trade)
            TextField(
              controller: _price,
              enabled: !widget.busy,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(labelText: l10n.demandOfferPriceLabel, prefixText: 'R\$ '),
            ),
          if (widget.slots.isNotEmpty) ...[
            Text(l10n.weeklySlotsPick, style: context.type.label),
            const SizedBox(height: ArahSpace.xs),
            Wrap(
              spacing: ArahSpace.xs,
              runSpacing: ArahSpace.xs,
              children: [
                for (final label in widget.slots.map((slot) => weeklySlotLabel(context, slot)))
                  ActionChip(
                    label: Text(label),
                    onPressed: widget.busy ? null : () => _availability.text = label,
                  ),
              ],
            ),
          ],
          TextField(
            controller: _availability,
            enabled: !widget.busy,
            maxLength: 120,
            decoration: InputDecoration(labelText: l10n.demandOfferAvailabilityLabel),
          ),
          MediaPickerField(draft: widget.photos, enabled: !widget.busy, allowVideo: false, maxItems: kMaxOfferPhotos),
          const SizedBox(height: ArahSpace.sm),
          ArahButton(
            label: widget.trade ? l10n.tradeProposalSend : (widget.interest ? l10n.demandInterestSend : l10n.demandOfferSend),
            symbol: widget.trade ? 'swap_horiz' : (widget.interest ? 'volunteer_activism' : 'sell'),
            expand: true,
            loading: widget.busy,
            onPressed: widget.busy
                ? null
                : () {
                    if (_message.text.trim().isEmpty) {
                      showErrorSnackBar(context, l10n.requiredField);
                      return;
                    }
                    if (!isValidOptionalAmount(_price.text)) {
                      showErrorSnackBar(context, l10n.demandInvalidAmount);
                      return;
                    }
                    widget.onSend(_message.text.trim(), parseCents(_price.text), _availability.text);
                  },
          ),
        ],
      ),
    );
  }
}
