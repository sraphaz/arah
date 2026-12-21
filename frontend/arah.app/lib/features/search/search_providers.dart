import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/providers/app_providers.dart';
import '../demands/data/demand.dart';
import '../demands/presentation/demands_providers.dart';
import '../events/data/models/event_item.dart';
import '../events/presentation/providers/territory_events_provider.dart';
import '../home/presentation/providers/territory_attention_providers.dart';
import '../marketplace/data/repositories/marketplace_repository.dart';
import '../projects/data/project.dart';
import '../projects/presentation/projects_providers.dart';

/// Tipo de um resultado de busca no território.
enum SearchHitKind { project, event, voting, need, offer, trade, product }

/// Um resultado de busca: o que é, o título, uma linha de contexto e para onde leva.
class SearchHit {
  const SearchHit({
    required this.kind,
    required this.id,
    required this.title,
    required this.route,
    this.subtitle,
    this.author,
    this.payload,
  });

  final SearchHitKind kind;
  final String id;
  final String title;
  final String route;
  final String? subtitle;

  /// Quem criou, organiza, pede ou vende.
  final String? author;

  /// O objeto original, quando a tela de destino precisa dele (produto).
  final Object? payload;
}

/// Minúsculas e sem acento: "Mutirão" acha "mutirao" e vice-versa. Tira também os acentos que
/// vêm separados da letra (texto colado pode trazer "a" + til combinante).
String normalizeSearch(String text) {
  const from = 'áàâãäéèêëíìîïóòôõöúùûüçñ';
  const to = 'aaaaaeeeeiiiiooooouuuucn';
  final lower = text.toLowerCase().replaceAll(RegExp('[\u0300-\u036f]'), '');
  final out = StringBuffer();
  for (final ch in lower.split('')) {
    final i = from.indexOf(ch);
    out.write(i < 0 ? ch : to[i]);
  }
  return out.toString();
}

/// Repositório do mercado para a busca (sobrescrito nos testes).
final searchMarketplaceRepositoryProvider =
    Provider<MarketplaceRepository>((ref) => MarketplaceRepository(client: ref.watch(bffClientProvider)));

/// Todas as palavras da busca aparecem em algum dos textos.
bool matchesSearch(String query, Iterable<String?> texts) {
  final words = normalizeSearch(query).split(RegExp(r'\s+')).where((w) => w.isNotEmpty);
  final haystack = normalizeSearch(texts.whereType<String>().join(' '));
  return words.every(haystack.contains);
}

/// Mínimo de letras para buscar conteúdo do território.
const kSearchMinChars = 2;

/// Páginas lidas por fonte (a busca filtra no app; o mercado busca no servidor).
const kSearchMaxPages = 3;

typedef TerritorySearchKey = ({String territoryId, String query});

/// Busca no que está acontecendo no território: projetos, próximos eventos, votações abertas,
/// pedidos, ofertas e trocas em aberto (filtrados aqui) e produtos do mercado (busca do servidor).
/// Cada fonte que falhar fica de fora; as outras aparecem mesmo assim.
final territorySearchProvider =
    FutureProvider.autoDispose.family<List<SearchHit>, TerritorySearchKey>((ref, key) async {
  final q = key.query.trim();
  final tid = key.territoryId;
  if (tid.isEmpty || q.length < kSearchMinChars) return const [];

  Future<List<SearchHit>> safe(Future<List<SearchHit>> Function() load) async {
    try {
      return await load();
    } catch (_) {
      return const [];
    }
  }

  final results = await Future.wait([
    safe(() async {
      final repo = ref.watch(projectsRepositoryProvider);
      final all = <Project>[];
      for (var n = 1; n <= kSearchMaxPages; n++) {
        final page = await repo.list(tid, filter: 'near', page: n);
        all.addAll(page.items);
        if (!page.hasMore) break;
      }
      return [
        for (final p in all)
          if (matchesSearch(q, [p.title, p.goal, p.creatorName]))
            SearchHit(
              kind: SearchHitKind.project,
              id: p.id,
              title: p.title,
              subtitle: p.goal.isEmpty ? null : p.goal,
              author: p.creatorName,
              route: '/projects/${p.id}',
            ),
      ];
    }),
    safe(() async {
      // Mais eventos que os dez de "Precisa de você": a busca precisa achar os de daqui a semanas.
      final now = DateTime.now().toUtc();
      final repo = ref.watch(eventsRepositoryProvider);
      final events = <EventItem>[];
      for (var n = 1; n <= kSearchMaxPages; n++) {
        final page = await repo.getTerritoryEvents(
          territoryId: tid,
          pageNumber: n,
          pageSize: 50,
          from: now,
          status: 'Scheduled',
        );
        events.addAll(page.items.where((e) => !e.isCancelled));
        if (!page.hasMore) break;
      }
      return [
        for (final e in events)
          if (matchesSearch(q, [e.title, e.description, e.locationLabel, e.createdByDisplayName]))
            SearchHit(
              kind: SearchHitKind.event,
              id: e.id,
              title: e.title,
              subtitle: e.locationLabel,
              author: e.createdByDisplayName,
              route: '/events/${e.id}?territoryId=$tid',
              // A tela do evento recebe o próprio evento: ele pode não estar nas listas curtas dela.
              payload: e,
            ),
      ];
    }),
    safe(() async {
      final votings = await ref.watch(openVotingsProvider(tid).future);
      return [
        for (final v in votings)
          if (matchesSearch(q, [v.title, v.description]))
            SearchHit(
              kind: SearchHitKind.voting,
              id: v.id,
              title: v.title,
              subtitle: v.description.isEmpty ? null : v.description,
              route: '/governance/votings/${v.id}?territoryId=$tid',
            ),
      ];
    }),
    safe(() async {
      // Pedidos e ofertas vêm sem trocas: as trocas são outra lista no servidor.
      final repo = ref.watch(demandsRepositoryProvider);
      final all = <Demand>[];
      for (final direction in <String?>[null, 'Trade']) {
        for (var n = 1; n <= kSearchMaxPages; n++) {
          final page = await repo.list(tid, page: n, direction: direction);
          all.addAll(page.items);
          if (!page.hasMore) break;
        }
      }
      // Um pedido que venha nas duas listas aparece uma vez só.
      final seen = <String>{};
      return [
        for (final d in all.where((d) => seen.add(d.id)))
          if (matchesSearch(q, [d.title, d.description, d.category, d.wants, d.creatorName]))
            SearchHit(
              kind: switch (d.direction.toLowerCase()) {
                'offer' => SearchHitKind.offer,
                'trade' => SearchHitKind.trade,
                _ => SearchHitKind.need,
              },
              id: d.id,
              title: d.title,
              subtitle: d.description.isEmpty ? null : d.description,
              author: d.creatorName,
              route: '/demands/${d.id}',
            ),
      ];
    }),
    safe(() async {
      // O servidor compara sem tirar acento: além da busca dele, a primeira página do mercado é
      // filtrada aqui (assim "cafe" acha "Café").
      final repo = ref.watch(searchMarketplaceRepositoryProvider);
      final byServer = await repo.search(territoryId: tid, query: q, pageSize: 10);
      final recent = await repo.search(territoryId: tid, pageSize: 50);
      final seen = <String>{};
      final items = [
        for (final m in [...byServer, ...recent.where((m) => matchesSearch(q, [m.title, m.description, m.storeName]))])
          if (seen.add(m.id)) m,
      ];
      return [
        for (final m in items)
          SearchHit(
            kind: SearchHitKind.product,
            id: m.id,
            title: m.title,
            subtitle: m.description.isEmpty ? null : m.description,
            author: m.storeName,
            route: '',
            payload: m,
          ),
      ];
    }),
  ]);
  return [for (final r in results) ...r];
});
