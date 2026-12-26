import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/alerts/data/models/official_alert.dart';
import 'package:arah_app/features/events/data/models/event_item.dart';
import 'package:arah_app/features/feed/presentation/providers/today_provider.dart';
import 'package:arah_app/features/feed/presentation/widgets/today_strip.dart';
import 'package:arah_app/features/projects/data/project.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

final _now = DateTime.utc(2026, 12, 26, 12);

EventItem _event(String id, DateTime start) => EventItem.fromJson({
      'id': id,
      'territoryId': 't1',
      'title': 'Evento $id',
      'startsAtUtc': start.toIso8601String(),
      'endsAtUtc': start.add(const Duration(hours: 1)).toIso8601String(),
      'status': 'SCHEDULED',
    });

const _alert = OfficialAlert(postId: 'a1', title: 'Onda de calor', attribution: 'INMET', severity: 'warning');
const _project = Project(
    id: 'p1', territoryId: 't1', title: 'Mata ciliar', goal: '', area: 'Other', status: 'Active', creatorName: '');

Widget _app(TodayDigest digest) => ProviderScope(
      overrides: [todayDigestProvider('t1').overrideWith((ref) => digest)],
      child: MaterialApp(
        theme: AppTheme.dark,
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: const Scaffold(body: TodayStrip(territoryId: 't1')),
      ),
    );

void main() {
  test('AC-F67-13: escolhe o próximo evento da semana e ignora passado e distante', () {
    final digest = todayDigest(now: _now, events: [
      _event('longe', _now.add(const Duration(days: 20))),
      _event('sexta', _now.add(const Duration(days: 5))),
      _event('amanha', _now.add(const Duration(days: 1))),
      _event('ontem', _now.subtract(const Duration(days: 1))),
    ]);
    expect(digest.event?.id, 'amanha');
    expect(todayDigest(now: _now, events: [_event('longe', _now.add(const Duration(days: 20)))]).isEmpty, isTrue);
  });

  testWidgets('AC-F67-13: mostra uma linha por assunto', (tester) async {
    await tester.pumpWidget(_app(TodayDigest(alert: _alert, event: _event('e1', _now), project: _project)));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('today-alert')), findsOneWidget);
    expect(find.text('Evento e1'), findsOneWidget);
    expect(find.text('Mata ciliar'), findsOneWidget);
  });

  testWidgets('sem nada, a faixa não aparece', (tester) async {
    await tester.pumpWidget(_app(const TodayDigest()));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('today-strip')), findsNothing);
  });
}
