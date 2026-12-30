import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../media/presentation/media_widgets.dart';
import '../../data/models/event_item.dart';
import '../providers/territory_events_provider.dart';
import 'create_event_screen.dart';
import 'event_detail_screen.dart';

/// Eventos do território (BFF events/territory-events), como a tela de eventos
/// do UI kit: bloco de data, categoria, título, hora/lugar e participar.
class EventsScreen extends ConsumerWidget {
  const EventsScreen({super.key, this.territoryId});

  final String? territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final effectiveTerritoryId =
        territoryId ?? ref.watch(selectedTerritoryIdValueProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final hasTerritory =
        effectiveTerritoryId != null && effectiveTerritoryId.isNotEmpty;

    if (!hasTerritory) {
      return ArahPage(
        title: l10n.events,
        body: ArahEmptyState(symbol: 'event', title: l10n.chooseTerritory),
      );
    }

    final state = ref.watch(territoryEventsProvider(effectiveTerritoryId));
    final notifier =
        ref.read(territoryEventsProvider(effectiveTerritoryId).notifier);

    return ArahPage(
      title: l10n.events,
      subtitle: territoryName == null || territoryName.isEmpty
          ? null
          : ArahContextLine(text: l10n.happeningIn, highlight: territoryName),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _openCreate(context, effectiveTerritoryId),
        icon: const Icon(Icons.add),
        label: Text(l10n.createEvent),
      ),
      body: _body(context, l10n, state, notifier, effectiveTerritoryId),
    );
  }

  Future<void> _openCreate(BuildContext context, String territoryId) async {
    final created = await Navigator.of(context).push<bool>(
      MaterialPageRoute(
        builder: (_) => CreateEventScreen(territoryId: territoryId),
      ),
    );
    if (created == true && context.mounted) {
      showSuccessSnackBar(context, AppLocalizations.of(context)!.eventCreated);
    }
  }

  Widget _body(
    BuildContext context,
    AppLocalizations l10n,
    TerritoryEventsState state,
    TerritoryEventsNotifier notifier,
    String territoryId,
  ) {
    if (state.error != null && state.items.isEmpty) {
      final error = state.error;
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      );
    }
    if (state.isLoading && state.items.isEmpty) {
      return const ArahListSkeleton(itemCount: 3, itemHeight: 140);
    }
    if (state.items.isEmpty) {
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(symbol: 'event', title: l10n.noEvents, description: l10n.noEventsHint),
      );
    }

    void participate(EventItem item, String status) {
      notifier.participate(item, status).catchError((Object e) {
        if (context.mounted) {
          showErrorSnackBar(
            context,
            e is ApiException ? e.userMessage : l10n.errorLoad,
          );
        }
      });
    }

    return ArahPageList(
      onRefresh: notifier.refresh,
      gap: 11,
      children: [
        for (final item in state.items)
          _EventCard(
            item: item,
            onParticipate: participate,
            onOpen: () => Navigator.of(context).push(MaterialPageRoute<void>(
              builder: (_) =>
                  EventDetailScreen(territoryId: territoryId, event: item),
            )),
          ),
        if (state.hasMore)
          Center(
            child: state.isLoading
                ? const Padding(
                    padding: EdgeInsets.all(ArahSpace.lg),
                    child: CircularProgressIndicator(),
                  )
                : TextButton(
                    onPressed: notifier.loadMore,
                    child: Text(l10n.loadMore),
                  ),
          ),
      ],
    );
  }
}

class _EventCard extends StatelessWidget {
  const _EventCard({
    required this.item,
    required this.onParticipate,
    required this.onOpen,
  });

  final EventItem item;
  final void Function(EventItem item, String status) onParticipate;
  final VoidCallback onOpen;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final start = item.startsAtUtc.toLocal();
    final confirmed = item.userParticipationStatus == 'CONFIRMED';
    final going = item.participants?.confirmedCount;
    // Datas no idioma do app ("DEZ", "qui"), não no padrão do Intl.
    final locale = Localizations.localeOf(context).toLanguageTag();

    final cover = item.coverUrl;
    return ArahCard(
      glow: true,
      onTap: onOpen,
      padding: const EdgeInsets.all(14),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (cover != null) ...[
            ClipRRect(
              key: ValueKey('event-cover-${item.id}'),
              borderRadius: BorderRadius.circular(ArahRadius.icon),
              child: AspectRatio(aspectRatio: 16 / 9, child: MediaImage(url: cover)),
            ),
            const SizedBox(height: ArahSpace.md),
          ],
          Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            ArahDateBadge(
              day: DateFormat('dd', locale).format(start),
              month: DateFormat.MMM(locale).format(start).replaceAll('.', ''),
            ),
            const SizedBox(width: 14),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(item.title, style: context.type.title),
                  if (item.isTradeFair) ...[
                    const SizedBox(height: ArahSpace.xs),
                    ArahBadge(l10n.eventTradeFair, symbol: 'swap_horiz'),
                  ],
                  if (item.description != null &&
                      item.description!.isNotEmpty) ...[
                    const SizedBox(height: 5),
                    Text(
                      item.description!,
                      style: context.type.bodySm,
                      maxLines: 3,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ],
                  const SizedBox(height: ArahSpace.sm),
                  ArahMetaRow(items: [
                    ('schedule', DateFormat('EEE · HH:mm', locale).format(start)),
                    ('place', item.locationLabel ?? ''),
                  ]),
                  const SizedBox(height: 11),
                  Row(
                    children: [
                      if (item.isCancelled)
                        ArahChip(
                          label: l10n.eventCancelledChip,
                          symbol: 'block',
                          tone: ArahTone.danger,
                          active: true,
                        )
                      else if (confirmed)
                        ArahChip(
                          label: l10n.eventConfirmed,
                          symbol: 'check_circle',
                          active: true,
                        )
                      else
                        ArahButton(
                          label: l10n.eventParticipate,
                          size: ArahButtonSize.sm,
                          symbol: 'event_available',
                          onPressed: () => onParticipate(item, 'CONFIRMED'),
                        ),
                      const Spacer(),
                      if (going != null)
                        Text(l10n.eventGoing('$going'), style: context.type.caption),
                    ],
                  ),
                ],
              ),
            ),
          ],
          ),
        ],
      ),
    );
  }
}
