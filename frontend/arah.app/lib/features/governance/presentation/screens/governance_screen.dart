import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/voting.dart';
import '../../../membership/presentation/providers/membership_provider.dart';
import '../providers/governance_provider.dart';
import 'create_voting_screen.dart';
import 'voting_labels.dart';

/// Governança: votações do território (BFF governance/{territoryId}/votings).
///
/// Com [focusVotingId] (`/governance/votings/:id`, vindo de um cartão), mostra
/// só aquela votação e um atalho para as outras; se ela não estiver na lista,
/// mostra todas.
class GovernanceScreen extends ConsumerWidget {
  const GovernanceScreen({super.key, this.territoryId, this.focusVotingId});

  final String? territoryId;
  final String? focusVotingId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final effectiveTerritoryId =
        territoryId ?? ref.watch(selectedTerritoryIdValueProvider);
    final hasTerritory =
        effectiveTerritoryId != null && effectiveTerritoryId.isNotEmpty;

    if (!hasTerritory) {
      return ArahPage(
        title: l10n.governance,
        body: ArahEmptyState(
          symbol: 'how_to_vote',
          title: l10n.chooseTerritoryForGovernance,
        ),
      );
    }

    final state = ref.watch(governanceProvider(effectiveTerritoryId));
    final notifier = ref.read(governanceProvider(effectiveTerritoryId).notifier);
    final focused = focusVotingId != null && state.votings.any((v) => v.id == focusVotingId);

    return ArahPage(
      title: focused ? l10n.feedCtxVoting : l10n.governance,
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _openCreate(context, effectiveTerritoryId, null),
        icon: const Icon(Icons.how_to_vote_outlined),
        label: Text(l10n.createVoting),
      ),
      body: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (!focused)
            _StatusFilterBar(
              selected: state.statusFilter,
              onSelected: notifier.setStatusFilter,
            ),
          Expanded(child: _buildBody(context, ref, state, notifier, focused: focused)),
        ],
      ),
    );
  }

  Future<void> _openCreate(BuildContext context, String territoryId, String? type) async {
    final created = await Navigator.of(context).push<bool>(
      MaterialPageRoute(
        builder: (_) => CreateVotingScreen(territoryId: territoryId, initialType: type),
      ),
    );
    if (created == true && context.mounted) {
      showSuccessSnackBar(context, AppLocalizations.of(context)!.votingCreated);
    }
  }

  Widget _buildBody(
    BuildContext context,
    WidgetRef ref,
    GovernanceState state,
    GovernanceNotifier notifier, {
    bool focused = false,
  }) {
    final l10n = AppLocalizations.of(context)!;

    if (state.isLoading && state.votings.isEmpty) {
      return const ArahListSkeleton();
    }

    if (state.error != null && state.votings.isEmpty) {
      final error = state.error;
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          // Cadeado só quando é falta de permissão; servidor fora é aviso comum.
          symbol: error is ApiException && error.isForbidden ? 'lock' : 'warning',
          tone: ArahTone.alert,
          title: error is ApiException ? error.userMessage : l10n.errorLoadVotings,
          actionLabel: l10n.tryAgain,
          onAction: notifier.refresh,
        ),
      );
    }

    if (state.votings.isEmpty) {
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          symbol: 'how_to_vote',
          title: l10n.noVotings,
          description: l10n.governanceSubtitle,
        ),
      );
    }

    final membership = ref.watch(membershipProvider).membership;
    final isVisitor = membership != null && membership.isVisitor;
    final hasResidentsOnly =
        state.votings.any((v) => v.visibility == 'ResidentsOnly' && v.isOpen);

    Future<void> refreshAll() async {
      ref.invalidate(votingResultsProvider);
      await notifier.refresh();
    }

    return ArahPageList(
      onRefresh: refreshAll,
      gap: ArahSpace.lg,
      children: [
        if (isVisitor && hasResidentsOnly)
          ArahNotice(
            symbol: 'lock',
            tone: ArahTone.neutral,
            child: Text(l10n.residentsOnlyVoteNotice, style: context.type.bodySm),
          ),
        for (final voting in focused ? state.votings.where((v) => v.id == focusVotingId) : state.votings)
          _VotingCard(
            territoryId: notifier.territoryId ?? '',
            voting: voting,
            alreadyVoted: state.votedIds.contains(voting.id),
            // Votação só de moradores fica só para leitura até o vínculo
            // estar carregado e ser de morador.
            canParticipate: voting.visibility != 'ResidentsOnly' ||
                (membership != null && !membership.isVisitor),
            onVote: (option) async {
              try {
                await notifier.vote(voting, option);
                ref.invalidate(votingResultsProvider(
                    (territoryId: notifier.territoryId ?? '', votingId: voting.id)));
                if (context.mounted) {
                  showSuccessSnackBar(context, l10n.voteRegistered);
                }
              } catch (e) {
                if (context.mounted) {
                  final msg = e is ApiException ? e.userMessage : l10n.errorVote;
                  showErrorSnackBar(context, msg);
                }
              }
            },
            onClose: () async {
              try {
                await notifier.closeVoting(voting);
                if (context.mounted) {
                  showSuccessSnackBar(context, l10n.votingClosedMsg);
                }
              } catch (e) {
                if (context.mounted) {
                  final msg =
                      e is ApiException ? e.userMessage : l10n.errorCloseVoting;
                  showErrorSnackBar(context, msg);
                }
              }
            },
          ),
        if (focused)
          ArahListItem(
            key: const ValueKey('governance-see-all'),
            leading: const ArahIconTile(symbol: 'how_to_vote', tone: ArahTone.alert),
            title: l10n.votingsSeeAll,
            trailing: const ArahChevron(),
            onTap: () => Navigator.of(context).pushReplacement(MaterialPageRoute<void>(
              builder: (_) => GovernanceScreen(territoryId: notifier.territoryId),
            )),
          ),
      ],
    );
  }
}

class _StatusFilterBar extends StatelessWidget {
  const _StatusFilterBar({required this.selected, required this.onSelected});

  final String? selected;
  final void Function(String?) onSelected;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: const EdgeInsets.fromLTRB(
          ArahSpace.page, 0, ArahSpace.page, ArahSpace.xs),
      child: Wrap(
        spacing: ArahSpace.sm,
        children: [
          ArahChip(
            label: l10n.filterAllVotings,
            active: selected == null,
            onTap: () => onSelected(null),
          ),
          ArahChip(
            label: l10n.filterOpenVotings,
            active: selected == 'Open',
            onTap: () => onSelected('Open'),
          ),
          ArahChip(
            label: l10n.filterClosedVotings,
            active: selected == 'Closed',
            onTap: () => onSelected('Closed'),
          ),
        ],
      ),
    );
  }
}

/// Resultado de uma votação, buscado quando ele deve aparecer no card.
final votingResultsProvider = FutureProvider.autoDispose
    .family<VotingResults, ({String territoryId, String votingId})>((ref, key) {
  return ref.watch(governanceRepositoryProvider).getResults(
        territoryId: key.territoryId,
        votingId: key.votingId,
      );
});

/// Card de votação do `ElectionsScreen` do UI kit: título, descrição, situação,
/// prazo e votos, opções para escolher e, depois de votar ou ao encerrar, a
/// porcentagem de cada opção.
class _VotingCard extends ConsumerStatefulWidget {
  const _VotingCard({
    required this.territoryId,
    required this.voting,
    required this.alreadyVoted,
    required this.canParticipate,
    required this.onVote,
    required this.onClose,
  });

  final String territoryId;
  final Voting voting;
  final bool alreadyVoted;

  /// Falso para visitante em votação só de moradores.
  final bool canParticipate;
  final void Function(String option) onVote;
  final VoidCallback onClose;

  @override
  ConsumerState<_VotingCard> createState() => _VotingCardState();
}

class _VotingCardState extends ConsumerState<_VotingCard> {
  String? _selectedOption;

  /// "Ver resultados" numa votação aberta: quem já votou em outra sessão
  /// (o app não guarda isso entre sessões) ainda consegue ver o andamento.
  bool _revealResults = false;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final voting = widget.voting;
    final isOpen = voting.isOpen;
    final canVote = isOpen && !widget.alreadyVoted && widget.canParticipate;
    final showResults = !isOpen || widget.alreadyVoted || _revealResults;
    final resultsKey = (territoryId: widget.territoryId, votingId: voting.id);

    final resultsAsync =
        showResults ? ref.watch(votingResultsProvider(resultsKey)) : null;
    final results = resultsAsync?.valueOrNull;
    final resultsFailed = resultsAsync?.hasError == true && results == null;
    final total = results?.totalVotes ?? 0;
    String? winner;
    // Troféu só em votação encerrada (não cancelada) e com um único maior.
    if (results != null && voting.status.toLowerCase() == 'closed' && total > 0) {
      final top = results.counts.values.reduce((a, b) => a > b ? a : b);
      final leaders =
          results.counts.entries.where((e) => e.value == top).toList();
      if (leaders.length == 1) winner = leaders.single.key;
    }

    final locale = Localizations.localeOf(context).toLanguageTag();
    final ends = voting.endsAtUtc;
    final meta = [
      if (!isOpen)
        l10n.votingEnded
      else if (ends != null)
        l10n.votingEndsOn(DateFormat.Md(locale).format(ends.toLocal())),
      if (results != null)
        total == 1 ? l10n.oneVoteLabel : l10n.votesCountLabel('$total'),
      votingTypeLabel(l10n, voting.type),
    ].join(' · ');

    return ArahCard(
      glow: isOpen,
      padding: const EdgeInsets.all(ArahSpace.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(voting.title, style: context.type.cardTitle),
                    if (voting.description.isNotEmpty) ...[
                      const SizedBox(height: ArahSpace.xxs),
                      Text(voting.description, style: context.type.bodySm),
                    ],
                  ],
                ),
              ),
              const SizedBox(width: ArahSpace.sm),
              ArahBadge(
                votingStatusLabel(l10n, voting.status),
                tone: isOpen ? ArahTone.canopy : ArahTone.neutral,
                symbol: isOpen ? 'how_to_vote' : 'lock',
              ),
              if (isOpen)
                PopupMenuButton<String>(
                  tooltip: l10n.closeVoting,
                  onSelected: (value) {
                    if (value == 'close') widget.onClose();
                  },
                  itemBuilder: (ctx) => [
                    PopupMenuItem(value: 'close', child: Text(l10n.closeVoting)),
                  ],
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.xs),
          Text(meta, style: context.type.caption),
          const SizedBox(height: ArahSpace.md),
          for (final option in voting.options) ...[
            ArahPollOption(
              label: option,
              // Eleição: cada opção é uma pessoa, com a proposta embaixo.
              leading: voting.candidateFor(option) == null
                  ? null
                  : ArahAvatar(name: option, size: 34, resident: true),
              subtitle: voting.candidateFor(option)?.pitch,
              selected: _selectedOption == option,
              onTap: canVote
                  ? () => setState(() => _selectedOption = option)
                  : null,
              fraction: results == null
                  ? null
                  : (total == 0 ? 0 : (results.counts[option] ?? 0) / total),
              winner: option == winner,
              winnerLabel: l10n.votingWinner,
            ),
            const SizedBox(height: ArahSpace.sm),
          ],
          if (resultsFailed) ...[
            const SizedBox(height: ArahSpace.xs),
            Row(
              children: [
                Expanded(child: Text(l10n.errorLoad, style: context.type.small)),
                ArahButton(
                  label: l10n.tryAgain,
                  symbol: 'sync',
                  kind: ArahButtonKind.ghost,
                  size: ArahButtonSize.sm,
                  onPressed: () => ref.invalidate(votingResultsProvider(resultsKey)),
                ),
              ],
            ),
          ],
          if (canVote) ...[
            const SizedBox(height: ArahSpace.xs),
            Row(
              key: const Key('vote-secrecy-note'),
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                ArahMaterialSymbol('lock', size: 16, color: context.appColors.onSurfaceVariant),
                const SizedBox(width: ArahSpace.xs),
                Expanded(child: Text(l10n.voteSecrecyNote, style: context.type.small)),
              ],
            ),
            const SizedBox(height: ArahSpace.sm),
            ArahButton(
              label: _selectedOption == null ? l10n.chooseOption : l10n.confirmVote,
              symbol: 'how_to_vote',
              expand: true,
              onPressed: _selectedOption == null
                  ? null
                  : () => widget.onVote(_selectedOption!),
            ),
            if (!_revealResults) ...[
              const SizedBox(height: ArahSpace.xs),
              ArahButton(
                label: l10n.viewResults,
                symbol: 'bar_chart',
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                expand: true,
                onPressed: () => setState(() => _revealResults = true),
              ),
            ],
          ] else if (isOpen && !widget.alreadyVoted && !_revealResults) ...[
            const SizedBox(height: ArahSpace.xs),
            ArahButton(
              label: l10n.viewResults,
              symbol: 'bar_chart',
              kind: ArahButtonKind.ghost,
              size: ArahButtonSize.sm,
              expand: true,
              onPressed: () => setState(() => _revealResults = true),
            ),
          ] else if (widget.alreadyVoted && isOpen) ...[
            const SizedBox(height: ArahSpace.xs),
            Row(
              children: [
                const ArahMaterialSymbol('check_circle',
                    size: 18, color: ArahColors.canopy, fill: 1),
                const SizedBox(width: ArahSpace.xs),
                Text(l10n.alreadyVoted, style: context.type.bodySm),
              ],
            ),
          ],
        ],
      ),
    );
  }
}
