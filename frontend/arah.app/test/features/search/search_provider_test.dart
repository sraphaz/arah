import 'package:arah_app/features/demands/data/demand.dart';
import 'package:arah_app/features/demands/data/demands_repository.dart';
import 'package:arah_app/features/demands/presentation/demands_providers.dart';
import 'package:arah_app/features/events/data/repositories/events_repository.dart';
import 'package:arah_app/features/events/presentation/providers/territory_events_provider.dart';
import 'package:arah_app/features/home/presentation/providers/territory_attention_providers.dart';
import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:arah_app/features/marketplace/data/repositories/marketplace_repository.dart';
import 'package:arah_app/features/projects/data/project.dart';
import 'package:arah_app/features/projects/data/projects_repository.dart';
import 'package:arah_app/features/projects/presentation/projects_providers.dart';
import 'package:arah_app/features/search/search_providers.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FailingProjects implements ProjectsRepository {
  @override
  Future<ProjectPage> list(String territoryId, {String filter = 'near', int page = 1}) async =>
      throw Exception('fora do ar');

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _Projects implements ProjectsRepository {
  @override
  Future<ProjectPage> list(String territoryId, {String filter = 'near', int page = 1}) async => const ProjectPage(items: [
        Project(id: 'p1', territoryId: 't1', title: 'Mutirão da mata ciliar', goal: 'Replantar', area: 'Regeneration', status: 'Active', creatorName: 'Joana'),
      ]);

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _Events implements EventsRepository {
  @override
  Future<EventsPage> getTerritoryEvents({
    required String territoryId,
    int pageNumber = 1,
    int pageSize = 20,
    DateTime? from,
    DateTime? to,
    String? status,
  }) async =>
      const EventsPage(items: [], hasMore: false, pageNumber: 1);

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

/// Sempre diz que há mais: a busca tem de parar no teto de páginas.
class _EndlessDemands implements DemandsRepository {
  final calls = <String>[];

  @override
  Future<DemandPage> list(String territoryId, {bool mine = false, int page = 1, String? direction, DemandsFilter filter = noDemandsFilter}) async {
    calls.add('${direction ?? 'open'}:$page');
    return DemandPage(
      items: [
        Demand(
          id: '${direction ?? 'open'}-$page',
          territoryId: territoryId,
          kind: 'Item',
          direction: direction ?? 'Need',
          title: direction == 'Trade' ? 'Troco mudas por mel' : 'Carona para as mudas',
          creatorId: 'u1',
        ),
      ],
      hasMore: true,
    );
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _Market implements MarketplaceRepository {
  @override
  Future<List<MarketplaceSearchItem>> search({
    required String territoryId,
    String? query,
    int pageNumber = 1,
    int pageSize = 20,
  }) async =>
      query == null
          ? const [
              MarketplaceSearchItem(id: 'm1', title: 'Café do sítio', description: '', priceAmount: 30, currency: 'BRL', storeName: 'Sítio'),
            ]
          : const [];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

ProviderContainer _container({required ProjectsRepository projects, DemandsRepository? demands}) {
  final c = ProviderContainer(overrides: [
    projectsRepositoryProvider.overrideWithValue(projects),
    eventsRepositoryProvider.overrideWithValue(_Events()),
    demandsRepositoryProvider.overrideWithValue(demands ?? _EndlessDemands()),
    openVotingsProvider.overrideWith((ref, tid) async => const []),
    searchMarketplaceRepositoryProvider.overrideWithValue(_Market()),
  ]);
  addTearDown(c.dispose);
  return c;
}

void main() {
  test('acento separado da letra também é ignorado', () {
    expect(matchesSearch('mutira\u0303o', ['Mutirão']), isTrue);
    expect(matchesSearch('mutirão', ['Mutira\u0303o']), isTrue);
  });

  test('uma fonte fora do ar não esconde as outras', () async {
    final c = _container(projects: _FailingProjects());
    final hits = await c.read(territorySearchProvider((territoryId: 't1', query: 'carona')).future);
    expect(hits.map((h) => h.kind), contains(SearchHitKind.need));
    expect(hits.where((h) => h.kind == SearchHitKind.project), isEmpty);
  });

  test('pedidos e trocas param no teto de páginas', () async {
    final demands = _EndlessDemands();
    final c = _container(projects: _Projects(), demands: demands);
    final hits = await c.read(territorySearchProvider((territoryId: 't1', query: 'mudas')).future);
    expect(demands.calls, ['open:1', 'open:2', 'open:3', 'Trade:1', 'Trade:2', 'Trade:3']);
    expect(hits.where((h) => h.kind == SearchHitKind.trade), hasLength(kSearchMaxPages));
  });

  test('produto com acento aparece buscando sem acento', () async {
    final c = _container(projects: _Projects());
    final hits = await c.read(territorySearchProvider((territoryId: 't1', query: 'cafe')).future);
    expect(hits.where((h) => h.kind == SearchHitKind.product).map((h) => h.title), ['Café do sítio']);
  });

  test('pedido que vem nas duas listas aparece uma vez', () async {
    final c = _container(projects: _Projects(), demands: _SameDemand());
    final hits = await c.read(territorySearchProvider((territoryId: 't1', query: 'carona')).future);
    expect(hits.where((h) => h.id == 'd1'), hasLength(1));
  });
}

class _SameDemand implements DemandsRepository {
  @override
  Future<DemandPage> list(String territoryId, {bool mine = false, int page = 1, String? direction, DemandsFilter filter = noDemandsFilter}) async => DemandPage(
        items: [Demand(id: 'd1', territoryId: territoryId, kind: 'Item', title: 'Carona para as mudas', creatorId: 'u1')],
      );

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}
