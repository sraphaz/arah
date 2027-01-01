import 'package:flutter/widgets.dart';

import '../../../../core/utils/money.dart';
import '../../data/local_producers.dart';

/// "R$ 12,00 / kg"; null quando a loja não pôs preço.
String? localProductPrice(BuildContext context, LocalProduct product) {
  final amount = product.priceAmount;
  if (amount == null) return null;
  final price = formatMoney(amount, currency: product.currency, locale: moneyLocaleOf(context));
  final unit = product.unit?.trim() ?? '';
  return unit.isEmpty ? price : '$price / $unit';
}
