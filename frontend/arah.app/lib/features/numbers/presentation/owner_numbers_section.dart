import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/providers/app_providers.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/owner_numbers.dart';

/// GET territories/{id}/my-numbers: só os números de quem está usando.
final ownerNumbersProvider = FutureProvider.autoDispose.family<OwnerNumbers, String>((ref, territoryId) async {
  final response = await ref.watch(bffClientProvider).get('territories', '${Uri.encodeComponent(territoryId)}/my-numbers');
  final data = response.data;
  return data is Map<String, dynamic> ? OwnerNumbers.fromJson(data) : const OwnerNumbers();
});

/// As vendas do mês, em Minha loja.
class StoreNumbersSection extends StatelessWidget {
  const StoreNumbersSection({super.key, required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final locale = moneyLocaleOf(context);
    String sold(StoreMonth month) =>
        month.soldAmount == null ? '—' : formatMoney(month.soldAmount!, currency: month.currency, locale: locale);

    return _NumbersSection(
      territoryId: territoryId,
      rows: (numbers) => [
        if (numbers.store case final store?) ...[
          _NumberRow('shopping_basket', l10n.numbersSales, '${store.current.sales}', '${store.previous.sales}'),
          _NumberRow('payments', l10n.numbersSold, sold(store.current), sold(store.previous)),
        ],
      ],
    );
  }
}

/// As estadias do mês, em Hospedar.
class StayNumbersSection extends StatelessWidget {
  const StayNumbersSection({super.key, required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final locale = moneyLocaleOf(context);
    String agreed(StayMonth month) => formatMoney(month.agreedCents / 100, locale: locale);

    return _NumbersSection(
      territoryId: territoryId,
      rows: (numbers) => [
        if (numbers.stays case final stays?) ...[
          _NumberRow('cottage', l10n.numbersStays, '${stays.current.stays}', '${stays.previous.stays}'),
          _NumberRow('calendar_month', l10n.numbersNights, '${stays.current.nights}', '${stays.previous.nights}'),
          _NumberRow('payments', l10n.numbersAgreed, agreed(stays.current), agreed(stays.previous)),
          if (numbers.waitingReply > 0) _NumberRow('schedule', l10n.numbersWaitingReply, '${numbers.waitingReply}'),
        ],
      ],
    );
  }
}

/// O quadro "Este mês". Sem linhas (quem não vende nem hospeda), não aparece.
class _NumbersSection extends ConsumerWidget {
  const _NumbersSection({required this.territoryId, required this.rows});

  final String territoryId;
  final List<Widget> Function(OwnerNumbers) rows;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    return ref.watch(ownerNumbersProvider(territoryId)).when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (_, __) => ArahCard(
            tone: ArahCardTone.outline,
            child: Text(l10n.numbersError, style: context.type.bodySm),
          ),
          data: (numbers) {
            final children = rows(numbers);
            return children.isEmpty ? const SizedBox.shrink() : ArahSettingsGroup(title: l10n.numbersThisMonth, children: children);
          },
        );
  }
}

/// O valor deste mês à direita e, embaixo do nome, o do mês passado inteiro.
class _NumberRow extends StatelessWidget {
  const _NumberRow(this.symbol, this.label, this.value, [this.lastMonth]);

  final String symbol;
  final String label;
  final String value;
  final String? lastMonth;

  @override
  Widget build(BuildContext context) => ArahSettingsRow(
        symbol: symbol,
        tone: ArahTone.water,
        label: label,
        detail: lastMonth == null ? null : AppLocalizations.of(context)!.numbersLastMonth(lastMonth!),
        trailing: Text(value, style: context.type.itemTitle.copyWith(color: context.appColors.onSurface)),
      );
}
