/// Taxa de um tipo de item no território (MarketFeeEntryResponse).
class MarketFee {
  const MarketFee({
    required this.itemType,
    required this.isPercentage,
    this.percent,
    this.fixedAmount,
    this.currency = 'BRL',
    this.territoryPercent,
  });

  /// PRODUCT | SERVICE
  final String itemType;
  final bool isPercentage;

  /// Pontos percentuais (8 = 8%).
  final double? percent;
  /// Valor fixo por unidade, na moeda (sem arredondar: o checkout multiplica pela quantidade).
  final double? fixedAmount;
  final String currency;

  /// Camada do território deste tipo (modelo de duas camadas), em pontos; nula no modelo antigo ou se for fixa.
  final double? territoryPercent;

  static MarketFee? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final type = json['itemType']?.toString().toUpperCase() ?? '';
    if (type.isEmpty) return null;
    final percent = json['percent'];
    final fixed = json['fixedAmount'];
    return MarketFee(
      itemType: type,
      isPercentage: (json['mode']?.toString().toUpperCase() ?? 'PERCENTAGE') == 'PERCENTAGE',
      percent: percent is num ? percent.toDouble() : null,
      fixedAmount: fixed is num ? fixed.toDouble() : null,
      currency: json['currency']?.toString() ?? 'BRL',
      territoryPercent: json['territoryPercent'] is num ? (json['territoryPercent'] as num).toDouble() : null,
    );
  }
}

/// Taxas públicas do Mercado num território (MarketFeesResponse): vender não exige
/// assinatura; a taxa só vale para venda confirmada pelo app, descontada no repasse.
class MarketFees {
  const MarketFees({
    this.fees = const [],
    this.platformPercent,
    this.territoryFundPercent,
    this.implementerPercent,
    this.subscriptionRequired = false,
    this.minPlatformPercent = 20,
    this.canEdit = false,
    this.platformLayerPercent,
    this.territoryLayerPercent,
    this.territoryMaxPercent = 10,
    this.scheduledPlatformPercent,
    this.scheduledPlatformFrom,
  });

  final List<MarketFee> fees;
  final double? platformPercent;
  final double? territoryFundPercent;
  final double? implementerPercent;
  final bool subscriptionRequired;

  /// Piso da parte da plataforma quando a curadoria muda a divisão.
  final double minPlatformPercent;

  /// Quem pede pode mudar a taxa e a divisão (curadoria eleita ou administração).
  final bool canEdit;

  /// Modelo de duas camadas (FASE66): parte do Arah, igual em todo território (pontos sobre a venda).
  final double? platformLayerPercent;

  /// Parte do território (produtos), que vai ao fundo do território; nula se for valor fixo por unidade.
  final double? territoryLayerPercent;

  /// Teto da parte do território.
  final double territoryMaxPercent;

  /// Próxima parte do Arah, já anunciada, e quando passa a valer.
  final double? scheduledPlatformPercent;
  final DateTime? scheduledPlatformFrom;

  /// A taxa já é plataforma + território (sem divisão editável). A parte do território pode ser nula quando
  /// é um valor fixo por unidade.
  bool get hasLayers => platformLayerPercent != null;

  /// Parte do território de um tipo (PRODUCT | SERVICE), se for percentual.
  double? territoryPercentFor(String itemType) {
    for (final fee in fees) {
      if (fee.itemType == itemType && fee.isPercentage) return fee.territoryPercent;
    }
    return null;
  }

  /// Percentual de um tipo (PRODUCT | SERVICE), se for cobrado por percentual.
  double? percentFor(String itemType) {
    for (final fee in fees) {
      if (fee.itemType == itemType && fee.isPercentage) return fee.percent;
    }
    return null;
  }

  /// Percentual único, quando toda taxa do território é percentual e igual (o caso comum); senão nulo.
  double? get uniformPercent {
    if (fees.isEmpty || fees.any((f) => !f.isPercentage || f.percent == null)) return null;
    final first = fees.first.percent!;
    return fees.every((f) => f.percent == first) ? first : null;
  }

  bool get hasSplit => platformPercent != null && territoryFundPercent != null && implementerPercent != null;

  static double? _num(Object? v) => v is num ? v.toDouble() : null;

  static MarketFees fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return const MarketFees();
    final list = json['fees'];
    final split = json['split'];
    return MarketFees(
      fees: list is List ? list.map(MarketFee.fromJson).whereType<MarketFee>().toList() : const [],
      platformPercent: split is Map<String, dynamic> ? _num(split['platformPercent']) : null,
      territoryFundPercent: split is Map<String, dynamic> ? _num(split['territoryFundPercent']) : null,
      implementerPercent: split is Map<String, dynamic> ? _num(split['implementerPercent']) : null,
      subscriptionRequired: json['subscriptionRequired'] == true,
      minPlatformPercent: _num(json['minPlatformPercent']) ?? 20,
      canEdit: json['canEdit'] == true,
      platformLayerPercent: _num(json['platformPercent']),
      territoryLayerPercent: _num(json['territoryPercent']),
      territoryMaxPercent: _num(json['territoryMaxPercent']) ?? 10,
      scheduledPlatformPercent: _num(json['scheduledPlatformPercent']),
      scheduledPlatformFrom: DateTime.tryParse(json['scheduledPlatformFromUtc']?.toString() ?? '')?.toLocal(),
    );
  }
}

/// "8", "7,5" e "8,25": até duas casas, sem zeros no fim (vírgula em português, ponto nos demais).
String percentLabel(double value, {String languageCode = 'pt'}) {
  final rounded = (value * 100).round() / 100;
  if (rounded % 1 == 0) return rounded.toStringAsFixed(0);
  var text = rounded.toStringAsFixed(2);
  while (text.endsWith('0')) {
    text = text.substring(0, text.length - 1);
  }
  return languageCode == 'pt' ? text.replaceAll('.', ',') : text;
}
