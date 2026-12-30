import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/links/app_links.dart';
import '../../../../core/links/share_link.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../media/presentation/media_widgets.dart';
import '../../../profile/presentation/person_route.dart';
import '../../data/models/event_item.dart';
import '../providers/territory_events_provider.dart';
import '../widgets/bringing_section.dart';

/// Detalhe do evento: data, lugar, quem organiza, descrição inteira, a minha
/// participação (interesse, presença, desistir), quem vai e, para quem criou,
/// cancelar.
class EventDetailScreen extends ConsumerStatefulWidget {
  const EventDetailScreen({
    super.key,
    required this.territoryId,
    required this.event,
  });

  final String territoryId;

  /// Como estava na lista; a versão viva vem do provider da lista.
  final EventItem event;

  @override
  ConsumerState<EventDetailScreen> createState() => _EventDetailScreenState();
}

class _EventDetailScreenState extends ConsumerState<EventDetailScreen> {
  bool _busy = false;

  /// Roda uma ação; avisa a falha e devolve se deu certo.
  Future<bool> _run(Future<void> Function() action) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      await action();
      ref.invalidate(eventParticipantsProvider(widget.event.id));
      return true;
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
      }
      return false;
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _confirmCancel(EventItem event) async {
    final l10n = AppLocalizations.of(context)!;
    final notifier =
        ref.read(territoryEventsProvider(widget.territoryId).notifier);
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.eventCancelTitle),
        content: Text(l10n.eventCancelBody),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: Text(l10n.cancel)),
          FilledButton(
              onPressed: () => Navigator.pop(ctx, true),
              child: Text(l10n.eventCancel)),
        ],
      ),
    );
    if (ok != true || !mounted) return;
    final done = await _run(() => notifier.cancel(event));
    if (done && mounted) showSuccessSnackBar(context, l10n.eventCancelled);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final notifier =
        ref.read(territoryEventsProvider(widget.territoryId).notifier);
    // A versão da lista é atualizada pelas ações; sem ela, a recebida.
    ref.watch(territoryEventsProvider(widget.territoryId));
    final me = ref.watch(currentUserIdProvider);
    final event = (notifier.byId(widget.event.id) ?? widget.event)
        .withMyParticipationFrom(ref.watch(eventParticipantsProvider(widget.event.id)).valueOrNull, me);
    final isOwner =
        me != null && me.isNotEmpty && event.createdByUserId == me;
    final locale = Localizations.localeOf(context).toLanguageTag();
    final start = event.startsAtUtc.toLocal();
    final end = event.endsAtUtc.toLocal();
    final sameMoment = !end.isAfter(start);
    final when = sameMoment
        ? DateFormat.yMMMEd(locale).add_Hm().format(start)
        : '${DateFormat.yMMMEd(locale).add_Hm().format(start)} – '
            '${DateFormat.Hm(locale).format(end)}';
    final counts = event.participants;

    return ArahPage(
      title: l10n.events,
      actions: [
        if (!event.isCancelled)
          ShareLinkButton(
            text: '${event.title} · $when',
            link: territoryLink(widget.territoryId, to: '/events/${event.id}?territoryId=${widget.territoryId}'),
          ),
      ],
      body: ListView(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
        children: [
          if (event.media.isNotEmpty) ...[
            MediaGallery(key: const ValueKey('event-gallery'), media: event.media),
            const SizedBox(height: ArahSpace.lg),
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
                child: Text(event.title, style: context.type.displaySm),
              ),
            ],
          ),
          if (event.isTradeFair) ...[
            const SizedBox(height: ArahSpace.sm),
            Align(
              alignment: Alignment.centerLeft,
              child: ArahBadge(l10n.eventTradeFair, symbol: 'swap_horiz'),
            ),
          ],
          const SizedBox(height: ArahSpace.lg),
          if (event.isCancelled) ...[
            ArahNotice(
              symbol: 'block',
              tone: ArahTone.danger,
              child: Text(l10n.eventIsCancelled),
            ),
            const SizedBox(height: ArahSpace.lg),
          ],
          ArahMetaRow(items: [
            ('schedule', when),
            ('place', event.locationLabel ?? ''),
          ]),
          if ((event.createdByDisplayName ?? '').isNotEmpty) ...[
            const SizedBox(height: ArahSpace.sm),
            ArahMetaRow(items: [
              ('person', l10n.eventOrganizedBy(event.createdByDisplayName!)),
            ]),
          ],
          if ((event.description ?? '').isNotEmpty) ...[
            const SizedBox(height: ArahSpace.lg),
            Text(event.description!, style: context.type.body),
          ],
          if (!event.isCancelled) ...[
            const SizedBox(height: ArahSpace.xl),
            _ParticipationActions(
              event: event,
              busy: _busy,
              onInterested: () =>
                  _run(() => notifier.participate(event, 'INTERESTED')),
              onConfirm: () =>
                  _run(() => notifier.participate(event, 'CONFIRMED')),
              onWithdraw: () => _run(() => notifier.withdraw(event)),
            ),
            if (event.isTradeFair && (event.isConfirmed || event.isInterested)) ...[
              const SizedBox(height: ArahSpace.md),
              BringingSection(
                bringing: event.bringing,
                enabled: !_busy,
                onChanged: (text) => _run(() =>
                    notifier.participate(event, event.userParticipationStatus!, bringing: text)),
              ),
            ],
          ],
          const SizedBox(height: ArahSpace.xl),
          ArahEyebrow(l10n.eventWhoIsGoing),
          const SizedBox(height: ArahSpace.xs),
          if (counts != null)
            Text(
              l10n.eventCounts('${counts.confirmedCount}', '${counts.interestedCount}'),
              style: context.type.caption,
            ),
          const SizedBox(height: ArahSpace.md),
          _Participants(eventId: event.id),
          if (isOwner && !event.isCancelled) ...[
            const SizedBox(height: ArahSpace.xl),
            ArahButton(
              label: l10n.eventCancel,
              symbol: 'block',
              kind: ArahButtonKind.secondary,
              expand: true,
              onPressed: _busy ? null : () => _confirmCancel(event),
            ),
          ],
        ],
      ),
    );
  }
}

class _ParticipationActions extends StatelessWidget {
  const _ParticipationActions({
    required this.event,
    required this.busy,
    required this.onInterested,
    required this.onConfirm,
    required this.onWithdraw,
  });

  final EventItem event;
  final bool busy;
  final VoidCallback onInterested;
  final VoidCallback onConfirm;
  final VoidCallback onWithdraw;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final participating = event.isConfirmed || event.isInterested;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Row(
          children: [
            Expanded(
              child: event.isInterested
                  ? ArahChip(label: l10n.eventInterested, symbol: 'star', active: true)
                  : ArahButton(
                      label: l10n.eventInterested,
                      symbol: 'star',
                      kind: ArahButtonKind.secondary,
                      onPressed: busy ? null : onInterested,
                    ),
            ),
            const SizedBox(width: ArahSpace.sm),
            Expanded(
              child: event.isConfirmed
                  ? ArahChip(
                      label: l10n.eventConfirmed,
                      symbol: 'check_circle',
                      active: true,
                    )
                  : ArahButton(
                      label: l10n.eventConfirm,
                      symbol: 'event_available',
                      onPressed: busy ? null : onConfirm,
                    ),
            ),
          ],
        ),
        if (participating) ...[
          const SizedBox(height: ArahSpace.sm),
          ArahButton(
            label: l10n.eventWithdraw,
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: busy ? null : onWithdraw,
          ),
        ],
      ],
    );
  }
}

class _Participants extends ConsumerWidget {
  const _Participants({required this.eventId});

  final String eventId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    return ref.watch(eventParticipantsProvider(eventId)).when(
          loading: () => const Padding(
            padding: EdgeInsets.symmetric(vertical: ArahSpace.md),
            child: Center(child: CircularProgressIndicator()),
          ),
          error: (_, __) => Text(l10n.eventParticipantsError, style: context.type.bodySm),
          data: (people) {
            if (people.isEmpty) {
              return Text(l10n.eventNoParticipants, style: context.type.bodySm);
            }
            final sorted = [
              ...people.where((p) => p.isConfirmed),
              ...people.where((p) => !p.isConfirmed),
            ];
            return Column(
              children: [
                for (final person in sorted)
                  InkWell(
                    borderRadius: BorderRadius.circular(ArahRadius.xs),
                    onTap: person.userId.isEmpty
                        ? null
                        : () => context.push(personProfileRoute(person.userId,
                            name: person.displayName)),
                    child: Padding(
                    padding: const EdgeInsets.only(bottom: ArahSpace.sm),
                    child: Row(
                      children: [
                        ArahAvatar(
                          name: person.displayName.isEmpty ? '?' : person.displayName,
                          size: 34,
                        ),
                        const SizedBox(width: 11),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                person.displayName.isEmpty ? l10n.someone : person.displayName,
                                style: context.type.body,
                                overflow: TextOverflow.ellipsis,
                              ),
                              if ((person.bringing ?? '').isNotEmpty)
                                Text(l10n.eventBringingPerson(person.bringing!), style: context.type.caption),
                            ],
                          ),
                        ),
                        Text(
                          person.isConfirmed ? l10n.eventGoingLabel : l10n.eventInterestedLabel,
                          style: context.type.caption,
                        ),
                      ],
                    ),
                  ),
                  ),
              ],
            );
          },
        );
  }
}
