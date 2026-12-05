import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/paged_list.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wellness.dart';
import 'wellness_book_journey.dart';
import 'wellness_providers.dart';
import 'wellness_widgets.dart';

enum WellnessTab { spaces, providers }

/// Bem-estar (FASE51), como o `WellnessScreen` do handoff: espaços (com "Ver agenda") e profissionais
/// (com "Agendar"). Na barra, a minha agenda (o que agendei) e a entrada para quem atende.
class WellnessScreen extends ConsumerStatefulWidget {
  const WellnessScreen({super.key, this.initialTab = WellnessTab.spaces});

  final WellnessTab initialTab;

  @override
  ConsumerState<WellnessScreen> createState() => _WellnessScreenState();
}

class _WellnessScreenState extends ConsumerState<WellnessScreen> {
  late WellnessTab _tab = widget.initialTab;
  String? _category;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.serviceWellness,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final header = <Widget>[
      Text(l10n.wellnessLead, style: context.type.bodySm),
      ArahSegmented<WellnessTab>(
        options: [
          (WellnessTab.spaces, l10n.wellnessTabSpaces, 'spa', ArahTone.canopy),
          (WellnessTab.providers, l10n.wellnessTabProviders, 'self_improvement', ArahTone.water),
        ],
        value: _tab,
        onChanged: (v) => setState(() => _tab = v),
      ),
    ];

    final body = switch (_tab) {
      WellnessTab.spaces => _SpacesTab(key: const ValueKey('spaces'), territoryId: territoryId, header: header),
      WellnessTab.providers => _ProvidersTab(
          key: ValueKey('providers-$_category'),
          territoryId: territoryId,
          header: header,
          category: _category,
          onCategory: (c) => setState(() => _category = c),
        ),
    };

    return ArahPage(
      title: l10n.serviceWellness,
      actions: [
        IconButton(
          tooltip: l10n.wellnessTabAgenda,
          icon: ArahMaterialSymbol('calendar_month', size: 22, color: context.appColors.onSurface),
          onPressed: () => context.push('/wellness/agenda'),
        ),
        IconButton(
          tooltip: l10n.wellnessProviderArea,
          icon: ArahMaterialSymbol('storefront', size: 22, color: context.appColors.onSurface),
          onPressed: () => context.push('/wellness/provider'),
        ),
      ],
      body: body,
    );
  }
}

Widget? _loadingOrError<T>(BuildContext context, PagedListState<T> state, List<Widget> header, Future<void> Function() retry) {
  final l10n = AppLocalizations.of(context)!;
  if (state.isLoading && state.items.isEmpty) {
    return ArahPageList(children: [...header, const Center(child: CircularProgressIndicator())]);
  }
  if (state.error != null && state.items.isEmpty) {
    return ArahPageList(onRefresh: retry, children: [
      ...header,
      ArahErrorState(
        message: state.error is ApiException ? (state.error as ApiException).userMessage : l10n.errorLoad,
        retryLabel: l10n.tryAgain,
        onRetry: retry,
      ),
    ]);
  }
  return null;
}

List<Widget> _footer<T>(BuildContext context, PagedListState<T> state, VoidCallback loadMore) {
  final l10n = AppLocalizations.of(context)!;
  return [
    if (state.loadMoreFailed) Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
    if (state.hasMore)
      Center(
        child: ArahButton(
          label: state.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
          kind: ArahButtonKind.ghost,
          size: ArahButtonSize.sm,
          onPressed: state.isLoadingMore ? null : loadMore,
        ),
      ),
  ];
}

class _SpacesTab extends ConsumerWidget {
  const _SpacesTab({super.key, required this.territoryId, required this.header});

  final String territoryId;
  final List<Widget> header;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final key = (territoryId: territoryId, mine: false);
    final state = ref.watch(wellnessSpacesProvider(key));
    final notifier = ref.read(wellnessSpacesProvider(key).notifier);
    final early = _loadingOrError(context, state, header, notifier.refresh);
    if (early != null) return early;
    return ArahPageList(
      onRefresh: notifier.refresh,
      gap: ArahSpace.md,
      children: [
        ...header,
        if (state.items.isEmpty) ArahEmptyState(symbol: 'spa', title: l10n.wellnessEmptySpaces, description: l10n.wellnessEmptySpacesHint),
        for (final space in state.items)
          WellnessSpaceCard(
            space: space,
            onTap: () => context.push('/wellness/spaces/${space.id}'),
            onAgenda: () => context.push('/wellness/spaces/${space.id}'),
          ),
        ..._footer(context, state, notifier.loadMore),
      ],
    );
  }
}

class _ProvidersTab extends ConsumerWidget {
  const _ProvidersTab({
    super.key,
    required this.territoryId,
    required this.header,
    required this.category,
    required this.onCategory,
  });

  final String territoryId;
  final List<Widget> header;
  final String? category;
  final ValueChanged<String?> onCategory;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final key = (territoryId: territoryId, mine: false, category: category);
    final state = ref.watch(wellnessOfferingsProvider(key));
    final notifier = ref.read(wellnessOfferingsProvider(key).notifier);
    final categories = ref.watch(wellnessSettingsProvider).valueOrNull?.categories ?? const <String>[];
    final top = [
      ...header,
      if (categories.isNotEmpty)
        SingleChildScrollView(
          scrollDirection: Axis.horizontal,
          child: Row(
            children: [
              ArahChip(label: l10n.wellnessAllCategories, active: category == null, onTap: () => onCategory(null)),
              for (final c in categories) ...[
                const SizedBox(width: ArahSpace.xs),
                ArahChip(label: c, active: category == c, onTap: () => onCategory(c)),
              ],
            ],
          ),
        ),
    ];
    final early = _loadingOrError(context, state, top, notifier.refresh);
    if (early != null) return early;
    return ArahPageList(
      onRefresh: notifier.refresh,
      gap: ArahSpace.md,
      children: [
        ...top,
        if (state.items.isEmpty)
          ArahEmptyState(symbol: 'self_improvement', title: l10n.wellnessEmptyProviders, description: l10n.wellnessEmptyProvidersHint),
        for (final offering in state.items)
          WellnessOfferingCard(
            offering: offering,
            onTap: () => context.push('/wellness/offerings/${offering.id}'),
            onBook: offering.isProvider ? null : () => context.push('/wellness/offerings/${offering.id}'),
          ),
        ..._footer(context, state, notifier.loadMore),
      ],
    );
  }
}

/// Minha agenda: o que agendei, próximos primeiro (com pagar e cancelar), depois os passados.
class WellnessAgendaScreen extends ConsumerWidget {
  const WellnessAgendaScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.wellnessTabAgenda,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }
    return ArahPage(title: l10n.wellnessTabAgenda, body: _AgendaList(territoryId: territoryId));
  }
}

class _AgendaList extends ConsumerWidget {
  const _AgendaList({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    const header = <Widget>[];
    final upcomingKey = (territoryId: territoryId, mine: false);
    final pastKey = (territoryId: territoryId, mine: true);
    final upcoming = ref.watch(wellnessBookingsProvider(upcomingKey));
    final past = ref.watch(wellnessBookingsProvider(pastKey));
    final upcomingNotifier = ref.read(wellnessBookingsProvider(upcomingKey).notifier);
    final pastNotifier = ref.read(wellnessBookingsProvider(pastKey).notifier);
    Future<void> refresh() => Future.wait([upcomingNotifier.refresh(), pastNotifier.refresh()]);
    final early = _loadingOrError(context, upcoming, header, refresh);
    if (early != null) return early;
    return ArahPageList(
      onRefresh: refresh,
      gap: ArahSpace.md,
      children: [
        ...header,
        if (upcoming.items.isEmpty)
          ArahEmptyState(symbol: 'calendar_month', title: l10n.wellnessEmptyAgenda, description: l10n.wellnessEmptyAgendaHint),
        for (final booking in upcoming.items) WellnessBookingCard(territoryId: territoryId, booking: booking),
        ..._footer(context, upcoming, upcomingNotifier.loadMore),
        if (past.items.isNotEmpty) ...[
          ArahEyebrow(l10n.wellnessPastBookings),
          for (final booking in past.items) WellnessBookingCard(territoryId: territoryId, booking: booking),
          ..._footer(context, past, pastNotifier.loadMore),
        ],
      ],
    );
  }
}

/// Um agendamento: serviço, quando, onde, situação e as ações (pagar, cancelar).
class WellnessBookingCard extends ConsumerStatefulWidget {
  const WellnessBookingCard({super.key, required this.territoryId, required this.booking});

  final String territoryId;
  final WellnessBooking booking;

  @override
  ConsumerState<WellnessBookingCard> createState() => _WellnessBookingCardState();
}

class _WellnessBookingCardState extends ConsumerState<WellnessBookingCard> {
  bool _busy = false;

  Future<void> _cancel() async {
    final l10n = AppLocalizations.of(context)!;
    final b = widget.booking;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.wellnessCancelTitle),
        content: Text(b.paymentMode == WellnessPaymentMode.inApp && b.isConfirmed
            ? (b.cancelRefunds ? l10n.wellnessCancelWithRefund(wellnessPrice(context, b.priceCents)) : l10n.wellnessCancelNoRefund)
            : l10n.wellnessCancelBody),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.wellnessKeep)),
          TextButton(onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.wellnessCancelConfirm)),
        ],
      ),
    );
    if (ok != true || !mounted) return;
    final promisedRefund = b.paymentMode == WellnessPaymentMode.inApp && b.isConfirmed && b.cancelRefunds;
    setState(() => _busy = true);
    try {
      final cancelled = await ref.read(wellnessActionsProvider).cancelBooking(widget.territoryId, b, requireRefund: promisedRefund);
      if (mounted) {
        showSuccessSnackBar(
          context,
          cancelled.refundCents > 0 ? l10n.wellnessCancelledRefund(wellnessPrice(context, cancelled.refundCents)) : l10n.wellnessCancelled,
        );
      }
    } catch (e) {
      if (!mounted) return;
      // O prazo do reembolso passou enquanto a pessoa decidia: nada foi cancelado; a lista se atualiza.
      if (promisedRefund && e is ApiException && e.statusCode == 409) {
        ref.invalidate(wellnessBookingsProvider((territoryId: widget.territoryId, mine: false)));
        showErrorSnackBar(context, l10n.wellnessRefundWindowPassed);
      } else {
        showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.wellnessActionError);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _review() async {
    final l10n = AppLocalizations.of(context)!;
    final result = await showDialog<(int, String)>(context: context, builder: (_) => _ReviewDialog(title: widget.booking.offeringTitle));
    if (result == null || !mounted) return;
    setState(() => _busy = true);
    try {
      await ref.read(wellnessActionsProvider).review(widget.territoryId, widget.booking, rating: result.$1, comment: result.$2);
      if (mounted) showSuccessSnackBar(context, l10n.wellnessReviewThanks);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.wellnessActionError);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _pay() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      final booking = await ref.read(wellnessActionsProvider).pay(widget.territoryId, widget.booking);
      if (!mounted) return;
      setState(() => _busy = false);
      await Navigator.of(context).push<WellnessBooking>(MaterialPageRoute(
        fullscreenDialog: true,
        builder: (_) => WellnessBookJourney(
          territoryId: widget.territoryId,
          placeName: booking.spaceName ?? booking.providerName,
          sessions: const [],
          initialBooking: booking,
        ),
      ));
    } catch (e) {
      if (!mounted) return;
      setState(() => _busy = false);
      showErrorSnackBar(context, e is ApiException && e.statusCode == 409 ? l10n.wellnessHoldExpired : l10n.wellnessActionError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final b = widget.booking;
    final (statusLabel, tone) = wellnessBookingStatus(l10n, b);
    return ArahCard(
      padding: const EdgeInsets.all(ArahSpace.md),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              ArahIconTile(symbol: 'self_improvement', tone: b.isCancelled ? ArahTone.neutral : ArahTone.canopy),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(b.offeringTitle, style: context.type.cardTitle),
                    Text(
                      [b.isProvider ? b.participantName : b.providerName, if (b.spaceName != null) b.spaceName!].join(' · '),
                      style: context.type.caption,
                    ),
                  ],
                ),
              ),
              ArahBadge(statusLabel, tone: tone),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          Text(
            '${wellnessWhen(context, b.startsAt)} · ${wellnessPriceLabel(context, l10n, b.priceCents, b.paymentMode)}',
            style: context.type.bodySm,
          ),
          if (b.refundCents > 0)
            Text(l10n.wellnessRefundInfo(wellnessPrice(context, b.refundCents)), style: context.type.caption),
          if (b.canReview) ...[
            const SizedBox(height: ArahSpace.sm),
            Align(
              alignment: Alignment.centerRight,
              child: ArahButton(
                label: l10n.wellnessReview,
                symbol: 'star',
                kind: ArahButtonKind.secondary,
                size: ArahButtonSize.sm,
                onPressed: _busy ? null : _review,
              ),
            ),
          ],
          if (b.canCancel || b.isAwaitingPayment) ...[
            const SizedBox(height: ArahSpace.sm),
            Row(
              mainAxisAlignment: MainAxisAlignment.end,
              children: [
                if (b.canCancel)
                  ArahButton(label: l10n.wellnessCancel, kind: ArahButtonKind.ghost, size: ArahButtonSize.sm, onPressed: _busy ? null : _cancel),
                if (b.isAwaitingPayment && !b.isProvider) ...[
                  const SizedBox(width: ArahSpace.xs),
                  ArahButton(label: l10n.wellnessPayNow, symbol: 'payments', size: ArahButtonSize.sm, loading: _busy, onPressed: _busy ? null : _pay),
                ],
              ],
            ),
          ],
        ],
      ),
    );
  }
}

/// Nota de 1 a 5 e comentário opcional.
class _ReviewDialog extends StatefulWidget {
  const _ReviewDialog({required this.title});

  final String title;

  @override
  State<_ReviewDialog> createState() => _ReviewDialogState();
}

class _ReviewDialogState extends State<_ReviewDialog> {
  int _rating = 0;
  final _comment = TextEditingController();

  @override
  void dispose() {
    _comment.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return AlertDialog(
      title: Text(l10n.wellnessReviewTitle),
      content: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(widget.title, style: context.type.bodySm),
          const SizedBox(height: ArahSpace.sm),
          Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              for (var i = 1; i <= 5; i++)
                IconButton(
                  tooltip: l10n.wellnessStars('$i'),
                  onPressed: () => setState(() => _rating = i),
                  icon: ArahMaterialSymbol('star', size: 30,
                      color: i <= _rating ? ArahTone.alert.color : context.appColors.onSurfaceVariant, fill: i <= _rating ? 1 : 0),
                ),
            ],
          ),
          TextField(
            controller: _comment,
            minLines: 2,
            maxLines: 4,
            maxLength: 1000,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(labelText: l10n.wellnessReviewComment),
          ),
        ],
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: Text(l10n.wellnessKeep)),
        TextButton(
          onPressed: _rating == 0 ? null : () => Navigator.pop(context, (_rating, _comment.text.trim())),
          child: Text(l10n.wellnessSend),
        ),
      ],
    );
  }
}

/// Abre o agendamento a partir de uma lista de horários (detalhe do espaço ou do serviço).
Future<void> bookFromSessions(
  BuildContext context,
  WidgetRef ref, {
  required String territoryId,
  required String placeName,
  required List<WellnessSession> sessions,
  String? sessionId,
}) async {
  final booking = await openWellnessBookJourney(
    context,
    territoryId: territoryId,
    placeName: placeName,
    sessions: sessions,
    initialSessionId: sessionId,
  );
  if (booking != null && context.mounted) context.push('/wellness/agenda');
}
