import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../../media/data/media_item.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/demand.dart';
import 'create_demand_sheet.dart';
import 'demand_filter_sheet.dart';
import 'demand_labels.dart';
import 'demands_providers.dart';

/// Demandas (FASE19): o que os vizinhos estão procurando e os meus pedidos.
class DemandsScreen extends ConsumerStatefulWidget {
  const DemandsScreen({super.key});

  @override
  ConsumerState<DemandsScreen> createState() => _DemandsScreenState();
}

class _DemandsScreenState extends ConsumerState<DemandsScreen> {
  bool _mine = false;

  /// Filtro dos abertos: null = tudo, `Need` = pedidos, `Offer` = ofertas (as abas do handoff).
  String? _direction;

  /// Categoria, valor e prazo escolhidos em "Filtrar"; vale só para os abertos.
  DemandsFilter _filter = noDemandsFilter;

  Future<void> _openFilter() async {
    final chosen = await showDemandFilterSheet(context, current: _filter);
    if (chosen == null || !mounted) return;
    setState(() => _filter = chosen);
  }

  Future<void> _ask(String territoryId) async {
    final created = await showCreateDemandSheet(context, territoryId: territoryId);
    if (created == null || !mounted) return;
    ref.invalidate(demandsListProvider);
    setState(() => _mine = true);
    context.push('/demands/${created.demand.id}');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.serviceDemands,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    final key = (territoryId: territoryId, mine: _mine, direction: _mine ? null : _direction, filter: _mine ? noDemandsFilter : _filter);
    final state = ref.watch(demandsListProvider(key));
    final notifier = ref.read(demandsListProvider(key).notifier);
    final filtered = key.filter != noDemandsFilter;
    // Atualizar falhou com a lista já na tela: avisa e mantém o que estava.
    ref.listen(demandsListProvider(key), (previous, next) {
      if (next.error != null && next.items.isNotEmpty && previous?.error == null && !next.isLoading) {
        showErrorSnackBar(context, l10n.demandRefreshFailed);
      }
    });

    final header = <Widget>[
      Text(l10n.demandsLead, style: context.type.bodySm),
      ArahSegmented<bool>(
        options: [
          (false, l10n.demandsTabOpen, 'campaign', ArahTone.canopy),
          (true, l10n.demandsTabMine, 'person', ArahTone.water),
        ],
        value: _mine,
        onChanged: (v) => setState(() => _mine = v),
      ),
      if (!_mine)
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final (value, label) in [(null, l10n.demandFilterAll), ('Need', l10n.demandFilterNeeds), ('Offer', l10n.demandFilterOffers)])
              ChoiceChip(
                label: Text(label),
                selected: _direction == value,
                onSelected: (_) => setState(() => _direction = value),
              ),
            FilterChip(
              avatar: ArahMaterialSymbol('tune', size: 18, color: context.appColors.primary),
              showCheckmark: false,
              label: Text(filtered ? demandsFilterLabel(context, _filter) : l10n.demandFilterOpen),
              selected: filtered,
              onSelected: (_) => _openFilter(),
            ),
          ],
        ),
      if (isResident)
        ArahButton(
          label: l10n.demandAsk,
          symbol: 'add',
          expand: true,
          onPressed: () => _ask(territoryId),
        )
      else
        ArahNotice(symbol: 'lock', tone: ArahTone.neutral, child: Text(l10n.demandOnlyResidents, style: context.type.bodySm)),
    ];

    final Widget body;
    if (state.isLoading && state.items.isEmpty) {
      body = ArahPageList(children: [...header, const Center(child: CircularProgressIndicator())]);
    } else if (state.error != null && state.items.isEmpty) {
      body = ArahPageList(onRefresh: notifier.refresh, children: [
        ...header,
        ArahErrorState(
          message: state.error is ApiException ? (state.error as ApiException).userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      ]);
    } else {
      body = ArahPageList(
        onRefresh: notifier.refresh,
        gap: ArahSpace.md,
        children: [
          ...header,
          if (state.items.isEmpty)
            ArahEmptyState(
              symbol: 'volunteer_activism',
              title: _mine ? l10n.demandsEmptyMine : (filtered ? l10n.demandsEmptyFiltered : l10n.demandsEmptyOpen),
              description: _mine ? null : (filtered ? l10n.demandsEmptyFilteredHint : l10n.demandsEmptyOpenHint),
            ),
          for (final demand in state.items)
            DemandCard(demand: demand, onTap: () => context.push('/demands/${demand.id}')),
          if (state.loadMoreFailed)
            Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
          if (state.hasMore)
            Center(
              child: ArahButton(
                label: state.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: state.isLoadingMore ? null : notifier.loadMore,
              ),
            ),
        ],
      );
    }

    return ArahPage(title: l10n.serviceDemands, body: body);
  }
}

/// Um pedido na lista: tipo, título, quem pediu, termos e ofertas.
class DemandCard extends StatelessWidget {
  const DemandCard({super.key, required this.demand, this.onTap});

  final Demand demand;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final terms = demandTermsLine(context, demand);
    final (statusText, statusTone) = demandStatusLabel(l10n, demand.status);
    final myOffer = demand.myOfferStatus;
    return ArahCard(
      onTap: onTap,
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // Com foto, a capa ocupa o lugar do ícone.
          if (mediaCoverUrl(demand.media) case final cover?)
            MediaCover(url: cover, size: 56)
          else
            ArahIconTile(
              symbol: demandKindSymbol(demand.kind),
              tone: demand.isService ? ArahTone.water : ArahTone.event,
            ),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(demand.title, style: context.type.cardTitle),
                const SizedBox(height: ArahSpace.xxs),
                Text(
                  [
                    if (!demand.isMine) (demand.direction == 'Need' ? l10n.demandBy(demand.creatorName) : l10n.demandPostedBy(demand.creatorName)),
                    relativeTimeLabel(context, demand.createdAt),
                  ].where((s) => s.isNotEmpty).join(' · '),
                  style: context.type.caption,
                ),
                if (terms.isNotEmpty) ...[
                  const SizedBox(height: ArahSpace.xs),
                  Text(terms, style: context.type.bodySm),
                ],
                const SizedBox(height: ArahSpace.sm),
                Wrap(
                  spacing: ArahSpace.xs,
                  runSpacing: ArahSpace.xs,
                  children: [
                    if (demand.isOffer)
                      ArahBadge(
                        demand.offerMode == null ? l10n.demandOfferBadge : demandOfferModeLabel(l10n, demand.offerMode!),
                        tone: ArahTone.canopy,
                        symbol: 'volunteer_activism',
                      ),
                    if (demand.isMine || !demand.isOpen) ArahBadge(statusText, tone: statusTone),
                    if (demand.isMine)
                      ArahBadge(
                          demand.isOffer ? demandInterestedLabel(l10n, demand.openOfferCount) : demandOffersLabel(l10n, demand.openOfferCount),
                          tone: ArahTone.neutral,
                          symbol: 'sell')
                    else if (myOffer != null)
                      ArahBadge(offerStatusLabel(l10n, myOffer).$1,
                          tone: offerStatusLabel(l10n, myOffer).$2, symbol: 'sell'),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
