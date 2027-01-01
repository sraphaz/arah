import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/weekly_slot.dart';

/// Uma data qualquer nesse dia da semana, para o nome do dia (1º de janeiro de 2024 foi segunda-feira).
DateTime _dateOn(int weekday) => DateTime(2024, 1, weekday);

String _timeLabel(BuildContext context, int minutes) =>
    TimeOfDay(hour: minutes ~/ 60, minute: minutes % 60).format(context);

/// "segunda-feira, das 09:00 às 12:00".
String weeklySlotLabel(BuildContext context, WeeklySlot slot) => AppLocalizations.of(context)!.weeklySlotLine(
      DateFormat.EEEE(Localizations.localeOf(context).toLanguageTag()).format(_dateOn(slot.weekday)),
      _timeLabel(context, slot.from),
      _timeLabel(context, slot.to),
    );

/// Dias e horários de quem oferece um serviço: a lista, com tirar e adicionar.
class WeeklySlotsField extends StatelessWidget {
  const WeeklySlotsField({super.key, required this.slots, required this.onChanged, this.enabled = true});

  final List<WeeklySlot> slots;
  final ValueChanged<List<WeeklySlot>> onChanged;
  final bool enabled;

  Future<void> _add(BuildContext context) async {
    final week = await showModalBottomSheet<List<WeeklySlot>>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => _AddWeeklySlotSheet(week: slots),
    );
    if (week != null && context.mounted) onChanged(week);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.weeklySlotsQuestion, style: context.type.label),
        Text(l10n.weeklySlotsHelp, style: context.type.small),
        for (final slot in slots)
          Row(
            children: [
              Expanded(child: Text(weeklySlotLabel(context, slot), style: context.type.bodySm)),
              IconButton(
                tooltip: l10n.weeklySlotRemove(weeklySlotLabel(context, slot)),
                onPressed: enabled ? () => onChanged(slots.where((s) => s != slot).toList()) : null,
                icon: ArahMaterialSymbol('close', size: 20, color: context.appColors.primary),
              ),
            ],
          ),
        const SizedBox(height: ArahSpace.xs),
        ArahButton(
          label: l10n.weeklySlotAdd,
          symbol: 'schedule',
          kind: ArahButtonKind.secondary,
          size: ArahButtonSize.sm,
          onPressed: enabled ? () => _add(context) : null,
        ),
      ],
    );
  }
}

/// Um horário em um ou mais dias; devolve a semana já com ele.
class _AddWeeklySlotSheet extends StatefulWidget {
  const _AddWeeklySlotSheet({required this.week});

  final List<WeeklySlot> week;

  @override
  State<_AddWeeklySlotSheet> createState() => _AddWeeklySlotSheetState();
}

class _AddWeeklySlotSheetState extends State<_AddWeeklySlotSheet> {
  final _weekdays = <int>{};
  int _from = 9 * 60;
  int _to = 12 * 60;
  WeeklySlotProblem? _problem;

  /// Mudou a escolha: o aviso da tentativa anterior sai.
  void _change(VoidCallback change) => setState(() {
        change();
        _problem = null;
      });

  Future<int?> _pickTime(int minutes) async {
    final picked = await showTimePicker(
      context: context,
      initialTime: TimeOfDay(hour: minutes ~/ 60, minute: minutes % 60),
    );
    return picked == null || !mounted ? null : picked.hour * 60 + picked.minute;
  }

  void _add() {
    // Segundo toque enquanto a folha fecha: não pode fechar também a de baixo.
    if (ModalRoute.of(context)?.isCurrent != true) return;
    final (week, problem) = WeeklySlot.add(widget.week, weekdays: _weekdays, from: _from, to: _to);
    if (problem == null) {
      Navigator.of(context).pop(week);
    } else {
      setState(() => _problem = problem);
    }
  }

  String _problemText(AppLocalizations l10n, WeeklySlotProblem problem) => switch (problem) {
        WeeklySlotProblem.noDay => l10n.weeklySlotNoDay,
        WeeklySlotProblem.endsBeforeStart => l10n.weeklySlotEndsBeforeStart,
        WeeklySlotProblem.overlap => l10n.weeklySlotOverlap,
        WeeklySlotProblem.tooMany => l10n.weeklySlotTooMany('${WeeklySlot.maxPerWeek}'),
      };

  Widget _timeRow(String title, int minutes, ValueChanged<int> onPicked) => ArahListItem(
        leading: const ArahIconTile(symbol: 'schedule', tone: ArahTone.water, size: 36),
        title: title,
        trailing: Text(_timeLabel(context, minutes), style: context.type.cardTitle),
        onTap: () async {
          final picked = await _pickTime(minutes);
          if (picked != null) _change(() => onPicked(picked));
        },
      );

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final shortDay = DateFormat.E(Localizations.localeOf(context).toLanguageTag());
    return ListView(
      shrinkWrap: true,
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
      children: [
        Text(l10n.weeklySlotAdd, style: context.type.cardTitle),
        const SizedBox(height: ArahSpace.md),
        Text(l10n.weeklySlotDays, style: context.type.label),
        const SizedBox(height: ArahSpace.xs),
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (var day = DateTime.monday; day <= DateTime.sunday; day++)
              FilterChip(
                label: Text(shortDay.format(_dateOn(day))),
                selected: _weekdays.contains(day),
                onSelected: (on) => _change(() => on ? _weekdays.add(day) : _weekdays.remove(day)),
              ),
          ],
        ),
        const SizedBox(height: ArahSpace.md),
        _timeRow(l10n.weeklySlotFrom, _from, (minutes) => _from = minutes),
        _timeRow(l10n.weeklySlotTo, _to, (minutes) => _to = minutes),
        if (_problem case final problem?) ...[
          const SizedBox(height: ArahSpace.sm),
          Semantics(
            liveRegion: true,
            child: ArahNotice(
              symbol: 'warning',
              tone: ArahTone.alert,
              child: Text(_problemText(l10n, problem), style: context.type.bodySm),
            ),
          ),
        ],
        const SizedBox(height: ArahSpace.lg),
        ArahButton(label: l10n.weeklySlotAddConfirm, symbol: 'check', expand: true, onPressed: _add),
      ],
    );
  }
}

/// Muda os horários de uma oferta que já está no ar.
Future<void> showEditWeeklySlotsSheet(
  BuildContext context, {
  required List<WeeklySlot> initial,
  required Future<void> Function(List<WeeklySlot> slots) onSave,
}) =>
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      enableDrag: false,
      builder: (_) => _EditWeeklySlotsSheet(initial: initial, onSave: onSave),
    );

class _EditWeeklySlotsSheet extends StatefulWidget {
  const _EditWeeklySlotsSheet({required this.initial, required this.onSave});

  final List<WeeklySlot> initial;
  final Future<void> Function(List<WeeklySlot> slots) onSave;

  @override
  State<_EditWeeklySlotsSheet> createState() => _EditWeeklySlotsSheetState();
}

class _EditWeeklySlotsSheetState extends State<_EditWeeklySlotsSheet> {
  late List<WeeklySlot> _slots = widget.initial;
  bool _saving = false;

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      await widget.onSave(_slots);
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.weeklySlotsSaved);
      Navigator.of(context).pop();
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.demandActionError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: !_saving,
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          WeeklySlotsField(slots: _slots, enabled: !_saving, onChanged: (slots) => setState(() => _slots = slots)),
          const SizedBox(height: ArahSpace.lg),
          ArahButton(
            label: l10n.weeklySlotsSave,
            symbol: 'check',
            expand: true,
            loading: _saving,
            onPressed: _saving ? null : _save,
          ),
        ],
      ),
    );
  }
}
