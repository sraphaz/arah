/// Avaliação de um produto (RatingResponse da API).
class ItemRating {
  const ItemRating({
    required this.id,
    required this.userId,
    required this.rating,
    this.comment,
    required this.createdAt,
  });

  final String id;
  final String userId;
  final int rating;
  final String? comment;
  final DateTime createdAt;

  static ItemRating? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return ItemRating(
      id: id,
      userId: json['userId']?.toString() ?? '',
      rating: ((json['rating'] as num?)?.toInt() ?? 0).clamp(0, 5),
      comment: json['comment']?.toString(),
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ??
          DateTime.fromMillisecondsSinceEpoch(0, isUtc: true),
    );
  }
}

/// Avaliações de um produto com a média.
class ItemRatings {
  const ItemRatings({this.items = const [], this.average});

  final List<ItemRating> items;
  final double? average;

  /// Média pelas avaliações carregadas quando a API não manda.
  double? get effectiveAverage {
    if (average != null && average! > 0) return average;
    if (items.isEmpty) return null;
    return items.map((r) => r.rating).reduce((a, b) => a + b) / items.length;
  }
}

/// Contato da loja que a API libera depois de uma pergunta.
class StoreContact {
  const StoreContact({
    this.phone,
    this.whatsapp,
    this.email,
    this.instagram,
    this.website,
  });

  final String? phone;
  final String? whatsapp;
  final String? email;
  final String? instagram;
  final String? website;

  List<String?> get _all => [whatsapp, phone, email, instagram, website];

  bool get isEmpty => _all.every((v) => v == null || v.isEmpty);

  /// Primeiro contato disponível, na ordem de preferência do bairro.
  String? get best =>
      _all.firstWhere((v) => v != null && v.isNotEmpty, orElse: () => null);

  static StoreContact? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    String? read(String key) {
      final value = json[key]?.toString().trim();
      return value == null || value.isEmpty ? null : value;
    }

    final contact = StoreContact(
      phone: read('phone'),
      whatsapp: read('whatsapp'),
      email: read('email'),
      instagram: read('instagram'),
      website: read('website'),
    );
    return contact.isEmpty ? null : contact;
  }
}

/// Pergunta que eu fiz sobre um produto e a resposta da loja (InquiryResponse).
class ItemQuestion {
  const ItemQuestion({
    required this.id,
    required this.listingId,
    this.message,
    this.replyMessage,
    this.repliedAt,
    required this.createdAt,
  });

  final String id;
  final String listingId;
  final String? message;
  final String? replyMessage;
  final DateTime? repliedAt;
  final DateTime createdAt;

  bool get isAnswered => (replyMessage ?? '').trim().isNotEmpty;

  static ItemQuestion? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    String? text(Object? v) {
      final s = v?.toString().trim();
      return s == null || s.isEmpty ? null : s;
    }

    return ItemQuestion(
      id: id,
      listingId: json['listingId']?.toString() ?? '',
      message: text(json['message']),
      replyMessage: text(json['replyMessage']),
      repliedAt: DateTime.tryParse(json['repliedAtUtc']?.toString() ?? ''),
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ??
          DateTime.fromMillisecondsSinceEpoch(0, isUtc: true),
    );
  }
}
