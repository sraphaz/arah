import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/paged_list.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';

/// Valor em Aratá no formato do idioma: "A̧ 1.250".
String formatArata(BuildContext context, int value, {String symbol = 'A̧', bool signed = false}) {
  final number = NumberFormat.decimalPattern(moneyLocaleOf(context)).format(value.abs());
  final sign = signed ? (value < 0 ? '− ' : '+ ') : (value < 0 ? '− ' : '');
  return '$sign$symbol $number';
}

/// Equivalência em reais (1 Aratá = R$ 1,00).
String formatArataInReais(BuildContext context, int value) => formatMoney(value, locale: moneyLocaleOf(context));

/// Uma movimentação da carteira: quem, o recado e o valor (verde quando entra).
class WalletEntryTile extends StatelessWidget {
  const WalletEntryTile({super.key, required this.entry, required this.symbol});

  final WalletEntry entry;
  final String symbol;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final who = entry.counterpartyName?.trim().isNotEmpty == true ? entry.counterpartyName!.trim() : l10n.someone;
    final (title, icon, tone) = switch (entry) {
      WalletEntry(isCredit: true) => (l10n.walletEntryCredit, 'volunteer_activism', ArahTone.canopy),
      WalletEntry(kind: 'FundContribution') => (l10n.walletEntryFundIn, 'groups', ArahTone.neutral),
      WalletEntry(kind: 'FundAllocation') => (l10n.walletEntryFundOut, 'groups', ArahTone.canopy),
      WalletEntry(kind: 'Reversal') => (l10n.walletEntryReversal, 'swap_horiz', ArahTone.neutral),
      WalletEntry(isIncoming: true) => (l10n.walletEntryReceivedFrom(who), 'south_west', ArahTone.canopy),
      _ => (l10n.walletEntrySentTo(who), 'north_east', ArahTone.neutral),
    };
    final note = entry.note?.trim();
    final subtitle = [
      if (entry.isCredit) l10n.walletEntryCreditBy(who),
      if (entry.kind == 'FundAllocation') l10n.fundEntryReleasedBy(who),
      if (note != null && note.isNotEmpty) note,
      if (entry.createdAt != null) DateFormat.MMMd(moneyLocaleOf(context)).add_Hm().format(entry.createdAt!.toLocal()),
    ].join(' · ');
    return ArahListItem(
      leading: ArahIconTile(symbol: icon, tone: tone, size: 38),
      title: title,
      subtitle: subtitle.isEmpty ? null : subtitle,
      trailing: Text(
        formatArata(context, entry.amount, symbol: symbol, signed: true),
        style: context.type.stat.copyWith(
          color: entry.isIncoming ? context.appColors.primary : context.appColors.onSurfaceVariant,
        ),
      ),
    );
  }
}

/// O fim de uma lista da carteira: "Carregar mais" e, se a atualização falhou, o aviso de que a lista pode
/// estar desatualizada. Sem itens não mostra nada: a tela diz se está vazia ou se deu erro.
class WalletListFooter<T> extends StatelessWidget {
  const WalletListFooter({super.key, required this.list, required this.onRetry, required this.onLoadMore});

  final PagedListState<T> list;
  final VoidCallback onRetry;
  final VoidCallback onLoadMore;

  @override
  Widget build(BuildContext context) {
    if (list.items.isEmpty) return const SizedBox.shrink();
    final l10n = AppLocalizations.of(context)!;
    final refreshError = list.error;
    final message = refreshError != null
        ? (refreshError is ApiException ? refreshError.userMessage : l10n.errorLoad)
        : (list.loadMoreFailed ? l10n.demandLoadMoreFailed : null);
    return Column(
      children: [
        if (message != null) Text(message, style: context.type.caption, textAlign: TextAlign.center),
        if (refreshError != null || list.hasMore)
          ArahButton(
            label: message == null ? l10n.loadMore : l10n.tryAgain,
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: list.isLoading || list.isLoadingMore ? null : (refreshError != null ? onRetry : onLoadMore),
          ),
      ],
    );
  }
}

/// Escolher alguém do território pelo nome (para enviar ou dar crédito).
class WalletRecipientPicker extends ConsumerStatefulWidget {
  const WalletRecipientPicker({
    super.key,
    required this.territoryId,
    required this.selected,
    required this.onSelected,
    this.enabled = true,
  });

  final String territoryId;
  final WalletRecipient? selected;
  final ValueChanged<WalletRecipient> onSelected;
  final bool enabled;

  @override
  ConsumerState<WalletRecipientPicker> createState() => _WalletRecipientPickerState();
}

class _WalletRecipientPickerState extends ConsumerState<WalletRecipientPicker> {
  final _search = TextEditingController();
  String _query = '';

  @override
  void dispose() {
    _search.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(walletRecipientsProvider((territoryId: widget.territoryId, query: _query)));
    final selected = widget.selected;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        TextField(
          controller: _search,
          enabled: widget.enabled,
          textInputAction: TextInputAction.search,
          decoration: InputDecoration(labelText: l10n.walletSearchPerson, prefixIcon: const Icon(Icons.search)),
          onChanged: (v) => setState(() => _query = v.trim()),
        ),
        const SizedBox(height: ArahSpace.md),
        async.when(
          loading: () => const Padding(
            padding: EdgeInsets.all(ArahSpace.lg),
            child: Center(child: CircularProgressIndicator()),
          ),
          error: (e, _) => ArahErrorState(
                message: e is ApiException ? e.userMessage : l10n.errorLoad,
                retryLabel: l10n.tryAgain,
                onRetry: () => ref.invalidate(walletRecipientsProvider((territoryId: widget.territoryId, query: _query))),
              ),
          data: (people) {
            final list = [
              if (selected != null && !people.any((p) => p.userId == selected.userId)) selected,
              ...people,
            ];
            if (list.isEmpty) return Text(l10n.walletNoPeople, style: context.type.caption);
            return Column(
              children: [
                for (final p in list)
                  Padding(
                    padding: const EdgeInsets.only(bottom: ArahSpace.sm),
                    child: ArahCard(
                      tone: p.userId == selected?.userId ? ArahCardTone.highlight : ArahCardTone.base,
                      padding: const EdgeInsets.all(ArahSpace.md),
                      onTap: widget.enabled ? () => widget.onSelected(p) : null,
                      child: Row(
                        children: [
                          ArahAvatar(name: p.displayName.isEmpty ? '?' : p.displayName, size: 40),
                          const SizedBox(width: ArahSpace.md),
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(p.displayName, style: context.type.cardTitle),
                                Text(p.isResident ? l10n.walletResident : l10n.walletVisitor, style: context.type.caption),
                              ],
                            ),
                          ),
                          Icon(
                            p.userId == selected?.userId ? Icons.check_circle : Icons.radio_button_unchecked,
                            color: p.userId == selected?.userId ? context.appColors.primary : context.appColors.onSurfaceSubtle,
                          ),
                        ],
                      ),
                    ),
                  ),
              ],
            );
          },
        ),
      ],
    );
  }
}

/// Valor grande com atalhos e campo para digitar.
class WalletAmountPicker extends StatefulWidget {
  const WalletAmountPicker({
    super.key,
    required this.value,
    required this.onChanged,
    required this.presets,
    required this.max,
    required this.symbol,
    this.enabled = true,
  });

  final int value;
  final ValueChanged<int> onChanged;
  final List<int> presets;
  final int max;
  final String symbol;
  final bool enabled;

  @override
  State<WalletAmountPicker> createState() => _WalletAmountPickerState();
}

class _WalletAmountPickerState extends State<WalletAmountPicker> {
  late final _controller = TextEditingController(text: widget.value > 0 ? '${widget.value}' : '');

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  void _set(int v) {
    _controller.text = '$v';
    widget.onChanged(v);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Padding(
          padding: const EdgeInsets.symmetric(vertical: ArahSpace.lg),
          child: Center(
            child: FittedBox(
              fit: BoxFit.scaleDown,
              child: Text(formatArata(context, widget.value, symbol: widget.symbol), style: context.type.hero),
            ),
          ),
        ),
        Wrap(
          alignment: WrapAlignment.center,
          spacing: ArahSpace.sm,
          runSpacing: ArahSpace.sm,
          children: [
            for (final p in widget.presets)
              ArahChip(
                label: formatArata(context, p, symbol: widget.symbol),
                active: widget.value == p,
                onTap: widget.enabled ? () => _set(p) : null,
              ),
          ],
        ),
        const SizedBox(height: ArahSpace.md),
        TextField(
          controller: _controller,
          enabled: widget.enabled,
          keyboardType: TextInputType.number,
          decoration: InputDecoration(labelText: l10n.walletOtherAmount(formatArata(context, widget.max, symbol: widget.symbol))),
          onChanged: (v) => widget.onChanged((int.tryParse(v.trim()) ?? 0).clamp(0, widget.max)),
        ),
      ],
    );
  }
}

/// Linha de revisão: ícone, rótulo e valor.
class WalletReviewRow extends StatelessWidget {
  const WalletReviewRow({super.key, required this.symbol, required this.label, required this.value});

  final String symbol;
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: ArahSpace.sm),
      child: Row(
        children: [
          ArahMaterialSymbol(symbol, size: 20, color: context.appColors.onSurfaceVariant),
          const SizedBox(width: ArahSpace.md),
          Expanded(child: Text(label, style: context.type.bodySm)),
          Flexible(child: Text(value, style: context.type.cardTitle, textAlign: TextAlign.end)),
        ],
      ),
    );
  }
}
