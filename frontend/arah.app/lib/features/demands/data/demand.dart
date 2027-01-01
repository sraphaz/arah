import '../../media/data/media_item.dart';
import 'weekly_slot.dart';

/// Busca nos pedidos abertos: categoria (nome igual, sem diferenciar maiúsculas), valor máximo em centavos e
/// prazo nos próximos dias.
typedef DemandsFilter = ({String? category, int? maxBudgetCents, int? withinDays});

const DemandsFilter noDemandsFilter = (category: null, maxBudgetCents: null, withinDays: null);

/// Pedido do território (GET demands): "procuro uma coisa ou um serviço".
class Demand {
  const Demand({
    required this.id,
    required this.territoryId,
    required this.kind,
    this.direction = 'Need',
    required this.title,
    this.description = '',
    this.category,
    this.budgetCents,
    this.neededBy,
    this.visibility = 'Public',
    this.status = 'Active',
    this.acceptedOfferId,
    required this.creatorId,
    this.creatorName = '',
    this.openOfferCount = 0,
    this.isMine = false,
    this.myOfferStatus,
    this.createdAt,
    this.media = const [],
    this.wants,
    this.offerMode,
    this.conditions,
    this.weeklySlots = const [],
  });

  /// Em trocas: o que a pessoa quer em troca.
  final String? wants;

  /// Em ofertas (Onda 3): `Sell`, `Share`, `Lend`, `Donate` ou `Commons` (bem comum). Nulo: venda/combinar.
  final String? offerMode;

  /// Em ofertas: condições de uso (devolver em 3 dias, retirar no local...).
  final String? conditions;

  /// Em ofertas de serviço: os dias e horários em que a pessoa atende.
  final List<WeeklySlot> weeklySlots;

  final String id;
  final String territoryId;

  /// Fotos e vídeos (a primeira foto é a capa).
  final List<MediaItem> media;

  /// `Item` ou `Service`.
  final String kind;

  /// `Need` (procuro), `Offer` (ofereço) ou `Trade` (troco). Em ofertas, responder é dizer que tem
  /// interesse; em trocas, propor o que dá em troca (sem dinheiro).
  final String direction;
  final String title;
  final String description;
  final String? category;

  /// Quanto a pessoa imagina pagar, em centavos.
  final int? budgetCents;
  final DateTime? neededBy;

  /// `Public` ou `ResidentsOnly`.
  final String visibility;

  /// `Active`, `Accepted`, `Fulfilled` ou `Cancelled`.
  final String status;
  final String? acceptedOfferId;
  final String creatorId;
  final String creatorName;
  final int openOfferCount;
  final bool isMine;

  /// Situação da minha oferta, se eu ofereci (`Pending`, `Accepted`...).
  final String? myOfferStatus;
  final DateTime? createdAt;

  bool get isService => kind == 'Service';
  bool get isOffer => direction == 'Offer';
  bool get isTrade => direction == 'Trade';

  /// Só oferta de serviço tem dias e horários.
  bool get hasSchedule => isService && isOffer;
  bool get isOpen => status == 'Active';

  static Demand? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    final createdBy = json['createdBy'];
    return Demand(
      id: id,
      territoryId: json['territoryId']?.toString() ?? '',
      kind: json['kind']?.toString() ?? 'Item',
      direction: switch (json['direction']?.toString()) { 'Offer' => 'Offer', 'Trade' => 'Trade', _ => 'Need' },
      title: json['title']?.toString() ?? '',
      description: json['description']?.toString() ?? '',
      category: _text(json['category']),
      budgetCents: (json['budgetCents'] as num?)?.toInt(),
      neededBy: DateTime.tryParse(json['neededByUtc']?.toString() ?? ''),
      visibility: json['visibility']?.toString() ?? 'Public',
      status: json['status']?.toString() ?? 'Active',
      acceptedOfferId: _text(json['acceptedOfferId']),
      creatorId: createdBy is Map ? createdBy['userId']?.toString() ?? '' : '',
      creatorName: createdBy is Map ? createdBy['displayName']?.toString() ?? '' : '',
      openOfferCount: (json['openOfferCount'] as num?)?.toInt() ?? 0,
      isMine: json['isMine'] == true,
      myOfferStatus: _text(json['myOfferStatus']),
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
      media: MediaItem.listFrom(json['media']),
      wants: _text(json['wants']),
      offerMode: _text(json['offerMode']),
      conditions: _text(json['conditions']),
      weeklySlots: WeeklySlot.listFrom(json['weeklySlots']),
    );
  }
}

/// Contraproposta de quem pediu, esperando a resposta de quem ofereceu. O que vier nulo não muda na oferta.
class DemandCounter {
  const DemandCounter({this.id = '', this.priceCents, this.availability});

  /// Vai na resposta (aceitar ou recusar); vazio enquanto a contraproposta não foi enviada.
  final String id;

  final int? priceCents;
  final String? availability;

  static DemandCounter? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return DemandCounter(
      id: id,
      priceCents: (json['priceCents'] as num?)?.toInt(),
      availability: _text(json['availability']),
    );
  }
}

/// Oferta para um pedido (só quem pediu e quem ofereceu veem).
class DemandOffer {
  const DemandOffer({
    required this.id,
    required this.demandId,
    required this.offererId,
    this.offererName = '',
    required this.message,
    this.priceCents,
    this.availability,
    this.status = 'Pending',
    this.isMine = false,
    this.createdAt,
    this.counter,
    this.media = const [],
  });

  final String id;
  final String demandId;
  final String offererId;
  final String offererName;
  final String message;

  /// Preço em centavos; null quando é de graça ou a combinar.
  final int? priceCents;
  final String? availability;

  /// `Pending`, `Accepted`, `Declined` ou `Withdrawn`.
  final String status;
  final bool isMine;
  final DateTime? createdAt;

  /// Contraproposta esperando resposta, se houver.
  final DemandCounter? counter;

  /// Fotos do que está sendo oferecido (até 3).
  final List<MediaItem> media;

  bool get isPending => status == 'Pending';

  static DemandOffer? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    final by = json['offeredBy'];
    return DemandOffer(
      id: id,
      demandId: json['demandId']?.toString() ?? '',
      offererId: by is Map ? by['userId']?.toString() ?? '' : '',
      offererName: by is Map ? by['displayName']?.toString() ?? '' : '',
      message: json['message']?.toString() ?? '',
      priceCents: (json['priceCents'] as num?)?.toInt(),
      availability: _text(json['availability']),
      status: json['status']?.toString() ?? 'Pending',
      isMine: json['isMine'] == true,
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
      counter: DemandCounter.fromJson(json['counter']),
      media: MediaItem.listFrom(json['media']),
    );
  }
}

/// Pedido com as ofertas que a pessoa pode ver.
class DemandDetail {
  const DemandDetail({required this.demand, this.offers = const []});

  final Demand demand;
  final List<DemandOffer> offers;

  /// Minha oferta em aberto, se houver.
  DemandOffer? get myOpenOffer {
    for (final o in offers) {
      if (o.isMine && (o.isPending || o.status == 'Accepted')) return o;
    }
    return null;
  }

  static DemandDetail? fromJson(Object? json) {
    if (json is! Map) return null;
    final demand = Demand.fromJson(json['demand']);
    if (demand == null) return null;
    final offers = json['offers'];
    return DemandDetail(
      demand: demand,
      offers: offers is List
          ? offers.map(DemandOffer.fromJson).whereType<DemandOffer>().toList()
          : const [],
    );
  }
}

/// Por que uma troca combina com a minha, como a API manda.
enum TradeFit {
  both('Both'),
  givesWhatIWant('GivesWhatIWant'),
  wantsWhatIGive('WantsWhatIGive');

  const TradeFit(this.api);

  final String api;
}

/// Uma troca de um vizinho que combina com a minha.
class TradeMatch {
  const TradeMatch({required this.trade, required this.fit});

  final Demand trade;
  final TradeFit fit;

  /// Null quando falta a troca ou o motivo é um que este app ainda não conhece.
  static TradeMatch? fromJson(Object? json) {
    if (json is! Map) return null;
    final trade = Demand.fromJson(json['trade']);
    final fit = TradeFit.values.where((f) => f.api == json['fit']).firstOrNull;
    if (trade == null || fit == null) return null;
    return TradeMatch(trade: trade, fit: fit);
  }
}

/// Uma página de pedidos.
class DemandPage {
  const DemandPage({this.items = const [], this.hasMore = false});

  final List<Demand> items;
  final bool hasMore;

  static DemandPage fromJson(Object? json) {
    if (json is! Map) return const DemandPage();
    final items = json['items'];
    return DemandPage(
      items: items is List ? items.map(Demand.fromJson).whereType<Demand>().toList() : const [],
      hasMore: json['hasMore'] == true,
    );
  }
}

String? _text(Object? value) {
  final s = value?.toString();
  return s == null || s.trim().isEmpty ? null : s;
}
