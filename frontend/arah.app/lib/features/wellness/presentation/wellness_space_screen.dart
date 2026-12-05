import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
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
              WellnessSpaceCard(space: space),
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
