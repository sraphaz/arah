import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wellness.dart';
import 'wellness_forms.dart';
import 'wellness_providers.dart';
import 'wellness_screen.dart';
import 'wellness_widgets.dart';

/// Detalhe de um serviço: quem atende, onde, preço, público, política de cancelamento e os próximos
/// horários. Para o profissional: abrir horário, ver quem agendou e cancelar um horário.
class WellnessOfferingScreen extends ConsumerWidget {
  const WellnessOfferingScreen({super.key, required this.offeringId});

  final String offeringId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final async = ref.watch(wellnessOfferingProvider(offeringId));
    return async.when(
      loading: () => ArahPage(title: l10n.serviceWellness, body: const Center(child: CircularProgressIndicator())),
      error: (e, _) => ArahPage(
        title: l10n.serviceWellness,
        body: ArahPageMessage(
          child: ArahErrorState(
            message: e is ApiException ? e.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(wellnessOfferingProvider(offeringId)),
          ),
        ),
      ),
      data: (o) => ArahPage(
        title: o.title,
        actions: [
          if (o.isProvider)
            IconButton(
              tooltip: l10n.wellnessEditService,
              icon: ArahMaterialSymbol('edit', size: 22, color: context.appColors.onSurface),
              onPressed: () => showWellnessOfferingSheet(context, territoryId: territoryId, offering: o),
            ),
        ],
        body: ArahPageList(
          onRefresh: () async => ref.invalidate(wellnessOfferingProvider(offeringId)),
          gap: ArahSpace.md,
          children: [
            WellnessOfferingCard(offering: o),
            if (o.description.isNotEmpty) Text(o.description, style: context.type.body),
            ArahCard(
              padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
              child: Column(
                children: [
                  WellnessReviewRow(symbol: 'spa', label: l10n.wellnessPlace, value: o.spaceName ?? l10n.wellnessPlaceToArrange),
                  WellnessReviewRow(
                    symbol: 'groups',
                    label: wellnessFormatLabel(l10n, o.format),
                    value: o.format == WellnessFormat.group ? wellnessSpotsText(l10n, o.capacity) : wellnessDuration(o.durationMinutes),
                  ),
                  WellnessReviewRow(symbol: 'public', label: l10n.wellnessWhoCanBook, value: wellnessAudienceLabel(l10n, o.audience)),
                  WellnessReviewRow(symbol: 'payments', label: wellnessPaymentModeLabel(l10n, o.paymentMode),
                      value: wellnessPriceLabel(context, l10n, o.priceCents, o.paymentMode), accent: true),
                  if (o.paymentMode == WellnessPaymentMode.inApp)
                    WellnessReviewRow(
                      symbol: 'event_available',
                      label: l10n.wellnessCancellation,
                      value: o.cancellationHours == 0 ? l10n.wellnessCancelAnytime : l10n.wellnessCancelUntil('${o.cancellationHours}'),
                    ),
                ],
              ),
            ),
            if (o.isProvider)
              ArahButton(
                label: l10n.wellnessOpenSlot,
                symbol: 'add',
                expand: true,
                onPressed: o.isActive ? () => showWellnessSessionSheet(context, territoryId: territoryId, offering: o) : null,
              ),
            ArahEyebrow(l10n.wellnessNextSlots),
            if (o.sessions.isEmpty)
              ArahEmptyState(
                symbol: 'calendar_month',
                title: l10n.wellnessNoSlots,
                description: o.isProvider ? l10n.wellnessNoSlotsProviderHint : null,
              ),
            for (final s in o.sessions)
              WellnessSessionTile(
                session: s,
                showOffering: false,
                trailing: o.isProvider && !s.isCancelled ? _ProviderSessionActions(territoryId: territoryId, session: s) : null,
                onBook: () => bookFromSessions(context, ref,
                    territoryId: territoryId, placeName: o.spaceName ?? o.providerName, sessions: o.sessions, sessionId: s.id),
              ),
            if (o.isProvider)
              ArahButton(
                label: l10n.wellnessReceivables,
                symbol: 'account_balance_wallet',
                kind: ArahButtonKind.ghost,
                onPressed: () => context.push('/wellness/provider'),
              ),
          ],
        ),
      ),
    );
  }
}

/// Para quem atende: ver quem agendou e cancelar o horário (com reembolso para todos).
class _ProviderSessionActions extends ConsumerWidget {
  const _ProviderSessionActions({required this.territoryId, required this.session});

  final String territoryId;
  final WellnessSession session;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    return PopupMenuButton<String>(
      tooltip: l10n.wellnessSlotActions,
      icon: ArahMaterialSymbol('tune', size: 20, color: context.appColors.onSurfaceVariant),
      onSelected: (action) async {
        if (action == 'people') {
          await showModalBottomSheet<void>(
            context: context,
            useSafeArea: true,
            builder: (_) => _SessionPeopleSheet(session: session),
          );
          return;
        }
        final ok = await showDialog<bool>(
          context: context,
          builder: (ctx) => AlertDialog(
            title: Text(l10n.wellnessCancelSlotTitle),
            content: Text(l10n.wellnessCancelSlotBody),
            actions: [
              TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.wellnessKeep)),
              TextButton(onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.wellnessCancelConfirm)),
            ],
          ),
        );
        if (ok != true || !context.mounted) return;
        try {
          await ref.read(wellnessActionsProvider).cancelSession(territoryId, session);
          if (context.mounted) showSuccessSnackBar(context, l10n.wellnessSlotCancelled);
        } catch (e) {
          if (context.mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.wellnessActionError);
        }
      },
      itemBuilder: (_) => [
        PopupMenuItem(value: 'people', child: Text(l10n.wellnessWhoBooked)),
        PopupMenuItem(value: 'cancel', child: Text(l10n.wellnessCancelSlot)),
      ],
    );
  }
}

class _SessionPeopleSheet extends ConsumerWidget {
  const _SessionPeopleSheet({required this.session});

  final WellnessSession session;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(wellnessSessionBookingsProvider(session.id));
    return Padding(
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.wellnessWhoBooked, style: context.type.title),
          Text(wellnessWhen(context, session.startsAt), style: context.type.caption),
          const SizedBox(height: ArahSpace.md),
          async.when(
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (e, _) => Text(e is ApiException ? e.userMessage : l10n.errorLoad, style: context.type.bodySm),
            data: (people) => people.isEmpty
                ? Text(l10n.wellnessNobodyYet, style: context.type.bodySm)
                : Column(
                    children: [
                      for (final b in people)
                        Padding(
                          padding: const EdgeInsets.symmetric(vertical: ArahSpace.xs),
                          child: Row(
                            children: [
                              ArahAvatar(name: b.participantName.isEmpty ? '?' : b.participantName, size: 32),
                              const SizedBox(width: ArahSpace.sm),
                              Expanded(child: Text(b.participantName, style: context.type.body)),
                              ArahBadge(wellnessBookingStatus(l10n, b).$1, tone: wellnessBookingStatus(l10n, b).$2),
                            ],
                          ),
                        ),
                    ],
                  ),
          ),
        ],
      ),
    );
  }
}
