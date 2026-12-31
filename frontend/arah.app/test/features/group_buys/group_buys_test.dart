import 'dart:async';

import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/deliveries/presentation/deliveries_screen.dart';
import 'package:arah_app/features/group_buys/data/group_buy.dart';
import 'package:arah_app/features/group_buys/data/group_buys_repository.dart';
import 'package:arah_app/features/group_buys/presentation/create_group_buy_sheet.dart';
import 'package:arah_app/features/group_buys/presentation/group_buy_detail_screen.dart';
import 'package:arah_app/features/group_buys/presentation/group_buy_next_items.dart';
import 'package:arah_app/features/group_buys/presentation/group_buy_widgets.dart';
import 'package:arah_app/features/group_buys/presentation/group_buys_providers.dart';
import 'package:arah_app/features/group_buys/presentation/group_buys_screen.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:arah_app/core/providers/paged_list.dart';
import 'package:arah_app/features/marketplace/data/local_producers.dart';
import 'package:arah_app/l10n/app_localizations_pt.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

const _tiers = [
  GroupBuyTier(minQuantity: 10, priceCents: 350000),
  GroupBuyTier(minQuantity: 20, priceCents: 240000),
  GroupBuyTier(minQuantity: 30, priceCents: 190000),
];

GroupBuy _groupBuy({bool organizer = false, int? mine, int total = 22, String status = 'Open', bool joinable = true, GroupBuyRecurrence recurrence = GroupBuyRecurrence.none, String? nextRoundId, List<String> items = const [], GroupBuyNextItems? nextItems, String? pickup, GroupBuyProduct? product}) => GroupBuy(
      id: 'g1',
      territoryId: 't1',
      title: 'Placas solares',
      description: 'Negociação com o fornecedor regional.',
      unit: 'famílias',
      goalQuantity: 30,
      tiers: _tiers,
      deadline: DateTime.utc(2027, 6, 20),
      status: status,
      organizerId: organizer ? 'me' : 'u2',
      organizerName: organizer ? 'Eu' : 'Conselho de Moradores',
      totalQuantity: total,
      participantCount: 3,
      reachedTier: total >= 20 ? _tiers[1] : (total >= 10 ? _tiers[0] : null),
      nextTier: total < 30 ? _tiers[2] : null,
      isOrganizer: organizer,
      myQuantity: mine,
      isJoinable: joinable,
      participantNames: const ['Ana', 'Bia', 'Cris'],
      recurrence: recurrence,
      nextRoundId: nextRoundId,
      items: items,
      nextItems: nextItems,
      pickup: pickup,
      product: product,
    );

class _FakeRepo implements GroupBuysRepository {
  _FakeRepo({this.open = const [], this.detail});

  final List<GroupBuy> open;
  GroupBuyDetail? detail;
  final calls = <String>[];

  @override
  Future<GroupBuyPage> list(String territoryId, {bool mine = false, int page = 1}) async {
    calls.add('list:${mine ? 'mine' : 'open'}');
    return GroupBuyPage(items: mine ? const [] : open);
  }

  /// O que o servidor passa a devolver depois de recusar o voto com 409 (a lista mudou).
  GroupBuyDetail? detailAfterConflict;

  /// Segura a próxima leitura do detalhe até o teste liberar.
  Completer<GroupBuyDetail>? pendingGet;

  @override
  Future<GroupBuyDetail> get(String id) => pendingGet?.future ?? Future.value(detail!);

  @override
  Future<GroupBuyDetail> join(String id, int quantity) async {
    calls.add('join:$quantity');
    return detail!;
  }

  @override
  Future<GroupBuyDetail> cancel(String id) async {
    calls.add('cancel');
    return detail!;
  }

  List<GroupBuyTier>? createdTiers;
  DateTime? createdDeadline;
  GroupBuyRecurrence? createdRecurrence;
  String? createdPickup;
  String? createdStoreItemId;

  @override
  Future<GroupBuyDetail> create({
    required String territoryId,
    required String title,
    String? description,
    required String unit,
    required int goalQuantity,
    required List<GroupBuyTier> tiers,
    required DateTime deadline,
    GroupBuyRecurrence recurrence = GroupBuyRecurrence.none,
    String? pickup,
    String? storeItemId,
  }) async {
    calls.add('create:$title:$unit:$goalQuantity');
    createdTiers = tiers;
    createdDeadline = deadline;
    createdRecurrence = recurrence;
    createdPickup = pickup;
    createdStoreItemId = storeItemId;
    return GroupBuyDetail(groupBuy: _groupBuy(organizer: true));
  }

  @override
  Future<GroupBuyDetail> setRecurrence(String id, GroupBuyRecurrence recurrence) async {
    calls.add('recurrence:${recurrence.apiName}');
    return detail!;
  }

  @override
  Future<GroupBuyDetail> setPickup(String id, String pickup) async {
    calls.add('pickup:$pickup');
    return detail!;
  }

  @override
  Future<GroupBuyDetail> setNextItems(String id, List<String> items) async {
    calls.add('next-items:${items.join(',')}');
    return detail!;
  }

  @override
  Future<GroupBuyDetail> voteNextItems(String id, List<String> items) async {
    calls.add('vote:${items.join(',')}');
    if (detailAfterConflict case final changed?) {
      detail = changed;
      throw ApiException('HTTP 409', statusCode: 409);
    }
    return detail!;
  }

  @override
  Future<GroupBuyDetail> confirm(String id) async {
    calls.add('confirm');
    return detail!;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeProducers implements LocalProducersRepository {
  @override
  Future<PagedResult<LocalProducer>> list(String territoryId, {int page = 1}) async => (
        items: const [
          LocalProducer(storeId: 's1', storeName: 'Horta da Lúcia', products: [
            LocalProduct(id: 'p1', title: 'Cesta da semana', priceAmount: 38, currency: 'BRL', unit: 'cesta'),
          ]),
          LocalProducer(storeId: 's2', storeName: 'Queijaria da serra'),
        ],
        hasMore: false,
      );
}

Widget _app(_FakeRepo repo, Widget home, {String role = 'RESIDENT', List<Override> extra = const []}) => ProviderScope(
      overrides: [
        ...extra,
        groupBuysRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(
              ref,
              MembershipInfo(id: 'm1', userId: 'me', territoryId: 't1', role: role),
            )),
      ],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: home,
      ),
    );

void main() {
  test('compra coletiva vem da API, com progresso e economia', () {
    final detail = GroupBuyDetail.fromJson({
      'groupBuy': {
        'id': 'g1',
        'territoryId': 't1',
        'title': 'Placas solares',
        'unit': 'famílias',
        'goalQuantity': 30,
        'tiers': [
          {'minQuantity': 10, 'priceCents': 350000},
          {'minQuantity': 20, 'priceCents': 240000},
        ],
        'deadlineUtc': '2027-06-20T23:59:00Z',
        'status': 'Open',
        'organizer': {'userId': 'u2', 'displayName': 'Conselho'},
        'totalQuantity': 22,
        'participantCount': 5,
        'reachedTier': {'minQuantity': 20, 'priceCents': 240000},
        'nextTier': null,
        'isOrganizer': false,
        'myQuantity': 2,
        'isJoinable': true,
        'participantNames': ['Ana', 'Bia'],
      },
      'participants': [],
    })!;
    final g = detail.groupBuy;
    expect(g.organizerName, 'Conselho');
    expect(g.progress, closeTo(22 / 30, 0.001));
    expect(g.savingPerUnitCents, 110000);
    expect(g.joined, isTrue);
    expect(g.nextTier, isNull);
    expect(GroupBuy.fromJson({'title': 'sem id'}), isNull);
  });

  test('faixas digitadas são validadas', () {
    final l10n = AppLocalizationsPt();
    String? error;
    final ok = parseTiers([('20', '2.400'), ('10', '3.500'), ('', '')], error: (m) => error = m, l10n: l10n);
    expect(ok!.map((t) => t.minQuantity), [10, 20]);
    expect(ok.first.priceCents, 350000);
    expect(parseTiers([('10', '100'), ('20', '200')], error: (m) => error = m, l10n: l10n), isNull);
    expect(error, l10n.groupBuyPricesMustDrop);
    expect(parseTiers([('0', '100')], error: (m) => error = m, l10n: l10n), isNull);
    expect(parseTiers([('', '')], error: (m) => error = m, l10n: l10n), isNull);
  });

  test('aviso da compra coletiva abre a compra', () {
    final item = NotificationItem.fromJson({
      'id': 'n1',
      'kind': 'groupbuy.confirmed',
      'title': 'Compra coletiva fechada',
      'dataJson': '{"groupBuyId":"g1","territoryId":"t1"}',
      'createdAtUtc': '2026-12-04T10:00:00Z',
    });
    expect(item.route, '/group-buys/g1');
  });

  testWidgets('morador vê as abertas e pode organizar', (tester) async {
    final repo = _FakeRepo(open: [_groupBuy(mine: 2)]);
    await tester.pumpWidget(_app(repo, const GroupBuysScreen()));
    await tester.pumpAndSettle();
    expect(find.text('Placas solares'), findsOneWidget);
    expect(find.text('22/30 famílias'), findsOneWidget);
    expect(find.text('Você entrou com 2'), findsOneWidget);
    expect(find.text('Organizar compra coletiva'), findsOneWidget);
  });

  testWidgets('a lista leva aos produtores do território', (tester) async {
    await tester.pumpWidget(_app(_FakeRepo(open: [_groupBuy()]), const GroupBuysScreen()));
    await tester.pumpAndSettle();
    final link = find.text('Produtores do território');
    await tester.scrollUntilVisible(link, 200, scrollable: find.byType(Scrollable).first);
    expect(link, findsOneWidget);
  });

  testWidgets('visitante não organiza, mas vê o aviso', (tester) async {
    await tester.pumpWidget(_app(_FakeRepo(), const GroupBuysScreen(), role: 'VISITOR'));
    await tester.pumpAndSettle();
    expect(find.text('Organizar compra coletiva'), findsNothing);
    expect(find.textContaining('Só moradores organizam'), findsOneWidget);
  });

  testWidgets('entrar com a quantidade escolhida', (tester) async {
    final repo = _FakeRepo(detail: GroupBuyDetail(groupBuy: _groupBuy()));
    await tester.pumpWidget(_app(repo, const GroupBuyDetailScreen(groupBuyId: 'g1')));
    await tester.pumpAndSettle();

    expect(find.textContaining('Economia de'), findsOneWidget);
    expect(find.textContaining('Faltam 8'), findsOneWidget);
    await tester.tap(find.byTooltip('Aumentar quantidade'));
    await tester.pump();
    expect(find.text('2 famílias'), findsOneWidget);
    await tester.scrollUntilVisible(find.text('Entrar na compra coletiva'), 200, scrollable: find.byType(Scrollable).first);
    await tester.tap(find.text('Entrar na compra coletiva'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('join:2'));
  });

  testWidgets('quem organizou vê quem entrou e fecha a compra', (tester) async {
    final repo = _FakeRepo(
      detail: GroupBuyDetail(groupBuy: _groupBuy(organizer: true), participants: const [
        GroupBuyParticipant(userId: 'u3', displayName: 'Ana Ribeiro', quantity: 2),
      ]),
    );
    await tester.pumpWidget(_app(repo, const GroupBuyDetailScreen(groupBuyId: 'g1')));
    await tester.pumpAndSettle();

    await tester.scrollUntilVisible(find.text('Ana Ribeiro'), 200, scrollable: find.byType(Scrollable).first);
    expect(find.text('2 famílias'), findsWidgets);
    await tester.scrollUntilVisible(find.text('Fechar a compra'), -200, scrollable: find.byType(Scrollable).first);
    await tester.tap(find.text('Fechar a compra'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Fechar a compra'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('confirm'));
  });

  test('prazo escolhido fica dentro dos 180 dias', () {
    final now = DateTime(2026, 12, 4, 10);
    final last = clampGroupBuyDeadline(now.add(const Duration(days: 180)), now);
    expect(last.isAfter(now.add(const Duration(days: 180))), isFalse);
    expect(isValidGroupBuyDeadline(last, now), isTrue);
    expect(clampGroupBuyDeadline(DateTime(2026, 12, 20), now), DateTime(2026, 12, 20, 23, 59));
    expect(isValidGroupBuyDeadline(now.add(const Duration(minutes: 30)), now), isFalse);
  });

  testWidgets('quem organizou cancela a compra', (tester) async {
    final repo = _FakeRepo(detail: GroupBuyDetail(groupBuy: _groupBuy(organizer: true)));
    await tester.pumpWidget(_app(repo, const GroupBuyDetailScreen(groupBuyId: 'g1')));
    await tester.pumpAndSettle();

    await tester.scrollUntilVisible(find.text('Cancelar compra'), 200, scrollable: find.byType(Scrollable).first);
    await tester.ensureVisible(find.text('Cancelar compra'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Cancelar compra'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Cancelar compra'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('cancel'));
  });

  testWidgets('abrir compra com cinco faixas', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo, const Scaffold(body: CreateGroupBuySheet(territoryId: 't1'))));
    await tester.pumpAndSettle();

    Finder field(String label) => find.widgetWithText(TextField, label);
    await tester.enterText(field('O que vamos comprar juntos?'), 'Placas solares');
    await tester.enterText(field('Meta (quantidade)'), '30');
    await tester.enterText(field('Unidade (ex.: famílias, kg, caixas)'), 'famílias');
    await tester.enterText(field('Onde e quando retirar (opcional)'), 'Praça, sábado às 9h');

    for (var i = 1; i < 5; i++) {
      final add = find.text('Adicionar faixa');
      await tester.scrollUntilVisible(add, 200, scrollable: find.byType(Scrollable).first);
      await tester.tap(add);
      await tester.pump();
    }
    expect(find.text('Adicionar faixa'), findsNothing);

    final mins = find.widgetWithText(TextField, 'A partir de');
    final prices = find.widgetWithText(TextField, 'Preço de cada');
    expect(mins, findsNWidgets(5));
    for (var i = 0; i < 5; i++) {
      await tester.enterText(mins.at(i), '${(i + 1) * 10}');
      await tester.enterText(prices.at(i), '${3500 - i * 400}');
    }

    final weekly = find.text('Toda semana');
    await tester.scrollUntilVisible(weekly, -200, scrollable: find.byType(Scrollable).first);
    await tester.ensureVisible(weekly);
    await tester.pumpAndSettle();
    await tester.tap(weekly);
    await tester.pump();
    expect(find.textContaining('a próxima abre com as mesmas condições'), findsOneWidget);

    final publish = find.text('Abrir compra coletiva');
    await tester.scrollUntilVisible(publish, 200, scrollable: find.byType(Scrollable).first);
    await tester.tap(publish);
    await tester.pumpAndSettle();
    expect(repo.calls, contains('create:Placas solares:famílias:30'));
    expect(repo.createdTiers!.map((t) => t.minQuantity), [10, 20, 30, 40, 50]);
    expect(repo.createdRecurrence, GroupBuyRecurrence.weekly);
    expect(repo.createdPickup, 'Praça, sábado às 9h');
  });

  group('AC-F17-23: compra de um produto do território', () {
    test('o produto vem da API, e sem ele a compra não tem vínculo', () {
      GroupBuy parse(Object? product) => GroupBuy.fromJson({'id': 'g1', 'product': product})!;
      final product = parse({'itemId': 'p1', 'title': 'Cesta da semana', 'storeId': 's1', 'storeName': 'Horta da Lúcia'}).product!;
      expect((product.id, product.title, product.storeName), ('p1', 'Cesta da semana', 'Horta da Lúcia'));
      expect(parse(null).product, isNull);
    });

    testWidgets('escolher preenche só o que está vazio, e tirar desfaz o vínculo', (tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(
        repo,
        const Scaffold(body: CreateGroupBuySheet(territoryId: 't1')),
        extra: [localProducersRepositoryProvider.overrideWithValue(_FakeProducers())],
      ));
      await tester.pumpAndSettle();
      Finder field(String label) => find.widgetWithText(TextField, label);
      String textOf(String label) => tester.widget<TextField>(field(label)).controller!.text;
      Future<void> pick() async {
        await tester.tap(find.text('De um produtor do território (opcional)'));
        await tester.pumpAndSettle();
        // Quem não tem nada à venda não aparece na escolha.
        expect(find.text('QUEIJARIA DA SERRA'), findsNothing);
        await tester.tap(find.text('Cesta da semana'));
        await tester.pumpAndSettle();
      }

      await tester.enterText(field('O que vamos comprar juntos?'), 'Cestas de sábado');
      await pick();
      expect(find.text('De Horta da Lúcia'), findsOneWidget);
      expect(textOf('O que vamos comprar juntos?'), 'Cestas de sábado');
      expect(textOf('Unidade (ex.: famílias, kg, caixas)'), 'cesta');

      await tester.tap(find.byTooltip('Tirar o produto'));
      await tester.pumpAndSettle();
      expect(find.text('De Horta da Lúcia'), findsNothing);

      await pick();
      await tester.enterText(field('Meta (quantidade)'), '30');
      await tester.enterText(find.widgetWithText(TextField, 'A partir de').first, '10');
      await tester.enterText(find.widgetWithText(TextField, 'Preço de cada').first, '35');
      await tester.tap(find.text('Abrir compra coletiva'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('create:Cestas de sábado:cesta:30'));
      expect(repo.createdStoreItemId, 'p1');
    });

    testWidgets('no detalhe, o produto e quem produz', (tester) async {
      const product = GroupBuyProduct(id: 'p1', title: 'Cesta da semana', storeName: 'Horta da Lúcia');
      await tester.pumpWidget(_app(
        _FakeRepo(detail: GroupBuyDetail(groupBuy: _groupBuy(product: product))),
        const GroupBuyDetailScreen(groupBuyId: 'g1'),
      ));
      await tester.pumpAndSettle();
      final from = find.text('De Horta da Lúcia');
      await tester.scrollUntilVisible(from, 200, scrollable: find.byType(Scrollable).first);
      expect(find.text('Cesta da semana'), findsOneWidget);
    });
  });

  group('AC-F17-12: compra que se repete', () {
    test('a repetição vem da API; valor desconhecido e compra cancelada não se repetem', () {
      GroupBuy parse(Map<String, dynamic> json) => GroupBuy.fromJson({'id': 'g1', ...json})!;

      final open = parse({'status': 'Open', 'recurrence': 'Biweekly'});
      expect((open.recurrence, open.repeats), (GroupBuyRecurrence.biweekly, true));
      expect(parse({'recurrence': 'Yearly'}).repeats, isFalse);
      expect(parse({}).repeats, isFalse);
      expect(parse({'status': 'Cancelled', 'recurrence': 'Weekly'}).repeats, isFalse);
      expect(parse({'status': 'Confirmed', 'recurrence': 'Weekly', 'nextRoundId': 'g2'}).nextRoundId, 'g2');
    });

    testWidgets('a lista mostra de quanto em quanto tempo ela se repete', (tester) async {
      final repo = _FakeRepo(open: [_groupBuy(recurrence: GroupBuyRecurrence.weekly)]);
      await tester.pumpWidget(_app(repo, const GroupBuysScreen()));
      await tester.pumpAndSettle();
      expect(find.text('Toda semana'), findsOneWidget);
    });

    testWidgets('quem organizou para a repetição, e a pergunta do fechamento avisa da próxima rodada', (tester) async {
      final repo = _FakeRepo(detail: GroupBuyDetail(groupBuy: _groupBuy(organizer: true, recurrence: GroupBuyRecurrence.weekly)));
      await tester.pumpWidget(_app(repo, const GroupBuyDetailScreen(groupBuyId: 'g1')));
      await tester.pumpAndSettle();

      final close = find.text('Fechar a compra');
      await tester.scrollUntilVisible(close, 200, scrollable: find.byType(Scrollable).first);
      await tester.ensureVisible(close);
      await tester.pumpAndSettle();
      await tester.tap(close);
      await tester.pumpAndSettle();
      expect(
        find.descendant(of: find.byType(AlertDialog), matching: find.textContaining('a próxima abre com as mesmas condições')),
        findsOneWidget,
      );
      await tester.tap(find.descendant(of: find.byType(AlertDialog), matching: find.byType(TextButton)));
      await tester.pumpAndSettle();
      expect(repo.calls, isNot(contains('confirm')));

      final stop = find.text('Não se repete');
      await tester.scrollUntilVisible(stop, -200, scrollable: find.byType(Scrollable).first);
      await tester.ensureVisible(stop);
      await tester.pumpAndSettle();
      await tester.tap(stop);
      await tester.pumpAndSettle();
      expect(repo.calls, contains('recurrence:None'));
    });

    testWidgets('quem entrou vê a repetição, sem poder mudar', (tester) async {
      final repo = _FakeRepo(detail: GroupBuyDetail(groupBuy: _groupBuy(mine: 2, recurrence: GroupBuyRecurrence.weekly)));
      await tester.pumpWidget(_app(repo, const GroupBuyDetailScreen(groupBuyId: 'g1')));
      await tester.pumpAndSettle();
      expect(find.text('Toda semana'), findsOneWidget);
      expect(find.byType(GroupBuyRecurrenceField), findsNothing);
    });

    testWidgets('a rodada fechada leva à próxima', (tester) async {
      final closed = _groupBuy(mine: 2, status: 'Confirmed', joinable: false, recurrence: GroupBuyRecurrence.weekly, nextRoundId: 'g2');
      final router = GoRouter(routes: [
        GoRoute(path: '/', builder: (_, __) => const GroupBuyDetailScreen(groupBuyId: 'g1')),
        GoRoute(path: '/group-buys/:id', builder: (_, state) => Text('rodada ${state.pathParameters['id']}')),
      ]);
      addTearDown(router.dispose);
      await tester.pumpWidget(ProviderScope(
        overrides: [groupBuysRepositoryProvider.overrideWithValue(_FakeRepo(detail: GroupBuyDetail(groupBuy: closed)))],
        child: MaterialApp.router(
          locale: const Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          routerConfig: router,
        ),
      ));
      await tester.pumpAndSettle();

      final next = find.text('Ver a próxima rodada');
      await tester.scrollUntilVisible(next, 200, scrollable: find.byType(Scrollable).first);
      await tester.ensureVisible(next);
      await tester.pumpAndSettle();
      await tester.tap(next);
      await tester.pumpAndSettle();
      expect(find.text('rodada g2'), findsOneWidget);
    });
  });

  group('AC-F17-15: o que vem na próxima rodada', () {
    const vote = GroupBuyNextItems(voterCount: 2, options: [
      GroupBuyNextItem(name: 'Pão', votes: 2, mine: true),
      GroupBuyNextItem(name: 'Mel'),
      GroupBuyNextItem(name: 'Ovos', votes: 1),
    ]);

    Future<_FakeRepo> open(WidgetTester tester, GroupBuy groupBuy) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final repo = _FakeRepo(detail: GroupBuyDetail(groupBuy: groupBuy));
      await tester.pumpWidget(_app(repo, const GroupBuyDetailScreen(groupBuyId: 'g1')));
      await tester.pumpAndSettle();
      return repo;
    }

    test('itens e votação vêm da API; sem votação, nada aparece', () {
      final g = GroupBuy.fromJson({
        'id': 'g1',
        'items': ['Couve'],
        'nextItems': {
          'voterCount': 2,
          'options': [
            {'name': 'Pão', 'votes': 2, 'mine': true},
            {'name': 'Mel', 'votes': 0, 'mine': false},
          ],
        },
      })!;
      expect(g.items, ['Couve']);
      expect(g.nextItems!.voterCount, 2);
      expect(g.nextItems!.toggled(g.nextItems!.options[0]), isEmpty);
      expect(g.nextItems!.toggled(g.nextItems!.options[1]), ['Pão', 'Mel']);
      expect(GroupBuy.fromJson({'id': 'g1'})!.nextItems, isNull);
    });

    test('a lista digitada precisa de 2 a 10 itens diferentes e curtos', () {
      expect(parseNextItems(' Pão \n\nMel\n'), ['Pão', 'Mel']);
      expect(parseNextItems('Pão'), isNull);
      expect(parseNextItems('Pão\npão'), isNull);
      expect(parseNextItems('Pão\n${'a' * 61}'), isNull);
      expect(parseNextItems([for (var i = 0; i < 11; i++) 'item $i'].join('\n')), isNull);
    });

    testWidgets('quem entrou marca mais um item, e o que já tinha marcado continua', (tester) async {
      final repo = await open(tester, _groupBuy(mine: 2, recurrence: GroupBuyRecurrence.weekly, items: ['Couve', 'Alface'], nextItems: vote));

      expect(find.text('Nesta rodada: Couve, Alface.'), findsOneWidget);
      expect(find.textContaining('2 pessoas votaram.'), findsOneWidget);
      await tester.tap(find.text('Ovos · 1'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('vote:Pão,Ovos'));
      expect(find.text('Perguntar o que vem na próxima'), findsNothing);
    });

    testWidgets('só os itens que escolhi têm o sinal de marcado', (tester) async {
      await open(tester, _groupBuy(mine: 2, recurrence: GroupBuyRecurrence.weekly, nextItems: vote));

      RawChip chip(String label) => tester.widget<RawChip>(find.widgetWithText(RawChip, label));
      expect((chip('Pão · 2').selected, chip('Pão · 2').showCheckmark), (true, true));
      expect(chip('Mel · 0').selected, isFalse);
      expect(chip('Ovos · 1').selected, isFalse);
    });

    testWidgets('dois toques seguidos não perdem a primeira escolha', (tester) async {
      final repo = await open(tester, _groupBuy(mine: 2, recurrence: GroupBuyRecurrence.weekly, nextItems: vote));
      final refreshed = repo.pendingGet = Completer<GroupBuyDetail>();

      await tester.tap(find.text('Ovos · 1'));
      await tester.pump();
      await tester.pump();
      // O voto foi salvo, mas a tela ainda não tem a escolha nova: os itens ficam desligados até lá.
      expect(tester.widget<RawChip>(find.widgetWithText(RawChip, 'Mel · 0')).isEnabled, isFalse);
      expect(find.textContaining('atualizando a votação'), findsOneWidget);
      await tester.tap(find.text('Mel · 0'));
      await tester.pump();
      expect(repo.calls.where((c) => c.startsWith('vote')), ['vote:Pão,Ovos']);

      refreshed.complete(GroupBuyDetail(
        groupBuy: _groupBuy(
          mine: 2,
          recurrence: GroupBuyRecurrence.weekly,
          nextItems: const GroupBuyNextItems(voterCount: 2, options: [
            GroupBuyNextItem(name: 'Pão', votes: 2, mine: true),
            GroupBuyNextItem(name: 'Mel'),
            GroupBuyNextItem(name: 'Ovos', votes: 2, mine: true),
          ]),
        ),
      ));
      await tester.pumpAndSettle();
      expect(tester.widget<RawChip>(find.widgetWithText(RawChip, 'Mel · 0')).isEnabled, isTrue);
      expect(find.textContaining('atualizando a votação'), findsNothing);
      await tester.tap(find.text('Mel · 0'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('vote:Pão,Mel,Ovos'));
    });

    testWidgets('se a lista mudou enquanto a pessoa votava, a tela mostra a nova', (tester) async {
      final repo = await open(tester, _groupBuy(mine: 2, recurrence: GroupBuyRecurrence.weekly, nextItems: vote));
      repo.detailAfterConflict = GroupBuyDetail(
        groupBuy: _groupBuy(
          mine: 2,
          recurrence: GroupBuyRecurrence.weekly,
          nextItems: const GroupBuyNextItems(options: [GroupBuyNextItem(name: 'Queijo'), GroupBuyNextItem(name: 'Pão')]),
        ),
      );

      await tester.tap(find.text('Ovos · 1'));
      await tester.pumpAndSettle();
      expect(find.text('Ovos · 1'), findsNothing);
      expect(find.text('Queijo · 0'), findsOneWidget);
    });

    testWidgets('quem não entrou vê a contagem, sem votar', (tester) async {
      final repo = await open(tester, _groupBuy(recurrence: GroupBuyRecurrence.weekly, nextItems: vote));

      expect(find.textContaining('Entre na compra para votar.'), findsOneWidget);
      // Chip desligado apaga o texto: só para leitura, ele não responde ao toque mas continua legível.
      final mel = tester.widget<RawChip>(find.widgetWithText(RawChip, 'Mel · 0'));
      expect((mel.isEnabled, mel.tapEnabled), (true, false));
      await tester.tap(find.text('Mel · 0'));
      await tester.pumpAndSettle();
      expect(repo.calls.where((c) => c.startsWith('vote')), isEmpty);
    });

    testWidgets('quem organizou abre a votação; lista inválida não é enviada', (tester) async {
      final repo = await open(tester, _groupBuy(organizer: true, recurrence: GroupBuyRecurrence.weekly));

      await tester.tap(find.text('Perguntar o que vem na próxima'));
      await tester.pumpAndSettle();
      expect(find.text('Tirar a votação'), findsNothing);
      await tester.enterText(find.byType(TextField), 'Pão');
      await tester.tap(find.text('Abrir a votação'));
      await tester.pump();
      expect(repo.calls.where((c) => c.startsWith('next-items')), isEmpty);
      await tester.enterText(find.byType(TextField), 'Pão\nMel');
      await tester.tap(find.text('Abrir a votação'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('next-items:Pão,Mel'));
      expect(find.byType(GroupBuyNextItemsSheet), findsNothing);
    });

    testWidgets('quem organizou tira a votação', (tester) async {
      final repo = await open(tester, _groupBuy(organizer: true, recurrence: GroupBuyRecurrence.weekly, nextItems: vote));

      await tester.tap(find.text('Mudar os itens da votação'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Tirar a votação'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('next-items:'));
    });

    testWidgets('compra que não se repete não tem votação', (tester) async {
      await open(tester, _groupBuy(organizer: true));
      expect(find.text('Perguntar o que vem na próxima'), findsNothing);
    });
  });

  group('AC-F17-18: retirada e entrega', () {
    Future<_FakeRepo> open(WidgetTester tester, GroupBuy groupBuy) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final repo = _FakeRepo(detail: GroupBuyDetail(groupBuy: groupBuy));
      await tester.pumpWidget(_app(repo, const GroupBuyDetailScreen(groupBuyId: 'g1')));
      await tester.pumpAndSettle();
      return repo;
    }

    testWidgets('com a compra fechada, quem entrou pede a entrega sem expor o local a todo o território', (tester) async {
      await open(tester, _groupBuy(mine: 2, status: 'Confirmed', joinable: false, pickup: 'Praça, sábado às 9h'));

      expect(find.text('Retirada: Praça, sábado às 9h'), findsOneWidget);
      await tester.tap(find.text('Pedir para um vizinho trazer'));
      await tester.pumpAndSettle();
      final form = find.byType(DeliveryRequestSheet);
      expect(find.descendant(of: form, matching: find.textContaining('Praça')), findsNothing);
      expect(find.descendant(of: form, matching: find.text('Com Conselho de Moradores, que organizou a compra')), findsOneWidget);
      expect(find.descendant(of: form, matching: find.textContaining('só a quem aceitar levar')), findsOneWidget);
      expect(find.descendant(of: form, matching: find.text('Placas solares: 2 famílias')), findsOneWidget);
    });

    testWidgets('com a compra aberta não há entrega a pedir', (tester) async {
      await open(tester, _groupBuy(mine: 2));
      expect(find.text('Pedir para um vizinho trazer'), findsNothing);
    });

    testWidgets('quem não entrou não pede entrega', (tester) async {
      await open(tester, _groupBuy(status: 'Confirmed', joinable: false));
      expect(find.text('Pedir para um vizinho trazer'), findsNothing);
    });

    testWidgets('quem organizou diz onde e quando retirar, também com a compra fechada', (tester) async {
      final repo = await open(tester, _groupBuy(organizer: true, status: 'Confirmed', joinable: false));

      await tester.tap(find.text('Dizer onde e quando retirar'));
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'Escola, domingo às 10h');
      await tester.tap(find.text('Salvar a retirada'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('pickup:Escola, domingo às 10h'));
    });

    testWidgets('numa compra cancelada não há retirada a dizer', (tester) async {
      await open(tester, _groupBuy(organizer: true, status: 'Cancelled', joinable: false));
      expect(find.text('Dizer onde e quando retirar'), findsNothing);
    });
  });
}
