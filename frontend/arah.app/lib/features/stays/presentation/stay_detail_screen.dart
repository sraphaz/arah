import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../safety/presentation/widgets/safety_sheets.dart';
import '../data/stay.dart';
import 'stay_calendar_section.dart';
import 'stay_listing_sheet.dart';
import 'stay_map.dart';
import 'stay_request_journey.dart';
import 'stay_review.dart';
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// Detalhe da hospedagem: tipo, quem hospeda, preço, regras e as datas já ocupadas.
class StayDetailScreen extends ConsumerStatefulWidget {
  const StayDetailScreen({super.key, required this.listingId});

  final String listingId;

  @override
  ConsumerState<StayDetailScreen> createState() => _StayDetailScreenState();
}

class _StayDetailScreenState extends ConsumerState<StayDetailScreen> {
  bool _busy = false;

  Future<void> _toggle(StayListing l) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      // Só o status: não reenvia título, preço etc. de uma cópia que pode estar velha.
      await ref.read(staysActionsProvider).setStatus(l.id, active: !l.isActive);
      if (mounted) showSuccessSnackBar(context, l.isActive ? l10n.stayPausedMsg : l10n.stayResumedMsg);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.stayActionError);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _toggleFavorite(StayListing l) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      await ref.read(staysActionsProvider).setFavorite(l, favorite: !l.isFavorite);
      if (mounted) showSuccessSnackBar(context, l.isFavorite ? l10n.stayUnsavedMsg : l10n.staySavedMsg);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.stayActionError);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  /// A nota vem no detalhe e os comentários à parte: puxar a tela relê os dois.
  Future<void> _refresh() {
    ref.invalidate(stayReviewsProvider(widget.listingId));
    return ref.refresh(stayDetailProvider(widget.listingId).future);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(stayDetailProvider(widget.listingId));
    final body = async.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(stayDetailProvider(widget.listingId)),
        ),
      ),
      data: (l) => ArahPageList(
        onRefresh: _refresh,
        gap: ArahSpace.md,
        children: [
          ArahCard(
            glow: l.isActive,
            padding: EdgeInsets.zero,
            child: ClipRRect(
              borderRadius: BorderRadius.circular(ArahRadius.card),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  StayBanner(
                    kind: l.kind,
                    label: stayKindLabel(l10n, l.kind),
                    height: l.media.isEmpty ? 150 : 240,
                    media: l.media,
                    gallery: true,
                    trailing: l.isActive ? null : Text(l10n.stayPaused, style: context.type.caption),
                  ),
                  Padding(
                    padding: const EdgeInsets.all(ArahSpace.lg),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        Text(l.title, style: context.type.title),
                        const SizedBox(height: ArahSpace.sm),
                        Row(
                          children: [
                            ArahAvatar(name: l.hostName.isEmpty ? '?' : l.hostName, size: 28),
                            const SizedBox(width: ArahSpace.sm),
                            Expanded(
                              child: Text('${l10n.stayHostLabel(l.hostName)} · ${l10n.stayVerifiedResident}', style: context.type.caption),
                            ),
                          ],
                        ),
                        const SizedBox(height: ArahSpace.md),
                        Text.rich(TextSpan(children: [
                          TextSpan(text: stayPrice(context, l.nightlyPriceCents), style: context.type.title),
                          TextSpan(text: ' / ${l10n.stayNight}', style: context.type.caption),
                        ])),
                        StayLongStayPrices(listing: l),
                        const SizedBox(height: ArahSpace.sm),
                        Wrap(
                          spacing: ArahSpace.xs,
                          runSpacing: ArahSpace.xs,
                          children: [
                            ArahBadge(stayGuestsUpToText(l10n, l.maxGuests), tone: ArahTone.water, symbol: 'group'),
                            if (l.instantBook) ArahBadge(l10n.stayInstantBadge, tone: ArahTone.canopy, symbol: 'event_available'),
                            if (l.cleaningFeeCents > 0)
                              ArahBadge(l10n.stayCleaningPlus(stayPrice(context, l.cleaningFeeCents)), tone: ArahTone.alert, symbol: 'auto_awesome'),
                            if (l.minNights > 1) ArahBadge(l10n.stayMinNights('${l.minNights}'), tone: ArahTone.event, symbol: 'bedtime'),
                          ],
                        ),
                        if (stayInstantRulesText(l10n, l) case final rules?) ...[
                          const SizedBox(height: ArahSpace.sm),
                          Text(rules, style: context.type.caption),
                        ],
                        if (l.description.isNotEmpty) ...[
                          const SizedBox(height: ArahSpace.md),
                          Text(l.description, style: context.type.body),
                        ],
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
          if (l.amenities.isNotEmpty) ...[
            ArahEyebrow(l10n.stayAmenitiesTitle),
            Wrap(
              spacing: ArahSpace.xs,
              runSpacing: ArahSpace.xs,
              children: [
                for (final amenity in StayAmenity.values)
                  if (l.amenities.contains(amenity)) ArahBadge(stayAmenityLabel(l10n, amenity), tone: ArahTone.water),
              ],
            ),
          ],
          if (l.houseRules.isNotEmpty) ...[
            ArahEyebrow(l10n.stayRules),
            Text(l.houseRules, style: context.type.body),
          ],
          if (l.rating case final rating?) StayReviewsSection(listingId: l.id, rating: rating),
          StayCalendarSection(listing: l),
          if (l.location case final location?) ...[
            ArahEyebrow(l10n.stayWhere),
            StayLocationMap(location: location),
            Text(
              l.isHost
                  ? l10n.stayRegionHost(stayRadiusText(context, location.radiusMeters))
                  : l10n.stayRegionGuest(stayRadiusText(context, location.radiusMeters)),
              style: context.type.caption,
            ),
          ] else if (l.isHost)
            ArahNotice(symbol: 'map', tone: ArahTone.alert, child: Text(l10n.stayNoPlaceHost, style: context.type.bodySm)),
          if (l.isHost) ...[
            if (l.checkInInstructions != null && l.checkInInstructions!.isNotEmpty) ...[
              ArahEyebrow(l10n.stayInstructionsTitle),
              Text(l.checkInInstructions!, style: context.type.body),
              Text(l10n.stayInstructionsHint, style: context.type.caption),
            ],
            ArahButton(
              label: l10n.stayEdit,
              symbol: 'edit',
              kind: ArahButtonKind.secondary,
              expand: true,
              onPressed: _busy ? null : () => showStayListingSheet(context, territoryId: l.territoryId, listing: l),
            ),
            ArahButton(
              label: l.isActive ? l10n.stayPause : l10n.stayResume,
              kind: ArahButtonKind.ghost,
              size: ArahButtonSize.sm,
              expand: true,
              loading: _busy,
              onPressed: _busy ? null : () => _toggle(l),
            ),
            ArahButton(
              label: l10n.stayRequestsReceived,
              symbol: 'calendar_month',
              kind: ArahButtonKind.ghost,
              size: ArahButtonSize.sm,
              expand: true,
              onPressed: () => context.push('/stays?tab=hosting'),
            ),
          ] else ...[
            ArahNotice(
              symbol: 'payments',
              tone: ArahTone.water,
              child: Text(l10n.stayPaymentNotice(l.hostName), style: context.type.bodySm),
            ),
            ArahButton(
              label: l10n.stayBook,
              symbol: 'calendar_month',
              expand: true,
              onPressed: l.isActive
                  ? () async {
                      final request = await openStayRequestJourney(context, l, search: ref.read(staySearchProvider));
                      if (request != null && context.mounted) context.push('/stays?tab=trips');
                    }
                  : null,
            ),
            ArahButton(
              label: l10n.demandTalk,
              symbol: 'forum',
              kind: ArahButtonKind.secondary,
              size: ArahButtonSize.sm,
              expand: true,
              onPressed: () => openDirectMessage(context, ref, userId: l.hostId, displayName: l.hostName),
            ),
          ],
        ],
      ),
    );
    final loaded = async.valueOrNull;
    return ArahPage(
      title: l10n.serviceHosting,
      actions: [
        if (loaded != null && !loaded.isHost)
          IconButton(
            tooltip: loaded.isFavorite ? l10n.stayUnsave : l10n.staySave,
            icon: ArahMaterialSymbol(
              loaded.isFavorite ? 'bookmark' : 'bookmark_border',
              size: 22,
              fill: loaded.isFavorite ? 1 : 0,
              color: loaded.isFavorite ? context.appColors.primary : context.appColors.onSurfaceVariant,
            ),
            // Se o detalhe não recarregou, o marcador pode estar velho: só volta com a releitura.
            onPressed: _busy || async.hasError ? null : () => _toggleFavorite(loaded),
          ),
        if (loaded != null)
          ContentMoreButton(
            report: ContentReportTarget(kind: 'stay-listing', id: loaded.id, label: l10n.reportStay),
            authorId: loaded.hostId,
            authorName: loaded.hostName,
            onBlocked: () => Navigator.of(context).maybePop(),
          ),
      ],
      body: body,
    );
  }
}
