import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';
import '../data/stay.dart';
import 'stay_request_journey.dart' show stayAddDays, stayBookingHorizonDays;
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// "13/06 – 16/06 · 2 pessoas · Wi-Fi", só com o que a pessoa escolheu.
String staySearchText(BuildContext context, AppLocalizations l10n, StaySearch search) {
  final day = DateFormat.Md(Localizations.localeOf(context).toLanguageTag());
  final (checkIn, checkOut) = (search.checkIn, search.checkOut);
  return [
    if (checkIn != null && checkOut != null) '${day.format(checkIn)} – ${day.format(checkOut)}',
    search.guests == 1 ? l10n.staySearchPerson : l10n.staySearchPeople('${search.guests}'),
    for (final amenity in StayAmenity.values)
      if (search.amenities.contains(amenity)) stayAmenityLabel(l10n, amenity),
  ].join(' · ');
}

/// A busca de Explorar, na lista e no mapa: datas, pessoas e comodidades, com um toque para limpar.
class StaySearchBar extends ConsumerWidget {
  const StaySearchBar({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final search = ref.watch(staySearchProvider);
    final active = search != noStaySearch;
    return ArahCard(
      onTap: () => showStaySearchSheet(context),
      padding: const EdgeInsets.only(left: ArahSpace.lg, right: ArahSpace.xs),
      child: SizedBox(
        height: 48,
        child: Row(
          children: [
            ArahMaterialSymbol('search', size: 20, color: active ? context.appColors.primary : context.appColors.onSurfaceVariant),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: Text(
                active ? staySearchText(context, l10n, search) : l10n.staySearchCta,
                style: context.type.body,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
              ),
            ),
            if (active)
              IconButton(
                tooltip: l10n.staySearchClear,
                onPressed: () => ref.read(staySearchProvider.notifier).state = noStaySearch,
                icon: ArahMaterialSymbol('close', size: 20, color: context.appColors.onSurfaceVariant),
              ),
          ],
        ),
      ),
    );
  }
}

Future<void> showStaySearchSheet(BuildContext context, {DateTime? today}) => showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => StaySearchSheet(today: today),
    );

class StaySearchSheet extends ConsumerStatefulWidget {
  const StaySearchSheet({super.key, this.today});

  /// Para testes; padrão é hoje.
  final DateTime? today;

  @override
  ConsumerState<StaySearchSheet> createState() => _StaySearchSheetState();
}

class _StaySearchSheetState extends ConsumerState<StaySearchSheet> {
  late StaySearch _search = ref.read(staySearchProvider);

  /// O período escolhido não tem de 1 a 60 noites.
  bool _badDates = false;

  Future<void> _pickDates() async {
    final l10n = AppLocalizations.of(context)!;
    final today = DateUtils.dateOnly(widget.today ?? DateTime.now());
    final (checkIn, checkOut) = (_search.checkIn, _search.checkOut);
    final picked = await showDateRangePicker(
      context: context,
      currentDate: today,
      firstDate: today,
      lastDate: stayAddDays(today, stayBookingHorizonDays),
      initialDateRange: checkIn == null || checkOut == null || checkIn.isBefore(today)
          ? null
          : DateTimeRange(start: checkIn, end: checkOut),
      helpText: l10n.staySearchDatesHelp,
      saveText: l10n.staySearchDates,
    );
    if (picked == null || !mounted) return;
    final nights = stayNightsBetween(picked.start, picked.end);
    setState(() {
      _badDates = nights < 1 || nights > 60;
      if (!_badDates) _search = _search.withDates(picked.start, picked.end);
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (checkIn, checkOut) = (_search.checkIn, _search.checkOut);
    return SafeArea(
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(ArahSpace.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(l10n.stayJourneyWhen, style: context.type.title),
            const SizedBox(height: ArahSpace.md),
            ArahCard(
              onTap: _pickDates,
              padding: const EdgeInsets.all(ArahSpace.lg),
              child: Row(
                children: [
                  const ArahIconTile(symbol: 'calendar_month', tone: ArahTone.event),
                  const SizedBox(width: ArahSpace.md),
                  Expanded(
                    child: Text(
                      checkIn == null || checkOut == null ? l10n.staySearchAnyDates : stayRange(context, checkIn, checkOut),
                      style: context.type.cardTitle,
                    ),
                  ),
                  Text(l10n.stayChangeDate, style: context.type.caption),
                ],
              ),
            ),
            if (_badDates) ...[
              const SizedBox(height: ArahSpace.xs),
              Text(l10n.staySearchBadDates, style: context.type.caption),
            ],
            const SizedBox(height: ArahSpace.md),
            StayCounter(
              label: l10n.stayGuests,
              value: _search.guests,
              min: 1,
              max: 30,
              onChanged: (v) => setState(() => _search = _search.withGuests(v)),
              decreaseLabel: l10n.stayFewerGuests,
              increaseLabel: l10n.stayMoreGuests,
            ),
            const SizedBox(height: ArahSpace.md),
            Text(l10n.stayAmenitiesSearch, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.xs),
            StayAmenityPicker(
              selected: _search.amenities,
              onChanged: (wanted) => setState(() => _search = _search.withAmenities(wanted)),
            ),
            const SizedBox(height: ArahSpace.lg),
            ArahButton(
              label: l10n.staySearchApply,
              symbol: 'search',
              expand: true,
              // Com datas que não valem, buscar usaria as anteriores sem a pessoa perceber.
              onPressed: _badDates
                  ? null
                  : () {
                      // O provider avisa pela identidade: sem comparar, marcar e desmarcar recarregaria a lista.
                      if (_search != ref.read(staySearchProvider)) ref.read(staySearchProvider.notifier).state = _search;
                      Navigator.of(context).pop();
                    },
            ),
          ],
        ),
      ),
    );
  }
}
