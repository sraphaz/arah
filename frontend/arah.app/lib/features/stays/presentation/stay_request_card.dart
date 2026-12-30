import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../safety/presentation/widgets/safety_sheets.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/stay.dart';
import 'stay_map.dart';
import 'stay_review.dart';
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// Um pedido de estadia com as ações de cada lado: quem hospeda aceita ou recusa; qualquer
/// das partes cancela e conversa.
class StayRequestCard extends ConsumerStatefulWidget {
  const StayRequestCard({super.key, required this.request});

  final StayRequest request;

  @override
  ConsumerState<StayRequestCard> createState() => _StayRequestCardState();
}

class _StayRequestCardState extends ConsumerState<StayRequestCard> {
  bool _busy = false;

  Future<void> _run(Future<StayRequest> Function() action, String success) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      await action();
      if (mounted) showSuccessSnackBar(context, success);
    } catch (e) {
      if (!mounted) return;
      final conflict = e is ApiException && e.statusCode == 409;
      showErrorSnackBar(context, conflict ? l10n.stayDatesTaken : (e is ApiException ? e.userMessage : l10n.stayActionError));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<bool> _ask(String title, String message, String confirm) async {
    final l10n = AppLocalizations.of(context)!;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(title),
        content: Text(message),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.back)),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: Text(confirm)),
        ],
      ),
    );
    return ok == true && mounted;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final r = widget.request;
    final actions = ref.read(staysActionsProvider);
    final (statusText, statusTone) = stayRequestStatus(l10n, r);
    final who = r.isHost ? l10n.stayGuestLabel(r.guestName) : l10n.stayHostLabel(r.hostName);
    return ArahCard(
      onTap: () => context.push('/stays/${r.listingId}'),
      glow: r.isPending && r.isHost,
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (r.listingCoverUrl case final cover?)
                MediaCover(url: cover, size: 48)
              else
                ArahIconTile(symbol: stayKindSymbol(r.listingKind), tone: stayKindTone(r.listingKind)),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(r.listingTitle, style: context.type.cardTitle),
                    const SizedBox(height: ArahSpace.xxs),
                    Text(who, style: context.type.caption),
                  ],
                ),
              ),
              const SizedBox(width: ArahSpace.sm),
              ArahBadge(statusText, tone: statusTone),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          StayReviewRow(symbol: 'calendar_month', label: stayRange(context, r.checkIn, r.checkOut), value: stayNightsText(l10n, r.nights)),
          StayReviewRow(symbol: 'group', label: l10n.stayGuests, value: '${r.guests}'),
          if (r.cleaningFeeCents > 0)
            StayReviewRow(symbol: 'auto_awesome', label: l10n.stayCleaning, value: stayPrice(context, r.cleaningFeeCents)),
          StayReviewRow(symbol: 'payments', label: l10n.stayTotal, value: stayPrice(context, r.totalCents)),
          if (r.message.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.xs),
            Text('“${r.message}”', style: context.type.bodySm),
          ],
          // Quem hospeda já sabe onde é; o ponto exato é para quem vai chegar.
          if (r.location case final location? when !r.isHost && r.isAccepted) ...[
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.stayWhere, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.xs),
            StayLocationMap(location: location, height: 140),
          ],
          if (r.checkInInstructions != null && r.checkInInstructions!.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.sm),
            ArahNotice(
              symbol: 'concierge',
              tone: ArahTone.water,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(l10n.stayInstructionsTitle, style: context.type.cardTitle),
                  const SizedBox(height: ArahSpace.xxs),
                  Text(r.checkInInstructions!, style: context.type.bodySm),
                ],
              ),
            ),
          ],
          const SizedBox(height: ArahSpace.md),
          Wrap(
            spacing: ArahSpace.sm,
            runSpacing: ArahSpace.sm,
            children: [
              if (r.isHost && r.isPending) ...[
                ArahButton(
                  label: l10n.stayAccept,
                  symbol: 'check',
                  size: ArahButtonSize.sm,
                  loading: _busy,
                  onPressed: _busy ? null : () => _run(() => actions.accept(r.id), l10n.stayAcceptedMsg),
                ),
                ArahButton(
                  label: l10n.stayDecline,
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  onPressed: _busy
                      ? null
                      : () async {
                          if (await _ask(l10n.stayDecline, l10n.stayDeclineAsk, l10n.stayDecline)) {
                            await _run(() => actions.decline(r.id), l10n.stayDeclinedMsg);
                          }
                        },
                ),
              ],
              if (r.canCheckIn)
                ArahButton(
                  label: l10n.stayCheckInAction,
                  symbol: 'login',
                  size: ArahButtonSize.sm,
                  loading: _busy,
                  onPressed: _busy ? null : () => _run(() => actions.checkIn(r.id), l10n.stayCheckedInMsg),
                ),
              if (r.canCheckOut)
                ArahButton(
                  label: l10n.stayCheckOutAction,
                  symbol: 'logout',
                  kind: ArahButtonKind.secondary,
                  size: ArahButtonSize.sm,
                  onPressed: _busy
                      ? null
                      : () async {
                          if (await _ask(l10n.stayCheckOutAction, l10n.stayCheckOutAsk, l10n.stayCheckOutAction)) {
                            await _run(() => actions.checkOut(r.id), l10n.stayCheckedOutMsg);
                          }
                        },
                ),
              if (r.canReview)
                ArahButton(
                  label: l10n.wellnessReview,
                  symbol: 'star',
                  size: ArahButtonSize.sm,
                  onPressed: () => showStayReviewSheet(context, r),
                ),
              ArahButton(
                label: l10n.demandTalk,
                symbol: 'forum',
                kind: ArahButtonKind.secondary,
                size: ArahButtonSize.sm,
                onPressed: () => openDirectMessage(context, ref, userId: r.otherId, displayName: r.otherName),
              ),
              if (r.canCancel(DateTime.now()) && !(r.isHost && r.isPending))
                ArahButton(
                  label: l10n.stayCancel,
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  onPressed: _busy
                      ? null
                      : () async {
                          if (await _ask(l10n.stayCancel, l10n.stayCancelAsk, l10n.stayCancel)) {
                            await _run(() => actions.cancel(r.id), l10n.stayCancelledMsg);
                          }
                        },
                ),
            ],
          ),
        ],
      ),
    );
  }
}
