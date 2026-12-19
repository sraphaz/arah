import 'package:flutter/material.dart';

import '../../../../core/design_system.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../moderation/presentation/widgets/signal_decision_sheet.dart';
import '../../data/intelligence_repository.dart';

/// Linhas que a publicação acrescenta ao texto do post (gravidade, validade, selo e fonte). O
/// cartão do alerta mostra essas informações no painel, então tira do texto para não repetir.
final _generatedLine = RegExp(r'^(Gravidade:|Fonte:|Publicado automaticamente|— https?://)', caseSensitive: false);

/// Texto do post para o cartão do alerta: o resumo do próprio alerta quando há; sem ele, o texto do
/// post sem as linhas geradas pela publicação (que o painel já mostra). Pode ficar vazio.
String alertPostSummary(String content, {String? summary}) {
  if (summary != null && summary.trim().isNotEmpty) return summary.trim();
  return content.split('\n').where((line) => !_generatedLine.hasMatch(line.trim())).join('\n').trim();
}

/// "Vale até hoje 20:27" ou "Encerrado ontem 18:00".
String alertValidityLabel(BuildContext context, TerritorialAlert alert) {
  final l10n = AppLocalizations.of(context)!;
  if (!alert.isActive) {
    // A hora do fim só vem de um registro de fim (encerrado ou vencido). A lista não traz a linha do
    // tempo, e um registro de publicação ou atualização não é o fim: sem ele, não inventa hora.
    final end = alert.timeline.where((e) => e.kind == 'Resolved' || e.kind == 'Expired').lastOrNull;
    if (end == null) return l10n.intelligenceEnded;
    return l10n.intelligenceEndedAt(dayTimeLabel(context, end.createdAt));
  }
  return alert.validUntil == null ? l10n.intelligenceActive : l10n.intelligenceValidUntil(dayTimeLabel(context, alert.validUntil));
}

/// Painel do alerta verificado dentro do cartão do post: gravidade, até quando vale, a fonte e o
/// caminho para o detalhe. Lido num relance, sem abrir o post.
class IntelligenceAlertPanel extends StatelessWidget {
  const IntelligenceAlertPanel({super.key, required this.alert, required this.onOpen});

  final TerritorialAlert alert;
  final VoidCallback onOpen;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final active = alert.isActive;
    return Semantics(
      button: true,
      label: l10n.intelligenceSeeAlert,
      child: InkWell(
        key: Key('alert-panel-${alert.id}'),
        onTap: onOpen,
        borderRadius: BorderRadius.circular(ArahRadius.tile),
        child: ArahNotice(
          symbol: active ? 'warning' : 'verified',
          tone: active ? ArahTone.alert : ArahTone.neutral,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                '${signalSeverityLabel(l10n, alert.severity)} · ${alertValidityLabel(context, alert)}',
                style: context.type.body.copyWith(fontWeight: FontWeight.w600),
              ),
              const SizedBox(height: ArahSpace.xxs),
              // Publicado sem revisão: o selo continua no feed (o texto gerado sai do post).
              if (alert.autoPublished) ...[
                ArahBadge(l10n.intelligenceAutoPublished, key: const Key('alert-panel-auto'), tone: ArahTone.neutral, symbol: 'auto_awesome'),
                const SizedBox(height: ArahSpace.xxs),
              ],
              Text(alert.sourceBlock, maxLines: 2, overflow: TextOverflow.ellipsis, style: context.type.small),
              const SizedBox(height: ArahSpace.xs),
              Row(
                children: [
                  Text(l10n.intelligenceSeeAlert, style: context.type.small.copyWith(fontWeight: FontWeight.w600)),
                  const SizedBox(width: ArahSpace.xxs),
                  const ArahChevron(),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}
