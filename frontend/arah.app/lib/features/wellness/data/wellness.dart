/// Bem-estar (FASE51): espaços com agenda, serviços de profissionais, horários e agendamentos.
library;

import '../../media/data/media_item.dart';

/// Atendimento individual (uma vaga) ou em grupo.
enum WellnessFormat {
  individual('Individual'),
  group('Group');

  const WellnessFormat(this.api);
  final String api;

  static WellnessFormat parse(Object? v) =>
      values.firstWhere((e) => e.api.toLowerCase() == v?.toString().toLowerCase(), orElse: () => WellnessFormat.group);
}

/// Como quem agenda paga.
enum WellnessPaymentMode {
  free('Free'),
  inApp('InApp'),
  direct('Direct');

  const WellnessPaymentMode(this.api);
  final String api;

  static WellnessPaymentMode parse(Object? v) =>
      values.firstWhere((e) => e.api.toLowerCase() == v?.toString().toLowerCase(), orElse: () => WellnessPaymentMode.free);
}

/// Resposta do espaço a um serviço de outro profissional.
enum WellnessSpaceApproval {
  notNeeded('NotNeeded'),
  pending('Pending'),
  approved('Approved'),
  rejected('Rejected');

  const WellnessSpaceApproval(this.api);
  final String api;

  static WellnessSpaceApproval parse(Object? v) => values.firstWhere((e) => e.api.toLowerCase() == v?.toString().toLowerCase(),
      orElse: () => WellnessSpaceApproval.notNeeded);
}

/// Quem pode agendar.
enum WellnessAudience {
  residentsOnly('ResidentsOnly'),
  residentsAndVisitors('ResidentsAndVisitors');

  const WellnessAudience(this.api);
  final String api;

  static WellnessAudience parse(Object? v) => values.firstWhere((e) => e.api.toLowerCase() == v?.toString().toLowerCase(),
      orElse: () => WellnessAudience.residentsOnly);
}

String _s(Object? v) => v?.toString() ?? '';
int _i(Object? v) => v is num ? v.toInt() : int.tryParse(v?.toString() ?? '') ?? 0;
bool _b(Object? v) => v == true;
String? _opt(Object? v) {
  final s = v?.toString().trim();
  return s == null || s.isEmpty ? null : s;
}

DateTime? _date(Object? v) => v == null ? null : DateTime.tryParse(v.toString())?.toLocal();
List<Map<String, dynamic>> _list(Object? v) => v is List ? v.whereType<Map<String, dynamic>>().toList() : const [];

/// Regras em vigor (configuração do deploy), para os formulários.
class WellnessSettings {
  const WellnessSettings({
    required this.platformFeePercent,
    required this.defaultCancellationHours,
    required this.maxCancellationHours,
    required this.maxCapacity,
    required this.minDurationMinutes,
    required this.maxDurationMinutes,
    required this.maxPriceCents,
    required this.paymentHoldMinutes,
    required this.minLeadMinutes,
    required this.maxDaysAhead,
    required this.allowVisitorAudience,
    required this.requireReceivingAccountForInApp,
    required this.categories,
    this.requireSpaceApproval = true,
    this.maxRecurringWeeks = 1,
    this.reviewWindowDays = 30,
  });

  final bool requireSpaceApproval;
  final int maxRecurringWeeks;
  final int reviewWindowDays;
  final double platformFeePercent;
  final int defaultCancellationHours;
  final int maxCancellationHours;
  final int maxCapacity;
  final int minDurationMinutes;
  final int maxDurationMinutes;
  final int maxPriceCents;
  final int paymentHoldMinutes;
  final int minLeadMinutes;
  final int maxDaysAhead;
  final bool allowVisitorAudience;
  final bool requireReceivingAccountForInApp;
  final List<String> categories;

  factory WellnessSettings.fromJson(Map<String, dynamic> j) => WellnessSettings(
        platformFeePercent: (j['platformFeePercent'] as num?)?.toDouble() ?? 0,
        defaultCancellationHours: _i(j['defaultCancellationHours']),
        maxCancellationHours: _i(j['maxCancellationHours']),
        maxCapacity: _i(j['maxCapacity']).clamp(1, 500).toInt(),
        minDurationMinutes: _i(j['minDurationMinutes']).clamp(1, 1440).toInt(),
        maxDurationMinutes: _i(j['maxDurationMinutes']).clamp(1, 1440).toInt(),
        maxPriceCents: _i(j['maxPriceCents']),
        paymentHoldMinutes: _i(j['paymentHoldMinutes']),
        minLeadMinutes: _i(j['minLeadMinutes']),
        maxDaysAhead: _i(j['maxDaysAhead']).clamp(1, 730).toInt(),
        allowVisitorAudience: _b(j['allowVisitorAudience']),
        requireReceivingAccountForInApp: _b(j['requireReceivingAccountForInApp']),
        categories: (j['categories'] as List?)?.map(_s).where((c) => c.isNotEmpty).toList() ?? const [],
        requireSpaceApproval: j['requireSpaceApproval'] != false,
        maxRecurringWeeks: _i(j['maxRecurringWeeks']).clamp(1, 52).toInt(),
        reviewWindowDays: _i(j['reviewWindowDays']),
      );

  /// Taxa da plataforma de um valor (arredondada para baixo, como na API).
  int feeFor(int cents) => (cents * platformFeePercent / 100).floor().clamp(0, cents).toInt();
}

/// Um horário na agenda.
class WellnessSession {
  const WellnessSession({
    required this.id,
    required this.offeringId,
    required this.offeringTitle,
    required this.category,
    required this.providerUserId,
    required this.providerName,
    required this.spaceId,
    required this.spaceName,
    required this.startsAt,
    required this.endsAt,
    required this.durationMinutes,
    required this.capacity,
    required this.spotsLeft,
    required this.priceCents,
    required this.paymentMode,
    required this.audience,
    required this.status,
    required this.isProvider,
    required this.canBook,
    required this.myBookingStatus,
  });

  final String id;
  final String offeringId;
  final String offeringTitle;
  final String category;
  final String providerUserId;
  final String providerName;
  final String? spaceId;
  final String? spaceName;
  final DateTime startsAt;
  final DateTime endsAt;
  final int durationMinutes;
  final int capacity;
  final int spotsLeft;
  final int priceCents;
  final WellnessPaymentMode paymentMode;
  final WellnessAudience audience;
  final String status;
  final bool isProvider;
  final bool canBook;
  final String? myBookingStatus;

  bool get isCancelled => status == 'Cancelled';
  bool get isBookedByMe => myBookingStatus != null;

  static WellnessSession? fromJson(Object? data) {
    if (data is! Map<String, dynamic>) return null;
    final id = _s(data['id']);
    final starts = _date(data['startsAtUtc']);
    if (id.isEmpty || starts == null) return null;
    return WellnessSession(
      id: id,
      offeringId: _s(data['offeringId']),
      offeringTitle: _s(data['offeringTitle']),
      category: _s(data['category']),
      providerUserId: _s(data['providerUserId']),
      providerName: _s(data['providerName']),
      spaceId: _opt(data['spaceId']),
      spaceName: _opt(data['spaceName']),
      startsAt: starts,
      endsAt: _date(data['endsAtUtc']) ?? starts,
      durationMinutes: _i(data['durationMinutes']),
      capacity: _i(data['capacity']),
      spotsLeft: _i(data['spotsLeft']),
      priceCents: _i(data['priceCents']),
      paymentMode: WellnessPaymentMode.parse(data['paymentMode']),
      audience: WellnessAudience.parse(data['audience']),
      status: _s(data['status']),
      isProvider: _b(data['isProvider']),
      canBook: _b(data['canBook']),
      myBookingStatus: _opt(data['myBookingStatus']),
    );
  }
}

List<WellnessSession> _sessions(Object? v) =>
    _list(v).map(WellnessSession.fromJson).whereType<WellnessSession>().toList();

/// Espaço de bem-estar (com a agenda no detalhe).
class WellnessSpace {
  const WellnessSpace({
    required this.id,
    required this.ownerUserId,
    required this.ownerName,
    required this.name,
    required this.description,
    required this.address,
    required this.categories,
    required this.openToProviders,
    required this.status,
    required this.isOwner,
    required this.offeringCount,
    required this.agenda,
    this.pendingRequests = 0,
    this.media = const [],
  });

  final int pendingRequests;
  final List<MediaItem> media;
  final String id;
  final String ownerUserId;
  final String ownerName;
  final String name;
  final String description;
  final String address;
  final List<String> categories;
  final bool openToProviders;
  final String status;
  final bool isOwner;
  final int offeringCount;
  final List<WellnessSession> agenda;

  bool get isActive => status == 'Active';

  static WellnessSpace? fromJson(Object? data) {
    if (data is! Map<String, dynamic>) return null;
    final id = _s(data['id']);
    if (id.isEmpty) return null;
    return WellnessSpace(
      id: id,
      ownerUserId: _s(data['ownerUserId']),
      ownerName: _s(data['ownerName']),
      name: _s(data['name']),
      description: _s(data['description']),
      address: _s(data['address']),
      categories: (data['categories'] as List?)?.map(_s).where((c) => c.isNotEmpty).toList() ?? const [],
      openToProviders: _b(data['openToProviders']),
      status: _s(data['status']),
      isOwner: _b(data['isOwner']),
      offeringCount: _i(data['offeringCount']),
      agenda: _sessions(data['agenda']),
      pendingRequests: _i(data['pendingRequests']),
      media: MediaItem.listFrom(data['media']),
    );
  }
}

/// Serviço oferecido por um profissional.
class WellnessOffering {
  const WellnessOffering({
    required this.id,
    required this.providerUserId,
    required this.providerName,
    required this.spaceId,
    required this.spaceName,
    required this.title,
    required this.category,
    required this.description,
    required this.format,
    required this.durationMinutes,
    required this.capacity,
    required this.priceCents,
    required this.paymentMode,
    required this.audience,
    required this.cancellationHours,
    required this.status,
    required this.isProvider,
    required this.sessions,
    this.spaceApproval = WellnessSpaceApproval.notNeeded,
    this.ratingAverage = 0,
    this.ratingCount = 0,
    this.media = const [],
  });

  final WellnessSpaceApproval spaceApproval;
  final double ratingAverage;
  final int ratingCount;
  final List<MediaItem> media;
  final String id;
  final String providerUserId;
  final String providerName;
  final String? spaceId;
  final String? spaceName;
  final String title;
  final String category;
  final String description;
  final WellnessFormat format;
  final int durationMinutes;
  final int capacity;
  final int priceCents;
  final WellnessPaymentMode paymentMode;
  final WellnessAudience audience;
  final int cancellationHours;
  final String status;
  final bool isProvider;
  final List<WellnessSession> sessions;

  bool get isActive => status == 'Active';

  static WellnessOffering? fromJson(Object? data) {
    if (data is! Map<String, dynamic>) return null;
    final id = _s(data['id']);
    if (id.isEmpty) return null;
    return WellnessOffering(
      id: id,
      providerUserId: _s(data['providerUserId']),
      providerName: _s(data['providerName']),
      spaceId: _opt(data['spaceId']),
      spaceName: _opt(data['spaceName']),
      title: _s(data['title']),
      category: _s(data['category']),
      description: _s(data['description']),
      format: WellnessFormat.parse(data['format']),
      durationMinutes: _i(data['durationMinutes']),
      capacity: _i(data['capacity']),
      priceCents: _i(data['priceCents']),
      paymentMode: WellnessPaymentMode.parse(data['paymentMode']),
      audience: WellnessAudience.parse(data['audience']),
      cancellationHours: _i(data['cancellationHours']),
      status: _s(data['status']),
      isProvider: _b(data['isProvider']),
      sessions: _sessions(data['sessions']),
      spaceApproval: WellnessSpaceApproval.parse(data['spaceApproval']),
      ratingAverage: (data['ratingAverage'] as num?)?.toDouble() ?? 0,
      ratingCount: _i(data['ratingCount']),
      media: MediaItem.listFrom(data['media']),
    );
  }
}

/// Um agendamento.
class WellnessBooking {
  const WellnessBooking({
    required this.id,
    required this.sessionId,
    required this.offeringId,
    required this.offeringTitle,
    required this.providerName,
    required this.participantName,
    required this.spaceName,
    required this.startsAt,
    required this.durationMinutes,
    required this.priceCents,
    required this.platformFeeCents,
    required this.netToProviderCents,
    required this.paymentMode,
    required this.status,
    required this.cancellationDeadline,
    required this.holdExpiresAt,
    required this.paidAt,
    required this.refundStatus,
    required this.refundCents,
    required this.isProvider,
    required this.canCancel,
    required this.cancelRefunds,
    required this.pixCode,
    this.canReview = false,
  });

  final bool canReview;
  final String id;
  final String sessionId;
  final String offeringId;
  final String offeringTitle;
  final String providerName;
  final String participantName;
  final String? spaceName;
  final DateTime startsAt;
  final int durationMinutes;
  final int priceCents;
  final int platformFeeCents;
  final int netToProviderCents;
  final WellnessPaymentMode paymentMode;
  final String status;
  final DateTime? cancellationDeadline;
  final DateTime? holdExpiresAt;
  final DateTime? paidAt;
  final String refundStatus;
  final int refundCents;
  final bool isProvider;
  final bool canCancel;
  final bool cancelRefunds;
  final String? pixCode;

  bool get isConfirmed => status == 'Confirmed';
  bool get isAwaitingPayment => status == 'AwaitingPayment';
  bool get isCancelled => status == 'Cancelled';

  static WellnessBooking? fromJson(Object? data) {
    if (data is! Map<String, dynamic>) return null;
    final id = _s(data['id']);
    if (id.isEmpty) return null;
    return WellnessBooking(
      id: id,
      sessionId: _s(data['sessionId']),
      offeringId: _s(data['offeringId']),
      offeringTitle: _s(data['offeringTitle']),
      providerName: _s(data['providerName']),
      participantName: _s(data['participantName']),
      spaceName: _opt(data['spaceName']),
      startsAt: _date(data['startsAtUtc']) ?? DateTime.now(),
      durationMinutes: _i(data['durationMinutes']),
      priceCents: _i(data['priceCents']),
      platformFeeCents: _i(data['platformFeeCents']),
      netToProviderCents: _i(data['netToProviderCents']),
      paymentMode: WellnessPaymentMode.parse(data['paymentMode']),
      status: _s(data['status']),
      cancellationDeadline: _date(data['cancellationDeadlineUtc']),
      holdExpiresAt: _date(data['holdExpiresAtUtc']),
      paidAt: _date(data['paidAtUtc']),
      refundStatus: _s(data['refundStatus']),
      refundCents: _i(data['refundCents']),
      isProvider: _b(data['isProvider']),
      canCancel: _b(data['canCancel']),
      cancelRefunds: _b(data['cancelRefunds']),
      pixCode: _opt(data['pixCopyPasteCode']),
      canReview: _b(data['canReview']),
    );
  }
}

/// Uma avaliação de quem participou.
class WellnessReview {
  const WellnessReview({required this.id, required this.authorName, required this.rating, required this.comment, required this.createdAt});

  final String id;
  final String authorName;
  final int rating;
  final String? comment;
  final DateTime createdAt;

  static WellnessReview? fromJson(Object? data) {
    if (data is! Map<String, dynamic>) return null;
    final id = _s(data['id']);
    if (id.isEmpty) return null;
    return WellnessReview(
      id: id,
      authorName: _s(data['authorName']),
      rating: _i(data['rating']).clamp(1, 5).toInt(),
      comment: _opt(data['comment']),
      createdAt: _date(data['createdAtUtc']) ?? DateTime.now(),
    );
  }
}

/// Horários abertos de uma vez e quantas semanas ficaram de fora.
class WellnessSessionBatch {
  const WellnessSessionBatch(this.created, this.skipped);

  final List<WellnessSession> created;
  final int skipped;

  factory WellnessSessionBatch.fromJson(Object? data) {
    final j = data is Map<String, dynamic> ? data : const <String, dynamic>{};
    return WellnessSessionBatch(_sessions(j['created']), _i(j['skipped']));
  }
}

/// Um recebimento do profissional.
class WellnessReceivable {
  const WellnessReceivable({
    required this.bookingId,
    required this.offeringTitle,
    required this.participantName,
    required this.startsAt,
    required this.priceCents,
    required this.feeCents,
    required this.netCents,
    required this.releaseAt,
    required this.available,
  });

  final String bookingId;
  final String offeringTitle;
  final String participantName;
  final DateTime startsAt;
  final int priceCents;
  final int feeCents;
  final int netCents;
  final DateTime releaseAt;
  final bool available;

  static WellnessReceivable? fromJson(Object? data) {
    if (data is! Map<String, dynamic>) return null;
    return WellnessReceivable(
      bookingId: _s(data['bookingId']),
      offeringTitle: _s(data['offeringTitle']),
      participantName: _s(data['participantName']),
      startsAt: _date(data['startsAtUtc']) ?? DateTime.now(),
      priceCents: _i(data['priceCents']),
      feeCents: _i(data['platformFeeCents']),
      netCents: _i(data['netCents']),
      releaseAt: _date(data['releaseAtUtc']) ?? DateTime.now(),
      available: _b(data['available']),
    );
  }
}

class WellnessReceivables {
  const WellnessReceivables({
    required this.scheduledCents,
    required this.availableCents,
    required this.feesCents,
    required this.hasReceivingAccount,
    required this.items,
  });

  final int scheduledCents;
  final int availableCents;
  final int feesCents;
  final bool hasReceivingAccount;
  final List<WellnessReceivable> items;

  factory WellnessReceivables.fromJson(Object? data) {
    final j = data is Map<String, dynamic> ? data : const <String, dynamic>{};
    return WellnessReceivables(
      scheduledCents: _i(j['scheduledCents']),
      availableCents: _i(j['availableCents']),
      feesCents: _i(j['feesCents']),
      hasReceivingAccount: _b(j['hasReceivingAccount']),
      items: _list(j['items']).map(WellnessReceivable.fromJson).whereType<WellnessReceivable>().toList(),
    );
  }
}

/// Uma página de resultados.
class WellnessPage<T> {
  const WellnessPage(this.items, this.hasMore);

  final List<T> items;
  final bool hasMore;

  static WellnessPage<T> fromJson<T>(Object? data, T? Function(Object?) parse) {
    final j = data is Map<String, dynamic> ? data : const <String, dynamic>{};
    final items = (j['items'] as List? ?? const []).map(parse).whereType<T>().toList();
    return WellnessPage<T>(items, _b(j['hasMore']));
  }
}
