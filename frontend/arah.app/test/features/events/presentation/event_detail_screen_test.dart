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

  /// A lista do território pode não ter o evento aberto.
  bool listed = true;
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
      EventsPage(items: [if (listed) event], hasMore: false, pageNumber: 1);

  @override
  Future<void> participate({required String eventId, required String status, String? bringing}) async =>
      calls.add('participate:$status${bringing == null ? '' : ':$bringing'}');

  @override
  Future<void> withdraw(String eventId) async => calls.add('withdraw');

  @override
  Future<void> cancel(String eventId) async => calls.add('cancel');

  @override
  Future<List<EventParticipant>> participants(String eventId) async => const [
        EventParticipant(userId: 'u2', displayName: 'Dona Lúcia', status: 'CONFIRMED'),
        EventParticipant(userId: 'u3', displayName: 'Bruno', status: 'INTERESTED', bringing: 'Mudas de pitanga'),
      ];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

EventItem _event({String? owner, String kind = 'GENERAL', String? participation = 'NONE'}) => EventItem(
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
      userParticipationStatus: participation,
      kind: kind,
    );

Future<_FakeEventsRepository> _pump(WidgetTester tester, EventItem event, {String? me, Widget? home, bool listed = true}) async {
  final repo = _FakeEventsRepository(event)..listed = listed;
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

  group('AC-F20-10: feira de trocas', () {
    test('o tipo e o que levo vêm da API', () {
      final fromJourney = EventItem.fromJson({
        'event': {'id': 'e1', 'title': 'Feira', 'kind': 'TRADEFAIR'},
        'userParticipation': {'status': 'CONFIRMED', 'bringing': 'Livros'},
      });
      expect((fromJourney.isTradeFair, fromJourney.bringing), (true, 'Livros'));
      expect(EventItem.fromJson({'event': {'id': 'e2', 'title': 'Roda'}}).isTradeFair, isFalse);

      final fromV1 = EventItem.fromV1Json({
        'eventId': 'e3',
        'title': 'Feira',
        'kind': 'TRADEFAIR',
        'startsAtUtc': '2027-01-09T12:00:00Z',
        'confirmedCount': 4,
        'coverImageUrl': 'https://exemplo.test/capa.jpg',
        'additionalImageUrls': ['https://exemplo.test/praca.jpg'],
      });
      expect(fromV1.media.map((m) => m.url), ['https://exemplo.test/capa.jpg', 'https://exemplo.test/praca.jpg']);
      expect(EventItem.fromV1Json({'eventId': 'e4', 'coverImageUrl': null}).media, isEmpty);
      expect((fromV1.id, fromV1.participants!.confirmedCount, fromV1.endsAtUtc), ('e3', 4, fromV1.startsAtUtc));
    });

    test('confirmar mantém o que levo; vazio e desistir apagam', () {
      final said = _event(kind: 'TRADEFAIR').withParticipation('INTERESTED', bringing: ' Livros ');
      expect(said.bringing, 'Livros');
      expect(said.withParticipation('CONFIRMED').bringing, 'Livros');
      expect(said.withParticipation('INTERESTED', bringing: '').bringing, isNull);
      expect(said.withParticipation(null).bringing, isNull);
    });

    testWidgets('confirmo, digo o que levo e vejo o que os outros levam', (tester) async {
      // Aberta por Trocas: a feira não está na lista do território.
      final repo = await _pump(tester, _event(kind: 'TRADEFAIR'), me: 'u1', listed: false);
      expect(find.text('Feira de trocas'), findsOneWidget);
      expect(find.text('leva: Mudas de pitanga'), findsOneWidget);
      expect(find.text('O que você vai levar'), findsNothing);

      await tester.tap(find.text('Confirmar presença'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Contar'));
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'Livros infantis');
      await tester.tap(find.text('Salvar'));
      await tester.pumpAndSettle();

      expect(repo.calls, ['participate:CONFIRMED', 'participate:CONFIRMED:Livros infantis']);
      expect(find.text('Livros infantis'), findsOneWidget);
      expect(find.text('Mudar'), findsOneWidget);
    });

    testWidgets('aberta por Trocas, já mostra a minha participação, e mudar acerta as contagens', (tester) async {
      final repo = await _pump(tester, _event(kind: 'TRADEFAIR', participation: null), me: 'u3', listed: false);
      expect(find.text('Desistir'), findsOneWidget);
      expect(find.text('Mudas de pitanga'), findsOneWidget);

      await tester.tap(find.text('Confirmar presença'));
      await tester.pumpAndSettle();
      expect(repo.calls, ['participate:CONFIRMED']);
      expect(find.text('2 confirmados · 0 com interesse'), findsOneWidget);
      expect(find.text('Mudas de pitanga'), findsOneWidget);
    });

    testWidgets('evento comum não pergunta o que levar', (tester) async {
      await _pump(tester, _event(), me: 'u1');
      await tester.tap(find.text('Confirmar presença'));
      await tester.pumpAndSettle();
      expect(find.text('Feira de trocas'), findsNothing);
      expect(find.text('O que você vai levar'), findsNothing);
    });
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
