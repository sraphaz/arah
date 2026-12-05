import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_journey_shell.dart';
import '../../../core/widgets/arah_pix_pay.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wellness.dart';
import 'wellness_providers.dart';
import 'wellness_widgets.dart';

/// Abre a jornada de agendamento (tela cheia) a partir da agenda de um espaço ou dos horários de um
/// serviço. Devolve o agendamento confirmado (ou esperando o Pix), ou null.
Future<WellnessBooking?> openWellnessBookJourney(
  BuildContext context, {
  required String territoryId,
  required String placeName,
  required List<WellnessSession> sessions,
  String? initialSessionId,
}) {
  return Navigator.of(context).push<WellnessBooking>(
    MaterialPageRoute(
      fullscreenDialog: true,
      builder: (_) => WellnessBookJourney(
        territoryId: territoryId,
        placeName: placeName,
        sessions: sessions,
        initialSessionId: initialSessionId,
      ),
    ),
  );
}

/// Agendamento como o `WellnessJourney` do handoff: escolha o serviço e o horário, confirme. Pago pelo
/// app, um terceiro passo mostra o Pix e o "Já paguei" (a vaga fica guardada enquanto isso).
class WellnessBookJourney extends ConsumerStatefulWidget {
  const WellnessBookJourney({
    super.key,
    required this.territoryId,
    required this.placeName,
    required this.sessions,
    this.initialSessionId,
    this.initialBooking,
  });

  final String territoryId;
  final String placeName;
  final List<WellnessSession> sessions;
  final String? initialSessionId;

  /// Retomar o pagamento de uma vaga já guardada (abre direto no Pix).
  final WellnessBooking? initialBooking;

  @override
  ConsumerState<WellnessBookJourney> createState() => _WellnessBookJourneyState();
}

class _WellnessBookJourneyState extends ConsumerState<WellnessBookJourney> {
  late final List<WellnessSession> _open = widget.sessions.where((s) => s.canBook).toList();
  late String? _offeringId = _initialSession?.offeringId ?? (_open.isEmpty ? null : _open.first.offeringId);
  late String? _sessionId = _initialSession?.id ?? _slotsFor(_offeringId).firstOrNull?.id;
  late int _step = widget.initialBooking == null ? 0 : 2;
  late WellnessBooking? _booking = widget.initialBooking;
  bool _busy = false;

  WellnessSession? get _initialSession =>
      widget.initialSessionId == null ? null : _open.where((s) => s.id == widget.initialSessionId).firstOrNull;

  List<WellnessSession> _slotsFor(String? offeringId) => _open.where((s) => s.offeringId == offeringId).toList();

  WellnessSession? get _session => _open.where((s) => s.id == _sessionId).firstOrNull;

  /// Um serviço por id, na ordem em que aparece na agenda.
  List<WellnessSession> get _services {
    final seen = <String>{};
    return _open.where((s) => seen.add(s.offeringId)).toList();
  }

  Future<void> _confirm() async {
    final session = _session;
    if (session == null) return;
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      final booking = await ref.read(wellnessActionsProvider).book(widget.territoryId, session);
      if (!mounted) return;
      if (booking.isAwaitingPayment) {
        setState(() {
          _booking = booking;
          _busy = false;
          _step = 2;
        });
        return;
      }
      showSuccessSnackBar(context, l10n.wellnessBookedMsg);
      Navigator.of(context).pop(booking);
    } catch (e) {
      if (!mounted) return;
      setState(() => _busy = false);
      showErrorSnackBar(context, _message(l10n, e));
    }
  }

  Future<void> _paid() async {
    final booking = _booking;
    if (booking == null) return;
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      final confirmed = await ref.read(wellnessActionsProvider).confirmPayment(widget.territoryId, booking);
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.wellnessBookedMsg);
      Navigator.of(context).pop(confirmed);
    } catch (e) {
      if (!mounted) return;
      setState(() => _busy = false);
      final pending = e is ApiException && e.statusCode == 409;
      showErrorSnackBar(context, pending ? l10n.wellnessPixPending : _message(l10n, e));
    }
  }

  Future<void> _copy() async {
    final code = _booking?.pixCode;
    if (code == null) return;
    await Clipboard.setData(ClipboardData(text: code));
    if (mounted) showSuccessSnackBar(context, AppLocalizations.of(context)!.pixCodeCopied);
  }

  String _message(AppLocalizations l10n, Object e) {
    if (e is ApiException && e.statusCode == 409) return l10n.wellnessBookConflict;
    if (e is ApiException && e.statusCode == 403) return l10n.wellnessBookForbidden;
    return e is ApiException ? e.userMessage : l10n.wellnessActionError;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final session = _session;
    final inApp = (session?.paymentMode ?? _booking?.paymentMode) == WellnessPaymentMode.inApp;
    final totalSteps = inApp ? 3 : 2;

    final (String label, VoidCallback? action) = switch (_step) {
      0 => (l10n.continueButton, session == null ? null : () => setState(() => _step = 1)),
      1 => (
          inApp ? l10n.wellnessPayWithPix(wellnessPrice(context, session?.priceCents ?? 0)) : l10n.wellnessConfirmBooking,
          session == null ? null : _confirm,
        ),
      _ => (l10n.wellnessIPaid, _paid),
    };

    return PopScope(
      canPop: !_busy,
      child: ArahJourneyShell(
        title: l10n.wellnessJourneyTitle,
        currentStep: _step,
        totalSteps: totalSteps,
        onClose: () {
          if (!_busy) Navigator.of(context).pop(_booking);
        },
        // Depois de guardar a vaga não volta: o Pix já foi gerado.
        onBack: _step == 1 && !_busy ? () => setState(() => _step = 0) : null,
        primaryActionLabel: label,
        primaryEnabled: !_busy && action != null,
        primaryLoading: _busy,
        onPrimaryAction: _busy ? null : action,
        secondaryActionLabel: _step == 2 && _booking?.pixCode != null ? l10n.pixCopyCode : null,
        onSecondaryAction: _step == 2 ? _copy : null,
        child: switch (_step) {
          0 => _chooseStep(context, l10n),
          1 => _reviewStep(context, l10n, session),
          _ => _payStep(context, l10n),
        },
      ),
    );
  }

  Widget _chooseStep(BuildContext context, AppLocalizations l10n) {
    if (_open.isEmpty) {
      return Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.wellnessChooseService, style: context.type.title),
          const SizedBox(height: ArahSpace.lg),
          ArahNotice(symbol: 'calendar_month', tone: ArahTone.alert, child: Text(l10n.wellnessNoOpenSlots, style: context.type.bodySm)),
        ],
      );
    }
    final slots = _slotsFor(_offeringId);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.wellnessChooseService, style: context.type.title),
        const SizedBox(height: ArahSpace.xxs),
        Text(widget.placeName, style: context.type.caption),
        const SizedBox(height: ArahSpace.lg),
        _PillGrid(
          options: [
            for (final s in _services) (s.offeringId, s.offeringTitle, s.providerName),
          ],
          value: _offeringId,
          onChanged: _busy
              ? null
              : (id) => setState(() {
                    _offeringId = id;
                    _sessionId = _slotsFor(id).firstOrNull?.id;
                  }),
        ),
        const SizedBox(height: ArahSpace.lg),
        ArahEyebrow(l10n.wellnessAvailableTimes),
        const SizedBox(height: ArahSpace.sm),
        _PillGrid(
          options: [
            for (final s in slots) (s.id, wellnessWhen(context, s.startsAt), wellnessSpotsText(l10n, s.spotsLeft)),
          ],
          value: _sessionId,
          onChanged: _busy ? null : (id) => setState(() => _sessionId = id),
        ),
      ],
    );
  }

  Widget _reviewStep(BuildContext context, AppLocalizations l10n, WellnessSession? session) {
    if (session == null) return const SizedBox.shrink();
    final settings = ref.watch(wellnessSettingsProvider).valueOrNull;
    final inApp = session.paymentMode == WellnessPaymentMode.inApp;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.wellnessConfirmTitle, style: context.type.title),
        const SizedBox(height: ArahSpace.lg),
        ArahCard(
          padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
          child: Column(
            children: [
              WellnessReviewRow(symbol: 'self_improvement', label: l10n.wellnessService, value: session.offeringTitle),
              WellnessReviewRow(symbol: 'person', label: l10n.wellnessProfessional, value: session.providerName),
              WellnessReviewRow(symbol: 'spa', label: l10n.wellnessPlace, value: session.spaceName ?? l10n.wellnessPlaceToArrange),
              WellnessReviewRow(symbol: 'schedule', label: l10n.wellnessTime, value: wellnessWhen(context, session.startsAt)),
              WellnessReviewRow(
                symbol: 'payments',
                label: l10n.wellnessValue,
                value: wellnessPriceLabel(context, l10n, session.priceCents, session.paymentMode),
                accent: true,
              ),
            ],
          ),
        ),
        const SizedBox(height: ArahSpace.md),
        ArahNotice(
          symbol: 'event_available',
          tone: ArahTone.water,
          child: Text(
            switch (session.paymentMode) {
              WellnessPaymentMode.inApp => l10n.wellnessInAppNotice('${settings?.paymentHoldMinutes ?? 15}'),
              WellnessPaymentMode.direct => l10n.wellnessDirectNotice(session.providerName),
              WellnessPaymentMode.free => l10n.wellnessFreeNotice,
            },
            style: context.type.bodySm,
          ),
        ),
        if (inApp) ...[
          const SizedBox(height: ArahSpace.sm),
          Text(l10n.wellnessRefundPolicyHint, style: context.type.caption),
        ],
      ],
    );
  }

  Widget _payStep(BuildContext context, AppLocalizations l10n) {
    final booking = _booking;
    if (booking == null) return const SizedBox.shrink();
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.wellnessPayTitle, style: context.type.title),
        const SizedBox(height: ArahSpace.xxs),
        Text('${booking.offeringTitle} · ${wellnessWhen(context, booking.startsAt)}', style: context.type.caption),
        const SizedBox(height: ArahSpace.lg),
        ArahPixPay(
          bannerLabel: l10n.checkoutPayPix,
          pixCode: booking.pixCode,
          unavailableLabel: l10n.pixCodeUnavailable,
          amountLabel: wellnessPrice(context, booking.priceCents),
        ),
        const SizedBox(height: ArahSpace.md),
        if (booking.holdExpiresAt != null)
          ArahNotice(
            symbol: 'schedule',
            tone: ArahTone.alert,
            child: Text(l10n.wellnessHoldUntil(wellnessTime(context, booking.holdExpiresAt!)), style: context.type.bodySm),
          ),
      ],
    );
  }
}

/// Grade de pílulas em duas colunas (o `PillSelect` do handoff), com uma linha de apoio.
class _PillGrid extends StatelessWidget {
  const _PillGrid({required this.options, required this.value, required this.onChanged});

  final List<(String, String, String)> options;
  final String? value;
  final ValueChanged<String>? onChanged;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return LayoutBuilder(
      builder: (context, constraints) {
        final width = (constraints.maxWidth - ArahSpace.sm) / 2;
        return Wrap(
          spacing: ArahSpace.sm,
          runSpacing: ArahSpace.sm,
          children: [
            for (final (id, title, hint) in options)
              SizedBox(
                width: width,
                child: Semantics(
                  button: true,
                  selected: id == value,
                  child: ArahCard(
                    onTap: onChanged == null ? null : () => onChanged!(id),
                    tone: id == value ? ArahCardTone.hi : ArahCardTone.base,
                    padding: const EdgeInsets.symmetric(horizontal: ArahSpace.md, vertical: ArahSpace.sm),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          title,
                          style: context.type.cardTitle.copyWith(color: id == value ? colors.primary : colors.onSurface),
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                        ),
                        if (hint.isNotEmpty) Text(hint, style: context.type.caption, maxLines: 1, overflow: TextOverflow.ellipsis),
                      ],
                    ),
                  ),
                ),
              ),
          ],
        );
      },
    );
  }
}
