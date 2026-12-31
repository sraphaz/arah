import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../demands/presentation/demand_labels.dart' show parseCents;
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/group_buy.dart';
import 'group_buy_pickup.dart';
import 'group_buy_product.dart';
import 'group_buy_widgets.dart';
import 'group_buys_providers.dart';

/// Abre o formulário de nova compra coletiva; devolve a compra criada (ou null).
Future<GroupBuyDetail?> showCreateGroupBuySheet(BuildContext context, {required String territoryId}) {
  return showModalBottomSheet<GroupBuyDetail>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    // Sem arrastar para fechar: enquanto publica, fechar não pode parecer que cancelou.
    enableDrag: false,
    builder: (_) => CreateGroupBuySheet(territoryId: territoryId),
  );
}

/// Valida as faixas digitadas: mínimo inteiro ≥ 1, preço válido, mínimos diferentes e preço que
/// não sobe com a quantidade. Devolve as faixas em ordem ou null (com [error] preenchido).
List<GroupBuyTier>? parseTiers(List<(String, String)> rows, {required void Function(String) error, required AppLocalizations l10n}) {
  final tiers = <GroupBuyTier>[];
  for (final (minText, priceText) in rows) {
    if (minText.trim().isEmpty && priceText.trim().isEmpty) continue;
    final min = int.tryParse(minText.trim());
    final price = parseCents(priceText);
    if (min == null || min < 1 || price == null) {
      error(l10n.groupBuyInvalidForm);
      return null;
    }
    tiers.add(GroupBuyTier(minQuantity: min, priceCents: price));
  }
  if (tiers.isEmpty) {
    error(l10n.groupBuyInvalidForm);
    return null;
  }
  tiers.sort((a, b) => a.minQuantity.compareTo(b.minQuantity));
  for (var i = 1; i < tiers.length; i++) {
    if (tiers[i].minQuantity == tiers[i - 1].minQuantity) {
      error(l10n.groupBuyInvalidForm);
      return null;
    }
    if (tiers[i].priceCents > tiers[i - 1].priceCents) {
      error(l10n.groupBuyPricesMustDrop);
      return null;
    }
  }
  return tiers;
}

/// Prazos que a API aceita: de 1 hora a 180 dias (com folga de alguns minutos para o envio).
const groupBuyMinDeadlineAhead = Duration(hours: 1, minutes: 5);
const groupBuyMaxDeadlineAhead = Duration(days: 180, minutes: -5);

/// Fim do dia escolhido, limitado ao máximo de 180 dias a partir de [now].
DateTime clampGroupBuyDeadline(DateTime picked, DateTime now) {
  final endOfDay = DateTime(picked.year, picked.month, picked.day, 23, 59);
  final latest = now.add(groupBuyMaxDeadlineAhead);
  return endOfDay.isAfter(latest) ? latest : endOfDay;
}

bool isValidGroupBuyDeadline(DateTime deadline, DateTime now) =>
    !deadline.isBefore(now.add(groupBuyMinDeadlineAhead)) && !deadline.isAfter(now.add(groupBuyMaxDeadlineAhead));

class CreateGroupBuySheet extends ConsumerStatefulWidget {
  const CreateGroupBuySheet({super.key, required this.territoryId});

  final String territoryId;

  @override
  ConsumerState<CreateGroupBuySheet> createState() => _CreateGroupBuySheetState();
}

class _CreateGroupBuySheetState extends ConsumerState<CreateGroupBuySheet> {
  static const _maxTiers = 5;

  final _title = TextEditingController();
  final _description = TextEditingController();
  final _unit = TextEditingController();
  final _goal = TextEditingController();
  final _pickup = TextEditingController();
  final List<(TextEditingController, TextEditingController)> _tiers = [
    (TextEditingController(), TextEditingController()),
  ];
  DateTime _deadline = DateTime.now().add(const Duration(days: 14));
  GroupBuyRecurrence _recurrence = GroupBuyRecurrence.none;
  bool _saving = false;
  final _media = MediaDraft();
  GroupBuyProduct? _product;

  @override
  void dispose() {
    _media.dispose();
    for (final c in [_title, _description, _unit, _goal, _pickup]) {
      c.dispose();
    }
    for (final (a, b) in _tiers) {
      a.dispose();
      b.dispose();
    }
    super.dispose();
  }

  Future<void> _pickDeadline() async {
    final now = DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: _deadline,
      firstDate: now.add(const Duration(days: 1)),
      lastDate: now.add(const Duration(days: 180)),
    );
    if (picked != null && mounted) {
      // Até o fim do dia escolhido, sem passar dos 180 dias que a API aceita.
      setState(() => _deadline = clampGroupBuyDeadline(picked, DateTime.now()));
    }
  }

  /// O nome e a unidade do produto entram só onde a pessoa ainda não escreveu.
  void _setProduct(PickedGroupBuyProduct? picked) => setState(() {
        _product = picked?.product;
        if (picked == null) return;
        if (_title.text.trim().isEmpty) _title.text = picked.product.title;
        if (_unit.text.trim().isEmpty) _unit.text = picked.unit ?? '';
      });

  Future<void> _publish() async {
    final l10n = AppLocalizations.of(context)!;
    final goal = int.tryParse(_goal.text.trim());
    if (_title.text.trim().isEmpty || _unit.text.trim().isEmpty || goal == null || goal < 1) {
      showErrorSnackBar(context, l10n.groupBuyInvalidForm);
      return;
    }
    if (!isValidGroupBuyDeadline(_deadline, DateTime.now())) {
      showErrorSnackBar(context, l10n.groupBuyInvalidDeadline);
      return;
    }
    String? problem;
    final tiers = parseTiers(
      [for (final (a, b) in _tiers) (a.text, b.text)],
      error: (m) => problem = m,
      l10n: l10n,
    );
    if (tiers == null) {
      showErrorSnackBar(context, problem ?? l10n.groupBuyInvalidForm);
      return;
    }

    setState(() => _saving = true);
    try {
      // As listas se atualizam mesmo que o formulário feche antes da resposta.
      final created = await ref.read(groupBuysActionsProvider).create(
            territoryId: widget.territoryId,
            title: _title.text.trim(),
            description: _description.text,
            unit: _unit.text.trim(),
            goalQuantity: goal,
            tiers: tiers,
            deadline: _deadline,
            recurrence: _recurrence,
            pickup: _pickup.text,
            storeItemId: _product?.id,
          );
      // As fotos sobem depois da compra criada; se falharem, a compra fica e a pessoa é avisada.
      var mediaFailed = false;
      try {
        await ref.read(groupBuysActionsProvider).saveMedia(created.groupBuy.id, _media);
      } catch (_) {
        mediaFailed = true;
      }
      if (!mounted) return;
      if (mediaFailed) {
        showErrorSnackBar(context, l10n.mediaSaveFailed);
      } else {
        showSuccessSnackBar(context, l10n.groupBuyCreated);
      }
      Navigator.of(context).pop(created);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      final message = e is ApiException && e.isForbidden
          ? l10n.groupBuyOnlyResidents
          : (e is ApiException ? e.userMessage : l10n.groupBuyActionError);
      showErrorSnackBar(context, message);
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
            Text(l10n.groupBuyNewTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.md),
            GroupBuyProductField(
              territoryId: widget.territoryId,
              value: _product,
              enabled: !_saving,
              onChanged: _setProduct,
            ),
            const SizedBox(height: ArahSpace.md),
            TextField(
              controller: _title,
              enabled: !_saving,
              maxLength: 120,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.groupBuyTitleLabel),
            ),
            TextField(
              controller: _description,
              enabled: !_saving,
              minLines: 2,
              maxLines: 5,
              maxLength: 2000,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.groupBuyDescriptionLabel, alignLabelWithHint: true),
            ),
            MediaPickerField(draft: _media, enabled: !_saving),
            const SizedBox(height: ArahSpace.md),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _goal,
                    enabled: !_saving,
                    keyboardType: TextInputType.number,
                    decoration: InputDecoration(labelText: l10n.groupBuyGoalLabel),
                  ),
                ),
                const SizedBox(width: ArahSpace.md),
                Expanded(
                  child: TextField(
                    controller: _unit,
                    enabled: !_saving,
                    maxLength: 30,
                    decoration: InputDecoration(labelText: l10n.groupBuyUnitLabel, counterText: ''),
                  ),
                ),
              ],
            ),
            const SizedBox(height: ArahSpace.md),
            ArahListItem(
              leading: const ArahIconTile(symbol: 'event_available', tone: ArahTone.event, size: 36),
              title: l10n.groupBuyDeadlineLabel,
              subtitle: groupBuyDate(context, _deadline),
              trailing: Text(l10n.groupBuyPickDate, style: context.type.caption),
              onTap: _saving ? null : _pickDeadline,
            ),
            const SizedBox(height: ArahSpace.md),
            GroupBuyPickupField(controller: _pickup, enabled: !_saving),
            const SizedBox(height: ArahSpace.md),
            GroupBuyRecurrenceField(
              value: _recurrence,
              onChanged: _saving ? null : (v) => setState(() => _recurrence = v),
            ),
            const SizedBox(height: ArahSpace.md),
            Text(l10n.groupBuyTiersLabel, style: context.type.cardTitle),
            Text(l10n.groupBuyTiersHint, style: context.type.caption),
            const SizedBox(height: ArahSpace.sm),
            for (final (minController, priceController) in _tiers)
              Padding(
                padding: const EdgeInsets.only(bottom: ArahSpace.sm),
                child: Row(
                  children: [
                    Expanded(
                      child: TextField(
                        controller: minController,
                        enabled: !_saving,
                        keyboardType: TextInputType.number,
                        decoration: InputDecoration(labelText: l10n.groupBuyTierMin),
                      ),
                    ),
                    const SizedBox(width: ArahSpace.md),
                    Expanded(
                      child: TextField(
                        controller: priceController,
                        enabled: !_saving,
                        keyboardType: const TextInputType.numberWithOptions(decimal: true),
                        decoration: InputDecoration(labelText: l10n.groupBuyTierPrice, prefixText: 'R\$ '),
                      ),
                    ),
                  ],
                ),
              ),
            if (_tiers.length < _maxTiers)
              Align(
                alignment: Alignment.centerLeft,
                child: ArahButton(
                  label: l10n.groupBuyAddTier,
                  symbol: 'add',
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  onPressed: _saving
                      ? null
                      : () => setState(() => _tiers.add((TextEditingController(), TextEditingController()))),
                ),
              ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: l10n.groupBuyPublish,
              symbol: 'groups',
              expand: true,
              loading: _saving,
              onPressed: _saving ? null : _publish,
            ),
          ],
        ),
      ),
    );
  }
}
