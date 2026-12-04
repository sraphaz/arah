import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/demand.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_widgets.dart';
import 'demand_labels.dart';
import 'demands_providers.dart';

/// Abre o formulário de novo pedido; devolve o pedido criado (ou null).
Future<DemandDetail?> showCreateDemandSheet(BuildContext context, {required String territoryId}) {
  return showModalBottomSheet<DemandDetail>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    // Sem arrastar para fechar: enquanto publica, fechar não pode parecer que cancelou.
    enableDrag: false,
    builder: (_) => CreateDemandSheet(territoryId: territoryId),
  );
}

class CreateDemandSheet extends ConsumerStatefulWidget {
  const CreateDemandSheet({super.key, required this.territoryId});

  final String territoryId;

  @override
  ConsumerState<CreateDemandSheet> createState() => _CreateDemandSheetState();
}

class _CreateDemandSheetState extends ConsumerState<CreateDemandSheet> {
  final _title = TextEditingController();
  final _description = TextEditingController();
  final _category = TextEditingController();
  final _budget = TextEditingController();
  final _media = MediaDraft();
  String _kind = 'Service';

  /// `Need` (procuro) ou `Offer` (ofereço).
  String _direction = 'Need';
  bool _residentsOnly = false;
  bool _saving = false;

  @override
  void dispose() {
    _title.dispose();
    _description.dispose();
    _category.dispose();
    _budget.dispose();
    _media.dispose();
    super.dispose();
  }

  Future<void> _publish() async {
    final l10n = AppLocalizations.of(context)!;
    if (_title.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.requiredField);
      return;
    }
    if (!isValidOptionalAmount(_budget.text)) {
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
            budgetCents: parseCents(_budget.text),
            visibility: _residentsOnly ? 'ResidentsOnly' : 'Public',
            direction: _direction,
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
        showSuccessSnackBar(context, l10n.demandCreated);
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
            Text(_direction == 'Offer' ? l10n.demandNewOfferTitle : l10n.demandNewTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.lg),
            ArahSegmented<String>(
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
            const SizedBox(height: ArahSpace.sm),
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
              decoration: InputDecoration(labelText: _direction == 'Offer' ? l10n.demandOfferTitleLabel : l10n.demandTitleLabel),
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
            TextField(
              controller: _budget,
              enabled: !_saving,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(
                labelText: _direction == 'Offer' ? l10n.demandPriceLabel : l10n.demandBudgetLabel,
                prefixText: 'R\$ ',
              ),
            ),
            const SizedBox(height: ArahSpace.sm),
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              value: _residentsOnly,
              onChanged: _saving ? null : (v) => setState(() => _residentsOnly = v),
              title: Text(l10n.demandResidentsOnly, style: context.type.body),
            ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: _direction == 'Offer' ? l10n.demandPublishOffer : l10n.demandPublish,
              symbol: _direction == 'Offer' ? 'volunteer_activism' : 'campaign',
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
