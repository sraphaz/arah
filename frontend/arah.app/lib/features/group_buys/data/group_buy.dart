import '../../media/data/media_item.dart';

/// Faixa de preço: a partir de [minQuantity] unidades, cada unidade sai por [priceCents].
class GroupBuyTier {
  const GroupBuyTier({required this.minQuantity, required this.priceCents});

  final int minQuantity;
  final int priceCents;

  Map<String, dynamic> toJson() => {'minQuantity': minQuantity, 'priceCents': priceCents};

  static GroupBuyTier? fromJson(Object? json) {
    if (json is! Map) return null;
    final min = (json['minQuantity'] as num?)?.toInt();
    final price = (json['priceCents'] as num?)?.toInt();
    if (min == null || price == null) return null;
    return GroupBuyTier(minQuantity: min, priceCents: price);
  }
}

/// De quanto em quanto tempo a compra se repete. Ao fechar uma rodada, a próxima abre com as mesmas condições.
enum GroupBuyRecurrence {
  none('None'),
  weekly('Weekly'),
  biweekly('Biweekly'),
  everyFourWeeks('EveryFourWeeks');

  const GroupBuyRecurrence(this.apiName);

  final String apiName;

  /// Um valor que esta versão do app não conhece vale como "não se repete".
  static GroupBuyRecurrence fromJson(Object? json) =>
      values.firstWhere((r) => r.apiName == json?.toString(), orElse: () => none);
}

/// Compra coletiva (GET group-buys): quanto mais gente entra, menor o preço.
class GroupBuy {
  const GroupBuy({
    required this.id,
    required this.territoryId,
    required this.title,
    this.description = '',
    required this.unit,
    required this.goalQuantity,
    this.tiers = const [],
    this.deadline,
    this.status = 'Open',
    required this.organizerId,
    this.organizerName = '',
    this.totalQuantity = 0,
    this.participantCount = 0,
    this.reachedTier,
    this.nextTier,
    this.isOrganizer = false,
    this.myQuantity,
    this.isJoinable = false,
    this.participantNames = const [],
    this.media = const [],
    this.recurrence = GroupBuyRecurrence.none,
    this.nextRoundId,
  });

  /// Fotos e vídeos do que vai ser comprado (a primeira foto é a capa).
  final List<MediaItem> media;

  final String id;
  final String territoryId;
  final String title;
  final String description;

  /// Unidade da meta (ex.: "famílias", "kg").
  final String unit;
  final int goalQuantity;
  final List<GroupBuyTier> tiers;
  final DateTime? deadline;

  /// `Open`, `Confirmed` ou `Cancelled`.
  final String status;
  final String organizerId;
  final String organizerName;
  final int totalQuantity;
  final int participantCount;
  final GroupBuyTier? reachedTier;
  final GroupBuyTier? nextTier;
  final bool isOrganizer;

  /// Quanto eu pedi; null se não entrei.
  final int? myQuantity;
  final bool isJoinable;

  /// Nomes dos primeiros que entraram (para os avatares).
  final List<String> participantNames;

  final GroupBuyRecurrence recurrence;

  /// A rodada que abriu quando esta fechou; null se não abriu nenhuma.
  final String? nextRoundId;

  /// Vai abrir (ou já abriu) outra rodada; uma compra cancelada não se repete mais.
  bool get repeats => recurrence != GroupBuyRecurrence.none && (isOpen || nextRoundId != null);

  bool get isOpen => status == 'Open';
  bool get joined => myQuantity != null;

  /// Progresso até a meta, de 0 a 1.
  double get progress => goalQuantity <= 0 ? 0 : (totalQuantity / goalQuantity).clamp(0, 1).toDouble();

  /// Quanto cada unidade economiza agora, comparado com a primeira faixa.
  int? get savingPerUnitCents {
    if (tiers.isEmpty || reachedTier == null) return null;
    final saving = tiers.first.priceCents - reachedTier!.priceCents;
    return saving > 0 ? saving : null;
  }

  static GroupBuy? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    final organizer = json['organizer'];
    final tiers = json['tiers'];
    final names = json['participantNames'];
    return GroupBuy(
      id: id,
      territoryId: json['territoryId']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      description: json['description']?.toString() ?? '',
      unit: json['unit']?.toString() ?? '',
      goalQuantity: (json['goalQuantity'] as num?)?.toInt() ?? 0,
      tiers: tiers is List ? tiers.map(GroupBuyTier.fromJson).whereType<GroupBuyTier>().toList() : const [],
      deadline: DateTime.tryParse(json['deadlineUtc']?.toString() ?? ''),
      status: json['status']?.toString() ?? 'Open',
      organizerId: organizer is Map ? organizer['userId']?.toString() ?? '' : '',
      organizerName: organizer is Map ? organizer['displayName']?.toString() ?? '' : '',
      totalQuantity: (json['totalQuantity'] as num?)?.toInt() ?? 0,
      participantCount: (json['participantCount'] as num?)?.toInt() ?? 0,
      reachedTier: GroupBuyTier.fromJson(json['reachedTier']),
      nextTier: GroupBuyTier.fromJson(json['nextTier']),
      isOrganizer: json['isOrganizer'] == true,
      myQuantity: (json['myQuantity'] as num?)?.toInt(),
      isJoinable: json['isJoinable'] == true,
      participantNames: names is List ? names.map((e) => e.toString()).toList() : const [],
      media: MediaItem.listFrom(json['media']),
      recurrence: GroupBuyRecurrence.fromJson(json['recurrence']),
      nextRoundId: json['nextRoundId']?.toString(),
    );
  }
}

/// Uma adesão (só quem organizou vê).
class GroupBuyParticipant {
  const GroupBuyParticipant({required this.userId, required this.displayName, required this.quantity});

  final String userId;
  final String displayName;
  final int quantity;

  static GroupBuyParticipant? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['userId']?.toString() ?? '';
    if (id.isEmpty) return null;
    return GroupBuyParticipant(
      userId: id,
      displayName: json['displayName']?.toString() ?? '',
      quantity: (json['quantity'] as num?)?.toInt() ?? 0,
    );
  }
}

/// Compra coletiva com quem entrou (lista só para quem organizou).
class GroupBuyDetail {
  const GroupBuyDetail({required this.groupBuy, this.participants = const []});

  final GroupBuy groupBuy;
  final List<GroupBuyParticipant> participants;

  static GroupBuyDetail? fromJson(Object? json) {
    if (json is! Map) return null;
    final groupBuy = GroupBuy.fromJson(json['groupBuy']);
    if (groupBuy == null) return null;
    final participants = json['participants'];
    return GroupBuyDetail(
      groupBuy: groupBuy,
      participants: participants is List
          ? participants.map(GroupBuyParticipant.fromJson).whereType<GroupBuyParticipant>().toList()
          : const [],
    );
  }
}

/// Uma página de compras coletivas.
class GroupBuyPage {
  const GroupBuyPage({this.items = const [], this.hasMore = false});

  final List<GroupBuy> items;
  final bool hasMore;

  static GroupBuyPage fromJson(Object? json) {
    if (json is! Map) return const GroupBuyPage();
    final items = json['items'];
    return GroupBuyPage(
      items: items is List ? items.map(GroupBuy.fromJson).whereType<GroupBuy>().toList() : const [],
      hasMore: json['hasMore'] == true,
    );
  }
}
