import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/stay.dart';
import 'stay_request_journey.dart';
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// Agenda da hospedagem: as noites ocupadas. Quem hospeda também bloqueia e libera períodos; para os
/// outros, um bloqueio é só uma data ocupada.
class StayCalendarSection extends ConsumerStatefulWidget {
  const StayCalendarSection({super.key, required this.listing, this.today});

  final StayListing listing;

  /// Para testes; padrão é hoje.
  final DateTime? today;

  @override
  ConsumerState<StayCalendarSection> createState() => _StayCalendarSectionState();
}

class _StayCalendarSectionState extends ConsumerState<StayCalendarSection> {
  bool _busy = false;

  Future<void> _block() async {
    final l10n = AppLocalizations.of(context)!;
    final today = DateUtils.dateOnly(widget.today ?? DateTime.now());
    final picked = await showDateRangePicker(
      context: context,
      currentDate: today,
      firstDate: today,
      lastDate: stayAddDays(today, stayBookingHorizonDays),
      helpText: l10n.stayBlockHelp,
      saveText: l10n.stayBlockDates,
    );
    if (picked == null || !mounted) return;
    // A pessoa escolhe a última noite; a API recebe o primeiro dia livre.
    await _change(
      (actions) => actions.block(widget.listing.id, from: picked.start, to: stayAddDays(picked.end, 1)),
      l10n.stayBlockedMsg,
    );
  }

  Future<void> _unblock(StayBlock block) => _change(
        (actions) => actions.unblock(widget.listing.id, block.id),
        AppLocalizations.of(context)!.stayUnblockedMsg,
      );

  Future<void> _change(Future<StayListing> Function(StaysActions actions) action, String done) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      await action(ref.read(staysActionsProvider));
      if (mounted) showSuccessSnackBar(context, done);
    } catch (e) {
      if (!mounted) return;
      final conflict = e is ApiException && e.statusCode == 409;
      showErrorSnackBar(context, conflict ? l10n.stayBlockConflict : (e is ApiException ? e.userMessage : l10n.stayActionError));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final listing = widget.listing;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahEyebrow(l10n.stayBooked),
        const SizedBox(height: ArahSpace.sm),
        if (listing.booked.isEmpty) Text(l10n.stayNoBooked, style: context.type.bodySm),
        for (final range in listing.booked)
          if (listing.blockOf(range) case final block?)
            _BlockRow(block: block, onFree: _busy ? null : () => _unblock(block))
          else
            StayReviewRow(
              symbol: 'calendar_month',
              label: stayRange(context, range.checkIn, range.checkOut),
              value: stayNightsText(l10n, stayNightsBetween(range.checkIn, range.checkOut)),
            ),
        if (listing.isHost) ...[
          const SizedBox(height: ArahSpace.sm),
          ArahButton(
            label: l10n.stayBlockDates,
            symbol: 'block',
            kind: ArahButtonKind.secondary,
            size: ArahButtonSize.sm,
            expand: true,
            loading: _busy,
            onPressed: _busy ? null : _block,
          ),
        ],
      ],
    );
  }
}

/// Um período bloqueado, da primeira à última noite, com "Liberar".
class _BlockRow extends StatelessWidget {
  const _BlockRow({required this.block, required this.onFree});

  final StayBlock block;
  final VoidCallback? onFree;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final nights = stayNightsBetween(block.from, block.to);
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: ArahSpace.xs),
      child: Row(
        children: [
          ArahMaterialSymbol('block', size: 20, color: context.appColors.onSurfaceVariant),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  nights == 1 ? stayDay(context, block.from) : stayRange(context, block.from, block.lastNight),
                  style: context.type.body,
                ),
                Text('${l10n.stayBlocked} · ${stayNightsText(l10n, nights)}', style: context.type.caption),
              ],
            ),
          ),
          const SizedBox(width: ArahSpace.sm),
          ArahButton(label: l10n.stayUnblock, kind: ArahButtonKind.ghost, size: ArahButtonSize.sm, onPressed: onFree),
        ],
      ),
    );
  }
}
