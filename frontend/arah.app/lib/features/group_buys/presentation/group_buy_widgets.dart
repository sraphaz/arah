import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/group_buy.dart';

/// Centavos em reais no formato do idioma.
String groupBuyPrice(BuildContext context, int cents) => formatMoney(cents / 100, locale: moneyLocaleOf(context));

/// Preço curto para as faixas: sem centavos quando é valor redondo (R\$ 2.400).
String groupBuyShortPrice(BuildContext context, int cents) {
  if (cents % 100 != 0) return groupBuyPrice(context, cents);
  return NumberFormat.simpleCurrency(locale: moneyLocaleOf(context), name: 'BRL', decimalDigits: 0).format(cents ~/ 100);
}

/// Prazo no formato do idioma, com ano.
String groupBuyDate(BuildContext context, DateTime date) =>
    DateFormat.yMd(Localizations.localeOf(context).toLanguageTag()).format(date.toLocal());

/// Situação em texto e tom. Aberta mas com prazo vencido aparece como "Prazo encerrado".
(String, ArahTone) groupBuyStatus(AppLocalizations l10n, GroupBuy g) => switch (g.status) {
      'Confirmed' => (l10n.groupBuyStatusConfirmed, ArahTone.water),
      'Cancelled' => (l10n.groupBuyStatusCancelled, ArahTone.neutral),
      _ => g.isJoinable ? (l10n.groupBuyStatusOpen, ArahTone.canopy) : (l10n.groupBuyStatusEnded, ArahTone.alert),
    };

String groupBuyRecurrenceLabel(AppLocalizations l10n, GroupBuyRecurrence recurrence) => switch (recurrence) {
      GroupBuyRecurrence.none => l10n.groupBuyRepeatNone,
      GroupBuyRecurrence.weekly => l10n.groupBuyRepeatWeekly,
      GroupBuyRecurrence.biweekly => l10n.groupBuyRepeatBiweekly,
      GroupBuyRecurrence.everyFourWeeks => l10n.groupBuyRepeatFourWeeks,
    };

/// Etiqueta "Toda semana" (ou a cada 2 ou 4 semanas) de uma compra que se repete.
class GroupBuyRecurrenceBadge extends StatelessWidget {
  const GroupBuyRecurrenceBadge({super.key, required this.recurrence});

  final GroupBuyRecurrence recurrence;

  @override
  Widget build(BuildContext context) =>
      ArahBadge(groupBuyRecurrenceLabel(AppLocalizations.of(context)!, recurrence), tone: ArahTone.water, symbol: 'sync');
}

/// Pergunta se a compra se repete, com uma opção por intervalo. Sem [onChanged], fica só para leitura.
class GroupBuyRecurrenceField extends StatelessWidget {
  const GroupBuyRecurrenceField({super.key, required this.value, required this.onChanged});

  final GroupBuyRecurrence value;
  final ValueChanged<GroupBuyRecurrence>? onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.groupBuyRepeatLabel, style: context.type.label),
        const SizedBox(height: ArahSpace.xs),
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final option in GroupBuyRecurrence.values)
              ChoiceChip(
                label: Text(groupBuyRecurrenceLabel(l10n, option)),
                selected: value == option,
                onSelected: onChanged == null
                    ? null
                    : (_) {
                        if (option != value) onChanged!(option);
                      },
              ),
          ],
        ),
        if (value != GroupBuyRecurrence.none) ...[
          const SizedBox(height: ArahSpace.xs),
          Text(l10n.groupBuyRepeatHint, style: context.type.caption),
        ],
      ],
    );
  }
}

/// Barra de progresso até a meta, com a contagem e os avatares de quem entrou
/// (`GroupBuyScreen` do handoff).
class GroupBuyProgress extends StatelessWidget {
  const GroupBuyProgress({super.key, required this.groupBuy, this.barHeight = 10});

  final GroupBuy groupBuy;
  final double barHeight;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final names = groupBuy.participantNames;
    final extra = groupBuy.participantCount - names.length;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Semantics(
          label: l10n.groupBuyProgress('${groupBuy.totalQuantity}', '${groupBuy.goalQuantity}', groupBuy.unit),
          child: ClipRRect(
            borderRadius: BorderRadius.circular(ArahRadius.pill),
            child: LinearProgressIndicator(
              value: groupBuy.progress,
              minHeight: barHeight,
              backgroundColor: colors.surfaceContainer,
              color: colors.primary,
            ),
          ),
        ),
        const SizedBox(height: ArahSpace.sm),
        Row(
          children: [
            Expanded(
              child: Text(
                l10n.groupBuyProgress('${groupBuy.totalQuantity}', '${groupBuy.goalQuantity}', groupBuy.unit),
                style: context.type.bodySm,
              ),
            ),
            if (names.isNotEmpty)
              SizedBox(
                height: 24,
                width: 16.0 * names.length + 8,
                child: Stack(
                  children: [
                    for (var i = 0; i < names.length; i++)
                      Positioned(left: 16.0 * i, child: ArahAvatar(name: names[i].isEmpty ? '?' : names[i], size: 24)),
                  ],
                ),
              ),
            if (extra > 0) ...[
              const SizedBox(width: ArahSpace.xs),
              Text('+$extra', style: context.type.caption),
            ],
          ],
        ),
      ],
    );
  }
}

/// Faixas de preço lado a lado; a alcançada fica em destaque.
class GroupBuyTiersRow extends StatelessWidget {
  const GroupBuyTiersRow({super.key, required this.groupBuy});

  final GroupBuy groupBuy;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    return Row(
      children: [
        for (var i = 0; i < groupBuy.tiers.length; i++) ...[
          if (i > 0) const SizedBox(width: ArahSpace.sm),
          Expanded(
            child: Builder(builder: (context) {
              final tier = groupBuy.tiers[i];
              final active = groupBuy.reachedTier?.minQuantity == tier.minQuantity;
              return ArahCard(
                padding: const EdgeInsets.symmetric(vertical: 11, horizontal: ArahSpace.sm),
                radius: 13,
                borderColor: active ? colors.primary : null,
                borderWidth: active ? 1.5 : 1,
                child: Column(
                  children: [
                    // Como no handoff: "10+ famílias" em cima, o preço embaixo.
                    Text(
                      l10n.groupBuyTierHeader('${tier.minQuantity}', groupBuy.unit),
                      style: context.type.caption,
                      textAlign: TextAlign.center,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                    const SizedBox(height: ArahSpace.xxs),
                    FittedBox(
                      fit: BoxFit.scaleDown,
                      child: Text(
                        groupBuyShortPrice(context, tier.priceCents),
                        style: context.type.cardTitle.copyWith(color: active ? colors.primary : null),
                        maxLines: 1,
                      ),
                    ),
                  ],
                ),
              );
            }),
          ),
        ],
      ],
    );
  }
}
