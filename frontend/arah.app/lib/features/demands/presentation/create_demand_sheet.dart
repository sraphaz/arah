import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/demand.dart';
import '../data/weekly_slot.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_widgets.dart';
import 'demand_labels.dart';
import 'demands_providers.dart';
import 'weekly_slots.dart';

/// Abre o formulário de novo pedido; devolve o pedido criado (ou null).
Future<DemandDetail?> showCreateDemandSheet(
  BuildContext context, {
  required String territoryId,
  bool trade = false,
  String? initialDirection,
}) {
  return showModalBottomSheet<DemandDetail>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    // Sem arrastar para fechar: enquanto publica, fechar não pode parecer que cancelou.
    enableDrag: false,
    builder: (_) => CreateDemandSheet(territoryId: territoryId, trade: trade, initialDirection: initialDirection),
  );
}

class CreateDemandSheet extends ConsumerStatefulWidget {
  const CreateDemandSheet({super.key, required this.territoryId, this.trade = false, this.initialDirection});

  final String territoryId;

  /// Trocas (FASE20): o que dá e o que quer em troca, sem dinheiro.
  final bool trade;

  /// 'Need' ou 'Offer': vem de "Criar" (pedir ou oferecer) já no modo certo.
  final String? initialDirection;

  @override
  ConsumerState<CreateDemandSheet> createState() => _CreateDemandSheetState();
}

class _CreateDemandSheetState extends ConsumerState<CreateDemandSheet> {
  final _title = TextEditingController();
  final _description = TextEditingController();
  final _category = TextEditingController();
  final _budget = TextEditingController();
  final _wants = TextEditingController();
  final _conditions = TextEditingController();

  /// Em ofertas (Onda 3): como fica disponível. Só vender tem preço. Começa sem escolha: "Oferecer
  /// algo" também é doar e emprestar, então a pessoa diz qual é.
  String? _offerMode;

  /// Em oferta de serviço: dias e horários em que atende.
  List<WeeklySlot> _weeklySlots = const [];
  final _media = MediaDraft();
  String _kind = 'Service';

  /// `Need` (procuro), `Offer` (ofereço) ou `Trade` (troco, quando aberto pelas Trocas).
  late String _direction = widget.trade ? 'Trade' : (widget.initialDirection == 'Offer' ? 'Offer' : 'Need');
  bool _residentsOnly = false;

  /// Em pedidos: até quando precisa (fim do dia escolhido); null = sem prazo.
  DateTime? _neededBy;
  bool _saving = false;

  @override
  void dispose() {
    _title.dispose();
    _description.dispose();
    _category.dispose();
    _budget.dispose();
    _wants.dispose();
    _conditions.dispose();
    _media.dispose();
    super.dispose();
  }

  bool get _asksDeadline => _direction == 'Need';

  bool get _asksSchedule => _direction == 'Offer' && _kind == 'Service';

  Future<void> _pickNeededBy() async {
    final now = DateTime.now();
    final today = DateTime(now.year, now.month, now.day);
    final saved = _neededBy;
    final picked = await showDatePicker(
      context: context,
      // Formulário aberto de um dia para o outro: a data guardada pode já ter passado.
      initialDate: saved == null || saved.isBefore(today) ? today : saved,
      firstDate: today,
      lastDate: today.add(const Duration(days: 365)),
    );
    if (picked == null || !mounted) return;
    setState(() => _neededBy = DateTime(picked.year, picked.month, picked.day, 23, 59, 59));
  }

  Future<void> _publish() async {
    final l10n = AppLocalizations.of(context)!;
    if (_title.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.requiredField);
      return;
    }
    if (widget.trade && _wants.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.tradeWantsRequired);
      return;
    }
    if (_direction == 'Offer' && _offerMode == null) {
      showErrorSnackBar(context, l10n.offerModeRequired);
      return;
    }
    // Preço só vale onde o campo aparece (pedido ou oferta de venda); nos outros modos ele fica de fora.
    final hasPrice = !widget.trade && !(_direction == 'Offer' && _offerMode != 'Sell');
    if (hasPrice && !isValidOptionalAmount(_budget.text)) {
      showErrorSnackBar(context, l10n.demandInvalidAmount);
      return;
    }
    setState(() => _saving = true);
    try {
      // As listas se atualizam mesmo que o formulário feche antes da resposta.
      final created = await ref.read(demandsActionsProvider).create(
            territoryId: widget.territoryId,
            kind: _kind,
            title: _title.text.trim(),
            description: _description.text,
            category: _category.text,
            budgetCents: widget.trade || (_direction == 'Offer' && _offerMode != 'Sell') ? null : parseCents(_budget.text),
            neededBy: _asksDeadline ? _neededBy : null,
            visibility: _residentsOnly ? 'ResidentsOnly' : 'Public',
            direction: _direction,
            wants: widget.trade ? _wants.text.trim() : null,
            offerMode: _direction == 'Offer' ? _offerMode : null,
            conditions: _direction == 'Offer' ? _conditions.text : null,
            weeklySlots: _asksSchedule ? _weeklySlots : const [],
          );
      // As fotos sobem depois do pedido criado; se falharem, o pedido fica e a pessoa é avisada.
      var mediaFailed = false;
      try {
        await ref.read(demandsActionsProvider).saveMedia(created.demand.id, _media);
      } catch (_) {
        mediaFailed = true;
      }
      if (!mounted) return;
      if (mediaFailed) {
        showErrorSnackBar(context, l10n.mediaSaveFailed);
      } else {
        showSuccessSnackBar(context, widget.trade ? l10n.tradeCreated : l10n.demandCreated);
      }
      Navigator.of(context).pop(created);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      final message = e is ApiException && e.isForbidden
          ? l10n.demandOnlyResidents
          : (e is ApiException ? e.userMessage : l10n.demandActionError);
      showErrorSnackBar(context, message);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    // Enquanto publica, o formulário não fecha pelo voltar.
    return PopScope(
      canPop: !_saving,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: ListView(
          shrinkWrap: true,
          padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
          children: [
            Text(
                widget.trade
                    ? l10n.tradeNewTitle
                    : (_direction == 'Offer' ? l10n.demandNewOfferTitle : l10n.demandNewTitle),
                style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.lg),
            if (!widget.trade) ArahSegmented<String>(
              options: [
                ('Need', l10n.demandDirectionNeed, 'campaign', ArahTone.alert),
                ('Offer', l10n.demandDirectionOffer, 'volunteer_activism', ArahTone.canopy),
              ],
              value: _direction,
              // Enquanto publica, a escolha fica presa ao que foi enviado.
              onChanged: (v) {
                if (_saving) return;
                setState(() => _direction = v);
              },
            ),
            if (!widget.trade) const SizedBox(height: ArahSpace.sm),
            ArahSegmented<String>(
              options: [
                ('Service', l10n.demandKindService, demandKindSymbol('Service'), ArahTone.water),
                ('Item', l10n.demandKindItem, demandKindSymbol('Item'), ArahTone.event),
              ],
              value: _kind,
              onChanged: (v) {
                if (_saving) return;
                setState(() => _kind = v);
              },
            ),
            const SizedBox(height: ArahSpace.md),
            TextField(
              controller: _title,
              enabled: !_saving,
              maxLength: 120,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(
                labelText: widget.trade
                    ? l10n.tradeTitleLabel
                    : (_direction == 'Offer' ? l10n.demandOfferTitleLabel : l10n.demandTitleLabel),
              ),
            ),
            if (widget.trade)
              TextField(
                controller: _wants,
                enabled: !_saving,
                maxLength: 200,
                textCapitalization: TextCapitalization.sentences,
                decoration: InputDecoration(labelText: l10n.tradeWantsLabel, hintText: l10n.tradeWantsHint),
              ),
            TextField(
              controller: _description,
              enabled: !_saving,
              minLines: 2,
              maxLines: 5,
              maxLength: 2000,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.demandDescriptionLabel, alignLabelWithHint: true),
            ),
            MediaPickerField(draft: _media, enabled: !_saving),
            const SizedBox(height: ArahSpace.md),
            TextField(
              controller: _category,
              enabled: !_saving,
              maxLength: 60,
              decoration: InputDecoration(labelText: l10n.demandCategoryLabel),
            ),
            if (_direction == 'Offer') ...[
              Text(l10n.offerModeQuestion, style: context.type.label),
              const SizedBox(height: ArahSpace.xs),
              Wrap(
                spacing: ArahSpace.xs,
                runSpacing: ArahSpace.xs,
                children: [
                  for (final mode in demandOfferModes)
                    ChoiceChip(
                      label: Text(demandOfferModeLabel(l10n, mode)),
                      selected: _offerMode == mode,
                      onSelected: _saving ? null : (_) => setState(() => _offerMode = mode),
                    ),
                ],
              ),
              if (_offerMode == 'Commons') ...[
                const SizedBox(height: ArahSpace.xs),
                Text(l10n.offerModeCommonsHelp, style: context.type.small),
              ],
              const SizedBox(height: ArahSpace.sm),
              TextField(
                controller: _conditions,
                enabled: !_saving,
                maxLength: 500,
                minLines: 1,
                maxLines: 3,
                textCapitalization: TextCapitalization.sentences,
                decoration: InputDecoration(labelText: l10n.offerConditionsLabel, hintText: l10n.offerConditionsHint),
              ),
            ],
            if (!widget.trade && !(_direction == 'Offer' && _offerMode != 'Sell'))
              TextField(
                controller: _budget,
                enabled: !_saving,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: InputDecoration(
                  labelText: _direction == 'Offer' ? l10n.demandPriceLabel : l10n.demandBudgetLabel,
                  prefixText: 'R\$ ',
                ),
              ),
            if (_asksSchedule) ...[
              const SizedBox(height: ArahSpace.md),
              WeeklySlotsField(
                slots: _weeklySlots,
                enabled: !_saving,
                onChanged: (slots) => setState(() => _weeklySlots = slots),
              ),
            ],
            if (_asksDeadline) ...[
              const SizedBox(height: ArahSpace.md),
              ArahListItem(
                leading: const ArahIconTile(symbol: 'event_available', tone: ArahTone.event, size: 36),
                title: l10n.demandNeededByLabel,
                subtitle: _neededBy == null ? l10n.demandNoDeadline : demandDateLabel(context, _neededBy!),
                trailing: _neededBy == null
                    ? Text(l10n.groupBuyPickDate, style: context.type.caption)
                    : IconButton(
                        tooltip: l10n.clear,
                        onPressed: _saving ? null : () => setState(() => _neededBy = null),
                        icon: ArahMaterialSymbol('close', size: 20, color: context.appColors.primary),
                      ),
                onTap: _saving ? null : _pickNeededBy,
              ),
            ],
            const SizedBox(height: ArahSpace.sm),
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              value: _residentsOnly,
              onChanged: _saving ? null : (v) => setState(() => _residentsOnly = v),
              title: Text(l10n.demandResidentsOnly, style: context.type.body),
            ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: widget.trade
                  ? l10n.tradePublish
                  : (_direction == 'Offer' ? l10n.demandPublishOffer : l10n.demandPublish),
              symbol: widget.trade ? 'swap_horiz' : (_direction == 'Offer' ? 'volunteer_activism' : 'campaign'),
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
