import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/events/data/models/event_item.dart';
import 'package:arah_app/features/events/data/repositories/events_repository.dart';
import 'package:arah_app/features/events/presentation/providers/territory_events_provider.dart';
import 'package:arah_app/features/events/presentation/screens/event_detail_screen.dart';
import 'package:arah_app/features/events/presentation/screens/event_link_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

/// Repositório em memória: grava as chamadas e devolve uma página fixa.
class _FakeEventsRepository implements EventsRepository {
  _FakeEventsRepository(this.event);

  final EventItem event;
  final calls = <String>[];

  @override
  Future<EventsPage> getTerritoryEvents({
    required String territoryId,
    int pageNumber = 1,
    int pageSize = 20,
    DateTime? from,
    DateTime? to,
    String? status,
  }) async =>
      EventsPage(items: [event], hasMore: false, pageNumber: 1);

  @override
  Future<void> participate({required String eventId, required String status}) async =>
      calls.add('participate:$status');

  @override
  Future<void> withdraw(String eventId) async => calls.add('withdraw');

  @override
  Future<void> cancel(String eventId) async => calls.add('cancel');

  @override
  Future<List<EventParticipant>> participants(String eventId) async => const [
        EventParticipant(userId: 'u2', displayName: 'Dona Lúcia', status: 'CONFIRMED'),
        EventParticipant(userId: 'u3', displayName: 'Bruno', status: 'INTERESTED'),
      ];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

EventItem _event({String? owner}) => EventItem(
      id: 'e1',
      territoryId: 't1',
      title: 'Mutirão na praia',
      description: 'Traga luvas.',
      startsAtUtc: DateTime.utc(2026, 12, 12, 12),
      endsAtUtc: DateTime.utc(2026, 12, 12, 14),
      locationLabel: 'Praia de Camburi',
      status: 'SCHEDULED',
      createdByDisplayName: 'Conselho',
      createdByUserId: owner,
      participants: const EventParticipantsSummary(interestedCount: 1, confirmedCount: 1),
      userParticipationStatus: 'NONE',
    );

Future<_FakeEventsRepository> _pump(WidgetTester tester, EventItem event, {String? me, Widget? home}) async {
  final repo = _FakeEventsRepository(event);
  tester.view.physicalSize = const Size(800, 2400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  await tester.pumpWidget(ProviderScope(
    overrides: [
      eventsRepositoryProvider.overrideWithValue(repo),
      currentUserIdProvider.overrideWithValue(me),
    ],
    child: MaterialApp(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: home ?? EventDetailScreen(territoryId: 't1', event: event),
    ),
  ));
  await tester.pumpAndSettle();
  return repo;
}

void main() {
  test('evento cancelado na grafia da API', () {
    expect(_event().copyWith(status: 'CANCELED').isCancelled, isTrue);
    expect(_event().copyWith(status: 'SCHEDULED').isCancelled, isFalse);
  });

  test('trocar de participação acerta as contagens', () {
    final e = _event();
    final interested = e.withParticipation('INTERESTED');
    expect(interested.participants!.interestedCount, 2);
    final going = interested.withParticipation('CONFIRMED');
    expect(going.participants!.interestedCount, 1);
    expect(going.participants!.confirmedCount, 2);
    final out = going.withParticipation(null);
    expect(out.participants!.confirmedCount, 1);
    expect(out.isConfirmed || out.isInterested, isFalse);
  });

  testWidgets('confirmar presença, desistir e ver quem vai', (tester) async {
    final repo = await _pump(tester, _event(), me: 'u1');

    expect(find.text('Mutirão na praia'), findsOneWidget);
    expect(find.text('Organizado por Conselho'), findsOneWidget);
    expect(find.text('Dona Lúcia'), findsOneWidget);
    expect(find.text('Bruno'), findsOneWidget);
    // Não é quem criou: sem cancelar.
    expect(find.text('Cancelar evento'), findsNothing);

    await tester.tap(find.text('Confirmar presença'));
    await tester.pumpAndSettle();
    expect(repo.calls, ['participate:CONFIRMED']);
    expect(find.text('Presença confirmada'), findsOneWidget);

    await tester.tap(find.text('Desistir'));
    await tester.pumpAndSettle();
    expect(repo.calls.last, 'withdraw');
    expect(find.text('Confirmar presença'), findsOneWidget);
  });

  testWidgets('quem criou pode cancelar', (tester) async {
    final repo = await _pump(tester, _event(owner: 'u1'), me: 'u1');

    await tester.tap(find.text('Cancelar evento'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Cancelar evento'));
    await tester.pumpAndSettle();

    expect(repo.calls, ['cancel']);
    expect(find.text('Este evento foi cancelado.'), findsOneWidget);
  });

  testWidgets('link do cartão abre o próprio evento', (tester) async {
    await _pump(tester, _event(), me: 'u1', home: const EventLinkScreen(eventId: 'e1', territoryId: 't1'));
    expect(find.text('Mutirão na praia'), findsOneWidget);
    expect(find.text('Organizado por Conselho'), findsOneWidget);
  });

  testWidgets('link de evento que saiu da agenda oferece a agenda', (tester) async {
    await _pump(tester, _event(), me: 'u1', home: const EventLinkScreen(eventId: 'outro', territoryId: 't1'));
    expect(find.byKey(const ValueKey('event-link-missing')), findsOneWidget);
    expect(find.text('Ver a agenda'), findsOneWidget);
  });
}
