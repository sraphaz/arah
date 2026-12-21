import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/providers/app_providers.dart';
import '../demands/presentation/demands_providers.dart';
import '../home/presentation/providers/territory_attention_providers.dart';
import '../marketplace/data/repositories/marketplace_repository.dart';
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

/// Minúsculas e sem acento: "Mutirão" acha "mutirao" e vice-versa.
String normalizeSearch(String text) {
  const from = 'áàâãäéèêëíìîïóòôõöúùûüçñ';
  const to = 'aaaaaeeeeiiiiooooouuuucn';
  final lower = text.toLowerCase();
  final out = StringBuffer();
  for (final ch in lower.split('')) {
    final i = from.indexOf(ch);
    out.write(i < 0 ? ch : to[i]);
  }
  return out.toString();
}

/// Todas as palavras da busca aparecem em algum dos textos.
bool matchesSearch(String query, Iterable<String?> texts) {
  final words = normalizeSearch(query).split(RegExp(r'\s+')).where((w) => w.isNotEmpty);
  final haystack = normalizeSearch(texts.whereType<String>().join(' '));
  return words.every(haystack.contains);
}

/// Mínimo de letras para buscar conteúdo do território.
const kSearchMinChars = 2;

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
      final page = await ref.watch(projectsRepositoryProvider).list(tid, filter: 'near');
      return [
        for (final p in page.items)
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
      final events = await ref.watch(upcomingEventsProvider(tid).future);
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
      final page = await ref.watch(demandsRepositoryProvider).list(tid);
      return [
        for (final d in page.items)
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
      final items = await MarketplaceRepository(client: ref.watch(bffClientProvider))
          .search(territoryId: tid, query: q, pageSize: 10);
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
