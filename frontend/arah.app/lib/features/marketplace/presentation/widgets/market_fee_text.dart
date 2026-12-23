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
    final perUnit = l10n.feePerUnit(formatMoney(fee.fixedAmount ?? 0, currency: fee.currency, locale: locale));
    // Duas camadas com parte do território fixa: a taxa é a parte do Arah (percentual) mais o valor por unidade.
    final platform = fees.platformLayerPercent;
    final value = fee.isPercentage
        ? '${percentLabel(fee.percent ?? 0, languageCode: lang)}%'
        : platform != null
            ? '${percentLabel(platform, languageCode: lang)}% + $perUnit'
            : perUnit;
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
  final platform = percentLabel(fees.platformLayerPercent!, languageCode: lang);
  // Uma parte do território só quando produtos e serviços têm a mesma (e percentual); senão, "o restante".
  final shares = fees.fees.map((f) => f.isPercentage ? f.territoryPercent : null).toSet();
  final territory = shares.length == 1 ? shares.first : null;
  final text = territory == null
      ? l10n.feeLayersSplitFixed(platform)
      : l10n.feeLayersSplit(platform, percentLabel(territory, languageCode: lang));
  final next = fees.scheduledPlatformPercent;
  final from = fees.scheduledPlatformFrom;
  if (next == null || from == null) return text;
  final date = DateFormat.yMMMd(Localizations.localeOf(context).toLanguageTag()).format(from);
  return '$text ${l10n.feeLayersScheduled(percentLabel(next, languageCode: lang), date)}';
}
