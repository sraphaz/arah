import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/widgets/arah_journey_shell.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/stay.dart';
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// Abre a jornada de reserva (tela cheia). Devolve o pedido criado, ou null.
Future<StayRequest?> openStayRequestJourney(BuildContext context, StayListing listing) {
  return Navigator.of(context).push<StayRequest>(
    MaterialPageRoute(fullscreenDialog: true, builder: (_) => StayRequestJourney(listing: listing)),
  );
}

<<<<<<< HEAD
/// Primeira data livre a partir de amanhã que comporta [nights] noites.
DateTime firstFreeCheckIn(StayListing listing, DateTime today, int nights) {
  var day = DateTime(today.year, today.month, today.day).add(const Duration(days: 1));
  for (var i = 0; i < 365; i++) {
    if (listing.isFree(day, day.add(Duration(days: nights)))) return day;
    day = day.add(const Duration(days: 1));
  }
  return day;
=======
/// Até quantos dias à frente dá para escolher a entrada (o mesmo limite do calendário).
const stayBookingHorizonDays = 364;

/// Soma dias de calendário (não horas): no horário de verão, meia-noite + 24h pode cair no mesmo dia.
DateTime stayAddDays(DateTime day, int days) => DateTime(day.year, day.month, day.day + days);

/// Primeira data livre a partir de amanhã que comporta [nights] noites, dentro do horizonte do
/// calendário. Null quando não há nenhuma.
DateTime? firstFreeCheckIn(StayListing listing, DateTime today, int nights) {
  for (var i = 1; i <= stayBookingHorizonDays; i++) {
    final day = stayAddDays(today, i);
    if (listing.isFree(day, stayAddDays(day, nights))) return day;
  }
  return null;
>>>>>>> origin/main
}

/// Reserva em três passos, como o `ReservaJourney` do handoff: quando, quantas pessoas e revisão.
/// Nesta entrega o pedido vai para quem hospeda aprovar; o pagamento é combinado direto com ela.
class StayRequestJourney extends ConsumerStatefulWidget {
  const StayRequestJourney({super.key, required this.listing, this.today});

  final StayListing listing;

  /// Para testes; padrão é hoje.
  final DateTime? today;

  @override
  ConsumerState<StayRequestJourney> createState() => _StayRequestJourneyState();
}

class _StayRequestJourneyState extends ConsumerState<StayRequestJourney> {
  int _step = 0;
  late int _nights = widget.listing.minNights;
<<<<<<< HEAD
  late DateTime _checkIn = firstFreeCheckIn(widget.listing, widget.today ?? DateTime.now(), _nights);
=======
  late final DateTime? _firstFree = firstFreeCheckIn(widget.listing, widget.today ?? DateTime.now(), _nights);
  late DateTime _checkIn = _firstFree ?? stayAddDays(widget.today ?? DateTime.now(), 1);
>>>>>>> origin/main
  int _guests = 1;
  final _message = TextEditingController();
  bool _sending = false;

<<<<<<< HEAD
  DateTime get _checkOut => _checkIn.add(Duration(days: _nights));
  bool get _free => widget.listing.isFree(_checkIn, _checkOut);
=======
  DateTime get _checkOut => stayAddDays(_checkIn, _nights);
  bool get _free => _firstFree != null && widget.listing.isFree(_checkIn, _checkOut);
>>>>>>> origin/main

  @override
  void dispose() {
    _message.dispose();
    super.dispose();
  }

  Future<void> _pickDate() async {
    final today = widget.today ?? DateTime.now();
    final first = DateTime(today.year, today.month, today.day);
    final picked = await showDatePicker(
      context: context,
      initialDate: _checkIn,
      firstDate: first,
<<<<<<< HEAD
      lastDate: first.add(const Duration(days: 364)),
=======
      lastDate: stayAddDays(first, stayBookingHorizonDays),
>>>>>>> origin/main
      // Noites já ocupadas não podem ser o dia de entrada.
      selectableDayPredicate: (day) => !widget.listing.booked.any((b) => b.coversNight(day)),
    );
    if (picked != null && mounted) setState(() => _checkIn = picked);
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      final request = await ref.read(staysActionsProvider).request(
            widget.listing.id,
            checkIn: _checkIn,
            checkOut: _checkOut,
            guests: _guests,
            message: _message.text,
          );
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.stayRequestSent(widget.listing.hostName));
      Navigator.of(context).pop(request);
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      final conflict = e is ApiException && e.statusCode == 409;
      showErrorSnackBar(context, conflict ? l10n.stayRequestConflict : (e is ApiException ? e.userMessage : l10n.stayActionError));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final listing = widget.listing;
    final total = listing.nightlyPriceCents * _nights;
    return PopScope(
      canPop: !_sending,
      child: ArahJourneyShell(
        title: l10n.stayJourneyTitle,
        currentStep: _step,
        totalSteps: 3,
        onClose: () {
          if (!_sending) Navigator.of(context).pop();
        },
        onBack: _step > 0 && !_sending ? () => setState(() => _step -= 1) : null,
        primaryActionLabel: _step < 2 ? l10n.continueButton : l10n.stayJourneySend,
        primaryEnabled: !_sending && (_step != 0 || _free),
        primaryLoading: _sending,
        onPrimaryAction: _sending || (_step == 0 && !_free)
            ? null
            : () => _step < 2 ? setState(() => _step += 1) : _send(),
        child: switch (_step) {
          0 => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.stayJourneyWhen, style: context.type.title),
                const SizedBox(height: ArahSpace.xxs),
                Text('${listing.title} · ${listing.hostName}', style: context.type.caption),
                const SizedBox(height: ArahSpace.lg),
<<<<<<< HEAD
=======
                if (_firstFree == null)
                  ArahNotice(
                    symbol: 'calendar_month',
                    tone: ArahTone.alert,
                    child: Text(l10n.stayNoDates, style: context.type.bodySm),
                  )
                else
>>>>>>> origin/main
                ArahCard(
                  onTap: _pickDate,
                  padding: const EdgeInsets.all(ArahSpace.lg),
                  child: Row(
                    children: [
                      const ArahIconTile(symbol: 'calendar_month', tone: ArahTone.event),
                      const SizedBox(width: ArahSpace.md),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(l10n.stayCheckIn, style: context.type.caption),
                            Text(stayDay(context, _checkIn), style: context.type.cardTitle),
                          ],
                        ),
                      ),
                      Text(l10n.stayChangeDate, style: context.type.caption),
                    ],
                  ),
                ),
                const SizedBox(height: ArahSpace.md),
                StayCounter(
                  label: l10n.stayNightsLabel,
                  value: _nights,
                  min: listing.minNights,
                  max: 60,
                  onChanged: (v) => setState(() => _nights = v),
                  decreaseLabel: l10n.stayFewerNights,
                  increaseLabel: l10n.stayMoreNights,
                ),
                const SizedBox(height: ArahSpace.sm),
                Text(l10n.stayCheckOutOn(stayDay(context, _checkOut)), style: context.type.caption),
                if (listing.minNights > 1) Text(l10n.stayMinNights('${listing.minNights}'), style: context.type.caption),
<<<<<<< HEAD
                if (!_free) ...[
=======
                if (!_free && _firstFree != null) ...[
>>>>>>> origin/main
                  const SizedBox(height: ArahSpace.md),
                  ArahNotice(
                    symbol: 'calendar_month',
                    tone: ArahTone.alert,
                    child: Text(l10n.stayDatesTaken, style: context.type.bodySm),
                  ),
                ],
              ],
            ),
          1 => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.stayJourneyWho, style: context.type.title),
                const SizedBox(height: ArahSpace.xxs),
<<<<<<< HEAD
                Text(l10n.stayGuestsUpTo('${listing.maxGuests}'), style: context.type.caption),
=======
                Text(stayGuestsUpToText(l10n, listing.maxGuests), style: context.type.caption),
>>>>>>> origin/main
                const SizedBox(height: ArahSpace.lg),
                StayCounter(
                  label: l10n.stayGuests,
                  value: _guests,
                  min: 1,
                  max: listing.maxGuests,
                  onChanged: (v) => setState(() => _guests = v),
                  decreaseLabel: l10n.stayFewerGuests,
                  increaseLabel: l10n.stayMoreGuests,
                ),
                const SizedBox(height: ArahSpace.md),
                ArahCard(
                  padding: const EdgeInsets.all(ArahSpace.md),
                  child: Row(
                    children: [
                      ArahAvatar(name: listing.hostName.isEmpty ? '?' : listing.hostName, size: 40),
                      const SizedBox(width: ArahSpace.md),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(l10n.stayHostLabel(listing.hostName), style: context.type.cardTitle),
                            Text(l10n.stayVerifiedResident, style: context.type.caption),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: ArahSpace.md),
                TextField(
                  controller: _message,
                  enabled: !_sending,
                  minLines: 2,
                  maxLines: 4,
                  maxLength: 500,
                  textCapitalization: TextCapitalization.sentences,
                  decoration: InputDecoration(labelText: l10n.stayMessageLabel, alignLabelWithHint: true),
                ),
              ],
            ),
          _ => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.stayJourneyReview, style: context.type.title),
                const SizedBox(height: ArahSpace.lg),
                ArahCard(
                  padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
                  child: Column(
                    children: [
                      StayReviewRow(symbol: stayKindSymbol(listing.kind), label: listing.title, value: stayKindLabel(l10n, listing.kind)),
                      StayReviewRow(symbol: 'calendar_month', label: l10n.stayCheckIn, value: stayDay(context, _checkIn)),
                      StayReviewRow(
                        symbol: 'bedtime',
                        label: l10n.stayNightsLabel,
                        value: '$_nights × ${stayPrice(context, listing.nightlyPriceCents)}',
                      ),
                      StayReviewRow(symbol: 'group', label: l10n.stayGuests, value: '$_guests'),
                      Padding(
                        padding: const EdgeInsets.only(top: ArahSpace.sm, bottom: ArahSpace.xs),
                        child: Row(
                          children: [
                            Expanded(child: Text(l10n.stayTotal, style: context.type.cardTitle)),
                            Text(stayPrice(context, total), style: context.type.title.copyWith(color: context.appColors.primary)),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: ArahSpace.md),
                ArahNotice(
                  symbol: 'payments',
                  tone: ArahTone.water,
                  child: Text(l10n.stayPaymentNotice(listing.hostName), style: context.type.bodySm),
                ),
              ],
            ),
        },
      ),
    );
  }
}
