import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../core/design_system.dart';
import '../../core/providers/territory_provider.dart';
import '../../l10n/app_localizations.dart';
import '../marketplace/data/models/marketplace_item.dart';
import '../marketplace/presentation/screens/product_detail_screen.dart';
import '../demands/presentation/create_demand_sheet.dart';
import 'search_providers.dart';

/// Uma função do app no diretório da busca.
class SearchFunction {
  const SearchFunction(this.title, this.symbol, this.route, this.keywords, this.tone);

  final String title;
  final String symbol;
  final String route;

  /// Outras palavras que levam a esta função ("carona" → Entregas).
  final String keywords;
  final ArahTone tone;
}

/// Diretório das funções, na ordem em que aparecem sem busca.
List<SearchFunction> searchFunctions(AppLocalizations l10n, String territoryId) {
  final tq = territoryId.isEmpty ? '' : '?territoryId=$territoryId';
  return [
    SearchFunction(l10n.projectsTitle, 'forest', '/projects', l10n.searchKwProjects, ArahTone.canopy),
    SearchFunction(l10n.insightsTitle, 'monitoring', '/insights', l10n.searchKwInsights, ArahTone.event),
    SearchFunction(l10n.events, 'event', '/events$tq', l10n.searchKwEvents, ArahTone.event),
    SearchFunction(l10n.serviceDemands, 'swap_horiz', '/demands', l10n.searchKwDemands, ArahTone.water),
    SearchFunction(l10n.serviceTrades, 'handshake', '/trades', l10n.searchKwTrades, ArahTone.water),
    SearchFunction(l10n.marketplace, 'storefront', '/marketplace', l10n.searchKwMarket, ArahTone.alert),
    SearchFunction(l10n.serviceGroupBuy, 'groups', '/group-buys', l10n.searchKwGroupBuy, ArahTone.alert),
    SearchFunction(l10n.serviceDeliveries, 'local_shipping', '/deliveries', l10n.searchKwDeliveries, ArahTone.water),
    SearchFunction(l10n.serviceHosting, 'cottage', '/stays', l10n.searchKwHosting, ArahTone.alert),
    SearchFunction(l10n.governance, 'how_to_vote', '/governance$tq', l10n.searchKwGovernance, ArahTone.alert),
    SearchFunction(l10n.map, 'map', '/map$tq', l10n.searchKwMap, ArahTone.canopy),
    SearchFunction(l10n.assetsTitle, 'water_drop', '/assets', l10n.searchKwAssets, ArahTone.canopy),
    SearchFunction(l10n.alertsTitle, 'warning', '/alerts', l10n.searchKwAlerts, ArahTone.alert),
    SearchFunction(l10n.serviceWellness, 'self_improvement', '/wellness', l10n.searchKwWellness, ArahTone.event),
    SearchFunction(l10n.serviceWallet, 'account_balance_wallet', '/wallet', l10n.searchKwWallet, ArahTone.alert),
    SearchFunction(l10n.chat, 'forum', '/chat', l10n.searchKwChat, ArahTone.water),
  ];
}

/// Busca do território (ponto 5 dos refinamentos): uma caixa que acha as funções do app e o que
/// está acontecendo agora — projetos, eventos, votações, pedidos, ofertas, trocas e produtos.
/// Sem texto, mostra o diretório de funções.
class SearchScreen extends ConsumerStatefulWidget {
  const SearchScreen({super.key, this.initialQuery = ''});

  final String initialQuery;

  @override
  ConsumerState<SearchScreen> createState() => _SearchScreenState();
}

class _SearchScreenState extends ConsumerState<SearchScreen> {
  late final TextEditingController _controller = TextEditingController(text: widget.initialQuery);
  late String _query = widget.initialQuery;
  Timer? _debounce;

  @override
  void dispose() {
    _debounce?.cancel();
    _controller.dispose();
    super.dispose();
  }

  void _onChanged(String value) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 300), () {
      if (mounted) setState(() => _query = value.trim());
    });
  }

  void _clear() {
    _debounce?.cancel();
    _controller.clear();
    setState(() => _query = '');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final tid = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final functions = searchFunctions(l10n, tid);
    final q = _query;
    final matchingFunctions =
        q.isEmpty ? functions : functions.where((f) => matchesSearch(q, [f.title, f.keywords])).toList();
    final searchContent = tid.isNotEmpty && q.length >= kSearchMinChars;
    final hits = searchContent ? ref.watch(territorySearchProvider((territoryId: tid, query: q))) : null;

    return ArahPage(
      title: l10n.searchTitle,
      body: ListView(
        key: const ValueKey('search-list'),
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, ArahSpace.xxl),
        children: [
          TextField(
            key: const ValueKey('search-field'),
            controller: _controller,
            autofocus: widget.initialQuery.isEmpty,
            textInputAction: TextInputAction.search,
            onChanged: _onChanged,
            onSubmitted: (v) {
              _debounce?.cancel();
              setState(() => _query = v.trim());
            },
            decoration: InputDecoration(
              hintText: l10n.searchHint,
              prefixIcon: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 12),
                child: ArahMaterialSymbol('search', size: 22, color: context.appColors.primary),
              ),
              prefixIconConstraints: const BoxConstraints(minWidth: 44, minHeight: 44),
              suffixIcon: _controller.text.isEmpty
                  ? null
                  : IconButton(
                      key: const ValueKey('search-clear'),
                      tooltip: l10n.searchClear,
                      onPressed: _clear,
                      icon: const ArahMaterialSymbol('close', size: 20, color: AppDesignTokens.onSurfaceSubtle),
                    ),
            ),
          ),
          if (q.isNotEmpty && q.length < kSearchMinChars) ...[
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.searchTypeMore, style: context.type.meta),
          ],
          if (hits != null) ..._contentSection(context, l10n, hits, q),
          const SizedBox(height: ArahSpace.xl),
          ArahSectionLabel(q.isEmpty ? l10n.searchAllFunctions : l10n.searchFunctions, symbol: 'apps'),
          const SizedBox(height: ArahSpace.sm),
          if (matchingFunctions.isEmpty)
            Text(l10n.searchNoFunctions, style: context.type.meta)
          else
            for (final f in matchingFunctions)
              ArahListItem(
                key: ValueKey('search-function-${f.route}'),
                leading: ArahIconTile(symbol: f.symbol, tone: f.tone),
                title: f.title,
                trailing: const ArahChevron(),
                onTap: () => context.push(f.route),
              ),
        ],
      ),
    );
  }

  List<Widget> _contentSection(
    BuildContext context,
    AppLocalizations l10n,
    AsyncValue<List<SearchHit>> hits,
    String q,
  ) {
    return [
      const SizedBox(height: ArahSpace.xl),
      ArahSectionLabel(l10n.searchInTerritory, symbol: 'travel_explore'),
      const SizedBox(height: ArahSpace.sm),
      hits.when(
        loading: () => const SizedBox(height: 3 * 72, child: ArahListSkeleton(itemCount: 3)),
        error: (_, __) => Text(l10n.errorSearch, style: context.type.meta),
        data: (items) => items.isEmpty
            ? _NothingFound(query: q)
            : Column(
                children: [
                  for (final hit in items) _HitRow(hit: hit),
                ],
              ),
      ),
    ];
  }
}

/// Nada encontrado não é o fim: a pessoa pergunta aos vizinhos ou põe o lugar no mapa.
class _NothingFound extends ConsumerWidget {
  const _NothingFound({required this.query});

  final String query;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final tid = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.searchNothingFound(query), key: const ValueKey('search-empty'), style: context.type.meta),
        const SizedBox(height: ArahSpace.sm),
        ArahButton(
          key: const ValueKey('search-ask-neighbors'),
          label: l10n.searchAskNeighbors,
          symbol: 'volunteer_activism',
          kind: ArahButtonKind.secondary,
          expand: true,
          onPressed: () async {
            final created = await showCreateDemandSheet(context, territoryId: tid, initialDirection: 'Need');
            if (created != null && context.mounted) context.push('/demands/${created.demand.id}');
          },
        ),
        const SizedBox(height: ArahSpace.xs),
        ArahButton(
          key: const ValueKey('search-suggest-place'),
          label: l10n.searchSuggestPlace,
          symbol: 'map',
          kind: ArahButtonKind.ghost,
          expand: true,
          onPressed: () => context.push('/map'),
        ),
      ],
    );
  }
}

class _HitRow extends StatelessWidget {
  const _HitRow({required this.hit});

  final SearchHit hit;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (label, symbol, tone) = switch (hit.kind) {
      SearchHitKind.place => (
          (hit.placeKind ?? '').isEmpty ? l10n.searchPlace : l10n.mapPlaceKind(hit.placeKind!),
          'location_on',
          ArahTone.water,
        ),
      SearchHitKind.project => (l10n.feedCtxProject, 'forest', ArahTone.canopy),
      SearchHitKind.event => (l10n.feedCtxEvent, 'event', ArahTone.event),
      SearchHitKind.voting => (l10n.feedCtxVoting, 'how_to_vote', ArahTone.alert),
      SearchHitKind.need => (l10n.feedCtxNeed, 'volunteer_activism', ArahTone.water),
      SearchHitKind.offer => (l10n.feedCtxOffer, 'redeem', ArahTone.canopy),
      SearchHitKind.trade => (l10n.feedCtxTrade, 'handshake', ArahTone.canopy),
      SearchHitKind.product => (l10n.searchProduct, 'storefront', ArahTone.alert),
    };
    final author = hit.author?.trim();
    final km = hit.distanceKm;
    final distance = km == null
        ? null
        : km < 1
            ? l10n.distanceMeters('${(km * 100).round() * 10}')
            : l10n.distanceKm(NumberFormat('0.#', Localizations.localeOf(context).toLanguageTag()).format(km));
    final meta = [label, if (author != null && author.isNotEmpty) author, if (distance != null) distance].join(' · ');
    return Padding(
      padding: const EdgeInsets.only(bottom: ArahSpace.sm),
      child: ArahListItem(
        key: ValueKey('search-hit-${hit.kind.name}-${hit.id}'),
        leading: ArahIconTile(symbol: symbol, tone: tone),
        title: hit.title,
        subtitle: meta,
        trailing: const ArahChevron(),
        onTap: () {
          final payload = hit.payload;
          if (payload is MarketplaceSearchItem) {
            Navigator.of(context).push(MaterialPageRoute<void>(builder: (_) => ProductDetailScreen(item: payload)));
          } else if (payload != null) {
            context.push(hit.route, extra: payload);
          } else {
            context.push(hit.route);
          }
        },
      ),
    );
  }
}
