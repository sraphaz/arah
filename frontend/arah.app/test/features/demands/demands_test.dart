import 'dart:async';
import 'dart:typed_data';

import 'package:arah_app/features/territory_finance/presentation/territory_finance_screen.dart';
import 'package:arah_app/core/design_system.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/demands/data/demand.dart';
import 'package:arah_app/features/demands/data/demands_repository.dart';
import 'package:arah_app/features/demands/data/weekly_slot.dart';
import 'package:arah_app/features/demands/presentation/create_demand_sheet.dart';
import 'package:arah_app/features/demands/presentation/demand_detail_screen.dart';
import 'package:arah_app/features/demands/presentation/demand_labels.dart';
import 'package:arah_app/features/demands/presentation/demands_providers.dart';
import 'package:arah_app/features/demands/presentation/demands_screen.dart';
import 'package:arah_app/features/demands/presentation/trades_screen.dart';
import 'package:arah_app/features/events/data/models/event_item.dart';
import 'package:arah_app/features/events/presentation/providers/territory_events_provider.dart';
import 'package:arah_app/features/media/data/media_item.dart';
import 'package:arah_app/features/media/data/repositories/media_repository.dart';
import 'package:arah_app/features/media/presentation/media_draft.dart';
import 'package:arah_app/features/media/presentation/media_providers.dart';
import 'package:arah_app/features/media/presentation/media_widgets.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/features/services/presentation/screens/services_hub_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:arah_app/l10n/app_localizations_pt.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

/// PNG 1×1 em data URL (as telas de teste não acessam a rede).
const _png =
    'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

class _FakeDemands implements DemandsRepository {
  _FakeDemands({this.open = const [], this.mine = const [], this.detail});

  final List<Demand> open;
  final List<Demand> mine;
  DemandDetail? detail;

  /// Como o pedido fica depois de uma oferta (null: igual).
  DemandDetail? afterOffer;
  final calls = <String>[];

  @override
  Future<DemandPage> list(String territoryId, {bool mine = false, int page = 1, String? direction, DemandsFilter filter = noDemandsFilter}) async {
    calls.add('list:${mine ? 'mine' : 'open'}:$page${direction == null ? '' : ':$direction'}');
    if (filter != noDemandsFilter) calls.add('filter:${filter.category}:${filter.maxBudgetCents}:${filter.withinDays}');
    final items = (mine ? this.mine : open)
        .where((d) => filter.category == null || d.category == filter.category)
        .toList();
    return DemandPage(items: direction == null ? items : items.where((d) => d.direction == direction).toList());
  }

  @override
  Future<DemandDetail> get(String demandId) async => detail!;

  /// Null: a busca do que combina falha.
  List<TradeMatch>? tradeMatches = const [];

  @override
  Future<List<TradeMatch>> matches(String tradeId) async {
    calls.add('matches:$tradeId');
    return tradeMatches ?? (throw ApiException('HTTP 500', statusCode: 500));
  }

  DateTime? createdNeededBy;
  List<WeeklySlot>? createdSlots;

  @override
  Future<DemandDetail> create({
    required String territoryId,
    required String kind,
    required String title,
    String? description,
    String? category,
    int? budgetCents,
    DateTime? neededBy,
    String visibility = 'Public',
    String direction = 'Need',
    String? wants,
    String? offerMode,
    String? conditions,
    List<WeeklySlot> weeklySlots = const [],
  }) async {
    calls.add('create:$title');
    createdNeededBy = neededBy;
    createdSlots = weeklySlots;
    return detail!;
  }

  List<WeeklySlot>? savedSlots;

  @override
  Future<DemandDetail> setWeeklySlots(String demandId, List<WeeklySlot> slots) async {
    savedSlots = slots;
    return detail!;
  }

  @override
  Future<DemandDetail> accept(String demandId, String offerId) async {
    calls.add('accept:$offerId');
    return detail!;
  }

  @override
  Future<DemandDetail> proposeCounter(String demandId, String offerId, DemandCounter counter) async {
    calls.add('counter:$offerId:${counter.priceCents}:${counter.availability}');
    return detail!;
  }

  @override
  Future<DemandDetail> acceptCounter(String demandId, String offerId, String counterId) async {
    calls.add('counter-accept:$offerId:$counterId');
    return detail!;
  }

  @override
  Future<DemandDetail> declineCounter(String demandId, String offerId, String counterId) async {
    calls.add('counter-decline:$offerId:$counterId');
    return detail!;
  }

  @override
  Future<DemandDetail> offer(String demandId, {required String message, int? priceCents, String? availability}) async {
    calls.add('offer:$message:$priceCents:$availability');
    return detail = afterOffer ?? detail!;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeMedia implements MediaRepository {
  _FakeMedia({this.upload});

  /// Quando presente, o envio só termina com ele.
  final Future<String>? upload;
  final calls = <String>[];

  @override
  Future<String> uploadFile({required String fileName, required String mimeType, String? filePath, List<int>? bytes}) async {
    calls.add('upload:$fileName');
    final pending = upload;
    return pending == null ? 'new' : await pending;
  }

  @override
  Future<List<MediaItem>> replaceOwnerMedia(String owner, String ownerId, List<String> mediaIds) async {
    calls.add('put:$owner:$ownerId:${mediaIds.join(',')}');
    return [for (final id in mediaIds) MediaItem(id: id, url: '')];
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _QueryClient implements BffClient {
  final queries = <Map<String, dynamic>?>[];

  @override
  Future<BffResponse> get(String journey, String pathAndQuery,
      {String? sessionIdOverride, Map<String, dynamic>? queryParameters}) async {
    queries.add(queryParameters);
    return BffResponse(statusCode: 200, data: const {'items': [], 'hasMore': false});
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Demand _demand({
  String id = 'd1',
  bool mine = false,
  String status = 'Active',
  String? myOffer,
  String direction = 'Need',
  String title = 'Conserto de bicicleta',
  List<MediaItem> media = const [],
  String? wants,
  List<WeeklySlot> weeklySlots = const [],
}) =>
    Demand(
      id: id,
      territoryId: 't1',
      kind: 'Service',
      direction: direction,
      title: title,
      description: 'Pneu furado',
      budgetCents: 5000,
      creatorId: mine ? 'me' : 'u2',
      creatorName: mine ? 'Eu' : 'Dona Marta',
      status: status,
      isMine: mine,
      openOfferCount: mine ? 2 : 0,
      myOfferStatus: myOffer,
      createdAt: DateTime.now().toUtc(),
      media: media,
      wants: wants,
      weeklySlots: weeklySlots,
    );

Widget _app(_FakeDemands repo, Widget home, {String role = 'RESIDENT', MediaRepository? media, List<EventItem> fairs = const []}) => ProviderScope(
      overrides: [
        tradeFairsProvider.overrideWith((ref, territoryId) async => fairs),
        if (media != null) mediaRepositoryProvider.overrideWithValue(media),
        demandsRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        territoryFinanceTeamProvider.overrideWith((ref, id) async => null),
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
  test('pedido, oferta e página vêm da API', () {
    final detail = DemandDetail.fromJson({
      'demand': {
        'id': 'd1',
        'territoryId': 't1',
        'kind': 'Item',
        'title': 'Escada',
        'description': '',
        'budgetCents': 3000,
        'visibility': 'ResidentsOnly',
        'status': 'Active',
        'createdBy': {'userId': 'u1', 'displayName': 'Ana'},
        'openOfferCount': 1,
        'isMine': false,
        'myOfferStatus': 'Pending',
      },
      'offers': [
        {
          'id': 'o1',
          'demandId': 'd1',
          'offeredBy': {'userId': 'me', 'displayName': 'Eu'},
          'message': 'Empresto a minha',
          'status': 'Pending',
          'isMine': true,
        },
      ],
    })!;
    expect(detail.demand.creatorName, 'Ana');
    expect(detail.demand.budgetCents, 3000);
    expect(detail.myOpenOffer?.id, 'o1');
    expect(detail.myOpenOffer?.priceCents, isNull);
    expect(DemandPage.fromJson({'items': [], 'hasMore': true}).hasMore, isTrue);
    expect(Demand.fromJson({'title': 'sem id'}), isNull);
  });

  test('valor digitado vira centavos', () {
    expect(parseCents('50'), 5000);
    expect(parseCents('50,9'), 5090);
    expect(parseCents('R\$ 1.234,50'), 123450);
    expect(parseCents('1,234.5'), 123450);
    expect(parseCents('2.000'), 200000);
    expect(parseCents(''), isNull);
    expect(parseCents('-50'), isNull);
    expect(parseCents('abc'), isNull);
    expect(parseCents(',5'), 50);
    expect(isValidOptionalAmount(''), isTrue);
    expect(isValidOptionalAmount('12a'), isFalse);
  });

  test('aviso de pedido abre o pedido', () {
    final item = NotificationItem.fromJson({
      'id': 'n1',
      'kind': 'demand.offer.received',
      'title': 'Nova oferta',
      'dataJson': '{"demandId":"d1","territoryId":"t1"}',
      'createdAtUtc': '2026-12-04T10:00:00Z',
    });
    expect(item.route, '/demands/d1');
  });

  testWidgets('morador vê os pedidos abertos e os seus', (tester) async {
    final repo = _FakeDemands(open: [_demand(myOffer: 'Pending')], mine: [_demand(id: 'd2', mine: true)]);
    await tester.pumpWidget(_app(repo, const DemandsScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Conserto de bicicleta'), findsOneWidget);
    expect(find.textContaining('Dona Marta'), findsOneWidget);
    expect(find.text('Aguardando'), findsOneWidget);
    expect(find.text('Pedir ou oferecer'), findsOneWidget);

    await tester.tap(find.text('Meus pedidos'));
    await tester.pumpAndSettle();
    expect(find.text('2 ofertas'), findsOneWidget);
    expect(repo.calls, containsAll(['list:open:1', 'list:mine:1']));
  });

  testWidgets('visitante não pede, mas vê o aviso', (tester) async {
    await tester.pumpWidget(_app(_FakeDemands(), const DemandsScreen(), role: 'VISITOR'));
    await tester.pumpAndSettle();
    expect(find.text('Pedir ou oferecer'), findsNothing);
    expect(find.textContaining('Só moradores podem pedir'), findsOneWidget);
    expect(find.text('Nenhum pedido aberto por aqui.'), findsOneWidget);
  });

  testWidgets('quem pediu escolhe uma oferta', (tester) async {
    final repo = _FakeDemands(
      detail: DemandDetail(demand: _demand(mine: true), offers: const [
        DemandOffer(id: 'o1', demandId: 'd1', offererId: 'u3', offererName: 'Seu Tião', message: 'Conserto hoje', priceCents: 4000),
      ]),
    );
    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();

    expect(find.text('Seu Tião'), findsOneWidget);
    expect(find.text('Cancelar pedido'), findsOneWidget);
    await tester.tap(find.text('Escolher'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('accept:o1'));
  });

  test('contraproposta vem da API só com identificador', () {
    DemandOffer offer(Object? counter) => DemandOffer.fromJson({'id': 'o1', 'message': 'Conserto', 'counter': counter})!;
    expect(offer({'id': 'c1', 'priceCents': 3000, 'availability': null}).counter?.priceCents, 3000);
    expect(offer(null).counter, isNull);
    expect(offer(const <String, Object?>{}).counter, isNull);
  });

  testWidgets('AC-F19-13: quem pediu faz contraproposta só do que muda', (tester) async {
    final repo = _FakeDemands(
      detail: DemandDetail(demand: _demand(mine: true), offers: const [
        DemandOffer(id: 'o1', demandId: 'd1', offererId: 'u3', offererName: 'Seu Tião', message: 'Conserto', priceCents: 4000, availability: 'hoje'),
      ]),
    );
    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Contrapropor'));
    await tester.tap(find.text('Contrapropor'));
    await tester.pumpAndSettle();

    // Nada, valor inválido ou o mesmo valor da oferta: avisa e não envia.
    await tester.tap(find.text('Enviar contraproposta'));
    await tester.pumpAndSettle();
    expect(find.text('Diga o que muda.'), findsOneWidget);
    await tester.enterText(find.widgetWithText(TextField, 'Novo valor'), 'abc');
    await tester.tap(find.text('Enviar contraproposta'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Valor inválido'), findsOneWidget);
    await tester.enterText(find.widgetWithText(TextField, 'Novo valor'), '40');
    await tester.tap(find.text('Enviar contraproposta'));
    await tester.pumpAndSettle();
    expect(repo.calls.where((c) => c.startsWith('counter')), isEmpty);

    // Dois toques seguidos enviam uma vez e fecham só a folha.
    await tester.enterText(find.widgetWithText(TextField, 'Novo valor'), '30');
    await tester.tap(find.text('Enviar contraproposta'));
    await tester.tap(find.text('Enviar contraproposta'), warnIfMissed: false);
    await tester.pumpAndSettle();
    expect(repo.calls.where((c) => c.startsWith('counter')), ['counter:o1:3000:null']);
    expect(find.byType(DemandDetailScreen), findsOneWidget);
  });

  testWidgets('AC-F19-13: em troca, a contraproposta não tem valor', (tester) async {
    final repo = _FakeDemands(
      detail: DemandDetail(demand: _demand(mine: true, direction: 'Trade', wants: 'Mudas'), offers: const [
        DemandOffer(id: 'o1', demandId: 'd1', offererId: 'u3', offererName: 'Seu Tião', message: 'Dou mudas'),
      ]),
    );
    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Contrapropor'));
    await tester.tap(find.text('Contrapropor'));
    await tester.pumpAndSettle();

    expect(find.text('Novo valor'), findsNothing);
    await tester.enterText(find.widgetWithText(TextField, 'Quando seria melhor'), 'sábado');
    await tester.tap(find.text('Enviar contraproposta'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('counter:o1:null:sábado'));
  });

  testWidgets('AC-F19-13: contraproposta esperando resposta aparece e não se repete', (tester) async {
    final repo = _FakeDemands(
      detail: DemandDetail(demand: _demand(mine: true), offers: const [
        DemandOffer(
          id: 'o1', demandId: 'd1', offererId: 'u3', offererName: 'Seu Tião', message: 'Conserto', priceCents: 4000,
          counter: DemandCounter(id: 'c1', availability: 'sábado'),
        ),
      ]),
    );
    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();
    expect(find.text('Sua contraproposta: sábado. Esperando resposta.'), findsOneWidget);
    expect(find.text('Contrapropor'), findsNothing);
    expect(find.text('Escolher'), findsOneWidget);
  });

  testWidgets('AC-F19-13: quem ofereceu aceita ou mantém como está', (tester) async {
    final repo = _FakeDemands(
      detail: DemandDetail(demand: _demand(myOffer: 'Pending'), offers: const [
        DemandOffer(
          id: 'o1', demandId: 'd1', offererId: 'me', offererName: 'Eu', message: 'Conserto', priceCents: 4000, isMine: true,
          counter: DemandCounter(id: 'c1', availability: 'sábado'),
        ),
      ]),
    );
    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();
    expect(find.text('Contraproposta de Dona Marta: sábado'), findsOneWidget);

    await tester.ensureVisible(find.text('Aceitar contraproposta'));
    await tester.tap(find.text('Aceitar contraproposta'));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Manter como está'));
    await tester.tap(find.text('Manter como está'));
    await tester.pumpAndSettle();
    expect(repo.calls, containsAllInOrder(['counter-accept:o1:c1', 'counter-decline:o1:c1']));
  });

  testWidgets('vizinho oferece num pedido aberto', (tester) async {
    final repo = _FakeDemands(detail: DemandDetail(demand: _demand()));
    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();

    expect(find.text('Só quem pediu vê a sua oferta.'), findsOneWidget);
    await tester.enterText(find.widgetWithText(TextField, 'O que você oferece'), 'Conserto amanhã');
    await tester.enterText(find.widgetWithText(TextField, 'Preço (em branco: de graça ou a combinar)'), '35');
    await tester.ensureVisible(find.text('Enviar oferta'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Enviar oferta'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('offer:Conserto amanhã:3500:'));
  });

  testWidgets('AC-F19-14: a oferta mostra as fotos, e só quem ofereceu mexe nelas', (tester) async {
    const photo = MediaItem(
      id: 'm1',
      url: _png,
    );
    DemandOffer offer({required bool mine}) => DemandOffer(
        id: 'o1', demandId: 'd1', offererId: 'u3', offererName: 'Seu Tião', message: 'Conserto', isMine: mine, media: const [photo]);

    await tester.pumpWidget(_app(
        _FakeDemands(detail: DemandDetail(demand: _demand(mine: true), offers: [offer(mine: false)])),
        const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();
    expect(find.byType(MediaGallery), findsOneWidget);
    expect(find.text('Fotos'), findsNothing);

    await tester.pumpWidget(const SizedBox());
    await tester.pumpWidget(_app(
        _FakeDemands(detail: DemandDetail(demand: _demand(myOffer: 'Pending'), offers: [offer(mine: true)])),
        const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Fotos'));
    await tester.tap(find.text('Fotos'));
    await tester.pumpAndSettle();
    expect(find.text('A primeira foto vira a capa. Até 3.'), findsOneWidget);
  });

  testWidgets('AC-F19-14: as fotos sobem depois da oferta e vão para ela', (tester) async {
    final media = _FakeMedia();
    final repo = _FakeDemands(
      detail: DemandDetail(demand: _demand(), offers: const [
        DemandOffer(id: 'o9', demandId: 'd1', offererId: 'me', message: 'Conserto', isMine: true),
      ]),
    );
    late WidgetRef ref;
    await tester.pumpWidget(ProviderScope(
      overrides: [
        demandsRepositoryProvider.overrideWithValue(repo),
        mediaRepositoryProvider.overrideWithValue(media),
      ],
      child: Consumer(builder: (_, r, __) {
        ref = r;
        return const SizedBox();
      }),
    ));
    final draft = MediaDraft()
      ..add(MediaDraftItem.local(fileName: 'roda.jpg', mimeType: 'image/jpeg', bytes: Uint8List.fromList([1, 2, 3])));
    addTearDown(draft.dispose);

    await ref.read(demandsActionsProvider).saveOfferMedia('d1', 'o9', draft);

    expect(media.calls, ['upload:roda.jpg', 'put:demand-offer:o9:new']);
  });

  group('AC-F19-14: fotos junto com a oferta', () {
    /// Pedido de um vizinho em que a pessoa oferece com uma foto; devolve a API de mídia falsa.
    Future<_FakeMedia> offerWithPhoto(WidgetTester tester, Completer<String> upload) async {
      final media = _FakeMedia(upload: upload.future);
      final repo = _FakeDemands(detail: DemandDetail(demand: _demand()))
        ..afterOffer = DemandDetail(demand: _demand(myOffer: 'Pending'), offers: const [
          DemandOffer(id: 'o9', demandId: 'd1', offererId: 'me', message: 'Conserto', isMine: true),
        ]);
      await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1'), media: media));
      await tester.pumpAndSettle();
      tester.widget<MediaPickerField>(find.byType(MediaPickerField)).draft.add(
          MediaDraftItem.local(fileName: 'roda.png', mimeType: 'image/png', bytes: UriData.parse(_png).contentAsBytes()));
      await tester.enterText(find.widgetWithText(TextField, 'O que você oferece'), 'Conserto');
      await tester.ensureVisible(find.text('Enviar oferta'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Enviar oferta'));
      await tester.pumpAndSettle();
      return media;
    }

    ArahButton photosButton(WidgetTester tester) =>
        tester.widget<ArahButton>(find.widgetWithText(ArahButton, 'Fotos'));

    testWidgets('enquanto sobem, não dá para abrir a edição delas', (tester) async {
      final upload = Completer<String>();
      final media = await offerWithPhoto(tester, upload);
      expect(photosButton(tester).onPressed, isNull);

      upload.complete('new');
      await tester.pumpAndSettle();
      expect(media.calls, ['upload:roda.png', 'put:demand-offer:o9:new']);
      expect(photosButton(tester).onPressed, isNotNull);
    });

    testWidgets('se falharem, a oferta fica, a pessoa é avisada e pode tentar de novo', (tester) async {
      final upload = Completer<String>();
      await offerWithPhoto(tester, upload);

      upload.completeError(Exception('sem rede'));
      await tester.pumpAndSettle();
      // O aviso espera o de "Oferta enviada." sair.
      await tester.pump(const Duration(seconds: 2));
      await tester.pumpAndSettle();
      expect(find.text('Salvo, mas as fotos não subiram. Tente de novo editando.'), findsOneWidget);
      expect(find.text('Sua oferta'.toUpperCase()), findsOneWidget);
      expect(photosButton(tester).onPressed, isNotNull);
    });
  });

  test('oferta retirada por outra pessoa não diz "você desistiu"', () {
    final l10n = AppLocalizationsPt();
    expect(offerStatusLabel(l10n, 'Withdrawn').$1, 'Você desistiu');
    expect(offerStatusLabel(l10n, 'Withdrawn', mine: false).$1, 'Retirada');
  });

  testWidgets('falha ao carregar mais avisa e deixa tentar de novo', (tester) async {
    final repo = _FlakyDemands();
    await tester.pumpWidget(_app(repo, const DemandsScreen()));
    await tester.pumpAndSettle();
    await tester.scrollUntilVisible(find.text('Carregar mais'), 200, scrollable: find.byType(Scrollable).first);
    await tester.tap(find.text('Carregar mais'));
    await tester.pumpAndSettle();
    expect(find.text('Não foi possível carregar mais.'), findsOneWidget);
    expect(find.text('Tentar de novo'), findsOneWidget);
  });

  testWidgets('abas Tudo, Demandas e Ofertas filtram os abertos', (tester) async {
    final repo = _FakeDemands(open: [
      _demand(),
      _demand(id: 'o1', direction: 'Offer', title: 'Ofereço aulas de violão'),
    ]);
    await tester.pumpWidget(_app(repo, const DemandsScreen()));
    await tester.pumpAndSettle();
    expect(find.text('Conserto de bicicleta'), findsOneWidget);
    expect(find.text('Ofereço aulas de violão'), findsOneWidget);
    expect(find.text('Oferta'), findsOneWidget);
    // Na oferta o valor é preço ("Por"); no pedido, teto ("Até").
    expect(find.textContaining(RegExp(r'^Por ')), findsOneWidget);
    expect(find.textContaining(RegExp(r'^Até ')), findsOneWidget);

    await tester.tap(find.widgetWithText(ChoiceChip, 'Ofertas'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('list:open:1:Offer'));
    expect(find.text('Conserto de bicicleta'), findsNothing);
    expect(find.text('Ofereço aulas de violão'), findsOneWidget);
  });

  test('filtros vão na consulta só quando escolhidos', () async {
    final client = _QueryClient();
    final repo = DemandsRepository(client: client);

    await repo.list('t1');
    await repo.list('t1', filter: (category: 'Horta', maxBudgetCents: 5090, withinDays: 7));

    expect(client.queries.first!.keys, isNot(anyOf(contains('category'), contains('maxBudgetCents'), contains('neededWithinDays'))));
    expect(client.queries.last, containsPair('category', 'Horta'));
    expect(client.queries.last, containsPair('maxBudgetCents', 5090));
    expect(client.queries.last, containsPair('neededWithinDays', 7));
  });

  testWidgets('Filtrar busca por categoria e valor, mostra a escolha e limpa', (tester) async {
    final repo = _FakeDemands(open: [_demand()]);
    await tester.pumpWidget(_app(repo, const DemandsScreen()));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Filtrar'));
    await tester.pumpAndSettle();
    expect(find.text('Limpar'), findsNothing);
    await tester.enterText(find.widgetWithText(TextField, 'Valor até'), '12a');
    await tester.tap(find.text('Ver resultados'));
    await tester.pump();
    expect(find.textContaining('Valor inválido'), findsOneWidget); // avisa e não fecha

    await tester.enterText(find.widgetWithText(TextField, 'Categoria'), ' Horta ');
    await tester.enterText(find.widgetWithText(TextField, 'Valor até'), '50,90');
    await tester.tap(find.text('Próximos 7 dias'));
    await tester.tap(find.text('Ver resultados'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('filter:Horta:5090:7'));
    expect(find.text('Nada com esses filtros.'), findsOneWidget);
    expect(find.textContaining(RegExp(r'^Horta · Até .* · Próximos 7 dias$')), findsOneWidget);

    // Reabre com a escolha preenchida; limpar volta à lista inteira.
    await tester.tap(find.textContaining('Horta · Até'));
    await tester.pumpAndSettle();
    expect(find.text('50,90'), findsOneWidget);
    await tester.tap(find.text('Limpar'));
    await tester.pumpAndSettle();
    expect(find.text('Conserto de bicicleta'), findsOneWidget);
    expect(find.text('Filtrar'), findsOneWidget);
  });

  testWidgets('em uma oferta, o vizinho diz que tem interesse (sem preço)', (tester) async {
    final repo = _FakeDemands(detail: DemandDetail(demand: _demand(direction: 'Offer', title: 'Ofereço aulas de violão')));
    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'o1')));
    await tester.pumpAndSettle();

    expect(find.text('Tenho interesse'), findsOneWidget);
    expect(find.widgetWithText(TextField, 'Preço (em branco: de graça ou a combinar)'), findsNothing);
    await tester.enterText(find.widgetWithText(TextField, 'O que você precisa'), 'Aulas para minha filha');
    await tester.ensureVisible(find.text('Enviar interesse'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Enviar interesse'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('offer:Aulas para minha filha:null:'));
  });

  testWidgets('pedido com foto mostra a capa na lista e a galeria no detalhe; quem pediu edita as fotos', (tester) async {
    const photo = MediaItem(
      id: 'm1',
      url: _png,
    );
    final repo = _FakeDemands(
      open: [_demand(media: const [photo])],
      detail: DemandDetail(demand: _demand(mine: true, media: const [photo])),
    );
    await tester.pumpWidget(_app(repo, const DemandsScreen()));
    await tester.pumpAndSettle();
    expect(find.byType(MediaCover), findsOneWidget);

    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
    await tester.pumpAndSettle();
    expect(find.byType(MediaGallery), findsOneWidget);
    expect(find.text('Fotos e vídeos'), findsOneWidget);
  });

  testWidgets('trocas: lista com "quer", proposta sem preço', (tester) async {
    final trade = _demand(id: 't1', direction: 'Trade', title: 'Bicicleta aro 26', wants: 'ferramentas de jardim');
    final repo = _FakeDemands(open: [trade, _demand()], detail: DemandDetail(demand: trade));
    await tester.pumpWidget(_app(repo, const TradesScreen()));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('list:open:1:Trade'));
    expect(find.text('Publicado por Dona Marta'), findsNothing); // o cartão mostra só o nome
    expect(find.text('Bicicleta aro 26'), findsOneWidget);
    expect(find.text('Conserto de bicicleta'), findsNothing);
    expect(find.text('quer: ferramentas de jardim'), findsOneWidget);
    await tester.tap(find.text('Minhas trocas'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('list:mine:1:Trade'));

    await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 't1')));
    await tester.pumpAndSettle();
    expect(find.text('Propor troca'), findsOneWidget);
    expect(find.textContaining('Publicado por Dona Marta'), findsOneWidget);
    expect(find.widgetWithText(TextField, 'Preço (em branco: de graça ou a combinar)'), findsNothing);
    await tester.enterText(find.widgetWithText(TextField, 'O que você oferece em troca'), 'Uma enxada e um ancinho');
    await tester.ensureVisible(find.text('Enviar proposta'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Enviar proposta'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('offer:Uma enxada e um ancinho:null:'));
  });

  testWidgets('AC-F20-10: as próximas feiras aparecem nas trocas abertas, não nas minhas', (tester) async {
    final fair = EventItem(
      id: 'f1',
      territoryId: 't1',
      title: 'Feira de trocas da praça',
      startsAtUtc: DateTime.utc(2027, 1, 9, 12),
      endsAtUtc: DateTime.utc(2027, 1, 9, 15),
      locationLabel: 'Praça da capela',
      status: 'SCHEDULED',
      kind: 'TRADEFAIR',
      participants: const EventParticipantsSummary(confirmedCount: 7),
    );
    await tester.pumpWidget(_app(_FakeDemands(), const TradesScreen(), fairs: [fair]));
    await tester.pumpAndSettle();
    expect(find.text('Feira de trocas da praça'), findsOneWidget);
    expect(find.textContaining('Praça da capela'), findsOneWidget);
    expect(find.text('7 vão'), findsOneWidget);
    expect(find.text('Marcar uma feira de trocas'), findsOneWidget);

    await tester.tap(find.text('Minhas trocas'));
    await tester.pumpAndSettle();
    expect(find.text('Feira de trocas da praça'), findsNothing);
  });

  group('AC-F20-7: trocas que combinam', () {
    final mine = _demand(id: 't1', mine: true, direction: 'Trade', title: 'Hortaliças da horta', wants: 'mel');
    final theirs = _demand(id: 't2', direction: 'Trade', title: 'Mel de jataí', wants: 'hortaliças');

    test('vêm da API com o motivo, e motivo desconhecido fica de fora', () {
      final trade = {'id': 't2', 'direction': 'Trade', 'title': 'Mel de jataí', 'wants': 'hortaliças'};
      expect(TradeMatch.fromJson({'trade': trade, 'fit': 'GivesWhatIWant'})!.fit, TradeFit.givesWhatIWant);
      expect(TradeMatch.fromJson({'trade': trade, 'fit': 'Outro'}), isNull);
      expect(TradeMatch.fromJson({'fit': 'Both'}), isNull);
    });

    testWidgets('a minha troca mostra cada uma com o motivo, e tocar abre a troca', (tester) async {
      final repo = _FakeDemands(detail: DemandDetail(demand: mine))
        ..tradeMatches = [TradeMatch(trade: theirs, fit: TradeFit.both)];
      final router = GoRouter(initialLocation: '/mine', routes: [
        GoRoute(path: '/mine', builder: (_, __) => const DemandDetailScreen(demandId: 't1')),
        GoRoute(path: '/demands/:id', builder: (_, state) => Text('troca ${state.pathParameters['id']}')),
      ]);
      await tester.pumpWidget(ProviderScope(
        overrides: [
          demandsRepositoryProvider.overrideWithValue(repo),
          selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        ],
        child: MaterialApp.router(
          locale: const Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          routerConfig: router,
        ),
      ));
      await tester.pumpAndSettle();

      final card = find.text('Mel de jataí');
      await tester.scrollUntilVisible(card, 200, scrollable: find.byType(Scrollable).first);
      expect(find.text('COMBINAM COM A SUA TROCA'), findsOneWidget);
      expect(find.text('Serve para os dois: dá o que você quer e quer o que você dá'), findsOneWidget);
      await tester.ensureVisible(card);
      await tester.pumpAndSettle();
      await tester.tap(card);
      await tester.pumpAndSettle();
      expect(find.text('troca t2'), findsOneWidget);
    });

    testWidgets('se a busca falha, o resto da troca continua na tela', (tester) async {
      final repo = _FakeDemands(detail: DemandDetail(demand: mine))..tradeMatches = null;
      await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 't1')));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('matches:t1'));
      expect(find.text('COMBINAM COM A SUA TROCA'), findsNothing);
      expect(find.text('Hortaliças da horta'), findsOneWidget);
    });

    testWidgets('puxar para atualizar busca de novo o que combina', (tester) async {
      final repo = _FakeDemands(detail: DemandDetail(demand: mine));
      await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 't1')));
      await tester.pumpAndSettle();
      expect(find.text('COMBINAM COM A SUA TROCA'), findsNothing);

      repo.tradeMatches = [TradeMatch(trade: theirs, fit: TradeFit.givesWhatIWant)];
      await tester.fling(find.text('Hortaliças da horta'), const Offset(0, 400), 1000);
      await tester.pumpAndSettle();

      expect(repo.calls.where((c) => c == 'matches:t1'), hasLength(2));
      await tester.scrollUntilVisible(find.text('Dá o que você quer'), 200, scrollable: find.byType(Scrollable).first);
      expect(find.text('Mel de jataí'), findsOneWidget);
    });

    testWidgets('na troca de outra pessoa não busca', (tester) async {
      final repo = _FakeDemands(detail: DemandDetail(demand: theirs));
      await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 't2')));
      await tester.pumpAndSettle();
      expect(repo.calls.where((c) => c.startsWith('matches:')), isEmpty);
    });
  });

  testWidgets('AC-F19-11: nova troca pede o que a pessoa quer em troca e não pede valor nem prazo', (tester) async {
    tester.view.physicalSize = const Size(1200, 3600);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakeDemands(), const Scaffold(body: CreateDemandSheet(territoryId: 't1', trade: true))));
    await tester.pumpAndSettle();
    expect(find.text('Nova troca'), findsOneWidget);
    expect(find.text('O que você quer em troca?'), findsOneWidget);
    expect(find.text('Procuro'), findsNothing);
    expect(find.text('Quanto pode pagar (opcional)'), findsNothing);
    expect(find.text('Precisa até quando? (opcional)'), findsNothing);
    expect(find.text('Publicar troca'), findsOneWidget);
  });

  testWidgets('Serviços → Trocas abre a lista e "Propor uma troca" abre o formulário', (tester) async {
    // Tela alta: o hub inteiro cabe sem rolar.
    tester.view.physicalSize = const Size(1200, 3600);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    final repo = _FakeDemands();
    final router = GoRouter(routes: [
      GoRoute(path: '/', builder: (_, __) => const Scaffold(body: ServicesHubScreen())),
      GoRoute(path: '/trades', builder: (_, __) => const TradesScreen()),
    ]);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        tradeFairsProvider.overrideWith((ref, territoryId) async => const []),
        demandsRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryNameProvider.overrideWithValue('Camburi'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(
              ref,
              MembershipInfo(id: 'm1', userId: 'me', territoryId: 't1', role: 'RESIDENT'),
            )),
      ],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: router,
      ),
    ));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Trocas'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('list:open:1:Trade'));

    await tester.tap(find.text('Propor uma troca'));
    await tester.pumpAndSettle();
    expect(find.text('Nova troca'), findsOneWidget);
  });

  testWidgets('"quer" longo quebra em vez de estourar o cartão', (tester) async {
    tester.view.physicalSize = const Size(360, 800);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final wants = List.filled(20, 'ferramenta').join(' ');
    await tester.pumpWidget(_app(_FakeDemands(), Scaffold(
      body: TradeCard(trade: _demand(id: 't9', direction: 'Trade', title: 'Bicicleta', wants: wants)),
    )));
    await tester.pumpAndSettle();
    expect(tester.takeException(), isNull);
    expect(find.textContaining('quer: ferramenta'), findsOneWidget);
  });

  testWidgets('AC-F19-11: pedido pode ter prazo, até o fim do dia escolhido; oferta não pede prazo', (tester) async {
    tester.view.physicalSize = const Size(1200, 3600);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    final repo = _FakeDemands(detail: DemandDetail(demand: _demand(mine: true)));
    await tester.pumpWidget(_app(
      repo,
      Scaffold(
        body: Builder(
          builder: (context) => TextButton(
            onPressed: () => showCreateDemandSheet(context, territoryId: 't1'),
            child: const Text('abrir'),
          ),
        ),
      ),
    ));
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();
    expect(find.text('Sem prazo'), findsOneWidget);

    await tester.tap(find.text('Ofereço'));
    await tester.pumpAndSettle();
    expect(find.text('Precisa até quando? (opcional)'), findsNothing);
    await tester.tap(find.text('Procuro'));
    await tester.pumpAndSettle();

    await tester.enterText(find.widgetWithText(TextField, 'O que você procura?'), 'Escada');
    await tester.tap(find.text('Precisa até quando? (opcional)'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('OK'));
    await tester.pumpAndSettle();
    expect(find.text('Sem prazo'), findsNothing);

    await tester.tap(find.text('Publicar pedido'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('create:Escada'));
    final today = DateTime.now();
    expect(repo.createdNeededBy, DateTime(today.year, today.month, today.day, 23, 59, 59));
  });

  testWidgets('ao escolher Ofereço, o formulário vira "Nova oferta" e publica oferta', (tester) async {
    // Tela alta: o botão de publicar fica no fim do formulário.
    tester.view.physicalSize = const Size(1200, 3600);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakeDemands(), const Scaffold(body: CreateDemandSheet(territoryId: 't1'))));
    await tester.pumpAndSettle();
    expect(find.text('Publicar pedido'), findsOneWidget);

    await tester.tap(find.text('Ofereço'));
    await tester.pumpAndSettle();
    expect(find.text('Nova oferta'), findsOneWidget);
    expect(find.text('Publicar oferta'), findsOneWidget);
    expect(find.text('Publicar pedido'), findsNothing);

    // Nenhum modo vem marcado: vender, emprestar e doar são escolha da pessoa.
    expect(tester.widgetList<ChoiceChip>(find.byType(ChoiceChip)).any((c) => c.selected), isFalse);
    await tester.enterText(find.byType(TextField).first, 'Mudas de ipê');
    await tester.tap(find.text('Publicar oferta'));
    await tester.pump();
    expect(find.textContaining('Escolha como fica disponível'), findsOneWidget);
  });

  group('AC-F65-7: dias e horários da oferta de serviço', () {
    const monday = WeeklySlot(weekday: DateTime.monday, from: 9 * 60, to: 12 * 60);
    const tuesday = WeeklySlot(weekday: DateTime.tuesday, from: 9 * 60, to: 12 * 60);

    void tallScreen(WidgetTester tester) {
      tester.view.physicalSize = const Size(1200, 3600);
      tester.view.devicePixelRatio = 1.5;
      addTearDown(tester.view.reset);
    }

    test('vêm da API, e o que o app não entende fica de fora', () {
      final slots = WeeklySlot.listFrom([
        {'day': 'Monday', 'from': '09:00', 'to': '12:00'},
        {'day': 'Someday', 'from': '09:00', 'to': '12:00'},
      ]);

      expect(slots, [monday]);
      expect(monday.toJson(), {'day': 'Monday', 'from': '09:00', 'to': '12:00'});
      expect(WeeklySlot.listFrom(null), isEmpty);
    });

    test('a semana fica em ordem e recusa o que a API recusaria', () {
      WeeklySlotProblem? problem(List<WeeklySlot> week, Set<int> days, int from, int to) =>
          WeeklySlot.add(week, weekdays: days, from: from * 60, to: to * 60).$2;

      expect(WeeklySlot.add([tuesday], weekdays: {DateTime.monday}, from: 9 * 60, to: 12 * 60).$1, [monday, tuesday]);
      expect(problem([monday], {DateTime.monday}, 12, 14), isNull);
      expect(problem([], {}, 9, 12), WeeklySlotProblem.noDay);
      expect(problem([], {DateTime.monday}, 12, 12), WeeklySlotProblem.endsBeforeStart);
      expect(problem([monday], {DateTime.monday}, 11, 13), WeeklySlotProblem.overlap);
      final full = [for (var h = 0; h < WeeklySlot.maxPerWeek; h++) WeeklySlot(weekday: 1, from: h * 60, to: h * 60 + 30)];
      expect(problem(full, {DateTime.sunday}, 9, 12), WeeklySlotProblem.tooMany);
    });

    testWidgets('quem oferece um serviço escolhe os dias ao publicar; em coisa não há horários', (tester) async {
      tallScreen(tester);
      // As fotos têm outro "Adicionar", por baixo.
      final confirmAdd = find.widgetWithText(ArahButton, 'Adicionar');
      final repo = _FakeDemands(detail: DemandDetail(demand: _demand(mine: true, direction: 'Offer')));
      await tester.pumpWidget(_app(
        repo,
        Scaffold(
          body: Builder(
            builder: (context) => TextButton(
              onPressed: () => showCreateDemandSheet(context, territoryId: 't1', initialDirection: 'Offer'),
              child: const Text('abrir'),
            ),
          ),
        ),
      ));
      await tester.tap(find.text('abrir'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Coisa'));
      await tester.pumpAndSettle();
      expect(find.text('Adicionar horário'), findsNothing);
      await tester.tap(find.text('Serviço'));
      await tester.pumpAndSettle();

      await tester.enterText(find.byType(TextField).first, 'Aula de violão');
      await tester.tap(find.text('Doar'));
      await tester.tap(find.text('Adicionar horário'));
      await tester.pumpAndSettle();
      await tester.tap(confirmAdd);
      await tester.pumpAndSettle();
      expect(find.text('Escolha pelo menos um dia.'), findsOneWidget);
      await tester.tap(find.byType(FilterChip).at(1));
      await tester.tap(find.byType(FilterChip).at(0));
      await tester.pumpAndSettle();
      expect(find.text('Escolha pelo menos um dia.'), findsNothing);
      await tester.tap(confirmAdd);
      await tester.pumpAndSettle();
      expect(find.text('segunda-feira, das 09:00 às 12:00'), findsOneWidget);

      await tester.tap(find.text('Publicar oferta'));
      await tester.pumpAndSettle();
      expect(repo.createdSlots, [monday, tuesday]);
    });

    testWidgets('quem publicou tira um horário e salva', (tester) async {
      tallScreen(tester);
      final repo = _FakeDemands(
        detail: DemandDetail(demand: _demand(mine: true, direction: 'Offer', weeklySlots: const [monday, tuesday])),
      );
      await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
      await tester.pumpAndSettle();

      await tester.tap(find.text('Dias e horários'));
      await tester.pumpAndSettle();
      await tester.tap(find.byTooltip('Tirar segunda-feira, das 09:00 às 12:00'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Salvar horários'));
      await tester.pumpAndSettle();

      expect(repo.savedSlots, [tuesday]);
      expect(find.text('Salvar horários'), findsNothing);
    });

    testWidgets('o vizinho toca num horário e ele vai no "quando"', (tester) async {
      tallScreen(tester);
      final repo = _FakeDemands(detail: DemandDetail(demand: _demand(direction: 'Offer', weeklySlots: const [monday])));
      await tester.pumpWidget(_app(repo, const DemandDetailScreen(demandId: 'd1')));
      await tester.pumpAndSettle();
      expect(find.text('Dias e horários'), findsNothing);

      await tester.enterText(find.widgetWithText(TextField, 'O que você precisa'), 'Aula');
      await tester.tap(find.widgetWithText(ActionChip, 'segunda-feira, das 09:00 às 12:00'));
      await tester.tap(find.text('Enviar interesse'));
      await tester.pumpAndSettle();

      expect(repo.calls, contains('offer:Aula:null:segunda-feira, das 09:00 às 12:00'));
    });
  });
}

class _FlakyDemands extends _FakeDemands {
  _FlakyDemands() : super(open: [_demand()]);

  @override
  Future<DemandPage> list(String territoryId, {bool mine = false, int page = 1, String? direction, DemandsFilter filter = noDemandsFilter}) async {
    if (page > 1) throw Exception('offline');
    return DemandPage(items: open, hasMore: true);
  }
}
