import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../demands/presentation/demands_providers.dart';
import '../../../events/presentation/providers/territory_events_provider.dart';
import '../../../governance/presentation/providers/governance_provider.dart';
import '../../../group_buys/presentation/group_buys_providers.dart';

/// Tipos de cartão contextual no feed (ADR-026, redesign B): entidades que já
/// existem em outras jornadas e passam a aparecer entre as publicações.
enum FeedContextKind { event, voting, groupBuy, need, offer, trade }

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
}

/// Itens contextuais do território: próximos eventos, votações abertas,
/// compras coletivas abertas e pedidos/ofertas/trocas em aberto, intercalados
/// por tipo para o feed não virar uma lista de um só domínio.
final feedContextItemsProvider =
    Provider.autoDispose.family<List<FeedContextItem>, String>((ref, territoryId) {
  if (territoryId.isEmpty) return const [];
  final now = DateTime.now().toUtc();
  final tq = 'territoryId=$territoryId';

  final events = ref
      .watch(territoryEventsProvider(territoryId))
      .items
      .where((e) => e.startsAtUtc.isAfter(now) && e.status.toLowerCase() != 'cancelled')
      .take(2)
      .map((e) => FeedContextItem(
            kind: FeedContextKind.event,
            id: e.id,
            title: e.title,
            subtitle: e.locationLabel,
            date: e.startsAtUtc.toLocal(),
            route: '/events?$tq',
          ))
      .toList();

  final votings = ref
      .watch(governanceProvider(territoryId))
      .votings
      .where((v) => v.status.toLowerCase() == 'open')
      .take(1)
      .map((v) => FeedContextItem(
            kind: FeedContextKind.voting,
            id: v.id,
            title: v.title,
            subtitle: v.description.isEmpty ? null : v.description,
            route: '/governance?$tq',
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
            subtitle: g.organizerName.isEmpty ? null : g.organizerName,
            progress: (g.totalQuantity / g.goalQuantity).clamp(0, 1).toDouble(),
            progressLabel: '${g.totalQuantity}/${g.goalQuantity} ${g.unit}',
            route: '/group-buys/${g.id}',
          ))
      .toList();

  final demands = ref
      .watch(demandsListProvider((territoryId: territoryId, mine: false, direction: null)))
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
            subtitle: d.creatorName.isEmpty ? null : d.creatorName,
            route: '/demands/${d.id}',
          ))
      .toList();

  // Intercala os domínios: evento, pedido, votação, compra coletiva, …
  final lanes = [events, demands, votings, groupBuys];
  final out = <FeedContextItem>[];
  for (var i = 0; lanes.any((l) => i < l.length); i++) {
    for (final lane in lanes) {
      if (i < lane.length) out.add(lane[i]);
    }
  }
  return out;
});
