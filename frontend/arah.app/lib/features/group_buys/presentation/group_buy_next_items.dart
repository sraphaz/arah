import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/group_buy.dart';
import 'group_buys_providers.dart';

/// Limites da API para a lista de itens da votação.
const groupBuyMinNextItems = 2;
const groupBuyMaxNextItems = 10;
const groupBuyMaxItemLength = 60;

/// Os itens digitados, um por linha. Null se não dá para votar neles (poucos, demais, longos ou repetidos).
List<String>? parseNextItems(String text) {
  final items = text.split('\n').map((line) => line.trim()).where((line) => line.isNotEmpty).toList();
  final valid = items.length >= groupBuyMinNextItems &&
      items.length <= groupBuyMaxNextItems &&
      items.every((item) => item.length <= groupBuyMaxItemLength) &&
      items.map((item) => item.toLowerCase()).toSet().length == items.length;
  return valid ? items : null;
}

/// "O que vem na próxima rodada?": quem entrou marca o que quer, e todos veem a contagem.
/// Sem [onVote], fica só para leitura; para quem pode votar, isso quer dizer que o voto está sendo salvo.
class GroupBuyNextItemsVote extends StatelessWidget {
  const GroupBuyNextItemsVote({super.key, required this.groupBuy, required this.vote, this.onVote});

  final GroupBuy groupBuy;
  final GroupBuyNextItems vote;
  final ValueChanged<List<String>>? onVote;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final saving = onVote == null && groupBuy.joined && groupBuy.isJoinable;
    final hint = switch (groupBuy) {
      GroupBuy(isJoinable: false) => l10n.groupBuyNextItemsClosed,
      GroupBuy(joined: false) => l10n.groupBuyNextItemsJoinFirst,
      _ => saving ? l10n.groupBuyNextItemsSaving : l10n.groupBuyNextItemsHint,
    };
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.groupBuyNextItemsTitle, style: context.type.label),
        const SizedBox(height: ArahSpace.xs),
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final option in vote.options)
              // RawChip e não FilterChip: sem ação, o FilterChip fica desligado e apaga a contagem de quem só lê.
              RawChip(
                label: Text(
                  '${option.name} · ${option.votes}',
                  style: context.type.label.copyWith(color: option.mine ? context.appColors.primary : null),
                ),
                tooltip: l10n.groupBuyNextItemVotes(option.votes),
                selected: option.mine,
                // Votar é marcar: o sinal deixa claro o que já está escolhido.
                showCheckmark: true,
                checkmarkColor: context.appColors.primary,
                isEnabled: !saving,
                tapEnabled: onVote != null,
                onSelected: onVote == null ? null : (_) => onVote!(vote.toggled(option)),
              ),
          ],
        ),
        const SizedBox(height: ArahSpace.xs),
        Text('${l10n.groupBuyNextItemsVoters(vote.voterCount)} $hint', style: context.type.caption),
      ],
    );
  }
}

/// Abre a lista do que pode vir na próxima rodada (quem organizou).
Future<void> showNextItemsSheet(BuildContext context, GroupBuy groupBuy) => showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      enableDrag: false,
      builder: (_) => GroupBuyNextItemsSheet(groupBuy: groupBuy),
    );

class GroupBuyNextItemsSheet extends ConsumerStatefulWidget {
  const GroupBuyNextItemsSheet({super.key, required this.groupBuy});

  final GroupBuy groupBuy;

  @override
  ConsumerState<GroupBuyNextItemsSheet> createState() => _GroupBuyNextItemsSheetState();
}

class _GroupBuyNextItemsSheetState extends ConsumerState<GroupBuyNextItemsSheet> {
  late final _items = TextEditingController(text: widget.groupBuy.nextItems?.options.map((o) => o.name).join('\n'));
  bool _saving = false;

  @override
  void dispose() {
    _items.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final items = parseNextItems(_items.text);
    if (items == null) {
      showErrorSnackBar(context, AppLocalizations.of(context)!.groupBuyNextItemsInvalid);
      return;
    }
    await _save(items);
  }

  Future<void> _save(List<String> items) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      await ref.read(groupBuysActionsProvider).setNextItems(widget.groupBuy.id, items);
      if (!mounted) return;
      showSuccessSnackBar(context, items.isEmpty ? l10n.groupBuyNextItemsRemovedMsg : l10n.groupBuyNextItemsSavedMsg);
      Navigator.of(context).pop();
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.groupBuyActionError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: !_saving,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: ListView(
          shrinkWrap: true,
          padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
          children: [
            Text(l10n.groupBuyNextItemsTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.xs),
            Text(l10n.groupBuyNextItemsAskHint, style: context.type.caption),
            const SizedBox(height: ArahSpace.md),
            TextField(
              controller: _items,
              enabled: !_saving,
              minLines: 4,
              maxLines: groupBuyMaxNextItems,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.groupBuyNextItemsField, alignLabelWithHint: true),
            ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: l10n.groupBuyNextItemsSave,
              symbol: 'how_to_vote',
              expand: true,
              loading: _saving,
              onPressed: _saving ? null : _submit,
            ),
            if (widget.groupBuy.nextItems != null)
              ArahButton(
                label: l10n.groupBuyNextItemsRemove,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                expand: true,
                onPressed: _saving ? null : () => _save(const []),
              ),
          ],
        ),
      ),
    );
  }
}
