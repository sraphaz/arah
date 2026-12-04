import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_app_bar.dart';
import '../../../../core/widgets/arah_scaffold.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../connections/data/models/connection_user.dart';
import '../../../connections/presentation/providers/connection_privacy_provider.dart';
import '../../data/models/voting.dart';
import '../providers/governance_provider.dart';
import 'voting_labels.dart';

/// Formulário de criação de votação no território.
class CreateVotingScreen extends ConsumerStatefulWidget {
  const CreateVotingScreen({super.key, required this.territoryId, this.initialType});

  final String territoryId;

  /// Tipo já escolhido (ex.: `CuratorElection`, vindo do fim da fundação).
  final String? initialType;

  @override
  ConsumerState<CreateVotingScreen> createState() => _CreateVotingScreenState();
}

class _CreateVotingScreenState extends ConsumerState<CreateVotingScreen> {
  final _formKey = GlobalKey<FormState>();
  final _titleController = TextEditingController();
  final _descController = TextEditingController();
  final List<TextEditingController> _optionControllers = [
    TextEditingController(),
    TextEditingController(),
  ];

  /// Candidatos de uma eleição: a pessoa e a proposta dela.
  final List<({ConnectionUser user, TextEditingController pitch})> _candidates = [];

  late String _type = votingTypes.contains(widget.initialType) ? widget.initialType! : votingTypes.first;

  bool get _isElection => _type == 'Election' || _type == 'CuratorElection';
  String _visibility = votingVisibilities.first;
  bool _submitting = false;

  @override
  void dispose() {
    _titleController.dispose();
    _descController.dispose();
    for (final c in _optionControllers) {
      c.dispose();
    }
    for (final c in _candidates) {
      c.pitch.dispose();
    }
    super.dispose();
  }

  void _addOption() {
    setState(() => _optionControllers.add(TextEditingController()));
  }

  void _removeOption(int index) {
    if (_optionControllers.length <= 2) return;
    setState(() {
      _optionControllers.removeAt(index).dispose();
    });
  }

  Future<void> _addCandidate() async {
    final picked = await showModalBottomSheet<ConnectionUser>(
      context: context,
      isScrollControlled: true,
      builder: (_) => ResidentPickerSheet(
        territoryId: widget.territoryId,
        excludeIds: _candidates.map((c) => c.user.id).toSet(),
      ),
    );
    if (picked == null || !mounted) return;
    setState(() => _candidates.add((user: picked, pitch: TextEditingController())));
  }

  void _removeCandidate(int index) {
    setState(() => _candidates.removeAt(index).pitch.dispose());
  }

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context)!;
    if (!_formKey.currentState!.validate()) return;

    final candidates = _isElection
        ? [
            for (final c in _candidates)
              VotingCandidate(
                name: c.user.displayName.trim(),
                userId: c.user.id,
                pitch: c.pitch.text.trim().isEmpty ? null : c.pitch.text.trim(),
              ),
          ]
        : const <VotingCandidate>[];
    // Na eleição, as opções da cédula são os candidatos.
    final options = _isElection
        ? candidates.map((c) => c.name).toList()
        : _optionControllers
            .map((c) => c.text.trim())
            .where((t) => t.isNotEmpty)
            .toList();
    if (_isElection && candidates.length < 2) {
      showErrorSnackBar(context, l10n.electionNeedsTwoCandidates);
      return;
    }
    if (options.length < 2) {
      showErrorSnackBar(context, l10n.votingNeedsTwoOptions);
      return;
    }

    setState(() => _submitting = true);
    try {
      await ref
          .read(governanceProvider(widget.territoryId).notifier)
          .createVoting(
            type: _type,
            title: _titleController.text.trim(),
            description: _descController.text.trim(),
            options: options,
            visibility: _visibility,
            candidates: candidates,
          );
      if (mounted) Navigator.of(context).pop(true);
    } catch (e) {
      if (mounted) {
        final msg =
            e is ApiException ? e.userMessage : l10n.errorCreateVoting;
        showErrorSnackBar(context, msg);
        setState(() => _submitting = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahScaffold(
      appBar: ArahAppBar(title: Text(l10n.createVoting)),
      body: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.all(AppConstants.spacingMd),
          children: [
            TextFormField(
              controller: _titleController,
              decoration: InputDecoration(labelText: l10n.votingTitleLabel),
              textInputAction: TextInputAction.next,
              validator: (v) =>
                  (v == null || v.trim().isEmpty) ? l10n.requiredField : null,
            ),
            const SizedBox(height: AppConstants.spacingMd),
            TextFormField(
              controller: _descController,
              decoration:
                  InputDecoration(labelText: l10n.votingDescriptionLabel),
              maxLines: 3,
            ),
            const SizedBox(height: AppConstants.spacingMd),
            DropdownButtonFormField<String>(
              value: _type,
              decoration: InputDecoration(labelText: l10n.votingTypeLabel),
              items: votingTypes
                  .map((t) => DropdownMenuItem(
                        value: t,
                        child: Text(votingTypeLabel(l10n, t)),
                      ))
                  .toList(),
              onChanged: (v) => setState(() => _type = v ?? _type),
            ),
            const SizedBox(height: AppConstants.spacingMd),
            DropdownButtonFormField<String>(
              value: _visibility,
              decoration:
                  InputDecoration(labelText: l10n.votingVisibilityLabel),
              items: votingVisibilities
                  .map((v) => DropdownMenuItem(
                        value: v,
                        child: Text(votingVisibilityLabel(l10n, v)),
                      ))
                  .toList(),
              onChanged: (v) => setState(() => _visibility = v ?? _visibility),
            ),
            const SizedBox(height: AppConstants.spacingLg),
            if (_isElection) ...[
              Text(l10n.electionCandidatesLabel,
                  style: Theme.of(context).textTheme.titleSmall),
              const SizedBox(height: AppConstants.spacingSm),
              Text(l10n.electionCandidatesHint, style: context.type.bodySm),
              if (_type == 'CuratorElection') ...[
                const SizedBox(height: AppConstants.spacingSm),
                Text(l10n.curatorElectionHint, style: context.type.bodySm),
              ],
              const SizedBox(height: AppConstants.spacingSm),
              ..._buildCandidateRows(l10n),
              Align(
                alignment: Alignment.centerLeft,
                child: TextButton.icon(
                  onPressed: _addCandidate,
                  icon: const Icon(Icons.person_add_alt_1_outlined),
                  label: Text(l10n.addCandidate),
                ),
              ),
            ] else ...[
              Text(l10n.votingOptionsLabel,
                  style: Theme.of(context).textTheme.titleSmall),
              const SizedBox(height: AppConstants.spacingSm),
              ..._buildOptionFields(l10n),
              Align(
                alignment: Alignment.centerLeft,
                child: TextButton.icon(
                  onPressed: _addOption,
                  icon: const Icon(Icons.add),
                  label: Text(l10n.addOption),
                ),
              ),
            ],
            const SizedBox(height: AppConstants.spacingLg),
            FilledButton(
              onPressed: _submitting ? null : _submit,
              child: _submitting
                  ? const SizedBox(
                      height: AppConstants.loadingIndicatorSize,
                      width: AppConstants.loadingIndicatorSize,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : Text(l10n.create),
            ),
          ],
        ),
      ),
    );
  }

  List<Widget> _buildCandidateRows(AppLocalizations l10n) {
    return List.generate(_candidates.length, (index) {
      final candidate = _candidates[index];
      return Padding(
        padding: const EdgeInsets.only(bottom: AppConstants.spacingSm),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Padding(
              padding: const EdgeInsets.only(top: ArahSpace.xs),
              child: ArahAvatar(name: candidate.user.displayName, size: 36, resident: true),
            ),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(candidate.user.displayName, style: context.type.cardTitle),
                  TextFormField(
                    controller: candidate.pitch,
                    maxLength: VotingCandidate.maxPitchLength,
                    decoration: InputDecoration(labelText: l10n.candidatePitchLabel),
                  ),
                ],
              ),
            ),
            IconButton(
              icon: const Icon(Icons.remove_circle_outline),
              tooltip: l10n.removeCandidate,
              onPressed: () => _removeCandidate(index),
            ),
          ],
        ),
      );
    });
  }

  List<Widget> _buildOptionFields(AppLocalizations l10n) {
    return List.generate(_optionControllers.length, (index) {
      return Padding(
        padding: const EdgeInsets.only(bottom: AppConstants.spacingSm),
        child: Row(
          children: [
            Expanded(
              child: TextFormField(
                controller: _optionControllers[index],
                decoration: InputDecoration(
                  labelText: '${l10n.optionLabel} ${index + 1}',
                ),
              ),
            ),
            if (_optionControllers.length > 2)
              IconButton(
                icon: const Icon(Icons.remove_circle_outline),
                tooltip: l10n.removeOption,
                onPressed: () => _removeOption(index),
              ),
          ],
        ),
      );
    });
  }
}

/// Busca de moradores do território para concorrer na eleição. Devolve a
/// pessoa escolhida pelo `Navigator.pop`.
class ResidentPickerSheet extends ConsumerStatefulWidget {
  const ResidentPickerSheet({super.key, required this.territoryId, this.excludeIds = const {}});

  final String territoryId;

  /// Quem já é candidato não aparece de novo.
  final Set<String> excludeIds;

  @override
  ConsumerState<ResidentPickerSheet> createState() => _ResidentPickerSheetState();
}

class _ResidentPickerSheetState extends ConsumerState<ResidentPickerSheet> {
  final _query = TextEditingController();
  List<ConnectionUser>? _results;
  bool _loading = false;
  bool _failed = false;
  int _searchId = 0;

  @override
  void dispose() {
    _query.dispose();
    super.dispose();
  }

  Future<void> _search(String text) async {
    final query = text.trim();
    final id = ++_searchId;
    if (query.length < 2) {
      setState(() {
        _results = null;
        _loading = false;
        _failed = false;
      });
      return;
    }
    setState(() => _loading = true);
    try {
      final found = await ref.read(connectionsRepositoryProvider).searchUsers(
            query: query,
            territoryId: widget.territoryId,
            role: 'Resident',
            // Qualquer morador pode concorrer, inclusive quem cria e suas conexões.
            excludeConnections: false,
          );
      if (!mounted || id != _searchId) return;
      setState(() {
        _results = found.where((u) => !widget.excludeIds.contains(u.id)).toList();
        _loading = false;
        _failed = false;
      });
    } catch (_) {
      if (!mounted || id != _searchId) return;
      setState(() {
        _loading = false;
        _failed = true;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final results = _results;
    return Padding(
      padding: EdgeInsets.only(
        left: ArahSpace.page,
        right: ArahSpace.page,
        top: ArahSpace.lg,
        bottom: MediaQuery.viewInsetsOf(context).bottom + ArahSpace.lg,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.addCandidate, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.md),
          TextField(
            controller: _query,
            autofocus: true,
            textInputAction: TextInputAction.search,
            decoration: InputDecoration(
              hintText: l10n.searchResidentsHint,
              prefixIcon: const Icon(Icons.search),
            ),
            onChanged: _search,
            onSubmitted: _search,
          ),
          const SizedBox(height: ArahSpace.sm),
          if (_loading)
            const Padding(
              padding: EdgeInsets.all(ArahSpace.lg),
              child: Center(child: CircularProgressIndicator(strokeWidth: 2)),
            )
          else if (_failed)
            Padding(
              padding: const EdgeInsets.all(ArahSpace.md),
              child: Text(l10n.errorLoad, style: context.type.bodySm),
            )
          else if (results != null && results.isEmpty)
            Padding(
              padding: const EdgeInsets.all(ArahSpace.md),
              child: Text(l10n.noResidentsFound, style: context.type.bodySm),
            )
          else if (results != null)
            ConstrainedBox(
              constraints: const BoxConstraints(maxHeight: 320),
              child: ListView(
                shrinkWrap: true,
                children: [
                  for (final user in results)
                    ArahListItem(
                      leading: ArahAvatar(name: user.displayName, size: 36, resident: true),
                      title: user.displayName,
                      onTap: () => Navigator.of(context).pop(user),
                    ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}
