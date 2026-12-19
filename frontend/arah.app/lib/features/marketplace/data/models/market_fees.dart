/// Taxa de um tipo de item no território (MarketFeeEntryResponse).
class MarketFee {
  const MarketFee({
    required this.itemType,
    required this.isPercentage,
    this.percent,
    this.fixedAmountInCents,
    this.currency = 'BRL',
  });

  /// PRODUCT | SERVICE
  final String itemType;
  final bool isPercentage;

  /// Pontos percentuais (8 = 8%).
  final double? percent;
  final int? fixedAmountInCents;
  final String currency;

  static MarketFee? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final type = json['itemType']?.toString().toUpperCase() ?? '';
    if (type.isEmpty) return null;
    final percent = json['percent'];
    final fixed = json['fixedAmountInCents'];
    return MarketFee(
      itemType: type,
      isPercentage: (json['mode']?.toString().toUpperCase() ?? 'PERCENTAGE') == 'PERCENTAGE',
      percent: percent is num ? percent.toDouble() : null,
      fixedAmountInCents: fixed is num ? fixed.toInt() : null,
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
  });

  final List<MarketFee> fees;
  final double? platformPercent;
  final double? territoryFundPercent;
  final double? implementerPercent;
  final bool subscriptionRequired;

  /// Taxa percentual dos produtos, se o território cobra por percentual.
  double? get productPercent {
    for (final fee in fees) {
      if (fee.itemType == 'PRODUCT' && fee.isPercentage) return fee.percent;
    }
    return null;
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
    );
  }
}

/// "8" para 8.0 e "7,5" para 7.5 (vírgula em português, ponto nos demais idiomas).
String percentLabel(double value, {String languageCode = 'pt'}) {
  final rounded = (value * 10).round() / 10;
  if (rounded % 1 == 0) return rounded.toStringAsFixed(0);
  final text = rounded.toStringAsFixed(1);
  return languageCode == 'pt' ? text.replaceAll('.', ',') : text;
}
