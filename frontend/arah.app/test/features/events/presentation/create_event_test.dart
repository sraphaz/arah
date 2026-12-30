import 'package:arah_app/features/events/data/models/event_item.dart';
import 'package:arah_app/features/events/data/repositories/events_repository.dart';
import 'package:arah_app/features/events/presentation/providers/territory_events_provider.dart';
import 'package:arah_app/features/events/presentation/screens/create_event_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Fake repository que registra a criação e devolve listas controladas, sem rede.
class _FakeEventsRepository implements EventsRepository {
  EventItem? lastCreated;
  Map<String, dynamic>? lastArgs;

  @override
  Future<EventsPage> getTerritoryEvents({
    required String territoryId,
    int pageNumber = 1,
    int pageSize = 20,
    DateTime? from,
    DateTime? to,
    String? status,
  }) async {
    return EventsPage(
      items: lastCreated != null ? [lastCreated!] : const [],
      hasMore: false,
      pageNumber: pageNumber,
    );
  }

  @override
  Future<void> participate({required String eventId, required String status, String? bringing}) async {}

  @override
  Future<List<EventParticipant>> participants(String eventId) async => const [];

  @override
  Future<void> withdraw(String eventId) async {}

  @override
  Future<void> cancel(String eventId) async {}

  @override
  Future<List<EventItem>> tradeFairs(String territoryId) async => const [];

  @override
  Future<EventItem> createEvent({
    required String territoryId,
    required String title,
    String? description,
    required DateTime startsAtUtc,
    DateTime? endsAtUtc,
    double? latitude,
    double? longitude,
    String? locationLabel,
    String? coverMediaId,
    List<String> additionalMediaIds = const [],
    bool tradeFair = false,
  }) async {
    lastArgs = {
      'coverMediaId': coverMediaId,
      'additionalMediaIds': additionalMediaIds,
      'territoryId': territoryId,
      'title': title,
      'startsAtUtc': startsAtUtc,
      'endsAtUtc': endsAtUtc,
      'locationLabel': locationLabel,
      'tradeFair': tradeFair,
    };
    lastCreated = EventItem(
      id: 'e-new',
      territoryId: territoryId,
      title: title,
      description: description,
      startsAtUtc: startsAtUtc,
      endsAtUtc: endsAtUtc ?? startsAtUtc,
      status: 'SCHEDULED',
    );
    return lastCreated!;
  }
}

void main() {
  testWidgets('CreateEventScreen renders the form fields', (tester) async {
    tester.view.physicalSize = const Size(800, 1400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(
      const ProviderScope(
        child: MaterialApp(
          locale: Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          home: CreateEventScreen(territoryId: 't1'),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Novo evento'), findsWidgets);
    expect(find.text('Título do evento'), findsOneWidget);
    expect(find.text('Início'), findsOneWidget);
    expect(find.text('Fotos'), findsOneWidget);
    expect(find.text('A primeira foto vira a capa. Até 6.'), findsOneWidget);
    await tester.scrollUntilVisible(find.text('Criar'), 200, scrollable: find.byType(Scrollable).first);
    expect(find.text('Criar'), findsOneWidget);
  });

  testWidgets('AC-F20-10: aberto por Trocas, o evento já vem como feira', (tester) async {
    tester.view.physicalSize = const Size(800, 1400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    bool isFair() => tester.widget<SwitchListTile>(find.byType(SwitchListTile)).value;
    Widget app({required bool tradeFair}) => ProviderScope(
          child: MaterialApp(
            locale: const Locale('pt'),
            localizationsDelegates: AppLocalizations.localizationsDelegates,
            supportedLocales: AppLocalizations.supportedLocales,
            home: CreateEventScreen(key: ValueKey(tradeFair), territoryId: 't1', tradeFair: tradeFair),
          ),
        );
    await tester.pumpWidget(app(tradeFair: false));
    await tester.pumpAndSettle();
    expect(isFair(), isFalse);

    await tester.pumpWidget(app(tradeFair: true));
    await tester.pumpAndSettle();
    expect(find.text('É uma feira de trocas'), findsOneWidget);
    expect(isFair(), isTrue);
  });

  test('TerritoryEventsNotifier.createEvent calls repo and reloads', () async {
    final fake = _FakeEventsRepository();
    final container = ProviderContainer(
      overrides: [eventsRepositoryProvider.overrideWithValue(fake)],
    );
    addTearDown(container.dispose);

    final notifier = container.read(territoryEventsProvider('t1').notifier);
    final start = DateTime.utc(2026, 7, 1, 19, 0);

    final created = await notifier.createEvent(
      title: 'Feira comunitária',
      description: 'Descrição',
      startsAtUtc: start,
      locationLabel: 'Praça Central',
    );

    expect(created.id, 'e-new');
    expect(fake.lastArgs!['territoryId'], 't1');
    expect(fake.lastArgs!['title'], 'Feira comunitária');
    expect(fake.lastArgs!['tradeFair'], isFalse);
    // Após criar, a lista é recarregada e passa a conter o evento criado.
    expect(container.read(territoryEventsProvider('t1')).items.single.title,
        'Feira comunitária');
  });

  test('a primeira foto vira capa do evento e as outras, adicionais', () async {
    final fake = _FakeEventsRepository();
    final container = ProviderContainer(
      overrides: [eventsRepositoryProvider.overrideWithValue(fake)],
    );
    addTearDown(container.dispose);

    await container.read(territoryEventsProvider('t1').notifier).createEvent(
      title: 'Mutirão na margem',
      startsAtUtc: DateTime.utc(2027, 1, 9, 11),
      mediaIds: const ['m1', 'm2', 'm3'],
    );

    expect(fake.lastArgs!['coverMediaId'], 'm1');
    expect(fake.lastArgs!['additionalMediaIds'], ['m2', 'm3']);
  });

  test('fotos do evento vêm da jornada (capa primeiro)', () {
    final e = EventItem.fromJson({
      'event': {'id': 'e1', 'territoryId': 't1', 'title': 'Feira', 'startsAtUtc': '2027-01-09T11:00:00Z', 'endsAtUtc': '2027-01-09T14:00:00Z', 'status': 'Scheduled'},
      'media': [
        {'url': 'https://x/capa.jpg', 'type': 'IMAGE'},
        {'url': 'https://x/2.jpg', 'type': 'IMAGE'},
        {'url': '', 'type': 'IMAGE'},
      ],
    });
    expect(e.media.map((m) => m.url), ['https://x/capa.jpg', 'https://x/2.jpg']);
    expect(e.coverUrl, 'https://x/capa.jpg');
    expect(e.withParticipation('CONFIRMED').media, hasLength(2), reason: 'a troca de participação mantém as fotos');
  });
}
