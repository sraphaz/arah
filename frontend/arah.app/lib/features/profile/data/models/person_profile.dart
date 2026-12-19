/// Perfil público de outra pessoa (GET people/{id}/profile), sem contato.
class PersonProfile {
  const PersonProfile({
    required this.id,
    required this.displayName,
    this.bio,
    this.avatarUrl,
    this.memberSince,
    this.interests = const [],
  });

  final String id;
  final String displayName;
  final String? bio;
  final String? avatarUrl;
  final DateTime? memberSince;
  final List<String> interests;

  static PersonProfile? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    String? text(Object? v) {
      final s = v?.toString().trim();
      return s == null || s.isEmpty ? null : s;
    }

    final rawInterests = json['interests'];
    return PersonProfile(
      id: id,
      displayName: text(json['displayName']) ?? '',
      bio: text(json['bio']),
      avatarUrl: text(json['avatarUrl']),
      memberSince: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
      interests: rawInterests is List
          ? rawInterests
              .map((e) => e?.toString().trim() ?? '')
              .where((e) => e.isNotEmpty)
              .toList()
          : const [],
    );
  }
}

/// Contribuição da pessoa no território (GET people/{id}/profile/stats).
class PersonStats {
  const PersonStats({
    this.postsCreated = 0,
    this.eventsCreated = 0,
    this.eventsParticipated = 0,
    this.territoriesMember = 0,
    this.placesConfirmed = 0,
    this.connections,
  });

  final int postsCreated;
  final int eventsCreated;
  final int eventsParticipated;
  final int territoriesMember;
  final int placesConfirmed;

  /// Quantas conexões a pessoa tem. Só vem se ela mostra as conexões no perfil
  /// e quem está vendo pode ver (Privacidade das conexões).
  final int? connections;

  static PersonStats fromJson(Object? json) {
    if (json is! Map) return const PersonStats();
    int n(String key) => (json[key] as num?)?.toInt() ?? 0;
    return PersonStats(
      postsCreated: n('postsCreated'),
      eventsCreated: n('eventsCreated'),
      eventsParticipated: n('eventsParticipated'),
      territoriesMember: n('territoriesMember'),
      placesConfirmed: n('entitiesConfirmed'),
      connections: (json['connections'] as num?)?.toInt(),
    );
  }
}
