import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/stay.dart';
import 'stay_listing_sheet.dart';
import 'stay_request_card.dart';
import 'stay_request_journey.dart';
import 'stay_search.dart';
import 'stay_widgets.dart';
import 'stays_map_view.dart';
import 'stays_providers.dart';

enum StaysTab { explore, trips, hosting }

/// Hospedagem (FASE18): explorar as hospedagens do território, minhas reservas e, para
/// moradores, o que eu hospedo e os pedidos recebidos.
class StaysScreen extends ConsumerStatefulWidget {
  const StaysScreen({super.key, this.initialTab = StaysTab.explore});

  final StaysTab initialTab;

  @override
  ConsumerState<StaysScreen> createState() => _StaysScreenState();
}

class _StaysScreenState extends ConsumerState<StaysScreen> {
  late StaysTab _tab = widget.initialTab;

  /// Explorar pelo mapa em vez da lista.
  bool _onMap = false;

  /// Explorar só as que salvei.
  bool _onlySaved = false;

  Future<void> _book(StayListing listing) async {
    final l10n = AppLocalizations.of(context)!;
    // A lista não traz as datas ocupadas: busca o detalhe antes de abrir a reserva.
    final StayListing full;
    try {
      full = await ref.read(stayDetailProvider(listing.id).future);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
      return;
    }
    if (!mounted) return;
    final request = await openStayRequestJourney(context, full, search: ref.read(staySearchProvider));
    if (request == null || !mounted) return;
    setState(() => _tab = StaysTab.trips);
  }

  Future<void> _host(String territoryId) async {
    final created = await showStayListingSheet(context, territoryId: territoryId);
    if (created == null || !mounted) return;
    context.push('/stays/${created.id}');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.serviceHosting,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    final tabs = ArahSegmented<StaysTab>(
      options: [
        (StaysTab.explore, l10n.staysTabExplore, 'cottage', ArahTone.event),
        (StaysTab.trips, l10n.staysTabTrips, 'calendar_month', ArahTone.canopy),
        (StaysTab.hosting, l10n.staysTabHosting, 'person', ArahTone.water),
      ],
      value: _tab,
      onChanged: (v) => setState(() => _tab = v),
    );
    if (_tab == StaysTab.explore && _onMap) {
      return ArahPage(
        title: l10n.serviceHosting,
        body: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.md),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [tabs, const SizedBox(height: ArahSpace.sm), const StaySearchBar()],
              ),
            ),
            Expanded(
              child: StaysMapView(
                key: ValueKey(territoryId),
                territoryId: territoryId,
                onShowList: () => setState(() => _onMap = false),
                onBook: _book,
              ),
            ),
          ],
        ),
      );
    }
    final header = <Widget>[Text(l10n.staysLead, style: context.type.bodySm), tabs];

    final savedFilter = Align(
      alignment: Alignment.centerLeft,
      child: FilterChip(
        avatar: ArahMaterialSymbol(_onlySaved ? 'bookmark' : 'bookmark_border', size: 18, color: context.appColors.primary),
        showCheckmark: false,
        label: Text(l10n.staysSavedFilter),
        selected: _onlySaved,
        onSelected: (on) => setState(() => _onlySaved = on),
      ),
    );

    // Com busca, lista vazia quer dizer outra coisa: nada livre, e não nada anunciado.
    final searching = ref.watch(staySearchProvider) != noStaySearch;
    final body = switch (_tab) {
      StaysTab.explore when _onlySaved => _ListingsList(
          key: const ValueKey('saved'),
          provider: stayFavoritesProvider(territoryId),
          header: [...header, savedFilter],
          emptyTitle: l10n.staysEmptySaved,
          emptyHint: l10n.staysEmptySavedHint,
          onBook: _book,
        ),
      StaysTab.explore => _ListingsList(
          key: const ValueKey('explore'),
          provider: stayListingsProvider((territoryId: territoryId, mine: false)),
          header: [...header, const StaySearchBar(), savedFilter],
          emptyTitle: searching ? l10n.staySearchEmpty : l10n.staysEmptyExplore,
          emptyHint: searching ? l10n.staySearchEmptyHint : l10n.staysEmptyExploreHint,
          onBook: _book,
        ),
      StaysTab.trips => _RequestsList(
          key: const ValueKey('trips'),
          listKey: (territoryId: territoryId, mine: false),
          header: header,
          emptyTitle: l10n.staysEmptyTrips,
        ),
      StaysTab.hosting => _HostingTab(
          key: const ValueKey('hosting'),
          territoryId: territoryId,
          header: header,
          isResident: isResident,
          onHost: () => _host(territoryId),
        ),
    };

    return ArahPage(
      title: l10n.serviceHosting,
      body: body,
      floatingActionButton: _tab == StaysTab.explore && !_onlySaved
          ? ArahButton(label: l10n.stayMapView, symbol: 'map', onPressed: () => setState(() => _onMap = true))
          : null,
    );
  }
}

/// Avisa quando a recarga falha com itens na tela.
void _listenRefresh<T>(WidgetRef ref, BuildContext context, ProviderListenable<StayListState<T>> provider) {
  final l10n = AppLocalizations.of(context)!;
  ref.listen(provider, (previous, next) {
    if (next.error != null && next.items.isNotEmpty && previous?.error == null && !next.isLoading) {
      showErrorSnackBar(context, l10n.demandRefreshFailed);
    }
  });
}

List<Widget> _footer<T>(BuildContext context, StayListState<T> state, VoidCallback loadMore) {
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

Widget? _loadingOrError<T>(BuildContext context, StayListState<T> state, List<Widget> header, Future<void> Function() retry) {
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

class _ListingsList extends ConsumerWidget {
  const _ListingsList({
    super.key,
    required this.provider,
    required this.header,
    required this.emptyTitle,
    this.emptyHint,
    this.onBook,
  });

  final AutoDisposeStateNotifierProvider<StayListNotifier<StayListing>, StayListState<StayListing>> provider;
  final List<Widget> header;
  final String emptyTitle;
  final String? emptyHint;
  final void Function(StayListing)? onBook;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(provider);
    final notifier = ref.read(provider.notifier);
    _listenRefresh(ref, context, provider);
    final early = _loadingOrError(context, state, header, notifier.refresh);
    if (early != null) return early;
    return ArahPageList(
      onRefresh: notifier.refresh,
      gap: ArahSpace.md,
      children: [
        ...header,
        if (state.items.isEmpty) ArahEmptyState(symbol: 'cottage', title: emptyTitle, description: emptyHint),
        for (final listing in state.items)
          StayCard(
            listing: listing,
            onTap: () => context.push('/stays/${listing.id}'),
            onBook: onBook == null || listing.isHost ? null : () => onBook!(listing),
          ),
        ..._footer(context, state, notifier.loadMore),
      ],
    );
  }
}

class _RequestsList extends ConsumerWidget {
  const _RequestsList({super.key, required this.listKey, required this.header, required this.emptyTitle});

  final StayListKey listKey;
  final List<Widget> header;
  final String emptyTitle;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(stayRequestsProvider(listKey));
    final notifier = ref.read(stayRequestsProvider(listKey).notifier);
    _listenRefresh(ref, context, stayRequestsProvider(listKey));
    final early = _loadingOrError(context, state, header, notifier.refresh);
    if (early != null) return early;
    return ArahPageList(
      onRefresh: notifier.refresh,
      gap: ArahSpace.md,
      children: [
        ...header,
        if (state.items.isEmpty) ArahEmptyState(symbol: 'calendar_month', title: emptyTitle),
        for (final request in state.items) StayRequestCard(request: request),
        ..._footer(context, state, notifier.loadMore),
      ],
    );
  }
}

/// Para quem hospeda: pedidos recebidos primeiro (é o que pede ação), depois as hospedagens.
class _HostingTab extends ConsumerWidget {
  const _HostingTab({
    super.key,
    required this.territoryId,
    required this.header,
    required this.isResident,
    required this.onHost,
  });

  final String territoryId;
  final List<Widget> header;
  final bool isResident;
  final VoidCallback onHost;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final key = (territoryId: territoryId, mine: true);
    final listings = ref.watch(stayListingsProvider(key));
    final requests = ref.watch(stayRequestsProvider(key));
    final listingsNotifier = ref.read(stayListingsProvider(key).notifier);
    final requestsNotifier = ref.read(stayRequestsProvider(key).notifier);
    _listenRefresh(ref, context, stayListingsProvider(key));
    _listenRefresh(ref, context, stayRequestsProvider(key));

    Future<void> refresh() => Future.wait([listingsNotifier.refresh(), requestsNotifier.refresh()]);

    final top = [
      ...header,
      if (isResident)
        ArahButton(label: l10n.stayHostCta, symbol: 'add', expand: true, onPressed: onHost)
      else
        ArahNotice(symbol: 'lock', tone: ArahTone.neutral, child: Text(l10n.stayOnlyResidents, style: context.type.bodySm)),
    ];
    final early = _loadingOrError(context, listings, top, refresh);
    if (early != null) return early;

    return ArahPageList(
      onRefresh: refresh,
      gap: ArahSpace.md,
      children: [
        ...top,
        if (listings.items.isNotEmpty || requests.items.isNotEmpty || requests.error != null) ...[
          ArahEyebrow(l10n.stayRequestsReceived),
          if (requests.isLoading && requests.items.isEmpty)
            const Center(child: CircularProgressIndicator())
          else if (requests.error != null && requests.items.isEmpty)
            ArahErrorState(
              message: requests.error is ApiException ? (requests.error as ApiException).userMessage : l10n.errorLoad,
              retryLabel: l10n.tryAgain,
              onRetry: requestsNotifier.refresh,
            )
          else if (requests.items.isEmpty)
            Text(l10n.stayNoRequestsReceived, style: context.type.bodySm)
          else
            for (final request in requests.items) StayRequestCard(request: request),
          ..._footer(context, requests, requestsNotifier.loadMore),
          ArahEyebrow(l10n.stayMyListings),
        ],
        if (listings.items.isEmpty && isResident)
          ArahEmptyState(symbol: 'cottage', title: l10n.staysEmptyHosting, description: l10n.staysEmptyHostingHint),
        for (final listing in listings.items)
          StayCard(listing: listing, onTap: () => context.push('/stays/${listing.id}')),
        ..._footer(context, listings, listingsNotifier.loadMore),
      ],
    );
  }
}
