import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/features/wellness/data/wellness.dart';
import 'package:arah_app/features/wellness/data/wellness_repository.dart';
import 'package:arah_app/features/wellness/presentation/wellness_book_journey.dart';
import 'package:arah_app/features/wellness/presentation/wellness_providers.dart';
import 'package:arah_app/features/wellness/presentation/wellness_screen.dart';
import 'package:arah_app/features/wellness/presentation/wellness_widgets.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

final _start = DateTime.now().add(const Duration(days: 3));

Map<String, dynamic> _sessionJson({String id = 's1', String mode = 'InApp', int left = 4, bool canBook = true}) => {
      'id': id,
      'offeringId': 'o1',
      'offeringTitle': 'Yoga ao nascer do sol',
      'category': 'Yoga',
      'providerUserId': 'u2',
      'providerName': 'Clara Ventos',
      'spaceId': 'sp1',
      'spaceName': 'Espaço Maré Yoga',
      'startsAtUtc': _start.toUtc().toIso8601String(),
      'endsAtUtc': _start.add(const Duration(hours: 1)).toUtc().toIso8601String(),
      'durationMinutes': 60,
      'capacity': 8,
      'spotsLeft': left,
      'priceCents': 6000,
      'paymentMode': mode,
      'audience': 'ResidentsAndVisitors',
      'status': 'Scheduled',
      'isProvider': false,
      'canBook': canBook,
    };

Map<String, dynamic> _bookingJson(String status, {String? pix}) => {
      'id': 'b1',
      'sessionId': 's1',
      'offeringId': 'o1',
      'offeringTitle': 'Yoga ao nascer do sol',
      'providerName': 'Clara Ventos',
      'participantName': 'Eu',
      'spaceName': 'Espaço Maré Yoga',
      'startsAtUtc': _start.toUtc().toIso8601String(),
      'durationMinutes': 60,
      'priceCents': 6000,
      'platformFeeCents': 600,
      'netToProviderCents': 5400,
      'paymentMode': 'InApp',
      'status': status,
      'holdExpiresAtUtc': DateTime.now().add(const Duration(minutes: 15)).toUtc().toIso8601String(),
      'refundStatus': 'None',
      'refundCents': 0,
      'canCancel': true,
      'pixCopyPasteCode': pix,
    };

class _FakeRepo implements WellnessRepository {
  final calls = <String>[];

  @override
  Future<WellnessSettings> settings() async => WellnessSettings.fromJson({
        'platformFeePercent': 10,
        'defaultCancellationHours': 24,
        'maxCancellationHours': 168,
        'maxCapacity': 50,
        'minDurationMinutes': 15,
        'maxDurationMinutes': 480,
        'maxPriceCents': 200000,
        'paymentHoldMinutes': 15,
        'minLeadMinutes': 30,
        'maxDaysAhead': 120,
        'allowVisitorAudience': true,
        'requireReceivingAccountForInApp': true,
        'categories': ['Yoga', 'Meditação'],
      });

  @override
  Future<WellnessPage<WellnessSpace>> spaces(String territoryId, {bool mine = false, int page = 1}) async =>
      WellnessPage(mine ? const [] : [WellnessSpace.fromJson(_spaceJson)!], false);

  @override
  Future<WellnessPage<WellnessBooking>> bookings(String territoryId, {bool past = false, int page = 1}) async =>
      WellnessPage(past ? const [] : [WellnessBooking.fromJson(_bookingJson('Confirmed'))!], false);

  @override
  Future<WellnessBooking> book(String sessionId) async {
    calls.add('book:$sessionId');
    return WellnessBooking.fromJson(_bookingJson('AwaitingPayment', pix: '00020126PIXMOCK'))!;
  }

  @override
  Future<WellnessBooking> confirmPayment(String bookingId) async {
    calls.add('confirm:$bookingId');
    return WellnessBooking.fromJson(_bookingJson('Confirmed'))!;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

const _spaceJson = {
  'id': 'sp1',
  'ownerUserId': 'u2',
  'ownerName': 'Clara Ventos',
  'name': 'Espaço Maré Yoga',
  'description': 'Sala de frente para o mar.',
  'address': 'Rua das Conchas, 12',
  'categories': ['Yoga', 'Meditação'],
  'openToProviders': true,
  'status': 'Active',
  'isOwner': false,
  'offeringCount': 2,
  'agenda': [],
};

Widget _app(_FakeRepo repo, Widget home) => ProviderScope(
      overrides: [
        wellnessRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(
              ref,
              MembershipInfo(id: 'm1', userId: 'me', territoryId: 't1', role: 'RESIDENT'),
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
  test('modelos do bem-estar vêm da API', () {
    final session = WellnessSession.fromJson(_sessionJson(mode: 'Direct', left: 0, canBook: false))!;
    expect(session.paymentMode, WellnessPaymentMode.direct);
    expect(session.audience, WellnessAudience.residentsAndVisitors);
    expect(session.spotsLeft, 0);
    expect(WellnessSession.fromJson({'id': 'sem data'}), isNull);

    final space = WellnessSpace.fromJson(_spaceJson)!;
    expect(space.isActive, isTrue);
    expect(space.categories, ['Yoga', 'Meditação']);

    final booking = WellnessBooking.fromJson(_bookingJson('AwaitingPayment', pix: 'PIX'))!;
    expect(booking.isAwaitingPayment, isTrue);
    expect(booking.netToProviderCents, 5400);
    expect(booking.pixCode, 'PIX');

    final receivables = WellnessReceivables.fromJson({
      'scheduledCents': 5400,
      'availableCents': 0,
      'feesCents': 600,
      'hasReceivingAccount': false,
      'items': [
        {'bookingId': 'b1', 'offeringTitle': 'Yoga', 'netCents': 5400, 'platformFeeCents': 600, 'available': false},
      ],
    });
    expect(receivables.items.single.netCents, 5400);
    expect(receivables.hasReceivingAccount, isFalse);
  });

  test('a taxa e os textos seguem a configuração', () {
    final settings = WellnessSettings.fromJson({'platformFeePercent': 12.5, 'categories': ['Yoga']});
    expect(settings.feeFor(10000), 1250);
    expect(settings.feeFor(0), 0);
    expect(wellnessDuration(45), '45 min');
    expect(wellnessDuration(90), '1h30');
    expect(wellnessDuration(120), '2h');
  });

  test('avisos do bem-estar abrem a tela certa', () {
    NotificationItem item(String kind) => NotificationItem.fromJson({
          'id': 'n1',
          'kind': kind,
          'title': 'x',
          'dataJson': '{"bookingId":"b1","sessionId":"s1","offeringId":"o1","territoryId":"t1"}',
          'createdAtUtc': '2026-12-04T10:00:00Z',
        });
    expect(item('wellness.booked').route, '/wellness/provider');
    expect(item('wellness.booking_cancelled').route, '/wellness/provider');
    expect(item('wellness.confirmed').route, '/wellness/agenda');
    expect(item('wellness.cancelled').route, '/wellness/agenda');
    expect(item('wellness.full').route, '/wellness/agenda');
    NotificationItem withData(String kind, String data) => NotificationItem.fromJson({
          'id': 'n2',
          'kind': kind,
          'title': 'x',
          'dataJson': data,
          'createdAtUtc': '2026-12-05T10:00:00Z',
        });
    expect(withData('wellness.space_request', '{"spaceId":"sp1","offeringId":"o1"}').route, '/wellness/spaces/sp1');
    expect(withData('wellness.space_approved', '{"offeringId":"o1"}').route, '/wellness/offerings/o1');
    expect(withData('wellness.space_rejected', '{"offeringId":"o1"}').route, '/wellness/offerings/o1');
  });

  test('pedido ao espaço, nota, fotos e repetição vêm da API', () {
    final offering = WellnessOffering.fromJson({
      'id': 'o1',
      'title': 'Yoga',
      'spaceApproval': 'Pending',
      'ratingAverage': 4.5,
      'ratingCount': 12,
      'media': [
        {'id': 'm1', 'url': 'https://cdn/x.jpg', 'type': 'Image'},
      ],
    })!;
    expect(offering.spaceApproval, WellnessSpaceApproval.pending);
    expect(offering.ratingCount, 12);
    expect(offering.media.single.url, 'https://cdn/x.jpg');
    final batch = WellnessSessionBatch.fromJson({
      'created': [_sessionJson(id: 'a'), _sessionJson(id: 'b')],
      'skipped': 1,
    });
    expect(batch.created.length, 2);
    expect(batch.skipped, 1);
    final review = WellnessReview.fromJson({'id': 'r1', 'authorName': 'Ana', 'rating': 9, 'comment': ' '})!;
    expect(review.rating, 5);
    expect(review.comment, isNull);
    expect(WellnessSettings.fromJson({'maxRecurringWeeks': 12}).maxRecurringWeeks, 12);
    expect(WellnessBooking.fromJson({..._bookingJson('Confirmed'), 'canReview': true})!.canReview, isTrue);
  });

  testWidgets('espaços mostram a agenda e a minha agenda os agendamentos', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo, const WellnessScreen()));
    await tester.pumpAndSettle();
    expect(find.text('Espaço Maré Yoga'), findsOneWidget);
    expect(find.text('Ver agenda'), findsOneWidget);

    await tester.pumpWidget(_app(repo, const WellnessAgendaScreen()));
    await tester.pumpAndSettle();
    expect(find.text('Yoga ao nascer do sol'), findsOneWidget);
    expect(find.text('Confirmado'), findsOneWidget);
  });

  testWidgets('agendar pago pelo app mostra o Pix e confirma com "Já paguei"', (tester) async {
    final repo = _FakeRepo();
    final sessions = [WellnessSession.fromJson(_sessionJson())!];
    await tester.pumpWidget(_app(
      repo,
      WellnessBookJourney(territoryId: 't1', placeName: 'Espaço Maré Yoga', sessions: sessions),
    ));
    await tester.pumpAndSettle();

    expect(find.text('Escolha o serviço'), findsOneWidget);
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();

    expect(find.text('Confirme'), findsOneWidget);
    expect(find.textContaining('fica guardada por 15 minutos'), findsOneWidget);
    await tester.tap(find.textContaining('com Pix'));
    await tester.pumpAndSettle();

    expect(repo.calls, contains('book:s1'));
    expect(find.text('00020126PIXMOCK'), findsOneWidget);
    await tester.tap(find.text('Já paguei'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('confirm:b1'));
  });

  testWidgets('sem horário com vaga, não dá para continuar', (tester) async {
    final sessions = [WellnessSession.fromJson(_sessionJson(left: 0, canBook: false))!];
    await tester.pumpWidget(_app(
      _FakeRepo(),
      WellnessBookJourney(territoryId: 't1', placeName: 'Espaço Maré Yoga', sessions: sessions),
    ));
    await tester.pumpAndSettle();
    expect(find.text('Nenhum horário com vaga agora.'), findsOneWidget);
  });

  test('estrelas da avaliação usam singular e plural', () {
    final pt = lookupAppLocalizations(const Locale('pt'));
    final en = lookupAppLocalizations(const Locale('en'));
    expect(pt.wellnessStars(1), '1 estrela');
    expect(pt.wellnessStars(4), '4 estrelas');
    expect(en.wellnessStars(1), '1 star');
    expect(en.wellnessStars(5), '5 stars');
  });
}
