import 'package:arah_app/features/events/data/models/event_item.dart';
import 'package:arah_app/features/events/data/repositories/events_repository.dart';
import 'package:arah_app/features/events/presentation/providers/territory_events_provider.dart';
import 'package:arah_app/features/governance/data/models/voting.dart';
import 'package:arah_app/features/governance/data/repositories/governance_repository.dart';
import 'package:arah_app/features/governance/presentation/providers/governance_provider.dart';
import 'package:arah_app/features/home/presentation/providers/territory_attention_providers.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeEventsRepository implements EventsRepository {
  _FakeEventsRepository(this.items);

  final List<EventItem> items;
  DateTime? lastFrom;
  String? lastStatus;
  int calls = 0;

  @override
  Future<EventsPage> getTerritoryEvents({
    required String territoryId,
    int pageNumber = 1,
    int pageSize = 20,
    DateTime? from,
    DateTime? to,
    String? status,
  }) async {
    calls++;
    lastFrom = from;
    lastStatus = status;
    return EventsPage(items: items, hasMore: false, pageNumber: pageNumber);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeGovernanceRepository implements GovernanceRepository {
  _FakeGovernanceRepository(this.votings);

  final List<Voting> votings;
  String? lastStatus;
  int calls = 0;

  @override
  Future<List<Voting>> listVotings(String territoryId, {String? status}) async {
    calls++;
    lastStatus = status;
    return votings;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

EventItem _event(String id, {required Duration inFuture, String status = 'SCHEDULED'}) {
  final start = DateTime.now().toUtc().add(inFuture);
  return EventItem(
    id: id,
    territoryId: 't1',
    title: 'Evento $id',
    startsAtUtc: start,
    endsAtUtc: start.add(const Duration(hours: 1)),
    status: status,
  );
}

Voting _voting(String id, String status) => Voting(
      id: id,
      territoryId: 't1',
      createdByUserId: 'u1',
      type: 'Poll',
      title: 'Votação $id',
      description: '',
      options: const ['Sim', 'Não'],
      visibility: 'Public',
      status: status,
      createdAtUtc: DateTime.now().toUtc(),
      updatedAtUtc: DateTime.now().toUtc(),
    );

void main() {
  test('upcomingEventsProvider pede a partir de agora, só agendados, e descarta cancelados e passados',
      () async {
    final repo = _FakeEventsRepository([
      _event('a', inFuture: const Duration(days: 1)),
      _event('b', inFuture: const Duration(days: 2), status: 'CANCELED'),
      _event('c', inFuture: const Duration(hours: -3)),
    ]);
    final container = ProviderContainer(overrides: [
      eventsRepositoryProvider.overrideWithValue(repo),
    ]);
    addTearDown(container.dispose);

    final before = DateTime.now().toUtc();
    final items = await container.read(upcomingEventsProvider('t1').future);

    expect(items.map((e) => e.id), ['a']);
    expect(repo.lastStatus, 'Scheduled');
    expect(repo.lastFrom, isNotNull);
    expect(repo.lastFrom!.isBefore(before.subtract(const Duration(minutes: 1))), isFalse);
  });

  test('upcomingEventsProvider sem território não consulta', () async {
    final repo = _FakeEventsRepository(const []);
    final container = ProviderContainer(overrides: [
      eventsRepositoryProvider.overrideWithValue(repo),
    ]);
    addTearDown(container.dispose);

    expect(await container.read(upcomingEventsProvider('').future), isEmpty);
    expect(repo.calls, 0);
  });

  test('openVotingsProvider pede só abertas, independente do filtro da Governança', () async {
    final repo = _FakeGovernanceRepository([_voting('1', 'Open'), _voting('2', 'Closed')]);
    final container = ProviderContainer(overrides: [
      governanceRepositoryProvider.overrideWithValue(repo),
    ]);
    addTearDown(container.dispose);

    final votings = await container.read(openVotingsProvider('t1').future);

    expect(repo.lastStatus, 'Open');
    expect(votings.map((v) => v.id), ['1']);
  });
}
