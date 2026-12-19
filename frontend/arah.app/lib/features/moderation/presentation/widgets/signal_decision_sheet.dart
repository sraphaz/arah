import 'package:flutter/material.dart';

import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/work_item.dart';

/// O que a curadoria decidiu sobre um sinal externo.
class SignalDecision {
  const SignalDecision({
    required this.outcome,
    this.notes,
    this.title,
    this.summary,
    this.severity,
    this.validUntilUtc,
  });

  /// APPROVE, ADJUST ou REJECT.
  final String outcome;
  final String? notes;
  final String? title;
  final String? summary;
  final String? severity;
  final DateTime? validUntilUtc;
}

/// Gravidades na escala comum da API.
const signalSeverities = ['info', 'watch', 'warning', 'emergency'];

String signalSeverityLabel(AppLocalizations l10n, String severity) => switch (severity) {
      'emergency' => l10n.signalSeverityEmergency,
      'warning' => l10n.signalSeverityWarning,
      'watch' => l10n.signalSeverityWatch,
      _ => l10n.signalSeverityInfo,
    };

/// Folha para aprovar, ajustar ou recusar um sinal. Ajustar e recusar pedem justificativa; sinal sem
/// validade pede até quando vale (publicar exige validade).
class SignalDecisionSheet extends StatefulWidget {
  const SignalDecisionSheet({super.key, required this.item, required this.initialOutcome});

  final WorkItem item;
  final String initialOutcome;

  static Future<SignalDecision?> show(BuildContext context, WorkItem item, String initialOutcome) =>
      showModalBottomSheet<SignalDecision>(
        context: context,
        isScrollControlled: true,
        useSafeArea: true,
        builder: (_) => SignalDecisionSheet(item: item, initialOutcome: initialOutcome),
      );

  @override
  State<SignalDecisionSheet> createState() => _SignalDecisionSheetState();
}

class _SignalDecisionSheetState extends State<SignalDecisionSheet> {
  late String _outcome = widget.initialOutcome;
  late final _title = TextEditingController(text: widget.item.signalTitle ?? '');
  late final _summary = TextEditingController(text: widget.item.signalSummary ?? '');
  final _notes = TextEditingController();
  late String _severity = widget.item.signalSeverity;
  /// Horas de validade escolhidas; 0 = manter a validade do sinal (só quando ele tem uma).
  late int _validHours = _needsValidity ? 24 : 0;
  String? _error;

  bool get _needsValidity => widget.item.signalExpiresAtUtc == null;

  @override
  void dispose() {
    _title.dispose();
    _summary.dispose();
    _notes.dispose();
    super.dispose();
  }

  void _submit() {
    final l10n = AppLocalizations.of(context)!;
    final notes = _notes.text.trim();
    if (_outcome != 'APPROVE' && notes.isEmpty) {
      setState(() => _error = l10n.signalJustificationRequired);
      return;
    }
    // Sem validade do sinal, aprovar vira ajuste com a validade escolhida (a API exige validade).
    final outcome = _outcome == 'APPROVE' && _needsValidity ? 'ADJUST' : _outcome;
    if (outcome == 'ADJUST' && notes.isEmpty) {
      setState(() => _error = l10n.signalJustificationRequired);
      return;
    }
    final adjusting = outcome == 'ADJUST';
    // Título e resumo não podem ser apagados no ajuste: a API manteria o texto original.
    if (adjusting && (_title.text.trim().isEmpty || (_summary.text.trim().isEmpty && (widget.item.signalSummary ?? '').isNotEmpty))) {
      setState(() => _error = l10n.signalTextRequired);
      return;
    }
    String? changed(TextEditingController c, String? original) {
      final v = c.text.trim();
      return v.isEmpty || v == (original ?? '') ? null : v;
    }

    Navigator.of(context).pop(SignalDecision(
      outcome: outcome,
      notes: notes.isEmpty ? null : notes,
      title: adjusting ? changed(_title, widget.item.signalTitle) : null,
      summary: adjusting ? changed(_summary, widget.item.signalSummary) : null,
      severity: adjusting && _severity != widget.item.signalSeverity ? _severity : null,
      validUntilUtc: adjusting && _validHours > 0 ? DateTime.now().toUtc().add(Duration(hours: _validHours)) : null,
    ));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final adjusting = _outcome == 'ADJUST';
    return Padding(
      padding: EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page,
          MediaQuery.viewInsetsOf(context).bottom + ArahSpace.lg),
      child: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(l10n.signalDecisionTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.xs),
            Text(widget.item.signalTitle ?? '', style: context.type.bodySm),
            const SizedBox(height: ArahSpace.md),
            ArahSegmented<String>(
              options: [
                ('APPROVE', l10n.signalApprove, 'task_alt', ArahTone.canopy),
                ('ADJUST', l10n.signalAdjust, 'tune', ArahTone.water),
                ('REJECT', l10n.rejectTooltip, 'close', ArahTone.alert),
              ],
              value: _outcome,
              onChanged: (v) => setState(() {
                _outcome = v;
                _error = null;
              }),
            ),
            if (adjusting) ...[
              const SizedBox(height: ArahSpace.md),
              TextField(
                key: const Key('signal-title'),
                controller: _title,
                maxLength: 200,
                decoration: InputDecoration(labelText: l10n.signalTitleLabel, border: const OutlineInputBorder()),
              ),
              const SizedBox(height: ArahSpace.sm),
              TextField(
                key: const Key('signal-summary'),
                controller: _summary,
                maxLength: 1000,
                maxLines: 3,
                decoration: InputDecoration(labelText: l10n.signalSummaryLabel, border: const OutlineInputBorder()),
              ),
              const SizedBox(height: ArahSpace.sm),
              DropdownButtonFormField<String>(
                key: const Key('signal-severity'),
                value: signalSeverities.contains(_severity) ? _severity : 'info',
                decoration: InputDecoration(labelText: l10n.signalSeverityLabel, border: const OutlineInputBorder()),
                items: [
                  for (final s in signalSeverities)
                    DropdownMenuItem(value: s, child: Text(signalSeverityLabel(l10n, s))),
                ],
                onChanged: (v) => setState(() => _severity = v ?? _severity),
              ),
            ],
            // Sem validade do sinal: escolher é obrigatório. Com validade: no ajuste dá para trocar.
            if ((_needsValidity && _outcome != 'REJECT') || (!_needsValidity && adjusting)) ...[
              const SizedBox(height: ArahSpace.md),
              Text(_needsValidity ? l10n.signalValidFor : l10n.signalValidForAdjust, style: context.type.small),
              const SizedBox(height: ArahSpace.xs),
              // Fichas que quebram linha: quatro opções lado a lado cortavam o "Manter".
              Wrap(
                spacing: ArahSpace.xs,
                runSpacing: ArahSpace.xs,
                children: [
                  for (final (hours, label) in [
                    if (!_needsValidity) (0, l10n.signalKeepValidity),
                    (6, l10n.signalHours('6')),
                    (24, l10n.signalHours('24')),
                    (72, l10n.signalHours('72')),
                  ])
                    ArahChip(
                      key: ValueKey('signal-valid-$hours'),
                      label: label,
                      symbol: 'schedule',
                      active: _validHours == hours,
                      onTap: () => setState(() => _validHours = hours),
                    ),
                ],
              ),
            ],
            const SizedBox(height: ArahSpace.md),
            TextField(
              key: const Key('signal-notes'),
              controller: _notes,
              maxLength: 2000,
              maxLines: 3,
              decoration: InputDecoration(
                labelText: _outcome == 'APPROVE' && !_needsValidity ? l10n.signalNotesOptional : l10n.signalNotesRequired,
                errorText: _error,
                border: const OutlineInputBorder(),
              ),
            ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              key: const Key('signal-submit'),
              label: _outcome == 'REJECT' ? l10n.rejectTooltip : l10n.signalPublish,
              symbol: _outcome == 'REJECT' ? 'close' : 'task_alt',
              expand: true,
              onPressed: _submit,
            ),
          ],
        ),
      ),
    );
  }
}
