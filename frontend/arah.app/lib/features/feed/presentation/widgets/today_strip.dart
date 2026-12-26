import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../alerts/presentation/widgets/official_alert_panel.dart';
import '../providers/today_provider.dart';

/// Faixa "Hoje" no topo do feed: até três linhas, cada uma leva ao assunto. Sem nada, não aparece.
class TodayStrip extends ConsumerWidget {
  const TodayStrip({super.key, required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final today = ref.watch(todayDigestProvider(territoryId));
    if (today.isEmpty) return const SizedBox.shrink();
    final rows = [
      if (today.alert case final a?)
        _TodayRow(
          key: const ValueKey('today-alert'),
          symbol: 'warning',
          tone: ArahTone.alert,
          title: a.title,
          detail: officialAlertStatus(context, a),
          onTap: () => context.push('/alerts'),
        ),
      if (today.event case final e?)
        _TodayRow(
          key: const ValueKey('today-event'),
          symbol: 'event',
          tone: ArahTone.event,
          title: e.title,
          detail: dayTimeLabel(context, e.startsAtUtc.toLocal()),
          onTap: () => context.push('/events/${e.id}?territoryId=$territoryId'),
        ),
      if (today.project case final p?)
        _TodayRow(
          key: const ValueKey('today-project'),
          symbol: 'handshake',
          tone: ArahTone.canopy,
          title: p.title,
          detail: l10n.todayProjectNeeds,
          onTap: () => context.push('/projects/${p.id}'),
        ),
    ];
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: ArahCard(
        key: const ValueKey('today-strip'),
        padding: const EdgeInsets.fromLTRB(14, 12, 14, 4),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(l10n.todayTitle, style: context.type.caption),
            const SizedBox(height: ArahSpace.xs),
            ...rows,
          ],
        ),
      ),
    );
  }
}

class _TodayRow extends StatelessWidget {
  const _TodayRow({
    super.key,
    required this.symbol,
    required this.tone,
    required this.title,
    required this.detail,
    required this.onTap,
  });

  final String symbol;
  final ArahTone tone;
  final String title;
  final String detail;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      label: detail.isEmpty ? title : '$title, $detail',
      onTap: onTap,
      excludeSemantics: true,
      child: Material(
        type: MaterialType.transparency,
        child: InkWell(
          onTap: onTap,
          child: ConstrainedBox(
            constraints: const BoxConstraints(minHeight: ArahSpace.touch),
            child: Row(
              children: [
                ArahMaterialSymbol(symbol, size: 20, color: tone.color, fill: 1),
                const SizedBox(width: ArahSpace.md),
                Expanded(
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(title, maxLines: 1, overflow: TextOverflow.ellipsis, style: context.type.itemTitle),
                      if (detail.isNotEmpty)
                        Text(detail, maxLines: 1, overflow: TextOverflow.ellipsis, style: context.type.small),
                    ],
                  ),
                ),
                const ArahChevron(),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
