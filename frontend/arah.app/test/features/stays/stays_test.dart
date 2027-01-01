import 'dart:async';

import 'package:arah_app/core/design_system.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/features/numbers/data/owner_numbers.dart';
import 'package:arah_app/features/numbers/presentation/owner_numbers_section.dart';
import 'package:arah_app/features/stays/data/stay.dart';
import 'package:arah_app/features/stays/data/stays_repository.dart';
import 'package:arah_app/features/stays/presentation/stay_calendar_section.dart';
import 'package:arah_app/features/stays/presentation/stay_detail_screen.dart';
import 'package:arah_app/features/stays/presentation/stay_listing_sheet.dart';
import 'package:arah_app/features/stays/presentation/stay_map.dart';
import 'package:arah_app/features/stays/presentation/stay_place_picker.dart';
import 'package:arah_app/features/stays/presentation/stay_request_card.dart';
import 'package:arah_app/features/stays/presentation/stay_request_journey.dart';
import 'package:arah_app/features/stays/presentation/stay_search.dart';
import 'package:arah_app/features/stays/presentation/stay_widgets.dart';
import 'package:arah_app/features/stays/presentation/stays_providers.dart';
import 'package:arah_app/features/stays/presentation/stays_screen.dart';
import 'package:arah_app/features/territories/data/repositories/territories_repository.dart';
import 'package:arah_app/features/territories/presentation/providers/territories_list_provider.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

/// Mapa sem rede: um quadradinho transparente no lugar das imagens.
class _LocalTiles extends TileProvider {
  @override
  ImageProvider getImage(TileCoordinates coordinates, TileLayer options) => MemoryImage(TileProvider.transparentImage);
}

const _territory = TerritoryDetail(id: 't1', name: 'Camburi', latitude: -23.7628, longitude: -45.6369, radiusKm: 1.2);

StayListing _listing({
  bool host = false,
  List<StayBookedRange> booked = const [],
  List<StayBlock> blocks = const [],
  int minNights = 2,
  int cleaning = 0,
  bool instant = false,
  StayLocation? location,
  Set<StayAmenity> amenities = const {},
  bool favorite = false,
  StayRating? rating,
  int? weekPrice,
  int? monthPrice,
  StayInstantRules rules = const StayInstantRules(),
}) =>
    StayListing(
      id: 'l1',
      territoryId: 't1',
      title: 'Casa caiçara à beira-mar',
      description: 'Varanda de frente para o mar.',
      kind: StayKind.wholeHome,
      maxGuests: 4,
      nightlyPriceCents: 18000,
      minNights: minNights,
      hostId: host ? 'me' : 'u2',
      hostName: host ? 'Eu' : 'Dona Marta',
      isHost: host,
      booked: booked,
      blocks: blocks,
      cleaningFeeCents: cleaning,
      instantBook: instant,
      location: location,
      amenities: amenities,
      isFavorite: favorite,
      rating: rating,
      weekPriceCents: weekPrice,
      monthPriceCents: monthPrice,
      instantRules: rules,
    );

StayRequest _request({
  bool host = false,
  String status = 'Pending',
  bool canCheckIn = false,
  bool canReview = false,
  String? instructions,
  StayLocation? location,
}) =>
    StayRequest(
      id: 'r1',
      listingId: 'l1',
      territoryId: 't1',
      listingTitle: 'Casa caiçara à beira-mar',
      listingKind: StayKind.wholeHome,
      hostId: host ? 'me' : 'u2',
      hostName: host ? 'Eu' : 'Dona Marta',
      guestId: host ? 'u3' : 'me',
      guestName: host ? 'Ana Ribeiro' : 'Eu',
      isHost: host,
      checkIn: DateTime(2027, 6, 13),
      checkOut: DateTime(2027, 6, 16),
      nights: 3,
      guests: 2,
      message: 'Chegamos à tarde.',
      nightlyPriceCents: 18000,
      totalCents: 54000,
      status: status,
      canCheckIn: canCheckIn,
      canReview: canReview,
      checkInInstructions: instructions,
      location: location,
    );

class _FakeRepo implements StaysRepository {
  _FakeRepo({this.listings = const [], this.received = const [], this.calendarError, this.locationError});

  final ApiException? locationError;

  final ApiException? calendarError;

  final List<StayListing> listings;
  final List<StayRequest> received;
  final calls = <String>[];
  final areas = <StayArea>[];
  final searches = <StaySearch>[];
  Set<StayAmenity>? savedAmenities;

  /// Os preços de semana e de mês do último anúncio salvo.
  (int?, int?)? savedLongStay;

  /// As regras da reserva automática do último anúncio salvo: noites, antecedência e identidade.
  (int?, int?, bool?)? savedRules;
  final favoriteIds = <String>{};
  ApiException? favoriteError;

  /// Com [favoriteError]: a API gravou e só a resposta se perdeu.
  bool favoriteReplyLost = false;

  /// A leitura do detalhe falha enquanto houver um erro aqui.
  ApiException? detailError;

  final reviewList = <StayReview>[];
  ApiException? reviewError;

  @override
  Future<StayPage<StayReview>> reviews(String listingId, {int page = 1}) async => StayPage(items: reviewList);

  @override
  Future<void> review(String requestId, {required int rating, String? comment}) async {
    calls.add('review:$requestId:$rating:$comment');
    if (reviewError case final error?) throw error;
  }

  /// Segura a leitura do detalhe enquanto não completa.
  Completer<void>? slowDetail;

  @override
  Future<StayPage<StayListing>> favorites(String territoryId, {int page = 1}) async =>
      StayPage(items: listings.where((l) => favoriteIds.contains(l.id)).toList());

  @override
  Future<void> setFavorite(String id, {required bool favorite}) async {
    calls.add('favorite:$id:$favorite');
    if (favoriteError == null || favoriteReplyLost) favorite ? favoriteIds.add(id) : favoriteIds.remove(id);
    if (favoriteError case final error?) throw error;
  }

  @override
  Future<StayListing> setLocation(String id, StayLocation point) async {
    calls.add('setLocation:$id:${point.latitude}:${point.longitude}:${point.radiusMeters}');
    if (locationError case final error?) throw error;
    return _listing(host: true, location: point);
  }

  @override
  Future<StayListing> removeLocation(String id) async {
    calls.add('removeLocation:$id');
    return _listing(host: true);
  }

  @override
  Future<StayPage<StayListing>> list(String territoryId, {bool mine = false, int page = 1, StayArea? area, StaySearch search = noStaySearch}) async {
    if (search != noStaySearch) searches.add(search);
    if (area != null) {
      areas.add(area);
      return StayPage(items: listings);
    }
    calls.add('list:${mine ? 'mine' : 'all'}');
    return StayPage(items: listings.where((l) => l.isHost == mine).toList());
  }

  @override
  Future<StayPage<StayRequest>> requests(String territoryId, {bool asHost = false, int page = 1}) async {
    calls.add('requests:${asHost ? 'host' : 'guest'}');
    return StayPage(items: received.where((r) => r.isHost == asHost).toList());
  }

  @override
  Future<StayListing> get(String id) async {
    calls.add('get:$id');
    await slowDetail?.future;
    if (detailError case final error?) throw error;
    return favoriteIds.contains(id) ? _listing(favorite: true) : listings.first;
  }

  @override
  Future<StayRequest> request(String listingId,
      {required DateTime checkIn, required DateTime checkOut, required int guests, String? message}) async {
    calls.add('request:${stayApiDate(checkIn)}:${stayApiDate(checkOut)}:$guests:$message');
    return _request();
  }

  @override
  Future<StayListing> block(String id, {required DateTime from, required DateTime to}) async {
    calls.add('block:$id:${stayApiDate(from)}:${stayApiDate(to)}');
    if (calendarError case final error?) throw error;
    return _listing(host: true);
  }

  @override
  Future<StayListing> unblock(String id, String blockId) async {
    calls.add('unblock:$id:$blockId');
    if (calendarError case final error?) throw error;
    return _listing(host: true);
  }

  @override
  Future<StayRequest> accept(String requestId) async {
    calls.add('accept:$requestId');
    return _request(host: true, status: 'Accepted');
  }

  @override
  Future<StayRequest> checkIn(String requestId) async {
    calls.add('checkin:$requestId');
    return _request(status: 'Accepted');
  }

  @override
  Future<StayListing> save({
    String? id,
    required String territoryId,
    required String title,
    String? description,
    required StayKind kind,
    required int maxGuests,
    required int nightlyPriceCents,
    required int minNights,
    String? houseRules,
    bool active = true,
    int cleaningFeeCents = 0,
    bool instantBook = false,
    String? checkInInstructions,
    Set<StayAmenity>? amenities,
    int? weekPriceCents,
    int? monthPriceCents,
    int? instantMaxNights,
    int? instantMinNoticeDays,
    bool? instantVerifiedOnly,
  }) async {
    savedAmenities = amenities;
    savedRules = (instantMaxNights, instantMinNoticeDays, instantVerifiedOnly);
    savedLongStay = (weekPriceCents, monthPriceCents);
    calls.add('save:$title:${kind.api}:$maxGuests:$nightlyPriceCents:$minNights:$cleaningFeeCents:$instantBook');
    return _listing(host: true);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_FakeRepo repo, Widget home, {String role = 'RESIDENT'}) => ProviderScope(
      overrides: [
        staysRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        stayTileProvider.overrideWithValue(_LocalTiles()),
        ownerNumbersProvider.overrideWith((ref, id) async => const OwnerNumbers()),
        territoryDetailProvider.overrideWith((ref, id) async => _territory),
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
  test('hospedagem e pedido vêm da API', () {
    final listing = StayListing.fromJson({
      'id': 'l1',
      'territoryId': 't1',
      'title': 'Quarto na vila',
      'kind': 'PrivateRoom',
      'maxGuests': 2,
      'nightlyPriceCents': 9000,
      'minNights': 1,
      'status': 'Paused',
      'host': {'userId': 'u2', 'displayName': 'Bruno'},
      'booked': [
        {'checkIn': '2027-06-13', 'checkOut': '2027-06-15'},
      ],
    })!;
    expect(listing.kind, StayKind.privateRoom);
    expect(listing.isActive, isFalse);
    expect(listing.isFree(DateTime(2027, 6, 15), DateTime(2027, 6, 17)), isTrue);
    expect(listing.isFree(DateTime(2027, 6, 12), DateTime(2027, 6, 14)), isFalse);
    expect(listing.booked.single.coversNight(DateTime(2027, 6, 14)), isTrue);
    expect(StayListing.fromJson({'title': 'sem id'}), isNull);

    final request = StayRequest.fromJson({
      'id': 'r1',
      'listingId': 'l1',
      'checkIn': '2027-06-13',
      'checkOut': '2027-06-16',
      'nights': 3,
      'guests': 2,
      'totalCents': 27000,
      'status': 'Accepted',
      'isHost': true,
      'host': {'userId': 'me', 'displayName': 'Eu'},
      'guest': {'userId': 'u3', 'displayName': 'Ana'},
    })!;
    expect(request.otherName, 'Ana');
    expect(request.canCancel(DateTime(2027, 6, 1)), isTrue);
    expect(request.canCancel(DateTime(2027, 6, 13)), isFalse);
  });

  test('primeira data livre pula as noites ocupadas', () {
    final listing = _listing(booked: [StayBookedRange(checkIn: DateTime(2027, 6, 2), checkOut: DateTime(2027, 6, 5))]);
    expect(firstFreeCheckIn(listing, DateTime(2027, 6, 1), 2), DateTime(2027, 6, 5));
    expect(firstFreeCheckIn(listing, DateTime(2027, 6, 1), 1), DateTime(2027, 6, 5));
    expect(firstFreeCheckIn(_listing(), DateTime(2027, 6, 1), 2), DateTime(2027, 6, 2));
    // Tudo ocupado no horizonte do calendário: não há data para sugerir.
    final full = _listing(booked: [StayBookedRange(checkIn: DateTime(2027, 6, 1), checkOut: DateTime(2028, 7, 1))]);
    expect(firstFreeCheckIn(full, DateTime(2027, 6, 1), 1), isNull);
    expect(stayAddDays(DateTime(2027, 10, 31), 1), DateTime(2027, 11, 1));
  });

  test('avisos da hospedagem abrem a aba certa', () {
    NotificationItem item(String kind) => NotificationItem.fromJson({
          'id': 'n1',
          'kind': kind,
          'title': 'x',
          'dataJson': '{"stayRequestId":"r1","listingId":"l1","territoryId":"t1"}',
          'createdAtUtc': '2026-12-04T10:00:00Z',
        });
    expect(item('stay.requested').route, '/stays?tab=hosting');
    expect(item('stay.accepted').route, '/stays?tab=trips');
    expect(item('stay.cancelled').route, '/stays/l1');
  });

  testWidgets('explorar mostra as hospedagens com preço por noite', (tester) async {
    final repo = _FakeRepo(listings: [_listing()]);
    await tester.pumpWidget(_app(repo, const StaysScreen()));
    await tester.pumpAndSettle();
    expect(find.text('Casa caiçara à beira-mar'), findsOneWidget);
    expect(find.textContaining('R\$'), findsWidgets);
    expect(find.text('Reservar'), findsOneWidget);
  });

  testWidgets('visitante vê o aviso em Hospedar', (tester) async {
    await tester.pumpWidget(_app(_FakeRepo(), const StaysScreen(initialTab: StaysTab.hosting), role: 'VISITOR'));
    await tester.pumpAndSettle();
    expect(find.text('Anunciar hospedagem'), findsNothing);
    expect(find.textContaining('Só moradores verificados'), findsOneWidget);
  });

  testWidgets('reservar em três passos envia o pedido', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo, StayRequestJourney(listing: _listing(), today: DateTime(2027, 6, 1))));
    await tester.pumpAndSettle();

    expect(find.text('Quando você vem?'), findsOneWidget);
    await tester.tap(find.byTooltip('Mais noites'));
    await tester.pump();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();

    await tester.tap(find.byTooltip('Mais pessoas'));
    await tester.pump();
    await tester.enterText(find.byType(TextField), 'Chegamos à tarde.');
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();

    expect(find.text('Revise o pedido'), findsOneWidget);
    expect(find.textContaining('O pagamento é combinado direto com Dona Marta'), findsOneWidget);
    await tester.tap(find.text('Enviar pedido'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('request:2027-06-02:2027-06-05:2:Chegamos à tarde.'));
  });

  testWidgets('datas ocupadas travam o primeiro passo', (tester) async {
    final listing = _listing(minNights: 1, booked: [StayBookedRange(checkIn: DateTime(2027, 6, 2), checkOut: DateTime(2027, 6, 30))]);
    await tester.pumpWidget(_app(_FakeRepo(), StayRequestJourney(listing: listing, today: DateTime(2027, 6, 1))));
    await tester.pumpAndSettle();
    // Começa na primeira data livre (30/06); mais noites continua livre.
    expect(find.textContaining('Essas noites já estão ocupadas'), findsNothing);
  });

  testWidgets('quem hospeda aceita o pedido recebido', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo, Scaffold(body: SingleChildScrollView(child: StayRequestCard(request: _request(host: true))))));
    await tester.pumpAndSettle();
    expect(find.text('Hóspede: Ana Ribeiro'), findsOneWidget);
    expect(find.text('Esperando resposta'), findsOneWidget);
    await tester.tap(find.text('Aceitar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('accept:r1'));
  });

  testWidgets('anunciar hospedagem', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo, const Scaffold(body: StayListingSheet(territoryId: 't1'))));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Quarto privativo'));
    await tester.enterText(find.widgetWithText(TextField, 'Nome da hospedagem'), 'Quarto na vila');
    await tester.enterText(find.widgetWithText(TextField, 'Preço por noite'), '90');
    await tester.tap(find.byTooltip('Mais noites'));
    await tester.pump();
    final publish = find.text('Publicar hospedagem');
    await tester.scrollUntilVisible(publish, 200, scrollable: find.byType(Scrollable).first);
    await tester.tap(publish);
    await tester.pumpAndSettle();
    expect(repo.calls, contains('save:Quarto na vila:PrivateRoom:2:9000:2:0:false'));
  });

  testWidgets('hospedar mostra os pedidos recebidos e minhas hospedagens', (tester) async {
    final repo = _FakeRepo(listings: [_listing(host: true)], received: [_request(host: true)]);
    await tester.pumpWidget(_app(repo, const StaysScreen(initialTab: StaysTab.hosting)));
    await tester.pumpAndSettle();
    expect(find.text('Anunciar hospedagem'), findsOneWidget);
    expect(find.text('Hóspede: Ana Ribeiro'), findsOneWidget);
    expect(repo.calls, containsAll(['list:mine', 'requests:host']));
  });

  testWidgets('sem datas livres a reserva avisa e não deixa seguir', (tester) async {
    final full = _listing(minNights: 1, booked: [StayBookedRange(checkIn: DateTime(2027, 6, 1), checkOut: DateTime(2028, 7, 1))]);
    await tester.pumpWidget(_app(_FakeRepo(), StayRequestJourney(listing: full, today: DateTime(2027, 6, 1))));
    await tester.pumpAndSettle();
    expect(find.textContaining('Não há datas livres'), findsOneWidget);
    expect(find.text('Trocar'), findsNothing);
  });

  test('singular quando é um', () async {
    final l10n = await AppLocalizations.delegate.load(const Locale('pt'));
    expect(stayNightsText(l10n, 1), '1 noite');
    expect(stayNightsText(l10n, 3), '3 noites');
    expect(stayGuestsUpToText(l10n, 1), 'até 1 hóspede');
    expect(stayNightsBetween(DateTime(2027, 6, 13), DateTime(2027, 6, 16)), 3);
  });

  test('limpeza, reserva automática e check-in vêm da API', () {
    final listing = StayListing.fromJson({
      'id': 'l1',
      'title': 'Casa',
      'kind': 'WholeHome',
      'maxGuests': 4,
      'nightlyPriceCents': 18000,
      'cleaningFeeCents': 6000,
      'instantBook': true,
      'host': {'userId': 'u2', 'displayName': 'Marta'},
    })!;
    expect(listing.instantBook, isTrue);
    expect(listing.totalFor(2), 42000);

    final request = StayRequest.fromJson({
      'id': 'r1',
      'checkIn': '2027-06-13',
      'checkOut': '2027-06-15',
      'status': 'Accepted',
      'cleaningFeeCents': 6000,
      'checkedInAtUtc': '2027-06-13T15:00:00Z',
      'canCheckOut': true,
      'checkInInstructions': 'Chave no vaso azul',
    })!;
    expect(request.isInStay, isTrue);
    expect(request.canCheckOut, isTrue);
    expect(request.canCancel(DateTime(2027, 6, 1)), isFalse);
    expect(request.checkInInstructions, 'Chave no vaso azul');
  });

  testWidgets('reserva automática mostra a limpeza no total e reserva direto', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo, StayRequestJourney(listing: _listing(cleaning: 6000, instant: true), today: DateTime(2027, 6, 1))));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();

    expect(find.text('Limpeza'), findsOneWidget);
    expect(find.textContaining('420'), findsOneWidget);
    expect(find.textContaining('reserva automática'), findsOneWidget);
    await tester.tap(find.text('Reservar'));
    await tester.pumpAndSettle();
    expect(repo.calls.where((c) => c.startsWith('request:')), hasLength(1));
  });

  testWidgets('hóspede vê as instruções e faz check-in', (tester) async {
    final repo = _FakeRepo();
    final request = _request(status: 'Accepted', canCheckIn: true, instructions: 'Chave no vaso azul');
    await tester.pumpWidget(_app(repo, Scaffold(body: SingleChildScrollView(child: StayRequestCard(request: request)))));
    await tester.pumpAndSettle();
    expect(find.text('Como chegar'), findsOneWidget);
    expect(find.text('Chave no vaso azul'), findsOneWidget);
    await tester.tap(find.text('Fazer check-in'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('checkin:r1'));
  });

  group('AC-F18-13: agenda de quem hospeda', () {
    final stay = StayBookedRange(checkIn: DateTime(2027, 6, 3), checkOut: DateTime(2027, 6, 5));
    final away = StayBookedRange(checkIn: DateTime(2027, 6, 10), checkOut: DateTime(2027, 6, 13));
    final block = StayBlock(id: 'b1', from: away.checkIn, to: away.checkOut);

    Widget section(_FakeRepo repo, StayListing listing) => _app(
          repo,
          Scaffold(body: SingleChildScrollView(child: StayCalendarSection(listing: listing, today: DateTime(2027, 6, 1)))),
        );

    Future<void> pickNights(WidgetTester tester, String first, String last) async {
      await tester.tap(find.text('Bloquear datas'));
      await tester.pumpAndSettle();
      await tester.tap(find.text(first).first);
      await tester.pump();
      await tester.tap(find.text(last).first);
      await tester.pump();
      await tester.tap(find.text('Bloquear datas').last);
      await tester.pumpAndSettle();
    }

    test('os bloqueios vêm da API só para quem hospeda', () {
      final json = {
        'id': 'l1',
        'booked': [
          {'checkIn': '2027-06-03', 'checkOut': '2027-06-05'},
          {'checkIn': '2027-06-10', 'checkOut': '2027-06-13'},
        ],
      };
      final host = StayListing.fromJson({
        ...json,
        'blocks': [
          {'id': 'b1', 'from': '2027-06-10', 'to': '2027-06-13'},
        ],
      })!;
      expect(host.blockOf(host.booked.first), isNull);
      expect(host.blockOf(host.booked.last)!.lastNight, DateTime(2027, 6, 12));
      final guest = StayListing.fromJson(json)!;
      expect(guest.blockOf(guest.booked.last), isNull);
    });

    testWidgets('bloquear manda o primeiro dia livre depois da última noite', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(section(repo, _listing(host: true)));
      await tester.pumpAndSettle();
      await pickNights(tester, '15', '17');
      expect(repo.calls, contains('block:l1:2027-06-15:2027-06-18'));
      expect(find.textContaining('Datas bloqueadas.'), findsOneWidget);
    });

    testWidgets('estadia aceita nas noites avisa e não bloqueia', (tester) async {
      final repo = _FakeRepo(calendarError: ApiException('HTTP 409', statusCode: 409));
      await tester.pumpWidget(section(repo, _listing(host: true, booked: [stay])));
      await tester.pumpAndSettle();
      await pickNights(tester, '15', '17');
      expect(find.textContaining('Já tem uma estadia aceita nessas noites.'), findsOneWidget);
    });

    test('com erro ao liberar, a agenda é lida de novo', () async {
      final repo = _FakeRepo(listings: [_listing(host: true)], calendarError: ApiException('HTTP 404', statusCode: 404));
      final container = ProviderContainer(overrides: [staysRepositoryProvider.overrideWithValue(repo)]);
      addTearDown(container.dispose);
      container.listen(stayDetailProvider('l1'), (_, __) {});
      await container.read(stayDetailProvider('l1').future);

      await expectLater(container.read(staysActionsProvider).unblock('l1', 'b1'), throwsA(isA<ApiException>()));

      await container.read(stayDetailProvider('l1').future);
      expect(repo.calls.where((c) => c == 'get:l1'), hasLength(2));
    });

    testWidgets('quem hospeda distingue o bloqueio e libera', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(section(repo, _listing(host: true, booked: [stay, away], blocks: [block])));
      await tester.pumpAndSettle();
      expect(find.text('2 noites'), findsOneWidget);
      expect(find.text('Bloqueado por você · 3 noites'), findsOneWidget);
      await tester.tap(find.text('Liberar'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('unblock:l1:b1'));
    });

    testWidgets('quem se hospeda só vê as datas ocupadas', (tester) async {
      await tester.pumpWidget(section(_FakeRepo(), _listing(booked: [stay, away])));
      await tester.pumpAndSettle();
      expect(find.text('3 noites'), findsOneWidget);
      expect(find.textContaining('Bloque'), findsNothing);
      expect(find.text('Liberar'), findsNothing);
    });
  });

  group('AC-F18-16: hospedagem no mapa', () {
    const region = StayLocation(latitude: -23.7628, longitude: -45.6369, radiusMeters: 400);

    Future<void> openMap(WidgetTester tester, _FakeRepo repo) async {
      await tester.pumpWidget(_app(repo, const StaysScreen()));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Mapa'));
      await tester.pumpAndSettle();
    }

    test('o lugar vem da API, com ou sem o ponto exato', () {
      final listing = StayListing.fromJson({
        'id': 'l1',
        'location': {'latitude': -23.76, 'longitude': -45.63, 'radiusMeters': 800, 'isExact': false},
      })!;
      expect(listing.location!.radiusMeters, 800);
      expect(listing.location!.isExact, isFalse);
      expect(StayListing.fromJson({'id': 'l1'})!.location, isNull);
      expect(StayLocation.fromJson({'latitude': -23.76}), isNull);
    });

    testWidgets('abre buscando o que está na tela e o preço mostra a hospedagem', (tester) async {
      final repo = _FakeRepo(listings: [_listing(location: region)]);
      await openMap(tester, repo);

      expect(repo.areas, hasLength(1));
      expect(repo.areas.single.south, lessThan(region.latitude));
      expect(repo.areas.single.north, greaterThan(region.latitude));
      expect(find.text('1 hospedagem nesta área'), findsOneWidget);
      expect(find.text('Buscar nesta área'), findsNothing);

      await tester.tap(find.textContaining('180'));
      await tester.pump(const Duration(milliseconds: 500));
      await tester.pumpAndSettle();
      expect(find.text('Casa caiçara à beira-mar'), findsOneWidget);
      expect(find.text('Reservar'), findsOneWidget);
    });

    testWidgets('mover o mapa oferece buscar na área nova', (tester) async {
      final repo = _FakeRepo(listings: [_listing(location: region)]);
      await openMap(tester, repo);

      await tester.drag(find.byType(FlutterMap), const Offset(-150, 0));
      await tester.pumpAndSettle();
      expect(repo.areas, hasLength(1));
      await tester.tap(find.text('Buscar nesta área'));
      await tester.pumpAndSettle();

      expect(repo.areas, hasLength(2));
      expect(repo.areas.last.west, greaterThan(repo.areas.first.west));
      expect(find.text('Buscar nesta área'), findsNothing);

      await tester.tap(find.text('Lista'));
      await tester.pumpAndSettle();
      expect(find.byType(FlutterMap), findsNothing);
    });

    testWidgets('área sem hospedagem diz o que fazer', (tester) async {
      await openMap(tester, _FakeRepo());
      expect(find.textContaining('Nenhuma hospedagem marcada aqui'), findsOneWidget);
    });

    testWidgets('quem hospeda escolhe o tamanho da região e o ponto', (tester) async {
      tester.view.physicalSize = const Size(400, 900);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      StayLocation? picked;
      await tester.pumpWidget(_app(
        _FakeRepo(),
        Builder(
          builder: (context) => TextButton(
            onPressed: () async => picked = await pickStayPlace(context, territoryId: 't1'),
            child: const Text('abrir'),
          ),
        ),
      ));
      await tester.tap(find.text('abrir'));
      await tester.pumpAndSettle();
      expect(find.text('Região mostrada: raio de 500 m'), findsOneWidget);

      await tester.tap(find.byType(Slider));
      await tester.pumpAndSettle();
      expect(find.text('Região mostrada: raio de 1,6 km'), findsOneWidget);
      await tester.tap(find.text('Usar este lugar'));
      await tester.pumpAndSettle();

      expect(picked!.radiusMeters, 1600);
      expect(picked!.latitude, closeTo(_territory.latitude, 0.0001));
      expect(picked!.longitude, closeTo(_territory.longitude, 0.0001));
    });

    Future<void> publishWithPlace(WidgetTester tester, _FakeRepo repo) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      await tester.pumpWidget(_app(
        repo,
        Builder(
          builder: (context) => Scaffold(
            body: TextButton(onPressed: () => showStayListingSheet(context, territoryId: 't1'), child: const Text('abrir')),
          ),
        ),
      ));
      await tester.tap(find.text('abrir'));
      await tester.pumpAndSettle();
      await tester.enterText(find.widgetWithText(TextField, 'Nome da hospedagem'), 'Quarto na vila');
      await tester.enterText(find.widgetWithText(TextField, 'Preço por noite'), '90');
      await tester.ensureVisible(find.text('Marcar no mapa'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Marcar no mapa'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Usar este lugar'));
      await tester.pumpAndSettle();
      expect(find.text('Mudar o lugar'), findsOneWidget);
      await tester.ensureVisible(find.text('Publicar hospedagem'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Publicar hospedagem'));
      await tester.pumpAndSettle();
    }

    testWidgets('publicar com o lugar marcado manda o ponto depois do anúncio', (tester) async {
      final repo = _FakeRepo();
      await publishWithPlace(tester, repo);
      expect(
        repo.calls.where((c) => c.startsWith('save:') || c.startsWith('setLocation:')),
        ['save:Quarto na vila:WholeHome:2:9000:1:0:false', 'setLocation:l1:-23.7628:-45.6369:500'],
      );
    });

    testWidgets('se só o lugar falha, o anúncio fica salvo e a pessoa sabe', (tester) async {
      final repo = _FakeRepo(locationError: ApiException('HTTP 500', statusCode: 500));
      await publishWithPlace(tester, repo);
      expect(find.textContaining('o lugar no mapa não'), findsOneWidget);
      expect(find.text('Publicar hospedagem'), findsNothing);
    });

    testWidgets('o ponto exato aparece na viagem aceita, não no pedido recebido', (tester) async {
      const exact = StayLocation(latitude: -23.7628, longitude: -45.6369, isExact: true);
      Widget card(StayRequest request) =>
          _app(_FakeRepo(), Scaffold(body: SingleChildScrollView(child: StayRequestCard(request: request))));
      await tester.pumpWidget(card(_request(status: 'Accepted', location: exact)));
      await tester.pumpAndSettle();
      expect(find.byType(StayLocationMap), findsOneWidget);

      await tester.pumpWidget(card(_request(host: true, status: 'Accepted', location: exact)));
      await tester.pumpAndSettle();
      expect(find.byType(StayLocationMap), findsNothing);
    });
  });

  group('AC-F18-22: hospedagens salvas', () {
    Future<void> openDetail(WidgetTester tester, _FakeRepo repo) async {
      await tester.pumpWidget(_app(repo, const StayDetailScreen(listingId: 'l1')));
      await tester.pumpAndSettle();
    }

    testWidgets('salvar e tirar no detalhe, com o marcador acompanhando', (tester) async {
      final repo = _FakeRepo(listings: [_listing()]);
      await openDetail(tester, repo);

      await tester.tap(find.byTooltip('Salvar hospedagem'));
      await tester.pumpAndSettle();
      expect(repo.favoriteIds, {'l1'});

      await tester.tap(find.byTooltip('Tirar das salvas'));
      await tester.pumpAndSettle();
      expect(repo.favoriteIds, isEmpty);
      expect(find.byTooltip('Salvar hospedagem'), findsOneWidget);
    });

    testWidgets('se não der para salvar, o marcador fica como estava', (tester) async {
      final repo = _FakeRepo(listings: [_listing()])..favoriteError = ApiException('HTTP 500', statusCode: 500);
      await openDetail(tester, repo);
      await tester.tap(find.byTooltip('Salvar hospedagem'));
      await tester.pumpAndSettle();
      expect(find.byTooltip('Salvar hospedagem'), findsOneWidget);
      expect(find.byType(SnackBar), findsOneWidget);
    });

    testWidgets('com a resposta perdida, o marcador mostra o que ficou gravado', (tester) async {
      final repo = _FakeRepo(listings: [_listing()])
        ..favoriteError = ApiException('sem resposta')
        ..favoriteReplyLost = true;
      await openDetail(tester, repo);
      await tester.tap(find.byTooltip('Salvar hospedagem'));
      await tester.pumpAndSettle();
      expect(find.byTooltip('Tirar das salvas'), findsOneWidget);
    });

    testWidgets('dois toques com o detalhe demorando salvam uma vez só', (tester) async {
      final repo = _FakeRepo(listings: [_listing()]);
      await openDetail(tester, repo);
      repo.slowDetail = Completer<void>();
      for (var tap = 0; tap < 2; tap++) {
        await tester.tap(find.byTooltip('Salvar hospedagem'));
        await tester.pump();
      }
      repo.slowDetail!.complete();
      await tester.pumpAndSettle();
      expect(repo.calls.where((c) => c.startsWith('favorite:')), ['favorite:l1:true']);
      expect(find.byTooltip('Tirar das salvas'), findsOneWidget);
    });

    testWidgets('salva mas sem reler o detalhe, o marcador fica desligado até a tela recarregar', (tester) async {
      final repo = _FakeRepo(listings: [_listing()]);
      await openDetail(tester, repo);
      repo.detailError = ApiException('HTTP 500', statusCode: 500);
      await tester.tap(find.byTooltip('Salvar hospedagem'));
      await tester.pumpAndSettle();
      expect(repo.favoriteIds, {'l1'});
      await tester.tap(find.byTooltip('Salvar hospedagem'), warnIfMissed: false);
      await tester.pumpAndSettle();
      expect(repo.calls.where((c) => c.startsWith('favorite:')), ['favorite:l1:true']);

      repo.detailError = null;
      await tester.tap(find.text('Tentar de novo'));
      await tester.pumpAndSettle();
      expect(find.byTooltip('Tirar das salvas'), findsOneWidget);
    });

    testWidgets('quem hospeda não salva a própria', (tester) async {
      await openDetail(tester, _FakeRepo(listings: [_listing(host: true)]));
      expect(find.byTooltip('Salvar hospedagem'), findsNothing);
    });

    testWidgets('Salvas mostra só as salvas, sem a busca nem o mapa', (tester) async {
      final repo = _FakeRepo(listings: [_listing()]);
      await tester.pumpWidget(_app(repo, const StaysScreen()));
      await tester.pumpAndSettle();
      expect(find.text('Casa caiçara à beira-mar'), findsOneWidget);

      await tester.tap(find.text('Salvas'));
      await tester.pumpAndSettle();
      expect(find.text('Nenhuma hospedagem salva'), findsOneWidget);
      expect(find.text('Quando e quantas pessoas?'), findsNothing);
      expect(find.text('Mapa'), findsNothing);

      repo.favoriteIds.add('l1');
      await tester.tap(find.text('Salvas'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Salvas'));
      await tester.pumpAndSettle();
      expect(find.text('Casa caiçara à beira-mar'), findsOneWidget);
    });
  });

  group('AC-F18-24: avaliações', () {
    Future<void> openCard(WidgetTester tester, _FakeRepo repo, StayRequest request) async {
      await tester.pumpWidget(_app(repo, Scaffold(body: SingleChildScrollView(child: StayRequestCard(request: request)))));
      await tester.pumpAndSettle();
    }

    test('nota, avaliação e o que dá para avaliar vêm da API', () {
      final rating = StayRating.fromJson({'average': 4.5, 'count': 2})!;
      expect((rating.average, rating.count), (4.5, 2));
      expect(StayRating.fromJson(null), isNull);
      final review = StayReview.fromJson({
        'id': 'v1',
        'author': {'userId': 'u3', 'displayName': 'Ana'},
        'rating': 4,
        'comment': null,
        'createdAtUtc': '2026-12-20T10:00:00Z',
      })!;
      expect((review.authorName, review.rating, review.comment), ('Ana', 4, null));
      expect(StayReview.fromJson({'rating': 4}), isNull);
    });

    test('estadia já avaliada é explicada em português', () {
      final error = ApiException('HTTP 409', statusCode: 409, serverError: 'You already reviewed this stay.');
      expect(error.userMessage, 'Você já avaliou esta estadia.');
    });

    testWidgets('quem se hospedou avalia com estrelas e comentário', (tester) async {
      final repo = _FakeRepo();
      await openCard(tester, repo, _request(status: 'Accepted', canReview: true));
      await tester.tap(find.text('Avaliar'));
      await tester.pumpAndSettle();

      // Sem estrelas, não envia.
      await tester.tap(find.text('Enviar avaliação'));
      await tester.pumpAndSettle();
      expect(repo.calls.where((c) => c.startsWith('review:')), isEmpty);

      await tester.tap(find.byTooltip('4 estrelas'));
      await tester.enterText(find.byType(TextField), ' Casa limpa ');
      await tester.pump();
      await tester.tap(find.text('Enviar avaliação'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('review:r1:4: Casa limpa '));
      expect(find.text('Como foi?'), findsNothing);
      expect(find.text('Avaliação enviada. Obrigado!'), findsOneWidget);
    });

    testWidgets('se o envio falha, o que a pessoa escreveu continua ali', (tester) async {
      final repo = _FakeRepo()..reviewError = ApiException('HTTP 500', statusCode: 500);
      await openCard(tester, repo, _request(status: 'Accepted', canReview: true));
      await tester.tap(find.text('Avaliar'));
      await tester.pumpAndSettle();
      await tester.tap(find.byTooltip('5 estrelas'));
      await tester.enterText(find.byType(TextField), 'Voltaria');
      await tester.pump();
      await tester.tap(find.text('Enviar avaliação'));
      await tester.pumpAndSettle();
      expect(find.text('Como foi?'), findsOneWidget);
      expect(find.text('Voltaria'), findsOneWidget);
      expect(find.byType(SnackBar), findsNothing);
      expect(find.byType(ArahNotice), findsOneWidget);
    });

    testWidgets('sem a API liberar, não há como avaliar', (tester) async {
      await openCard(tester, _FakeRepo(), _request(status: 'Accepted'));
      expect(find.text('Avaliar'), findsNothing);
    });

    testWidgets('o detalhe mostra a nota e os comentários; sem avaliação, nada', (tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final repo = _FakeRepo(listings: [_listing(rating: const StayRating(average: 4.5, count: 2))])
        ..reviewList.add(StayReview(id: 'v1', authorName: 'Ana Ribeiro', rating: 5, comment: 'Acordei com o mar.', createdAt: DateTime.now()));
      await tester.pumpWidget(_app(repo, const StayDetailScreen(listingId: 'l1')));
      await tester.pumpAndSettle();
      expect(find.text('4,5 · 2 avaliações'), findsOneWidget);
      expect(find.text('Acordei com o mar.'), findsOneWidget);

      await tester.pumpWidget(const SizedBox());
      await tester.pumpWidget(_app(_FakeRepo(listings: [_listing()]), const StayDetailScreen(listingId: 'l1')));
      await tester.pumpAndSettle();
      expect(find.textContaining('avaliações'), findsNothing);
    });

    testWidgets('puxar o detalhe relê também os comentários', (tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final repo = _FakeRepo(listings: [_listing(rating: const StayRating(average: 5, count: 1))])
        ..reviewList.add(StayReview(id: 'v1', authorName: 'Ana Ribeiro', rating: 5, comment: 'Acordei com o mar.', createdAt: DateTime.now()));
      await tester.pumpWidget(_app(repo, const StayDetailScreen(listingId: 'l1')));
      await tester.pumpAndSettle();

      repo.reviewList.insert(0, StayReview(id: 'v2', authorName: 'Bruno Sá', rating: 4, comment: 'Leve repelente.', createdAt: DateTime.now()));
      unawaited(tester.widget<RefreshIndicator>(find.byType(RefreshIndicator)).onRefresh());
      await tester.pumpAndSettle();
      expect(find.text('Leve repelente.'), findsOneWidget);
    });

    testWidgets('a nota aparece na lista', (tester) async {
      final repo = _FakeRepo(listings: [_listing(rating: const StayRating(average: 5, count: 1))]);
      await tester.pumpWidget(_app(repo, const StaysScreen()));
      await tester.pumpAndSettle();
      expect(find.text('5,0 · 1 avaliação'), findsOneWidget);
    });
  });

  group('AC-F18-28: regras da reserva automática', () {
    void tallScreen(WidgetTester tester) {
      tester.view.physicalSize = const Size(1080, 2600);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
    }

    const rules = StayInstantRules(maxNights: 5, minNoticeDays: 3);

    test('o pedido precisa cumprir todas as regras', () {
      final listing = _listing(instant: true, rules: rules);
      expect(listing.approvalFor(nights: 5, noticeDays: 3), StayApproval.instant);
      expect(listing.approvalFor(nights: 6, noticeDays: 3), StayApproval.byHost);
      expect(listing.approvalFor(nights: 5, noticeDays: 2), StayApproval.byHost);
      expect(_listing(rules: rules).approvalFor(nights: 1, noticeDays: 30), StayApproval.byHost);
      expect(_listing(instant: true).approvalFor(nights: 60, noticeDays: -1), StayApproval.instant);
      const verified = StayInstantRules(verifiedOnly: true);
      expect(_listing(instant: true, rules: verified).approvalFor(nights: 1, noticeDays: 0), StayApproval.instantIfVerified);
      final fromApi = StayListing.fromJson({'id': 'l1', 'instantMaxNights': 5, 'instantVerifiedGuestsOnly': true})!.instantRules;
      expect((fromApi.maxNights, fromApi.minNoticeDays, fromApi.verifiedOnly), (5, null, true));
    });

    testWidgets('o detalhe diz para quem a reserva é automática', (tester) async {
      tallScreen(tester);
      await tester.pumpWidget(_app(_FakeRepo(listings: [_listing(instant: true, rules: rules)]), const StayDetailScreen(listingId: 'l1')));
      await tester.pumpAndSettle();
      expect(find.textContaining('estadias de até 5 noites · pedidos com pelo menos 3 dias de antecedência.'), findsOneWidget);
    });

    testWidgets('fora das regras, a reserva avisa que espera a resposta', (tester) async {
      final listing = _listing(instant: true, minNights: 6, rules: rules);
      await tester.pumpWidget(_app(_FakeRepo(), StayRequestJourney(listing: listing, today: DateTime(2027, 6, 1))));
      await tester.pumpAndSettle();
      for (var step = 0; step < 2; step++) {
        await tester.tap(find.text('Continuar'));
        await tester.pumpAndSettle();
      }
      expect(find.text('Enviar pedido'), findsOneWidget);
      expect(find.textContaining('fora das regras da reserva automática'), findsOneWidget);
    });

    Future<void> openForm(WidgetTester tester, _FakeRepo repo, StayListing listing) async {
      tallScreen(tester);
      await tester.pumpWidget(_app(repo, Scaffold(body: StayListingSheet(territoryId: 't1', listing: listing))));
      await tester.pumpAndSettle();
    }

    Future<void> save(WidgetTester tester) async {
      await tester.ensureVisible(find.text('Salvar alterações'));
      await tester.tap(find.text('Salvar alterações'));
      await tester.pumpAndSettle();
    }

    final nights = find.widgetWithText(TextField, 'Até quantas noites (opcional)');
    final notice = find.widgetWithText(TextField, 'Dias de antecedência (opcional)');

    testWidgets('ao editar, só manda a regra que mudou', (tester) async {
      final repo = _FakeRepo();
      await openForm(tester, repo, _listing(host: true, instant: true, rules: rules));
      await tester.enterText(nights, '');
      await tester.tap(find.text('Só para quem tem a identidade verificada'));
      await tester.pumpAndSettle();
      await save(tester);
      expect(repo.savedRules, (0, null, true));
    });

    testWidgets('sem reserva automática, as regras não aparecem nem mudam', (tester) async {
      final repo = _FakeRepo();
      await openForm(tester, repo, _listing(host: true, rules: rules));
      expect(nights, findsNothing);
      await save(tester);
      expect(repo.savedRules, (null, null, null));
    });

    testWidgets('regra fora do limite não é salva', (tester) async {
      final repo = _FakeRepo();
      await openForm(tester, repo, _listing(host: true, instant: true));
      await tester.enterText(notice, '400');
      await save(tester);
      expect(repo.savedRules, isNull);
      expect(find.textContaining('de 1 a 180 dias'), findsOneWidget);
    });
  });

  group('AC-F18-26: preço para semana e mês', () {
    void tallScreen(WidgetTester tester) {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
    }

    Finder field(String label) => find.widgetWithText(TextField, label);
    const week = 'Preço por noite, 7 noites ou mais (opcional)';
    const month = 'Preço por noite, 28 noites ou mais (opcional)';

    Future<void> openForm(WidgetTester tester, _FakeRepo repo, {StayListing? listing}) async {
      tallScreen(tester);
      await tester.pumpWidget(_app(repo, Scaffold(body: StayListingSheet(territoryId: 't1', listing: listing))));
      await tester.pumpAndSettle();
    }

    Future<void> save(WidgetTester tester) async {
      final button = find.text('Salvar alterações');
      await tester.ensureVisible(button);
      await tester.tap(button);
      await tester.pumpAndSettle();
    }

    test('o total usa o menor preço que se aplica', () {
      final listing = _listing(weekPrice: 15000, monthPrice: 11000, cleaning: 6000);
      expect(listing.totalFor(6), 6 * 18000 + 6000);
      expect(listing.totalFor(7), 7 * 15000 + 6000);
      expect(listing.totalFor(28), 28 * 11000 + 6000);
      expect(_listing(weekPrice: 20000).totalFor(7), 7 * 18000);
      expect(StayListing.fromJson({'id': 'l1', 'weekNightlyPriceCents': 15000})!.weekPriceCents, 15000);
      expect(StayListing.fromJson({'id': 'l1', 'weekNightlyPriceCents': null})!.weekPriceCents, isNull);
    });

    testWidgets('o detalhe mostra os preços', (tester) async {
      tallScreen(tester);
      await tester.pumpWidget(_app(_FakeRepo(listings: [_listing(weekPrice: 15000)]), const StayDetailScreen(listingId: 'l1')));
      await tester.pumpAndSettle();
      expect(find.textContaining('a partir de 7 noites'), findsOneWidget);
      expect(find.textContaining('a partir de 28 noites'), findsNothing);
    });

    testWidgets('preço de mês que nunca vale não é anunciado', (tester) async {
      tallScreen(tester);
      final repo = _FakeRepo(listings: [_listing(weekPrice: 15000, monthPrice: 16000)]);
      await tester.pumpWidget(_app(repo, const StayDetailScreen(listingId: 'l1')));
      await tester.pumpAndSettle();
      expect(find.textContaining('a partir de 7 noites'), findsOneWidget);
      expect(find.textContaining('a partir de 28 noites'), findsNothing);
    });

    testWidgets('a reserva de uma semana entra com o preço da semana', (tester) async {
      final listing = _listing(minNights: 7, weekPrice: 15000);
      await tester.pumpWidget(_app(_FakeRepo(), StayRequestJourney(listing: listing, today: DateTime(2027, 6, 1))));
      await tester.pumpAndSettle();
      for (var step = 0; step < 2; step++) {
        await tester.tap(find.text('Continuar'));
        await tester.pumpAndSettle();
      }
      expect(find.textContaining(RegExp(r'^7 × R\$\s150$')), findsOneWidget);
      expect(find.textContaining(RegExp(r'^R\$\s1\.050$')), findsOneWidget);
    });

    testWidgets('ao editar, só manda o preço que mudou, e campo vazio tira', (tester) async {
      final repo = _FakeRepo();
      final listing = _listing(host: true, weekPrice: 15000, monthPrice: 11000);
      await openForm(tester, repo, listing: listing);
      await save(tester);
      expect(repo.savedLongStay, (null, null));

      await tester.pumpWidget(const SizedBox());
      await openForm(tester, repo, listing: listing);
      await tester.enterText(field(week), '140');
      await tester.enterText(field(month), '');
      await save(tester);
      expect(repo.savedLongStay, (14000, 0));
    });

    testWidgets('com a diária já abaixo do preço de semana, dá para editar o resto', (tester) async {
      final repo = _FakeRepo();
      await openForm(tester, repo, listing: _listing(host: true, weekPrice: 20000));
      await save(tester);
      expect(repo.savedLongStay, (null, null));
    });

    testWidgets('preço de semana maior que a diária não é salvo', (tester) async {
      final repo = _FakeRepo();
      await openForm(tester, repo, listing: _listing(host: true));
      await tester.enterText(field(week), '180');
      await save(tester);
      expect(repo.savedLongStay, isNull);
      expect(find.textContaining('precisa ser menor'), findsOneWidget);
    });
  });

  group('AC-F18-20: comodidades', () {
    void tallScreen(WidgetTester tester) {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
    }

    test('vêm da API pelo nome, e uma que o app não conhece é ignorada', () {
      expect(StayAmenity.setFrom(['PetsAllowed', 'Wifi', 'Sauna']), {StayAmenity.wifi, StayAmenity.petsAllowed});
      expect(StayAmenity.setFrom(null), isEmpty);
    });

    test('a busca compara as comodidades pelo que são, não pela ordem', () {
      const both = {StayAmenity.wifi, StayAmenity.kitchen};
      expect(const StaySearch(amenities: both), StaySearch(amenities: both.toList().reversed.toSet()));
      expect(const StaySearch(amenities: both), isNot(noStaySearch));
    });

    Future<void> openSearch(WidgetTester tester) async {
      await tester.tap(find.text('Quando e quantas pessoas?'));
      await tester.pumpAndSettle();
    }

    Future<void> apply(WidgetTester tester) async {
      await tester.tap(find.text('Ver hospedagens'));
      await tester.pumpAndSettle();
    }

    testWidgets('comodidades e pessoas filtram a lista e o mapa e aparecem na busca', (tester) async {
      tallScreen(tester);
      final repo = _FakeRepo(listings: [_listing()]);
      await tester.pumpWidget(_app(repo, const StaysScreen()));
      await tester.pumpAndSettle();

      await openSearch(tester);
      await tester.tap(find.byTooltip('Mais pessoas'));
      await tester.pump();
      await tester.tap(find.text('Aceita animais'));
      await tester.pump();
      await apply(tester);
      const search = StaySearch(guests: 2, amenities: {StayAmenity.petsAllowed});
      expect(repo.searches, const [search]);
      expect(find.text('2 pessoas · Aceita animais'), findsOneWidget);

      await tester.tap(find.text('Mapa'));
      await tester.pumpAndSettle();
      expect(repo.areas, hasLength(1));
      expect(repo.searches, const [search, search]);
    });

    testWidgets('marcar e desmarcar não recarrega a lista', (tester) async {
      tallScreen(tester);
      final repo = _FakeRepo(listings: [_listing()]);
      await tester.pumpWidget(_app(repo, const StaysScreen()));
      await tester.pumpAndSettle();
      final before = repo.calls.length;

      await openSearch(tester);
      for (var tap = 0; tap < 2; tap++) {
        await tester.tap(find.text('Aceita animais'));
        await tester.pump();
      }
      await apply(tester);
      expect(repo.calls, hasLength(before));
    });

    Future<_FakeRepo> edit(WidgetTester tester, List<String> taps) async {
      tallScreen(tester);
      final repo = _FakeRepo();
      final listing = _listing(host: true, amenities: const {StayAmenity.wifi, StayAmenity.parking});
      await tester.pumpWidget(_app(repo, Scaffold(body: StayListingSheet(territoryId: 't1', listing: listing))));
      await tester.pumpAndSettle();
      for (final label in taps) {
        await tester.tap(find.text(label));
        await tester.pump();
      }
      await tester.ensureVisible(find.text('Salvar alterações'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Salvar alterações'));
      await tester.pumpAndSettle();
      expect(repo.calls.where((c) => c.startsWith('save:')), hasLength(1));
      return repo;
    }

    testWidgets('quem hospeda edita a partir das que já tinha marcadas', (tester) async {
      final repo = await edit(tester, ['Estacionamento', 'Cozinha']);
      expect(repo.savedAmenities, {StayAmenity.wifi, StayAmenity.kitchen});
    });

    testWidgets('editar outra coisa não manda as comodidades, para não apagar as de outro aparelho', (tester) async {
      final repo = await edit(tester, const []);
      expect(repo.savedAmenities, isNull);
    });
  });

  group('AC-F18-18: buscar por datas e pessoas', () {
    final search = StaySearch(checkIn: DateTime(2027, 6, 13), checkOut: DateTime(2027, 6, 16), guests: 3);

    testWidgets('escolher datas e pessoas filtra a lista e o mapa, e limpar desfaz', (tester) async {
      final repo = _FakeRepo(listings: [_listing()]);
      await tester.pumpWidget(_app(
        repo,
        Builder(
          builder: (context) => Column(
            children: [
              TextButton(
                onPressed: () => showStaySearchSheet(context, today: DateTime(2027, 6, 1)),
                child: const Text('buscar'),
              ),
              const Expanded(child: StaysScreen()),
            ],
          ),
        ),
      ));
      await tester.pumpAndSettle();
      expect(repo.searches, isEmpty);

      await tester.tap(find.text('buscar'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Qualquer data'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('13').first);
      await tester.pump();
      await tester.tap(find.text('16').first);
      await tester.pump();
      await tester.tap(find.text('Usar estas datas'));
      await tester.pumpAndSettle();
      await tester.tap(find.byTooltip('Mais pessoas'));
      await tester.pump();
      await tester.tap(find.byTooltip('Mais pessoas'));
      await tester.pump();
      await tester.tap(find.text('Ver hospedagens'));
      await tester.pumpAndSettle();
      expect(repo.searches, [search]);
      expect(find.textContaining('3 pessoas'), findsOneWidget);

      await tester.tap(find.text('Mapa'));
      await tester.pumpAndSettle();
      expect(repo.areas, hasLength(1));
      expect(repo.searches, [search, search]);

      await tester.tap(find.byTooltip('Limpar a busca'));
      await tester.pumpAndSettle();
      expect(repo.areas, hasLength(2));
      expect(repo.searches, hasLength(2));
      expect(find.text('Quando e quantas pessoas?'), findsOneWidget);
    });

    testWidgets('a reserva começa com o que a pessoa procurou', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, StayRequestJourney(listing: _listing(), today: DateTime(2027, 6, 1), search: search)));
      await tester.pumpAndSettle();
      for (var step = 0; step < 2; step++) {
        await tester.tap(find.text('Continuar'));
        await tester.pumpAndSettle();
      }
      await tester.tap(find.text('Enviar pedido'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('request:2027-06-13:2027-06-16:3:'));
    });

    testWidgets('datas procuradas que já passaram não entram na reserva', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, StayRequestJourney(listing: _listing(), today: DateTime(2027, 6, 14), search: search)));
      await tester.pumpAndSettle();
      for (var step = 0; step < 2; step++) {
        await tester.tap(find.text('Continuar'));
        await tester.pumpAndSettle();
      }
      await tester.tap(find.text('Enviar pedido'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('request:2027-06-15:2027-06-17:3:'));
    });

    testWidgets('período sem noites avisa e não busca com as datas antigas', (tester) async {
      final repo = _FakeRepo();
      await tester.pumpWidget(_app(repo, Scaffold(body: StaySearchSheet(today: DateTime(2027, 6, 1)))));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Qualquer data'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('13').first);
      await tester.pump();
      await tester.tap(find.text('13').first);
      await tester.pump();
      await tester.tap(find.text('Usar estas datas'));
      await tester.pumpAndSettle();
      expect(find.text('Escolha de 1 a 60 noites.'), findsOneWidget);
      await tester.tap(find.text('Ver hospedagens'));
      await tester.pumpAndSettle();
      expect(find.byType(StaySearchSheet), findsOneWidget);
    });

    test('bloquear datas e aceitar pedido refazem a busca', () async {
      final repo = _FakeRepo(listings: [_listing()]);
      final container = ProviderContainer(overrides: [staysRepositoryProvider.overrideWithValue(repo)]);
      addTearDown(container.dispose);
      container.listen(stayListingsProvider((territoryId: 't1', mine: false)), (_, __) {});
      int searches() => repo.calls.where((c) => c == 'list:all').length;
      expect(searches(), 1);

      await container.read(staysActionsProvider).block('l1', from: DateTime(2027, 6, 13), to: DateTime(2027, 6, 14));
      await container.pump();
      expect(searches(), 2);
      await container.read(staysActionsProvider).accept('r1');
      await container.pump();
      expect(searches(), 3);
    });

    testWidgets('se as datas procuradas não servem mais, sugere a primeira livre', (tester) async {
      final repo = _FakeRepo();
      final taken = _listing(booked: [StayBookedRange(checkIn: DateTime(2027, 6, 14), checkOut: DateTime(2027, 6, 15))]);
      await tester.pumpWidget(_app(repo, StayRequestJourney(listing: taken, today: DateTime(2027, 6, 1), search: search)));
      await tester.pumpAndSettle();
      for (var step = 0; step < 2; step++) {
        await tester.tap(find.text('Continuar'));
        await tester.pumpAndSettle();
      }
      await tester.tap(find.text('Enviar pedido'));
      await tester.pumpAndSettle();
      expect(repo.calls, contains('request:2027-06-02:2027-06-04:3:'));
    });
  });
}
