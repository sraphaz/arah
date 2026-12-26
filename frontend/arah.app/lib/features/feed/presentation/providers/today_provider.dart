import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../alerts/data/models/official_alert.dart';
import '../../../alerts/presentation/providers/alerts_provider.dart';
import '../../../events/data/models/event_item.dart';
import '../../../home/presentation/providers/territory_attention_providers.dart';
import '../../../projects/data/project.dart';
import '../../../projects/presentation/projects_providers.dart';

/// O que cabe na faixa "Hoje": um alerta, um evento e algo que precisa de ajuda.
class TodayDigest {
  const TodayDigest({this.alert, this.event, this.project});

  final OfficialAlert? alert;
  final EventItem? event;
  final Project? project;

  bool get isEmpty => alert == null && event == null && project == null;
}

/// Evento mais longe que isto não é assunto de hoje.
const todayEventWindow = Duration(days: 7);

/// Escolhe o mais importante de cada assunto. Os alertas já vêm do mais grave para o mais leve.
TodayDigest todayDigest({
  Iterable<OfficialAlert> alerts = const [],
  Iterable<EventItem> events = const [],
  Iterable<Project> projects = const [],
  required DateTime now,
}) {
  final limit = now.add(todayEventWindow);
  EventItem? next;
  for (final event in events) {
    if (event.isCancelled || event.startsAtUtc.isBefore(now) || event.startsAtUtc.isAfter(limit)) continue;
    if (next == null || event.startsAtUtc.isBefore(next.startsAtUtc)) next = event;
  }
  return TodayDigest(alert: alerts.firstOrNull, event: next, project: projects.firstOrNull);
}

/// Junta o que o app já carrega; uma fonte que falha só deixa de fora a sua linha.
final todayDigestProvider = Provider.autoDispose.family<TodayDigest, String>((ref, territoryId) {
  if (territoryId.isEmpty) return const TodayDigest();
  return todayDigest(
    alerts: ref.watch(officialAlertsProvider(territoryId)).valueOrNull?.items ?? const [],
    events: ref.watch(upcomingEventsProvider(territoryId)).valueOrNull ?? const [],
    projects: ref.watch(projectsNeedingHelpProvider(territoryId)).valueOrNull ?? const [],
    now: DateTime.now(),
  );
});
