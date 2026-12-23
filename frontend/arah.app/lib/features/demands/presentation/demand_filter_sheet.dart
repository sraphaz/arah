import 'package:flutter/material.dart';

import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';
import '../data/demand.dart';
import 'demand_labels.dart';

/// Abre os filtros dos pedidos abertos; devolve a escolha (ou null se a pessoa fechar sem aplicar).
Future<DemandsFilter?> showDemandFilterSheet(BuildContext context, {required DemandsFilter current}) {
  return showModalBottomSheet<DemandsFilter>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    builder: (_) => DemandFilterSheet(current: current),
  );
}

class DemandFilterSheet extends StatefulWidget {
  const DemandFilterSheet({super.key, required this.current});

  final DemandsFilter current;

  @override
  State<DemandFilterSheet> createState() => _DemandFilterSheetState();
}

class _DemandFilterSheetState extends State<DemandFilterSheet> {
  late final _category = TextEditingController(text: widget.current.category ?? '');
  late final _maxValue = TextEditingController(text: _reais(widget.current.maxBudgetCents));

  /// Prazo nos próximos dias; null = qualquer.
  late int? _withinDays = widget.current.withinDays;

  /// O valor digitado não é um número: o aviso fica no próprio campo.
  bool _invalidValue = false;

  /// Centavos como a pessoa digita: 5000 → "50", 5090 → "50,90".
  static String _reais(int? cents) {
    if (cents == null) return '';
    final whole = '${cents ~/ 100}';
    final rest = cents % 100;
    return rest == 0 ? whole : '$whole,${'$rest'.padLeft(2, '0')}';
  }

  @override
  void dispose() {
    _category.dispose();
    _maxValue.dispose();
    super.dispose();
  }

  void _apply() {
    if (!isValidOptionalAmount(_maxValue.text)) {
      setState(() => _invalidValue = true);
      return;
    }
    final category = _category.text.trim();
    Navigator.of(context).pop<DemandsFilter>((
      category: category.isEmpty ? null : category,
      maxBudgetCents: parseCents(_maxValue.text),
      withinDays: _withinDays,
    ));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.demandFilterTitle, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.lg),
          TextField(
            controller: _category,
            maxLength: 60,
            decoration: InputDecoration(
              labelText: l10n.demandFilterCategory,
              hintText: l10n.demandFilterCategoryHint,
            ),
          ),
          TextField(
            controller: _maxValue,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(
              labelText: l10n.demandFilterMaxValue,
              prefixText: 'R\$ ',
              errorText: _invalidValue ? l10n.demandInvalidAmount : null,
            ),
          ),
          const SizedBox(height: ArahSpace.lg),
          Text(l10n.demandFilterDeadline, style: context.type.label),
          const SizedBox(height: ArahSpace.xs),
          Wrap(
            spacing: ArahSpace.xs,
            runSpacing: ArahSpace.xs,
            children: [
              for (final days in const [null, 7, 30])
                ChoiceChip(
                  label: Text(days == null ? l10n.demandFilterAnyDeadline : l10n.demandFilterWithinDays('$days')),
                  selected: _withinDays == days,
                  onSelected: (_) => setState(() => _withinDays = days),
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.lg),
          ArahButton(label: l10n.demandFilterApply, symbol: 'search', expand: true, onPressed: _apply),
          if (widget.current != noDemandsFilter) ...[
            const SizedBox(height: ArahSpace.sm),
            ArahButton(
              label: l10n.clear,
              kind: ArahButtonKind.ghost,
              expand: true,
              onPressed: () => Navigator.of(context).pop<DemandsFilter>(noDemandsFilter),
            ),
          ],
        ],
      ),
    );
  }
}
