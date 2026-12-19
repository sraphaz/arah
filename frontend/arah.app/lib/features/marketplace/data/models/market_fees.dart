/// Taxa de um tipo de item no território (MarketFeeEntryResponse).
class MarketFee {
  const MarketFee({
    required this.itemType,
    required this.isPercentage,
    this.percent,
    this.fixedAmount,
    this.currency = 'BRL',
  });

  /// PRODUCT | SERVICE
  final String itemType;
  final bool isPercentage;

  /// Pontos percentuais (8 = 8%).
  final double? percent;
  /// Valor fixo por unidade, na moeda (sem arredondar: o checkout multiplica pela quantidade).
  final double? fixedAmount;
  final String currency;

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
