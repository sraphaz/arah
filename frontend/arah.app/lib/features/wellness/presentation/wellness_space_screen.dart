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

/// Detalhe de um espaço com a agenda dos próximos 30 dias (todos os serviços marcados ali), agrupada
/// por dia. "Agendar" abre a jornada com o horário escolhido.
class WellnessSpaceScreen extends ConsumerWidget {
  const WellnessSpaceScreen({super.key, required this.spaceId});

  final String spaceId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final async = ref.watch(wellnessSpaceProvider(spaceId));
    return async.when(
      loading: () => ArahPage(title: l10n.serviceWellness, body: const Center(child: CircularProgressIndicator())),
      error: (e, _) => ArahPage(
        title: l10n.serviceWellness,
        body: ArahPageMessage(
          child: ArahErrorState(
            message: e is ApiException ? e.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(wellnessSpaceProvider(spaceId)),
          ),
        ),
      ),
      data: (space) {
        final days = <DateTime, List<WellnessSession>>{};
        for (final s in space.agenda) {
          days.putIfAbsent(DateTime(s.startsAt.year, s.startsAt.month, s.startsAt.day), () => []).add(s);
        }
        return ArahPage(
          title: space.name,
          actions: [
            if (space.isOwner)
              IconButton(
                tooltip: l10n.wellnessEditSpace,
                icon: ArahMaterialSymbol('edit', size: 22, color: context.appColors.onSurface),
                onPressed: () => showWellnessSpaceSheet(context, territoryId: territoryId, space: space),
              ),
          ],
          body: ArahPageList(
            onRefresh: () async => ref.invalidate(wellnessSpaceProvider(spaceId)),
            gap: ArahSpace.md,
            children: [
              WellnessSpaceCard(space: space, gallery: true),
              if (space.isOwner && space.pendingRequests > 0) _SpaceRequests(space: space),
              if (space.description.isNotEmpty) Text(space.description, style: context.type.body),
              Row(
                children: [
                  ArahAvatar(name: space.ownerName.isEmpty ? '?' : space.ownerName, size: 32, resident: true),
                  const SizedBox(width: ArahSpace.sm),
                  Expanded(child: Text(l10n.wellnessSpaceBy(space.ownerName), style: context.type.bodySm)),
                ],
              ),
              if (space.isOwner || space.openToProviders)
                ArahButton(
                  label: l10n.wellnessOfferHere,
                  symbol: 'add',
                  kind: ArahButtonKind.secondary,
                  expand: true,
                  onPressed: () async {
                    final created = await showWellnessOfferingSheet(context, territoryId: territoryId, spaceId: space.id);
                    if (created != null && context.mounted) context.push('/wellness/offerings/${created.id}');
                  },
                ),
              ArahEyebrow(l10n.wellnessAgenda),
              if (space.agenda.isEmpty)
                ArahEmptyState(symbol: 'calendar_month', title: l10n.wellnessNoSlotsSpace, description: l10n.wellnessNoSlotsSpaceHint),
              for (final entry in days.entries) ...[
                Text(wellnessDayTitle(context, entry.key), style: context.type.cardTitle),
                for (final s in entry.value)
                  WellnessSessionTile(
                    session: s,
                    onTap: () => context.push('/wellness/offerings/${s.offeringId}'),
                    onBook: () => bookFromSessions(context, ref,
                        territoryId: territoryId, placeName: space.name, sessions: space.agenda, sessionId: s.id),
                  ),
              ],
            ],
          ),
        );
      },
    );
  }
}

/// Para quem cuida do espaço: profissionais pedindo para atender ali (aceitar ou recusar).
class _SpaceRequests extends ConsumerStatefulWidget {
  const _SpaceRequests({required this.space});

  final WellnessSpace space;

  @override
  ConsumerState<_SpaceRequests> createState() => _SpaceRequestsState();
}

class _SpaceRequestsState extends ConsumerState<_SpaceRequests> {
  String? _busy;

  Future<void> _decide(WellnessOffering offering, bool approve) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = offering.id);
    try {
      await ref.read(wellnessActionsProvider).decideSpaceRequest(widget.space.id, offering, approve: approve);
      if (mounted) showSuccessSnackBar(context, approve ? l10n.wellnessRequestApproved : l10n.wellnessRequestRejected);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.wellnessActionError);
    } finally {
      if (mounted) setState(() => _busy = null);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(wellnessSpaceRequestsProvider(widget.space.id));
    final notifier = ref.read(wellnessSpaceRequestsProvider(widget.space.id).notifier);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahEyebrow(l10n.wellnessSpaceRequests),
        const SizedBox(height: ArahSpace.sm),
        if (state.items.isEmpty && state.isLoading)
          const Center(child: CircularProgressIndicator())
        else if (state.items.isEmpty && state.error != null)
          Text(state.error is ApiException ? (state.error as ApiException).userMessage : l10n.errorLoad, style: context.type.bodySm)
        else
          Column(
            children: [
              for (final o in state.items)
                Padding(
                  padding: const EdgeInsets.only(bottom: ArahSpace.sm),
                  child: ArahCard(
                    padding: const EdgeInsets.all(ArahSpace.md),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        Text(o.providerName, style: context.type.cardTitle),
                        Text('${o.title} · ${wellnessDuration(o.durationMinutes)}', style: context.type.caption),
                        const SizedBox(height: ArahSpace.sm),
                        Row(
                          mainAxisAlignment: MainAxisAlignment.end,
                          children: [
                            ArahButton(
                              label: l10n.wellnessReject,
                              kind: ArahButtonKind.ghost,
                              size: ArahButtonSize.sm,
                              onPressed: _busy == null ? () => _decide(o, false) : null,
                            ),
                            const SizedBox(width: ArahSpace.xs),
                            ArahButton(
                              label: l10n.wellnessAccept,
                              symbol: 'check',
                              size: ArahButtonSize.sm,
                              loading: _busy == o.id,
                              onPressed: _busy == null ? () => _decide(o, true) : null,
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ),
              ...wellnessPagedFooter(context, state, notifier.loadMore),
            ],
          ),
      ],
    );
  }
}
