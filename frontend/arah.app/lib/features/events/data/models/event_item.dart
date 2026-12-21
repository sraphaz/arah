import '../../../media/data/media_item.dart';

/// Evento do território (BFF events/territory-events). Alinhado a EventItemJourneyDto.
class EventItem {
  const EventItem({
    required this.id,
    required this.territoryId,
    required this.title,
    this.description,
    required this.startsAtUtc,
    required this.endsAtUtc,
    this.latitude,
    this.longitude,
    this.locationLabel,
    required this.status,
    this.createdByDisplayName,
    this.createdByUserId,
    this.participants,
    this.userParticipationStatus,
    this.media = const [],
  });

  final String id;
  final String territoryId;
  final String title;
  final String? description;
  final DateTime startsAtUtc;
  final DateTime endsAtUtc;
  final double? latitude;
  final double? longitude;
  final String? locationLabel;
  final String status;
  final String? createdByDisplayName;

  /// Quem criou (para mostrar "Cancelar evento"); a API pode não mandar.
  final String? createdByUserId;
  final EventParticipantsSummary? participants;
  final String? userParticipationStatus; // NONE | INTERESTED | CONFIRMED

  /// Fotos do evento: a capa primeiro, depois as adicionais.
  final List<MediaItem> media;

  String? get coverUrl => mediaCoverUrl(media);

  /// A API manda `CANCELED` (EventStatus.Canceled); aceita as duas grafias.
  bool get isCancelled {
    final upper = status.toUpperCase();
    return upper == 'CANCELED' || upper == 'CANCELLED';
  }

  bool get isConfirmed => userParticipationStatus?.toUpperCase() == 'CONFIRMED';

  bool get isInterested => userParticipationStatus?.toUpperCase() == 'INTERESTED';

  /// O usuário trocou de participação: muda o próprio status e as contagens
  /// na hora (a lista do BFF fica em cache por alguns segundos).
  EventItem withParticipation(String? next) {
    final counts = participants ?? const EventParticipantsSummary();
    var interested = counts.interestedCount;
    var confirmed = counts.confirmedCount;
    if (isInterested) interested--;
    if (isConfirmed) confirmed--;
    final upper = next?.toUpperCase();
    if (upper == 'INTERESTED') interested++;
    if (upper == 'CONFIRMED') confirmed++;
    return copyWith(
      participants: EventParticipantsSummary(
        interestedCount: interested < 0 ? 0 : interested,
        confirmedCount: confirmed < 0 ? 0 : confirmed,
      ),
      userParticipationStatus: upper ?? 'NONE',
    );
  }

  EventItem copyWith({
    String? status,
    EventParticipantsSummary? participants,
    String? userParticipationStatus,
  }) =>
      EventItem(
        id: id,
        territoryId: territoryId,
        title: title,
        description: description,
        startsAtUtc: startsAtUtc,
        endsAtUtc: endsAtUtc,
        latitude: latitude,
        longitude: longitude,
        locationLabel: locationLabel,
        status: status ?? this.status,
        createdByDisplayName: createdByDisplayName,
        createdByUserId: createdByUserId,
        participants: participants ?? this.participants,
        userParticipationStatus:
            userParticipationStatus ?? this.userParticipationStatus,
        media: media,
      );

  factory EventItem.fromJson(Map<String, dynamic> json) {
    final event = json['event'] as Map<String, dynamic>? ?? json;
    final id = event['id'];
    final startsAt = event['startsAtUtc'];
    final endsAt = event['endsAtUtc'];

    final participantsJson = json['participants'] as Map<String, dynamic>?;
    final userPart = json['userParticipation'] as Map<String, dynamic>?;

    return EventItem(
      id: id == null ? '' : id.toString(),
      territoryId: (event['territoryId'] ?? '').toString(),
      title: event['title'] as String? ?? '',
      description: event['description'] as String?,
      startsAtUtc: startsAt != null
          ? DateTime.tryParse(startsAt.toString()) ?? DateTime.now()
          : DateTime.now(),
      endsAtUtc: endsAt != null
          ? DateTime.tryParse(endsAt.toString()) ?? DateTime.now()
          : DateTime.now(),
      latitude: (event['latitude'] as num?)?.toDouble(),
      longitude: (event['longitude'] as num?)?.toDouble(),
      locationLabel: event['locationLabel'] as String?,
      status: event['status'] as String? ?? 'Draft',
      createdByDisplayName: event['createdByDisplayName'] as String?,
      createdByUserId: event['createdByUserId']?.toString(),
      participants: participantsJson != null
          ? EventParticipantsSummary.fromJson(participantsJson)
          : null,
      userParticipationStatus: userPart?['status'] as String?,
      media: _media(json['media']),
    );
  }

  /// `media` da jornada: [{url, type: IMAGE|VIDEO}] (sem id; a URL serve de chave).
  static List<MediaItem> _media(Object? raw) {
    if (raw is! List) return const [];
    return [
      for (final m in raw)
        if (m is Map && (m['url']?.toString() ?? '').isNotEmpty)
          MediaItem(
            id: m['url'].toString(),
            url: m['url'].toString(),
            isVideo: m['type']?.toString().toUpperCase() == 'VIDEO',
          ),
    ];
  }
}

class EventParticipantsSummary {
  const EventParticipantsSummary({
    this.interestedCount = 0,
    this.confirmedCount = 0,
  });

  final int interestedCount;
  final int confirmedCount;

  factory EventParticipantsSummary.fromJson(Map<String, dynamic> json) {
    return EventParticipantsSummary(
      interestedCount: (json['interestedCount'] as num?)?.toInt() ?? 0,
      confirmedCount: (json['confirmedCount'] as num?)?.toInt() ?? 0,
    );
  }
}

/// Pessoa que marcou interesse ou confirmou (GET events-v1/{id}/participants).
class EventParticipant {
  const EventParticipant({
    required this.userId,
    required this.displayName,
    required this.status,
  });

  final String userId;
  final String displayName;
  final String status; // INTERESTED | CONFIRMED

  bool get isConfirmed => status.toUpperCase() == 'CONFIRMED';

  static EventParticipant? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['userId']?.toString() ?? '';
    if (id.isEmpty) return null;
    return EventParticipant(
      userId: id,
      displayName: json['displayName']?.toString() ?? '',
      status: json['status']?.toString() ?? '',
    );
  }
}
