import 'package:flutter/widgets.dart';
import 'package:intl/intl.dart';

/// Valor em dinheiro no formato do idioma: "R$ 18,00" em pt, "R$18.00" em en.
/// [currency] é o código ISO (BRL, USD…); sem ele, BRL.
String formatMoney(num amount, {String? currency, String? locale}) {
  final code = (currency == null || currency.trim().isEmpty)
      ? 'BRL'
      : currency.trim().toUpperCase();
  return NumberFormat.simpleCurrency(locale: locale, name: code).format(amount);
}

/// Locale do app para [formatMoney] (ex.: `pt`, `en`).
String moneyLocaleOf(BuildContext context) =>
    Localizations.localeOf(context).toLanguageTag();
