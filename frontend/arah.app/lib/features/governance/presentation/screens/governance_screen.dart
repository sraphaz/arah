import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/voting.dart';
import '../providers/governance_provider.dart';
import 'create_voting_screen.dart';
import 'voting_labels.dart';

/// Governança: votações do território (BFF governance/{territoryId}/votings).
class GovernanceScreen extends ConsumerWidget {
  const GovernanceScreen({super.key, this.territoryId});

  final String? territoryId;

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

    return ArahPage(
      title: l10n.governance,
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _openCreate(context, effectiveTerritoryId),
        icon: const Icon(Icons.how_to_vote_outlined),
        label: Text(l10n.createVoting),
      ),
      body: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          _StatusFilterBar(
            selected: state.statusFilter,
            onSelected: notifier.setStatusFilter,
          ),
          Expanded(child: _buildBody(context, ref, state, notifier)),
        ],
      ),
    );
  }

  Future<void> _openCreate(BuildContext context, String territoryId) async {
    final created = await Navigator.of(context).push<bool>(
      MaterialPageRoute(
        builder: (_) => CreateVotingScreen(territoryId: territoryId),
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
    GovernanceNotifier notifier,
  ) {
    final l10n = AppLocalizations.of(context)!;

    if (state.isLoading && state.votings.isEmpty) {
      return const ArahListSkeleton();
    }

    if (state.error != null && state.votings.isEmpty) {
      final error = state.error;
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          symbol: 'lock',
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

    return ArahPageList(
      onRefresh: notifier.refresh,
      gap: 11,
      children: [
        for (final voting in state.votings)
          _VotingCard(
          voting: voting,
          alreadyVoted: state.votedIds.contains(voting.id),
          onVote: (option) async {
            try {
              await notifier.vote(voting, option);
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
          onShowResults: () => _showResults(context, notifier, voting),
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
      ],
    );
  }

  Future<void> _showResults(
    BuildContext context,
    GovernanceNotifier notifier,
    Voting voting,
  ) async {
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (ctx) => _VotingResultsSheet(
        voting: voting,
        load: () => notifier.results(voting),
      ),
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

class _VotingCard extends StatefulWidget {
  const _VotingCard({
    required this.voting,
    required this.alreadyVoted,
    required this.onVote,
    required this.onShowResults,
    required this.onClose,
  });

  final Voting voting;
  final bool alreadyVoted;
  final void Function(String option) onVote;
  final VoidCallback onShowResults;
  final VoidCallback onClose;

  @override
  State<_VotingCard> createState() => _VotingCardState();
}

class _VotingCardState extends State<_VotingCard> {
  String? _selectedOption;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final voting = widget.voting;
    final theme = Theme.of(context);
    final canVote = voting.isOpen && !widget.alreadyVoted;

    return ArahCard(
      child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(
                  child: Text(voting.title, style: context.type.title),
                ),
                _StatusBadge(status: voting.status),
                PopupMenuButton<String>(
                  onSelected: (value) {
                    if (value == 'results') widget.onShowResults();
                    if (value == 'close') widget.onClose();
                  },
                  itemBuilder: (ctx) => [
                    PopupMenuItem(
                        value: 'results', child: Text(l10n.viewResults)),
                    if (voting.isOpen)
                      PopupMenuItem(
                          value: 'close', child: Text(l10n.closeVoting)),
                  ],
                ),
              ],
            ),
            Text(
              '${votingTypeLabel(l10n, voting.type)} · ${votingVisibilityLabel(l10n, voting.visibility)}',
              style: context.type.caption,
            ),
            if (voting.description.isNotEmpty) ...[
              const SizedBox(height: ArahSpace.sm),
              Text(voting.description, style: context.type.bodySm),
            ],
            const SizedBox(height: AppConstants.spacingSm),
            if (canVote) ...[
              ...voting.options.map(
                (option) => RadioListTile<String>(
                  value: option,
                  groupValue: _selectedOption,
                  onChanged: (value) =>
                      setState(() => _selectedOption = value),
                  title: Text(option),
                  contentPadding: EdgeInsets.zero,
                  dense: true,
                ),
              ),
              const SizedBox(height: AppConstants.spacingXs),
              Align(
                alignment: Alignment.centerRight,
                child: ArahButton(
                  label: l10n.voteAction,
                  size: ArahButtonSize.sm,
                  symbol: 'how_to_vote',
                  onPressed: _selectedOption == null
                      ? null
                      : () => widget.onVote(_selectedOption!),
                ),
              ),
            ] else ...[
              if (widget.alreadyVoted)
                Row(
                  children: [
                    Icon(Icons.check_circle,
                        size: AppConstants.iconSizeSm,
                        color: theme.colorScheme.primary),
                    const SizedBox(width: AppConstants.spacingXs),
                    Text(l10n.alreadyVoted,
                        style: theme.textTheme.bodySmall?.copyWith(
                            color: theme.colorScheme.onSurfaceVariant)),
                  ],
                ),
              const SizedBox(height: AppConstants.spacingXs),
              Align(
                alignment: Alignment.centerRight,
                child: TextButton.icon(
                  onPressed: widget.onShowResults,
                  icon: const Icon(Icons.bar_chart_outlined),
                  label: Text(l10n.viewResults),
                ),
              ),
            ],
          ],
        ),
    );
  }
}

class _StatusBadge extends StatelessWidget {
  const _StatusBadge({required this.status});

  final String status;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final tone =
        status.toLowerCase() == 'open' ? ArahTone.canopy : ArahTone.neutral;
    return Container(
      margin: const EdgeInsets.only(left: ArahSpace.sm),
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      decoration: BoxDecoration(
        color: tone.dim,
        borderRadius: BorderRadius.circular(ArahRadius.pill),
      ),
      child: Text(
        votingStatusLabel(l10n, status).toUpperCase(),
        style: context.type.tag.copyWith(color: tone.color),
      ),
    );
  }
}

class _VotingResultsSheet extends StatelessWidget {
  const _VotingResultsSheet({required this.voting, required this.load});

  final Voting voting;
  final Future<VotingResults> Function() load;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final theme = Theme.of(context);
    return Padding(
      padding: const EdgeInsets.fromLTRB(
        AppConstants.spacingLg,
        0,
        AppConstants.spacingLg,
        AppConstants.spacingLg,
      ),
      child: FutureBuilder<VotingResults>(
        future: load(),
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const Padding(
              padding: EdgeInsets.all(AppConstants.spacingXl),
              child: Center(child: CircularProgressIndicator()),
            );
          }
          if (snapshot.hasError) {
            final err = snapshot.error;
            final msg = err is ApiException ? err.userMessage : l10n.errorLoad;
            return Padding(
              padding: const EdgeInsets.all(AppConstants.spacingLg),
              child: Text(msg, textAlign: TextAlign.center),
            );
          }
          final results = snapshot.data ?? VotingResults(votingId: voting.id, counts: const {});
          final total = results.totalVotes;
          return Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(voting.title,
                  style: theme.textTheme.titleMedium
                      ?.copyWith(fontWeight: FontWeight.w600)),
              const SizedBox(height: AppConstants.spacingXs),
              Text(l10n.totalVotesLabel(total),
                  style: theme.textTheme.bodySmall?.copyWith(
                      color: theme.colorScheme.onSurfaceVariant)),
              const SizedBox(height: AppConstants.spacingMd),
              ...voting.options.map((option) {
                final count = results.counts[option] ?? 0;
                final fraction = total == 0 ? 0.0 : count / total;
                final percent = (fraction * 100).round();
                return Padding(
                  padding:
                      const EdgeInsets.only(bottom: AppConstants.spacingMd),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          Expanded(child: Text(option)),
                          Text('$count · $percent%',
                              style: theme.textTheme.bodySmall),
                        ],
                      ),
                      const SizedBox(height: AppConstants.spacingXs),
                      ClipRRect(
                        borderRadius:
                            BorderRadius.circular(AppConstants.radiusSm),
                        child: LinearProgressIndicator(
                          value: fraction,
                          minHeight: 8,
                          backgroundColor: theme
                              .colorScheme.surfaceContainerHighest,
                        ),
                      ),
                    ],
                  ),
                );
              }),
            ],
          );
        },
      ),
    );
  }
}
