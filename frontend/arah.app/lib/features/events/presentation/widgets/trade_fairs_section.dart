import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/event_item.dart';
import '../providers/territory_events_provider.dart';

/// As próximas feiras de trocas, dentro de Trocas, e o atalho para marcar uma. Se a busca falhar, fica só o
/// atalho: a lista de trocas continua.
class TradeFairsSection extends ConsumerWidget {
  const TradeFairsSection({super.key, required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final fairs = ref.watch(tradeFairsProvider(territoryId)).valueOrNull ?? const <EventItem>[];
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (fairs.isNotEmpty) ...[
          ArahEyebrow(l10n.tradeFairsTitle),
          const SizedBox(height: ArahSpace.sm),
          for (final fair in fairs) ...[
            _FairItem(fair: fair, onTap: () => context.push('/events/${fair.id}?territoryId=$territoryId', extra: fair)),
            const SizedBox(height: ArahSpace.sm),
          ],
        ],
        ArahButton(
          label: l10n.tradeFairsNew,
          symbol: 'event_available',
          kind: ArahButtonKind.secondary,
          size: ArahButtonSize.sm,
          onPressed: () => context.push('/events/new?territoryId=$territoryId&kind=trade-fair'),
        ),
      ],
    );
  }
}

class _FairItem extends StatelessWidget {
  const _FairItem({required this.fair, required this.onTap});

  final EventItem fair;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final locale = Localizations.localeOf(context).toLanguageTag();
    final start = fair.startsAtUtc.toLocal();
    return ArahListItem(
      leading: ArahDateBadge(
        day: DateFormat('dd', locale).format(start),
        month: DateFormat.MMM(locale).format(start).replaceAll('.', ''),
      ),
      title: fair.title,
      subtitle: [DateFormat('EEE · HH:mm', locale).format(start), fair.locationLabel ?? ''].where((s) => s.isNotEmpty).join(' · '),
      meta: AppLocalizations.of(context)!.eventGoing('${fair.participants?.confirmedCount ?? 0}'),
      onTap: onTap,
    );
  }
}
