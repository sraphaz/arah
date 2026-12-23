import 'package:flutter/widgets.dart';
import 'package:intl/intl.dart';

import '../../../../core/utils/money.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/market_fees.dart';

/// "Produtos: 8% · Serviços: R$ 2,50 por unidade" — cada taxa do território com o seu tipo e modo.
String marketFeeList(BuildContext context, MarketFees fees) {
  final l10n = AppLocalizations.of(context)!;
  final lang = Localizations.localeOf(context).languageCode;
  final locale = moneyLocaleOf(context);
  String label(MarketFee fee) {
    final type = fee.itemType == 'SERVICE' ? l10n.feeItemServices : l10n.feeItemProducts;
    final value = fee.isPercentage
        ? '${percentLabel(fee.percent ?? 0, languageCode: lang)}%'
        : l10n.feePerUnit(formatMoney(fee.fixedAmount ?? 0, currency: fee.currency, locale: locale));
    return '$type: $value';
  }

  return fees.fees.map(label).join(' · ');
}

/// Frase da taxa do território para quem vende: um percentual só, a lista por tipo, ou "sem taxa definida".
String marketFeeSentence(BuildContext context, MarketFees fees) {
  final l10n = AppLocalizations.of(context)!;
  if (fees.fees.isEmpty) return l10n.storeFeeDetailNoRate;
  final uniform = fees.uniformPercent;
  if (uniform != null) {
    return l10n.storeFeeDetail(percentLabel(uniform, languageCode: Localizations.localeOf(context).languageCode));
  }
  return l10n.storeFeeDetailList(marketFeeList(context, fees));
}

/// Como a taxa se divide no modelo de duas camadas, com o aviso de mudança da parte do Arah, se houver.
/// Nulo quando o território ainda está no modelo antigo.
String? marketFeeLayersText(BuildContext context, MarketFees fees) {
  if (!fees.hasLayers) return null;
  final l10n = AppLocalizations.of(context)!;
  final lang = Localizations.localeOf(context).languageCode;
  final text = l10n.feeLayersSplit(
    percentLabel(fees.platformLayerPercent!, languageCode: lang),
    percentLabel(fees.territoryLayerPercent!, languageCode: lang),
  );
  final next = fees.scheduledPlatformPercent;
  final from = fees.scheduledPlatformFrom;
  if (next == null || from == null) return text;
  final date = DateFormat.yMMMd(Localizations.localeOf(context).toLanguageTag()).format(from);
  return '$text ${l10n.feeLayersScheduled(percentLabel(next, languageCode: lang), date)}';
}
