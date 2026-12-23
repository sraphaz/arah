import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../demands/data/demand.dart';
import '../../../demands/presentation/demands_providers.dart';
import '../../../group_buys/presentation/group_buys_providers.dart';
import '../../../home/presentation/providers/territory_attention_providers.dart';
import '../../../media/data/media_item.dart';
import '../../../projects/presentation/projects_providers.dart';

/// Tipos de cartão contextual no feed (ADR-026, redesign B): entidades que já
/// existem em outras jornadas e passam a aparecer entre as publicações.
enum FeedContextKind { event, voting, groupBuy, need, offer, trade, project }

/// Resumo de uma entidade para o cartão contextual. O cartão só mostra e leva
/// à jornada da entidade; não duplica a regra de negócio dela.
class FeedContextItem {
  const FeedContextItem({
    required this.kind,
    required this.id,
    required this.title,
    required this.route,
    this.subtitle,
    this.date,
    this.progress,
    this.progressLabel,
    this.imageUrl,
    this.authorName,
  });

  final FeedContextKind kind;
  final String id;
  final String title;
  final String route;
  final String? subtitle;
  final DateTime? date;

  /// 0..1 (compra coletiva).
  final double? progress;
  final String? progressLabel;

  /// Capa da entidade (primeira foto), quando houver.
  final String? imageUrl;

  /// Quem organiza, pede, oferece ou propõe (aparece com avatar no cartão).
  final String? authorName;
}

/// Itens contextuais do território: próximos eventos, votações abertas,
/// compras coletivas abertas e pedidos/ofertas/trocas em aberto, intercalados
/// por tipo para o feed não virar uma lista de um só domínio.
final feedContextItemsProvider =
    Provider.autoDispose.family<List<FeedContextItem>, String>((ref, territoryId) {
  if (territoryId.isEmpty) return const [];
  final tq = 'territoryId=$territoryId';

  final events = (ref.watch(upcomingEventsProvider(territoryId)).valueOrNull ?? const [])
      .take(2)
      .map((e) => FeedContextItem(
            kind: FeedContextKind.event,
            id: e.id,
            title: e.title,
            subtitle: e.locationLabel,
            date: e.startsAtUtc.toLocal(),
            imageUrl: e.coverUrl,
            authorName: e.createdByDisplayName,
            route: '/events/${e.id}?$tq',
          ))
      .toList();

  final votings = (ref.watch(openVotingsProvider(territoryId)).valueOrNull ?? const [])
      .take(1)
      .map((v) => FeedContextItem(
            kind: FeedContextKind.voting,
            id: v.id,
            title: v.title,
            subtitle: v.description.isEmpty ? null : v.description,
            route: '/governance/votings/${v.id}?$tq',
          ))
      .toList();

  final groupBuys = ref
      .watch(groupBuysListProvider((territoryId: territoryId, mine: false)))
      .items
      .where((g) => g.isOpen && g.goalQuantity > 0)
      .take(1)
      .map((g) => FeedContextItem(
            kind: FeedContextKind.groupBuy,
            id: g.id,
            title: g.title,
            authorName: g.organizerName,
            progress: (g.totalQuantity / g.goalQuantity).clamp(0, 1).toDouble(),
            progressLabel: '${g.totalQuantity}/${g.goalQuantity} ${g.unit}',
            imageUrl: mediaCoverUrl(g.media),
            route: '/group-buys/${g.id}',
          ))
      .toList();

  final demands = ref
      .watch(demandsListProvider((territoryId: territoryId, mine: false, direction: null, filter: noDemandsFilter)))
      .items
      .where((d) => d.isOpen && !d.isMine)
      .take(2)
      .map((d) => FeedContextItem(
            kind: switch (d.direction.toLowerCase()) {
              'offer' => FeedContextKind.offer,
              'trade' => FeedContextKind.trade,
              _ => FeedContextKind.need,
            },
            id: d.id,
            title: d.title,
            subtitle: d.description.isEmpty ? null : d.description,
            authorName: d.creatorName,
            imageUrl: mediaCoverUrl(d.media),
            route: '/demands/${d.id}',
          ))
      .toList();

  // Projetos com necessidades em aberto (FASE63): o cartão leva ao "o que falta".
  final projects = (ref.watch(projectsNeedingHelpProvider(territoryId)).valueOrNull ?? const [])
      .take(1)
      .map((p) => FeedContextItem(
            kind: FeedContextKind.project,
            id: p.id,
            title: p.title,
            subtitle: p.goal.isEmpty ? null : p.goal,
            progress: p.steps.isEmpty ? null : p.progressPercent / 100,
            imageUrl: p.coverUrl,
            authorName: p.creatorName,
            route: '/projects/${p.id}',
          ))
      .toList();

  // Intercala os domínios: projeto, evento, pedido, votação, compra coletiva, …
  final lanes = [projects, events, demands, votings, groupBuys];
  final out = <FeedContextItem>[];
  for (var i = 0; lanes.any((l) => i < l.length); i++) {
    for (final lane in lanes) {
      if (i < lane.length) out.add(lane[i]);
    }
  }
  return out;
});
