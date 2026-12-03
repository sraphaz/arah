import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/features/events/data/models/event_item.dart';
import 'package:arah_app/features/events/presentation/providers/territory_events_provider.dart';
import 'package:arah_app/features/events/presentation/screens/events_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:intl/intl.dart';

class _FakeEventsNotifier extends TerritoryEventsNotifier {
  _FakeEventsNotifier(super.ref, super.territoryId, List<EventItem> items) {
    state = TerritoryEventsState(items: items);
  }

  @override
  Future<void> loadPage(int pageNumber, {required bool append}) async {}

  @override
  Future<void> refresh() async {}
}

void main() {
  testWidgets('data do evento segue o idioma do app, não o padrão do Intl',
      (tester) async {
    final previous = Intl.defaultLocale;
    Intl.defaultLocale = 'en_US';
    addTearDown(() => Intl.defaultLocale = previous);

    // Quinta-feira, 10 de dezembro de 2026, 15h (local).
    final start = DateTime(2026, 12, 10, 15);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        currentTerritoryNameProvider.overrideWithValue('Camburi'),
        territoryEventsProvider('t1').overrideWith((ref) => _FakeEventsNotifier(ref, 't1', [
              EventItem(
                id: 'e1',
                territoryId: 't1',
                title: 'Roda de conversa',
                startsAtUtc: start.toUtc(),
                endsAtUtc: start.add(const Duration(hours: 2)).toUtc(),
                locationLabel: 'Capela',
                status: 'Scheduled',
              ),
            ])),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: EventsScreen(territoryId: 't1'),
      ),
    ));
    await tester.pumpAndSettle();

    expect(find.text('DEZ'), findsOneWidget);
    expect(find.textContaining('qui'), findsOneWidget);
    expect(find.text('DEC'), findsNothing);
  });
}
