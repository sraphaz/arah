import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../alerts/data/models/alert_item.dart';
import '../../../alerts/data/models/official_alert.dart';
import '../../../alerts/presentation/providers/alerts_provider.dart';
import '../../../alerts/presentation/widgets/official_alert_panel.dart';
import '../../../demands/data/demand.dart';
import '../../../demands/presentation/demands_providers.dart';
import '../../../events/data/models/event_item.dart';
import '../../../governance/data/models/voting.dart';
import '../../../home/presentation/providers/territory_attention_providers.dart';
import '../../../marketplace/data/models/marketplace_item.dart';
import '../../../marketplace/presentation/screens/product_detail_screen.dart';
import '../../../media/presentation/media_widgets.dart';
import '../../../projects/data/project.dart';
import '../../../projects/presentation/project_labels.dart';
import '../../../projects/presentation/projects_providers.dart';
import '../../../search/search_providers.dart';

/// Pedidos e ofertas em aberto de outras pessoas, para "Oportunidades". Falha vira lista vazia.
final territoryOpportunitiesProvider = FutureProvider.autoDispose.family<List<Demand>, String>((ref, territoryId) async {
  // Recarrega quando um pedido muda (a aba fica viva no IndexedStack do shell).
  ref.watch(demandsRevisionProvider);
  try {
    final page = await ref.watch(demandsRepositoryProvider).list(territoryId);
    return page.items.where((d) => d.isOpen && !d.isMine).take(3).toList();
  } catch (_) {
    return const [];
  }
});

/// Produtos do mercado do território, para "Feito aqui perto". Falha vira lista vazia.
final territoryProductsProvider =
    FutureProvider.autoDispose.family<List<MarketplaceSearchItem>, String>((ref, territoryId) async {
  try {
    return withPhotosFirst(await ref.watch(searchMarketplaceRepositoryProvider).search(territoryId: territoryId, pageSize: 8));
  } catch (_) {
    return const [];
  }
});

/// Alertas em aberto do território, para "Para saber". Falha vira lista vazia.
final territoryOpenAlertsProvider = FutureProvider.autoDispose.family<List<AlertItem>, String>((ref, territoryId) async {
  try {
    final items = await ref.watch(alertsRepositoryProvider).listAlerts(territoryId: territoryId);
    // Estados do alerta: PENDING, VALIDATED, REJECTED. Rejeitado não é aviso; validado vem primeiro.
    final live = items.where((a) => a.status.toUpperCase() != 'REJECTED').toList()
      ..sort((a, b) => (a.status.toUpperCase() == 'VALIDATED' ? 0 : 1).compareTo(b.status.toUpperCase() == 'VALIDATED' ? 0 : 1));
    return live.take(2).toList();
  } catch (_) {
    return const [];
  }
});

/// Aba "Meu Território" (redesign B, ADR-026; refinamentos pós-benchmark): o território vivo.
///
/// Mostra o que está acontecendo, cada tipo no seu formato: o projeto que precisa de ajuda
/// (foto, quem propôs, o que falta), a semana (eventos e votações), oportunidades com a pessoa
/// por trás, o que é feito aqui perto e avisos. As funções do app ficam na busca (lupa no topo
/// e linha no fim), acesso secundário.
class MyTerritoryScreen extends ConsumerWidget {
  const MyTerritoryScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final tid = territoryId ?? '';
    final hasTerritory = tid.isNotEmpty;

    return ListView(
      key: const ValueKey('my-territory-list'),
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, 120),
      children: [
        if (territoryName != null && territoryName.isNotEmpty)
          ArahContextLine(
            text: l10n.myTerritoryIntroPrefix,
            highlight: territoryName,
            suffix: l10n.myTerritoryIntroSuffix,
          )
        else
          Text(l10n.myTerritoryIntro, style: context.type.bodySm),
        const SizedBox(height: ArahSpace.lg),
        if (hasTerritory) _LiveTerritory(territoryId: tid) else _NeedsYouEmpty(onAction: () => context.push('/demands')),
        const SizedBox(height: ArahSpace.xl),
        ArahListItem(
          key: const ValueKey('my-territory-search'),
          leading: const ArahIconTile(symbol: 'search'),
          title: l10n.myTerritorySearchTitle,
          subtitle: l10n.myTerritorySearchHint,
          trailing: const ArahChevron(),
          onTap: () => context.push('/search'),
        ),
        const SizedBox(height: ArahSpace.sm),
        ArahListItem(
          key: const ValueKey('my-territory-insights'),
          leading: const ArahIconTile(symbol: 'monitoring', tone: ArahTone.event),
          title: l10n.insightsTitle,
          subtitle: l10n.myTerritoryInsightsHint,
          trailing: const ArahChevron(),
          onTap: () => context.push('/insights'),
        ),
        const SizedBox(height: ArahSpace.sm),
        ArahListItem(
          key: const ValueKey('my-territory-all-features'),
          leading: const ArahIconTile(symbol: 'apps'),
          title: l10n.allFeaturesTitle,
          subtitle: l10n.allFeaturesHint,
          trailing: const ArahChevron(),
          onTap: () => context.push('/services'),
        ),
      ],
    );
  }
}

/// O conteúdo vivo do território. Mostra o que carregou mesmo se uma fonte falhar; o erro só
/// aparece quando nada veio e as fontes principais falharam, e o vazio quando tudo respondeu sem nada.
class _LiveTerritory extends ConsumerWidget {
  const _LiveTerritory({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final tid = territoryId;
    final tq = '?territoryId=$tid';
    final projectsAsync = ref.watch(projectsNeedingHelpProvider(tid));
    final eventsAsync = ref.watch(upcomingEventsProvider(tid));
    final votingsAsync = ref.watch(openVotingsProvider(tid));
    final opportunities = ref.watch(territoryOpportunitiesProvider(tid)).valueOrNull ?? const <Demand>[];
    final products = ref.watch(territoryProductsProvider(tid)).valueOrNull ?? const <MarketplaceSearchItem>[];
    final alerts = ref.watch(territoryOpenAlertsProvider(tid)).valueOrNull ?? const <AlertItem>[];
    // Os mesmos do feed e da tela Alertas, os mais graves primeiro.
    final officialAsync = ref.watch(officialAlertsProvider(tid));
    final officialAlerts = officialAsync.valueOrNull ?? const OfficialAlerts();
    final official = officialAlerts.items;
    // Fonte que não respondeu não é o mesmo que "sem alerta".
    final unchecked = officialAsync.hasError || officialAlerts.uncheckedSources.isNotEmpty
        ? Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahListItem(
              key: const ValueKey('my-territory-official-unchecked'),
              leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
              title: l10n.alertsUncheckedTitle,
              subtitle: l10n.tryAgain,
              onTap: () => ref.invalidate(officialAlertsProvider(tid)),
            ),
          )
        : null;

    final projects = projectsAsync.valueOrNull ?? const <Project>[];
    final events = (eventsAsync.valueOrNull ?? const <EventItem>[]).take(3).toList();
    final votings = (votingsAsync.valueOrNull ?? const <Voting>[]).take(2).toList();

    final nothing = projects.isEmpty &&
        events.isEmpty &&
        votings.isEmpty &&
        opportunities.isEmpty &&
        products.isEmpty &&
        alerts.isEmpty &&
        official.isEmpty;
    if (nothing) {
      // Na primeira leitura dos oficiais ainda não dá para dizer que está tudo bem; nas seguintes, a tela não pisca.
      final checkingOfficial = officialAsync.isLoading && !officialAsync.hasValue && !officialAsync.hasError;
      if (projectsAsync.isLoading || eventsAsync.isLoading || votingsAsync.isLoading || checkingOfficial) {
        return const SizedBox(
          key: ValueKey('needs-you-loading'),
          height: 3 * 72,
          child: ArahListSkeleton(itemCount: 3),
        );
      }
      if (eventsAsync.hasError || votingsAsync.hasError) {
        return ArahErrorState(
          key: const ValueKey('needs-you-error'),
          message: l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () {
            ref.invalidate(upcomingEventsProvider(tid));
            ref.invalidate(openVotingsProvider(tid));
            ref.invalidate(projectsNeedingHelpProvider(tid));
          },
        );
      }
      final empty = _NeedsYouEmpty(onAction: () => context.push('/demands'));
      if (unchecked == null) return empty;
      return Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        mainAxisSize: MainAxisSize.min,
        children: [unchecked, empty],
      );
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (unchecked != null) unchecked,
        // Aviso oficial em vigor vem antes de tudo.
        for (final a in official.take(2))
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahListItem(
              key: ValueKey('my-territory-official-${a.postId}'),
              leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
              title: a.title,
              subtitle: officialAlertStatus(context, a),
              trailing: const ArahChevron(),
              onTap: () => context.push('/alerts'),
            ),
          ),
        if (projects.isNotEmpty) ...[
          _HeroProject(project: projects.first),
          for (final p in projects.skip(1).take(2))
            Padding(
              padding: const EdgeInsets.only(top: ArahSpace.sm),
              child: ArahListItem(
                key: ValueKey('needs-you-project-${p.id}'),
                leading: ArahIconTile(symbol: projectAreaSymbol(p.area), tone: projectAreaTone(p.area)),
                title: p.title,
                subtitle: l10n.needsYouProjectMeta(p.openNeedCount),
                trailing: const ArahChevron(),
                onTap: () => context.push('/projects/${p.id}'),
              ),
            ),
        ],
        if (events.isNotEmpty || votings.isNotEmpty) ...[
          _Section(title: l10n.myTerritoryThisWeek, action: l10n.myTerritoryAgenda, onAction: () => context.push('/events$tq')),
          SizedBox(
            height: 236,
            child: ListView(
              key: const ValueKey('my-territory-week'),
              scrollDirection: Axis.horizontal,
              children: [
                for (final e in events) _EventCard(event: e, territoryId: tid),
                for (final v in votings) _VotingCard(voting: v, territoryId: tid),
              ],
            ),
          ),
        ],
        if (opportunities.isNotEmpty) ...[
          _Section(title: l10n.myTerritoryOpportunities, action: l10n.myTerritorySeeAll, onAction: () => context.push('/demands')),
          for (final d in opportunities) _OpportunityRow(demand: d),
        ],
        if (products.isNotEmpty) ...[
          _Section(title: l10n.myTerritoryMadeNearby, action: l10n.marketplace, onAction: () => context.push('/marketplace')),
          SizedBox(
            height: 196,
            child: ListView(
              key: const ValueKey('my-territory-products'),
              scrollDirection: Axis.horizontal,
              children: [for (final m in products) _ProductTile(item: m)],
            ),
          ),
        ],
        if (alerts.isNotEmpty) ...[
          _Section(title: l10n.myTerritoryToKnow),
          for (final a in alerts)
            Padding(
              padding: const EdgeInsets.only(bottom: ArahSpace.sm),
              child: ArahListItem(
                key: ValueKey('my-territory-alert-${a.id}'),
                leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
                title: a.title,
                subtitle: a.description.isEmpty ? null : a.description,
                trailing: const ArahChevron(),
                onTap: () => context.push('/alerts'),
              ),
            ),
        ],
      ],
    );
  }
}

class _Section extends StatelessWidget {
  const _Section({required this.title, this.action, this.onAction});

  final String title;
  final String? action;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(top: ArahSpace.xl, bottom: ArahSpace.sm),
      child: Row(
        children: [
          Expanded(child: Text(title, style: context.type.section)),
          if (action != null && onAction != null)
            TextButton(onPressed: onAction, child: Text(action!)),
        ],
      ),
    );
  }
}

/// O projeto que mais precisa de ajuda: foto, quem propôs e até duas necessidades em aberto.
class _HeroProject extends ConsumerWidget {
  const _HeroProject({required this.project});

  final Project project;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final p = project;
    final detail = ref.watch(projectDetailProvider(p.id)).valueOrNull;
    final needs = (detail?.needs ?? const <ProjectNeed>[]).where((n) => !n.isCovered).take(2).toList();
    final cover = p.coverUrl;
    void open() => context.push('/projects/${p.id}');

    // Rótulo explícito: o cartão inteiro é um botão que leva ao projeto (leitor de tela e testes).
    return Semantics(
      container: true,
      button: true,
      label: '${l10n.feedCtxProject}: ${p.title}',
      child: _heroCard(context, l10n, p, needs, cover, open),
    );
  }

  Widget _heroCard(
    BuildContext context,
    AppLocalizations l10n,
    Project p,
    List<ProjectNeed> needs,
    String? cover,
    VoidCallback open,
  ) {
    return ArahCard(
      key: ValueKey('needs-you-project-${p.id}'),
      onTap: open,
      padding: EdgeInsets.zero,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (cover != null)
            ClipRRect(
              borderRadius: const BorderRadius.vertical(top: Radius.circular(ArahRadius.card)),
              child: AspectRatio(aspectRatio: 16 / 9, child: MediaImage(url: cover)),
            ),
          Padding(
            padding: const EdgeInsets.all(ArahSpace.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                ArahBadge(l10n.myTerritoryProjectNeedsYou, tone: ArahTone.canopy, symbol: 'forest'),
                const SizedBox(height: ArahSpace.sm),
                Text(p.title, style: context.type.title),
                if (p.creatorName.isNotEmpty) ...[
                  const SizedBox(height: ArahSpace.sm),
                  Row(
                    children: [
                      ArahAvatar(name: p.creatorName, size: 24),
                      const SizedBox(width: ArahSpace.sm),
                      Expanded(
                        child: Text(
                          p.participantCount > 1
                              ? l10n.myTerritoryProposedWith(p.creatorName, p.participantCount)
                              : l10n.projectProposedBy(p.creatorName),
                          style: context.type.meta,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ),
                    ],
                  ),
                ],
                if (needs.isEmpty) ...[
                  const SizedBox(height: ArahSpace.sm),
                  Text(l10n.needsYouProjectMeta(p.openNeedCount), style: context.type.bodySm),
                ],
                for (final n in needs) ...[
                  const SizedBox(height: ArahSpace.md),
                  Row(
                    key: ValueKey('hero-need-${n.id}'),
                    children: [
                      ArahMaterialSymbol(projectNeedSymbol(n.kind), size: 20, color: ArahColors.canopy),
                      const SizedBox(width: ArahSpace.sm),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(n.title, style: context.type.bodySm, maxLines: 1, overflow: TextOverflow.ellipsis),
                            if (n.requested > 0) ...[
                              const SizedBox(height: 4),
                              ClipRRect(
                                borderRadius: BorderRadius.circular(ArahRadius.pill),
                                child: LinearProgressIndicator(value: n.progress, minHeight: 5),
                              ),
                              const SizedBox(height: 2),
                              Text(
                                l10n.projectNeedProgress('${n.committed}', '${n.requested}', n.unit),
                                style: context.type.meta,
                              ),
                            ],
                          ],
                        ),
                      ),
                    ],
                  ),
                ],
                const SizedBox(height: ArahSpace.md),
                ArahButton(
                  label: l10n.feedCtxActProject,
                  symbol: 'volunteer_activism',
                  size: ArahButtonSize.sm,
                  onPressed: open,
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _EventCard extends StatelessWidget {
  const _EventCard({required this.event, required this.territoryId});

  final EventItem event;
  final String territoryId;

  @override
  Widget build(BuildContext context) {
    final locale = Localizations.localeOf(context).toLanguageTag();
    final start = event.startsAtUtc.toLocal();
    final cover = event.coverUrl;
    final organizer = event.createdByDisplayName;
    return Padding(
      padding: const EdgeInsets.only(right: ArahSpace.sm),
      child: SizedBox(
        width: 232,
        child: ArahCard(
          key: ValueKey('my-territory-event-${event.id}'),
          onTap: () => context.push('/events/${event.id}?territoryId=$territoryId', extra: event),
          padding: EdgeInsets.zero,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              ClipRRect(
                borderRadius: const BorderRadius.vertical(top: Radius.circular(ArahRadius.card)),
                child: SizedBox(
                  height: 96,
                  width: double.infinity,
                  child: cover == null
                      ? const ColoredBox(color: ArahColors.eventDim, child: Center(child: ArahMaterialSymbol('event', size: 32, color: ArahColors.event)))
                      : MediaImage(url: cover),
                ),
              ),
              Padding(
                padding: const EdgeInsets.all(ArahSpace.md),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    ArahDateBadge(
                      day: DateFormat('dd', locale).format(start),
                      month: DateFormat.MMM(locale).format(start).replaceAll('.', ''),
                    ),
                    const SizedBox(width: ArahSpace.sm),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(event.title, style: context.type.itemTitle, maxLines: 2, overflow: TextOverflow.ellipsis),
                          if (organizer != null && organizer.isNotEmpty) ...[
                            const SizedBox(height: 4),
                            Text(organizer, style: context.type.meta, maxLines: 1, overflow: TextOverflow.ellipsis),
                          ],
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _VotingCard extends StatelessWidget {
  const _VotingCard({required this.voting, required this.territoryId});

  final Voting voting;
  final String territoryId;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    void open() => context.push('/governance/votings/${voting.id}?territoryId=$territoryId');
    return Padding(
      padding: const EdgeInsets.only(right: ArahSpace.sm),
      child: SizedBox(
        width: 210,
        child: ArahCard(
          key: ValueKey('my-territory-voting-${voting.id}'),
          onTap: open,
          padding: const EdgeInsets.all(ArahSpace.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              ArahBadge(l10n.feedCtxVoting, tone: ArahTone.alert, symbol: 'how_to_vote'),
              const SizedBox(height: ArahSpace.sm),
              Text(voting.title, style: context.type.cardTitle, maxLines: 4, overflow: TextOverflow.ellipsis),
              const SizedBox(height: ArahSpace.md),
              ArahButton(label: l10n.feedCtxActVote, symbol: 'how_to_vote', size: ArahButtonSize.sm, onPressed: open),
            ],
          ),
        ),
      ),
    );
  }
}

class _OpportunityRow extends StatelessWidget {
  const _OpportunityRow({required this.demand});

  final Demand demand;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final offer = demand.direction.toLowerCase() == 'offer';
    final kind = offer ? l10n.feedCtxOffer : l10n.feedCtxNeed;
    final who = demand.creatorName.trim();
    return Padding(
      padding: const EdgeInsets.only(bottom: ArahSpace.sm),
      child: ArahListItem(
        key: ValueKey('my-territory-opportunity-${demand.id}'),
        leading: who.isEmpty
            ? ArahIconTile(symbol: offer ? 'redeem' : 'volunteer_activism', tone: offer ? ArahTone.canopy : ArahTone.water)
            : ArahAvatar(name: who, size: 40),
        title: demand.title,
        subtitle: who.isEmpty ? kind : '$kind · $who',
        trailing: const ArahChevron(),
        onTap: () => context.push('/demands/${demand.id}'),
      ),
    );
  }
}

class _ProductTile extends StatelessWidget {
  const _ProductTile({required this.item});

  final MarketplaceSearchItem item;

  @override
  Widget build(BuildContext context) {
    final image = item.primaryImageUrl;
    return Padding(
      padding: const EdgeInsets.only(right: ArahSpace.md),
      child: SizedBox(
        width: 128,
        child: InkWell(
          key: ValueKey('my-territory-product-${item.id}'),
          borderRadius: BorderRadius.circular(ArahRadius.icon),
          onTap: () => Navigator.of(context).push(MaterialPageRoute<void>(builder: (_) => ProductDetailScreen(item: item))),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              ClipRRect(
                borderRadius: BorderRadius.circular(ArahRadius.icon),
                child: SizedBox.square(
                  dimension: 128,
                  child: image == null || image.isEmpty
                      ? const ColoredBox(color: ArahColors.alertDim, child: Center(child: ArahMaterialSymbol('storefront', size: 32, color: ArahColors.alert)))
                      : MediaImage(url: image),
                ),
              ),
              const SizedBox(height: ArahSpace.xs),
              Text(item.title, style: context.type.bodySm, maxLines: 1, overflow: TextOverflow.ellipsis),
              Text(item.storeName, style: context.type.meta, maxLines: 1, overflow: TextOverflow.ellipsis),
            ],
          ),
        ),
      ),
    );
  }
}

class _NeedsYouEmpty extends StatelessWidget {
  const _NeedsYouEmpty({required this.onAction});

  final VoidCallback onAction;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      child: ArahEmptyState(
        symbol: 'volunteer_activism',
        title: l10n.needsYouEmptyTitle,
        description: l10n.needsYouEmptyText,
        actionLabel: l10n.needsYouAskOrOffer,
        onAction: onAction,
      ),
    );
  }
}
