import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:url_launcher/url_launcher.dart';

import '../../../../core/design_system.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/official_alert.dart';

/// Grau e prazo numa linha: "Grande perigo · Vale até amanhã 18:00".
String officialAlertStatus(BuildContext context, OfficialAlert alert) {
  final l10n = AppLocalizations.of(context)!;
  final severity = switch (alert.severity) {
    'emergency' => l10n.officialAlertEmergency,
    'warning' => l10n.officialAlertWarning,
    'watch' => l10n.officialAlertWatch,
    _ => null,
  };
  final until = alert.expiresAt == null ? null : l10n.officialAlertUntil(dayTimeLabel(context, alert.expiresAt));
  return [severity, until].whereType<String>().join(' · ');
}

/// Painel do alerta oficial no cartão do post: grau escrito, prazo, fonte e, em risco alto, os
/// telefones de emergência. [onOpen] leva ao texto completo; no detalhe fica nulo.
class OfficialAlertPanel extends StatelessWidget {
  const OfficialAlertPanel({super.key, required this.alert, this.onOpen});

  final OfficialAlert alert;
  final VoidCallback? onOpen;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final status = officialAlertStatus(context, alert);
    return ArahNotice(
      key: Key('official-alert-panel-${alert.postId}'),
      symbol: 'warning',
      tone: ArahTone.alert,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (status.isNotEmpty) Text(status, style: context.type.body.copyWith(fontWeight: FontWeight.w600)),
          Text(alert.attribution, style: context.type.small),
          if (alert.isHighRisk) const EmergencyPhones(),
          if (onOpen != null)
            TextButton(
              onPressed: onOpen,
              style: TextButton.styleFrom(padding: EdgeInsets.zero),
              child: Text(l10n.officialAlertSeeFull),
            ),
        ],
      ),
    );
  }
}

/// Defesa Civil e Bombeiros a um toque. Sem telefone no aparelho (computador), copia o número.
class EmergencyPhones extends StatelessWidget {
  const EmergencyPhones({super.key});

  Future<void> _call(BuildContext context, String number) async {
    final l10n = AppLocalizations.of(context)!;
    var opened = false;
    try {
      opened = await launchUrl(Uri(scheme: 'tel', path: number));
    } catch (_) {
      opened = false;
    }
    if (opened) return;
    await Clipboard.setData(ClipboardData(text: number));
    if (context.mounted) showSuccessSnackBar(context, l10n.officialAlertPhoneCopied(number));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Wrap(
      spacing: ArahSpace.md,
      children: [
        for (final (label, number) in [
          (l10n.officialAlertCallCivilDefense, '199'),
          (l10n.officialAlertCallFire, '193'),
        ])
          TextButton(
            key: Key('call-$number'),
            onPressed: () => _call(context, number),
            style: TextButton.styleFrom(padding: EdgeInsets.zero),
            child: Text(label),
          ),
      ],
    );
  }
}
