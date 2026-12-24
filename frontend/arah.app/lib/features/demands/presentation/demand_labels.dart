import 'package:flutter/widgets.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/demand.dart';

/// Ícone do tipo de pedido.
String demandKindSymbol(String kind) => kind == 'Service' ? 'handyman' : 'inventory_2';

String demandKindLabel(AppLocalizations l10n, String kind) =>
    kind == 'Service' ? l10n.demandKindService : l10n.demandKindItem;

(String, ArahTone) demandStatusLabel(AppLocalizations l10n, String status) => switch (status) {
      'Accepted' => (l10n.demandStatusAccepted, ArahTone.water),
      'Fulfilled' => (l10n.demandStatusFulfilled, ArahTone.neutral),
      'Cancelled' => (l10n.demandStatusCancelled, ArahTone.neutral),
      _ => (l10n.demandStatusActive, ArahTone.canopy),
    };

/// [mine]: a oferta é de quem está vendo ("Você desistiu"); senão, "Retirada".
(String, ArahTone) offerStatusLabel(AppLocalizations l10n, String status, {bool mine = true}) => switch (status) {
      'Accepted' => (l10n.offerStatusAccepted, ArahTone.canopy),
      'Declined' => (l10n.offerStatusDeclined, ArahTone.neutral),
      'Withdrawn' => (mine ? l10n.offerStatusWithdrawn : l10n.offerStatusWithdrawnOther, ArahTone.neutral),
      _ => (l10n.offerStatusPending, ArahTone.alert),
    };

String demandOffersLabel(AppLocalizations l10n, int count) => switch (count) {
      0 => l10n.demandNoOffers,
      1 => l10n.demandOneOffer,
      _ => l10n.demandOffersCount('$count'),
    };

/// Quantos têm interesse numa oferta.
String demandInterestedLabel(AppLocalizations l10n, int count) => switch (count) {
      0 => l10n.demandNoInterested,
      1 => l10n.demandOneInterested,
      _ => l10n.demandInterestedCount('$count'),
    };

/// Centavos em dinheiro na moeda do app (BRL).
String centsLabel(BuildContext context, int cents) =>
    formatMoney(cents / 100, locale: moneyLocaleOf(context));

/// Dia no formato do idioma do app ("12/12/2026").
String demandDateLabel(BuildContext context, DateTime date) =>
    DateFormat.yMd(Localizations.localeOf(context).toLanguageTag()).format(date.toLocal());

/// Orçamento e prazo em uma linha ("Até R$ 50,00 · Precisa até 12/12").
String demandTermsLine(BuildContext context, Demand demand) {
  final l10n = AppLocalizations.of(context)!;
  final parts = <String>[
    // Em oferta o valor é o preço; em pedido, quanto a pessoa topa pagar ("Até").
    if (demand.budgetCents != null)
      demand.isOffer
          ? l10n.demandOfferPriceTerms(centsLabel(context, demand.budgetCents!))
          : l10n.demandBudget(centsLabel(context, demand.budgetCents!)),
    if (demand.neededBy != null)
      l10n.demandNeededBy(demandDateLabel(context, demand.neededBy!)),
    if (demand.category != null) demand.category!,
  ];
  return parts.join(' · ');
}

/// O que a contraproposta muda, em uma linha ("R$ 30,00 · sábado de manhã").
String demandCounterTerms(BuildContext context, DemandCounter counter) => [
      if (counter.priceCents != null) centsLabel(context, counter.priceCents!),
      if (counter.availability != null) counter.availability!,
    ].join(' · ');

/// Os filtros escolhidos em uma linha ("Horta · Até R$ 50,00 · Próximos 7 dias").
String demandsFilterLabel(BuildContext context, DemandsFilter filter) {
  final l10n = AppLocalizations.of(context)!;
  return [
    if (filter.category != null) filter.category!,
    if (filter.maxBudgetCents != null) l10n.demandBudget(centsLabel(context, filter.maxBudgetCents!)),
    if (filter.withinDays != null) l10n.demandFilterWithinDays('${filter.withinDays}'),
  ].join(' · ');
}

/// Valor digitado ("50", "50,90", "1.234,50", "R\$ 20") em centavos; null se vazio
/// ou inválido (letras, sinal de menos, mais de um separador decimal...).
int? parseCents(String text) {
  var s = text.trim().replaceFirst(RegExp(r'^R\$\s*'), '').replaceAll(' ', '');
  if (s.isEmpty || !RegExp(r'^[0-9.,]+$').hasMatch(s) || !RegExp(r'[0-9]').hasMatch(s)) return null;
  final lastComma = s.lastIndexOf(',');
  final lastDot = s.lastIndexOf('.');
  final decimalAt = lastComma > lastDot ? lastComma : lastDot;
  // Separador com 1 ou 2 dígitos depois é decimal; senão é milhar.
  if (decimalAt >= 0 && s.length - decimalAt - 1 <= 2) {
    final whole = s.substring(0, decimalAt).replaceAll(RegExp(r'[,.]'), '');
    final frac = s.substring(decimalAt + 1).padRight(2, '0');
    s = '${whole.isEmpty ? '0' : whole}.$frac';
  } else {
    s = s.replaceAll(RegExp(r'[,.]'), '');
  }
  final value = double.tryParse(s);
  if (value == null) return null;
  return (value * 100).round();
}

/// Campo de valor opcional: vazio vale; preenchido precisa ser um valor de verdade.
bool isValidOptionalAmount(String text) => text.trim().isEmpty || parseCents(text) != null;

/// Modos de uma oferta (Onda 3): como fica disponível para o território.
const demandOfferModes = ['Sell', 'Share', 'Lend', 'Donate', 'Commons'];

String demandOfferModeLabel(AppLocalizations l10n, String mode) => switch (mode) {
      'Share' => l10n.offerModeShare,
      'Lend' => l10n.offerModeLend,
      'Donate' => l10n.offerModeDonate,
      'Commons' => l10n.offerModeCommons,
      _ => l10n.offerModeSell,
    };
