/// Hospedagem no território (FASE18) — modelos da jornada `stays`.
library;

import 'dart:math' show min;

import 'package:flutter/foundation.dart' show immutable, setEquals;

import '../../media/data/media_item.dart';

/// Tipos de acomodação, como a API manda (`WholeHome`, `PrivateRoom`, `SharedRoom`, `Camping`).
enum StayKind {
  wholeHome('WholeHome'),
  privateRoom('PrivateRoom'),
  sharedRoom('SharedRoom'),
  camping('Camping');

  const StayKind(this.api);

  final String api;

  static StayKind parse(Object? value) =>
      StayKind.values.firstWhere((k) => k.api.toLowerCase() == value?.toString().toLowerCase(), orElse: () => StayKind.wholeHome);
}

/// O que o lugar tem, como a API manda (`Wifi`, `Kitchen`...). Na ordem em que aparece.
enum StayAmenity {
  wifi('Wifi'),
  kitchen('Kitchen'),
  petsAllowed('PetsAllowed'),
  parking('Parking'),
  washingMachine('WashingMachine'),
  airConditioning('AirConditioning'),
  stepFreeAccess('StepFreeAccess');

  const StayAmenity(this.api);

  final String api;

  /// Só as que este app conhece: uma nova na API não quebra a tela. Antes de criar a próxima, a API precisa guardar
  /// as que um app antigo não conhece, porque mudar as comodidades por ele manda a lista inteira.
  static Set<StayAmenity> setFrom(Object? json) => {
        for (final amenity in values)
          if (json is List && json.contains(amenity.api)) amenity,
      };
}

DateTime? _date(Object? value) => value is String ? DateTime.tryParse(value) : null;

String _apiDate(DateTime d) =>
    '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

/// Datas como a API recebe (AAAA-MM-DD), sem fuso.
String stayApiDate(DateTime d) => _apiDate(d);

int _int(Object? v) => v is num ? v.toInt() : int.tryParse('$v') ?? 0;

int? _optionalInt(Object? v) => v == null ? null : _int(v);

/// Noites ocupadas, por estadia aceita ou por bloqueio de quem hospeda: [checkIn, checkOut).
class StayBookedRange {
  const StayBookedRange({required this.checkIn, required this.checkOut});

  final DateTime checkIn;
  final DateTime checkOut;

  /// A noite que começa em [day] está ocupada.
  bool coversNight(DateTime day) {
    final d = DateTime(day.year, day.month, day.day);
    return !d.isBefore(checkIn) && d.isBefore(checkOut);
  }

  bool overlaps(DateTime from, DateTime to) => checkIn.isBefore(to) && from.isBefore(checkOut);

  static StayBookedRange? fromJson(Object? json) {
    if (json is! Map) return null;
    final checkIn = _date(json['checkIn']);
    final checkOut = _date(json['checkOut']);
    if (checkIn == null || checkOut == null) return null;
    return StayBookedRange(checkIn: checkIn, checkOut: checkOut);
  }
}

/// Período que quem hospeda bloqueou: da noite de [from] até [to], o primeiro dia livre.
class StayBlock {
  const StayBlock({required this.id, required this.from, required this.to});

  final String id;
  final DateTime from;
  final DateTime to;

  /// A última noite bloqueada, que é o que a pessoa escolheu no calendário.
  DateTime get lastNight => DateTime(to.year, to.month, to.day - 1);

  static StayBlock? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString();
    final from = _date(json['from']);
    final to = _date(json['to']);
    if (id == null || id.isEmpty || from == null || to == null) return null;
    return StayBlock(id: id, from: from, to: to);
  }
}

/// O pedaço do mapa que a pessoa está olhando, como a API recebe.
typedef StayArea = ({double south, double west, double north, double east});

/// As datas, quantas pessoas e o que o lugar precisa ter. Uma pessoa cabe em qualquer lugar: sozinha, não
/// filtra nada.
@immutable
class StaySearch {
  const StaySearch({this.checkIn, this.checkOut, this.guests = 1, this.amenities = const {}});

  final DateTime? checkIn;
  final DateTime? checkOut;
  final int guests;
  final Set<StayAmenity> amenities;

  StaySearch withDates(DateTime from, DateTime to) =>
      StaySearch(checkIn: from, checkOut: to, guests: guests, amenities: amenities);

  StaySearch withGuests(int count) =>
      StaySearch(checkIn: checkIn, checkOut: checkOut, guests: count, amenities: amenities);

  StaySearch withAmenities(Set<StayAmenity> wanted) =>
      StaySearch(checkIn: checkIn, checkOut: checkOut, guests: guests, amenities: wanted);

  @override
  bool operator ==(Object other) =>
      other is StaySearch &&
      other.checkIn == checkIn &&
      other.checkOut == checkOut &&
      other.guests == guests &&
      setEquals(other.amenities, amenities);

  @override
  int get hashCode => Object.hash(checkIn, checkOut, guests, Object.hashAllUnordered(amenities));
}

const noStaySearch = StaySearch();

/// Onde fica a hospedagem. Para quem procura, [latitude] e [longitude] são o centro de uma região de
/// [radiusMeters] sorteada em volta do lugar; o ponto exato ([isExact]) só vem da API para quem hospeda
/// e para quem tem a estadia aceita.
class StayLocation {
  const StayLocation({
    required this.latitude,
    required this.longitude,
    this.radiusMeters = defaultRadius,
    this.isExact = false,
  });

  /// Tamanhos de região que a API aceita, em metros.
  static const minRadius = 200;
  static const maxRadius = 3000;
  static const defaultRadius = 500;

  final double latitude;
  final double longitude;
  final int radiusMeters;
  final bool isExact;

  static StayLocation? fromJson(Object? json) {
    if (json is! Map) return null;
    final latitude = json['latitude'];
    final longitude = json['longitude'];
    if (latitude is! num || longitude is! num) return null;
    final radius = json['radiusMeters'];
    return StayLocation(
      latitude: latitude.toDouble(),
      longitude: longitude.toDouble(),
      radiusMeters: radius is num ? radius.toInt() : defaultRadius,
      isExact: json['isExact'] == true,
    );
  }
}

/// A média das notas de quem se hospedou (1 a 5) e quantas são.
class StayRating {
  const StayRating({required this.average, required this.count});

  final double average;
  final int count;

  static StayRating? fromJson(Object? json) {
    if (json is! Map) return null;
    final average = json['average'];
    final count = _int(json['count']);
    return average is num && count > 0 ? StayRating(average: average.toDouble(), count: count) : null;
  }
}

/// A avaliação de alguém que se hospedou.
class StayReview {
  const StayReview({required this.id, required this.authorName, required this.rating, this.comment, required this.createdAt});

  /// O tamanho de comentário que a API aceita.
  static const maxCommentLength = 1000;

  final String id;
  final String authorName;
  final int rating;
  final String? comment;
  final DateTime createdAt;

  static StayReview? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString();
    final createdAt = _date(json['createdAtUtc']);
    if (id == null || id.isEmpty || createdAt == null) return null;
    final author = json['author'] is Map ? json['author'] as Map : const {};
    return StayReview(
      id: id,
      authorName: author['displayName']?.toString() ?? '',
      rating: _int(json['rating']),
      comment: json['comment']?.toString(),
      createdAt: createdAt,
    );
  }
}

/// O que acontece com um pedido feito agora.
enum StayApproval {
  /// Entra aceito.
  instant,

  /// Entra aceito se a pessoa tiver a identidade verificada, o que só a API sabe.
  instantIfVerified,

  /// Espera a resposta de quem hospeda.
  byHost,
}

/// Quando a reserva automática vale. Sem uma regra, ela não limita.
class StayInstantRules {
  const StayInstantRules({this.maxNights, this.minNoticeDays, this.verifiedOnly = false});

  /// Até onde a API aceita.
  static const nightsLimit = 60;
  static const noticeLimit = 180;

  final int? maxNights;
  final int? minNoticeDays;
  final bool verifiedOnly;

  bool get isEmpty => maxNights == null && minNoticeDays == null && !verifiedOnly;
}

class StayListing {
  const StayListing({
    required this.id,
    required this.territoryId,
    required this.title,
    this.description = '',
    required this.kind,
    required this.maxGuests,
    required this.nightlyPriceCents,
    this.minNights = 1,
    this.houseRules = '',
    this.cleaningFeeCents = 0,
    this.instantBook = false,
    this.checkInInstructions,
    this.status = 'Active',
    required this.hostId,
    required this.hostName,
    this.isHost = false,
    this.booked = const [],
    this.blocks = const [],
    this.media = const [],
    this.location,
    this.amenities = const {},
    this.isFavorite = false,
    this.rating,
    this.weekPriceCents,
    this.monthPriceCents,
    this.instantRules = const StayInstantRules(),
  });

  final StayInstantRules instantRules;

  /// A partir de quantas noites valem [weekPriceCents] e [monthPriceCents].
  static const weekNights = 7;
  static const monthNights = 28;

  /// Preços por noite, menores, para quem fica uma semana ou um mês.
  final int? weekPriceCents;
  final int? monthPriceCents;

  /// A nota de quem se hospedou, ou null sem avaliação.
  final StayRating? rating;

  /// A pessoa salvou para ver depois (só ela sabe).
  final bool isFavorite;

  /// O que o lugar tem.
  final Set<StayAmenity> amenities;

  /// Onde fica, quando quem hospeda marcou no mapa.
  final StayLocation? location;

  /// Fotos e vídeos do lugar (a primeira foto é a capa).
  final List<MediaItem> media;

  final String id;
  final String territoryId;
  final String title;
  final String description;
  final StayKind kind;
  final int maxGuests;
  final int nightlyPriceCents;
  final int minNights;
  final String houseRules;

  /// Taxa de limpeza por estadia (uma vez).
  final int cleaningFeeCents;

  /// Reserva automática: com datas livres, o pedido já entra aceito.
  final bool instantBook;

  /// Instruções de chegada — só vêm da API para quem hospeda.
  final String? checkInInstructions;
  final String status;
  final String hostId;
  final String hostName;
  final bool isHost;
  final List<StayBookedRange> booked;

  /// Os bloqueios que estão em [booked]; só vêm da API para quem hospeda.
  final List<StayBlock> blocks;

  /// O bloqueio que ocupa [range], ou null quando é uma estadia (ou quando a pessoa não hospeda).
  StayBlock? blockOf(StayBookedRange range) =>
      blocks.where((b) => b.from == range.checkIn && b.to == range.checkOut).firstOrNull;

  bool get isActive => status == 'Active';

  /// Como entra um pedido de [nights] noites, feito [noticeDays] dias antes da entrada.
  StayApproval approvalFor({required int nights, required int noticeDays}) {
    final rules = instantRules;
    if (!instantBook || nights > (rules.maxNights ?? nights) || noticeDays < (rules.minNoticeDays ?? noticeDays)) {
      return StayApproval.byHost;
    }
    return rules.verifiedOnly ? StayApproval.instantIfVerified : StayApproval.instant;
  }

  /// O preço da noite numa estadia de [nights] noites: o menor que se aplica, como na API.
  int nightlyFor(int nights) => [
        nightlyPriceCents,
        if (nights >= weekNights) weekPriceCents ?? nightlyPriceCents,
        if (nights >= monthNights) monthPriceCents ?? nightlyPriceCents,
      ].reduce(min);

  /// Total de uma estadia de [nights] noites, com a limpeza.
  int totalFor(int nights) => nightlyFor(nights) * nights + cleaningFeeCents;

  /// As noites de [from] até [to] (saída) estão livres.
  bool isFree(DateTime from, DateTime to) => !booked.any((b) => b.overlaps(from, to));

  static StayListing? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString();
    if (id == null || id.isEmpty) return null;
    final host = json['host'] is Map ? json['host'] as Map : const {};
    return StayListing(
      id: id,
      territoryId: json['territoryId']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      description: json['description']?.toString() ?? '',
      kind: StayKind.parse(json['kind']),
      maxGuests: _int(json['maxGuests']),
      nightlyPriceCents: _int(json['nightlyPriceCents']),
      minNights: _int(json['minNights']).clamp(1, 30),
      houseRules: json['houseRules']?.toString() ?? '',
      cleaningFeeCents: _int(json['cleaningFeeCents']),
      instantBook: json['instantBook'] == true,
      checkInInstructions: json['checkInInstructions']?.toString(),
      status: json['status']?.toString() ?? 'Active',
      hostId: host['userId']?.toString() ?? '',
      hostName: host['displayName']?.toString() ?? '',
      isHost: json['isHost'] == true,
      booked: [
        for (final b in (json['booked'] is List ? json['booked'] as List : const []))
          if (StayBookedRange.fromJson(b) case final range?) range,
      ],
      blocks: [
        for (final b in (json['blocks'] is List ? json['blocks'] as List : const []))
          if (StayBlock.fromJson(b) case final block?) block,
      ],
      media: MediaItem.listFrom(json['media']),
      location: StayLocation.fromJson(json['location']),
      amenities: StayAmenity.setFrom(json['amenities']),
      isFavorite: json['isFavorite'] == true,
      rating: StayRating.fromJson(json['rating']),
      weekPriceCents: _optionalInt(json['weekNightlyPriceCents']),
      monthPriceCents: _optionalInt(json['monthNightlyPriceCents']),
      instantRules: StayInstantRules(
        maxNights: _optionalInt(json['instantMaxNights']),
        minNoticeDays: _optionalInt(json['instantMinNoticeDays']),
        verifiedOnly: json['instantVerifiedGuestsOnly'] == true,
      ),
    );
  }
}

class StayRequest {
  const StayRequest({
    required this.id,
    required this.listingId,
    required this.territoryId,
    required this.listingTitle,
    required this.listingKind,
    required this.hostId,
    required this.hostName,
    required this.guestId,
    required this.guestName,
    required this.isHost,
    required this.checkIn,
    required this.checkOut,
    required this.nights,
    required this.guests,
    this.message = '',
    required this.nightlyPriceCents,
    required this.totalCents,
    required this.status,
    this.cleaningFeeCents = 0,
    this.checkedInAt,
    this.checkedOutAt,
    this.canCheckIn = false,
    this.canCheckOut = false,
    this.checkInInstructions,
    this.listingCoverUrl,
    this.location,
    this.canReview = false,
  });

  /// A API diz se quem se hospedou pode avaliar agora.
  final bool canReview;

  /// O ponto exato, só com a estadia aceita e até a saída.
  final StayLocation? location;

  /// A capa do anúncio, para o cartão da viagem.
  final String? listingCoverUrl;

  final String id;
  final String listingId;
  final String territoryId;
  final String listingTitle;
  final StayKind listingKind;
  final String hostId;
  final String hostName;
  final String guestId;
  final String guestName;
  final bool isHost;
  final DateTime checkIn;
  final DateTime checkOut;
  final int nights;
  final int guests;
  final String message;
  final int nightlyPriceCents;
  final int totalCents;
  final String status;
  final int cleaningFeeCents;
  final DateTime? checkedInAt;
  final DateTime? checkedOutAt;

  /// A API diz se o check-in e o check-out estão liberados agora para esta pessoa.
  final bool canCheckIn;
  final bool canCheckOut;

  /// Instruções de chegada, quando liberadas (quem hospeda, ou hóspede perto da data).
  final String? checkInInstructions;

  /// Hospedado agora: fez check-in e ainda não saiu.
  bool get isInStay => checkedInAt != null && checkedOutAt == null;
  bool get isFinished => checkedOutAt != null;

  bool get isPending => status == 'Pending';
  bool get isAccepted => status == 'Accepted';

  /// Dá para cancelar: esperando resposta, ou aceita e ainda não começou.
  bool canCancel(DateTime today) =>
      isPending || (isAccepted && checkedInAt == null && checkIn.isAfter(DateTime(today.year, today.month, today.day)));

  /// Nome da outra parte (quem hospeda, para quem pediu; quem pediu, para quem hospeda).
  String get otherName => isHost ? guestName : hostName;
  String get otherId => isHost ? guestId : hostId;

  static StayRequest? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString();
    final checkIn = _date(json['checkIn']);
    final checkOut = _date(json['checkOut']);
    if (id == null || id.isEmpty || checkIn == null || checkOut == null) return null;
    final host = json['host'] is Map ? json['host'] as Map : const {};
    final guest = json['guest'] is Map ? json['guest'] as Map : const {};
    return StayRequest(
      id: id,
      listingId: json['listingId']?.toString() ?? '',
      territoryId: json['territoryId']?.toString() ?? '',
      listingTitle: json['listingTitle']?.toString() ?? '',
      listingKind: StayKind.parse(json['listingKind']),
      hostId: host['userId']?.toString() ?? '',
      hostName: host['displayName']?.toString() ?? '',
      guestId: guest['userId']?.toString() ?? '',
      guestName: guest['displayName']?.toString() ?? '',
      isHost: json['isHost'] == true,
      checkIn: checkIn,
      checkOut: checkOut,
      nights: _int(json['nights']),
      guests: _int(json['guests']),
      message: json['message']?.toString() ?? '',
      nightlyPriceCents: _int(json['nightlyPriceCents']),
      totalCents: _int(json['totalCents']),
      status: json['status']?.toString() ?? 'Pending',
      cleaningFeeCents: _int(json['cleaningFeeCents']),
      checkedInAt: _date(json['checkedInAtUtc']),
      checkedOutAt: _date(json['checkedOutAtUtc']),
      canCheckIn: json['canCheckIn'] == true,
      canCheckOut: json['canCheckOut'] == true,
      checkInInstructions: json['checkInInstructions']?.toString(),
      listingCoverUrl: json['listingCoverUrl']?.toString(),
      canReview: json['canReview'] == true,
      location: StayLocation.fromJson(json['location']),
    );
  }
}

/// Uma página de itens e se há mais.
class StayPage<T> {
  const StayPage({required this.items, this.hasMore = false});

  final List<T> items;
  final bool hasMore;

  static StayPage<T> fromJson<T>(Object? json, T? Function(Object?) parse) {
    if (json is! Map) return StayPage<T>(items: const []);
    final raw = json['items'] is List ? json['items'] as List : const [];
    return StayPage<T>(
      items: [
        for (final item in raw)
          if (parse(item) case final T value) value,
      ],
      hasMore: json['hasMore'] == true,
    );
  }
}
