import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/territory_project.dart';
import 'project_labels.dart';
import 'projects_providers.dart';

/// Abre o formulário de novo projeto; devolve o projeto criado (ou null).
Future<ProjectDetail?> showCreateProjectSheet(BuildContext context, {required String territoryId}) {
  return showModalBottomSheet<ProjectDetail>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    enableDrag: false,
    builder: (_) => CreateProjectSheet(territoryId: territoryId),
  );
}

class CreateProjectSheet extends ConsumerStatefulWidget {
  const CreateProjectSheet({super.key, required this.territoryId});

  final String territoryId;

  @override
  ConsumerState<CreateProjectSheet> createState() => _CreateProjectSheetState();
}

class _CreateProjectSheetState extends ConsumerState<CreateProjectSheet> {
  final _title = TextEditingController();
  final _objective = TextEditingController();
  final _justification = TextEditingController();
  final _organization = TextEditingController();
  final _fundNote = TextEditingController();
  String _category = 'Regeneration';

  /// Personal | Organization | Community
  String _origin = 'Personal';
  bool _fund = false;
  bool _residentsOnly = false;
  bool _saving = false;

  @override
  void dispose() {
    _title.dispose();
    _objective.dispose();
    _justification.dispose();
    _organization.dispose();
    _fundNote.dispose();
    super.dispose();
  }

  Future<void> _publish() async {
    final l10n = AppLocalizations.of(context)!;
    if (_title.text.trim().length < 3 || _objective.text.trim().length < 10) {
      showErrorSnackBar(context, l10n.projectFormRequired);
      return;
    }
    if (_origin == 'Organization' && _organization.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.projectOrganizationRequired);
      return;
    }
    setState(() => _saving = true);
    try {
      final created = await ref.read(projectsRepositoryProvider).create(
            widget.territoryId,
            title: _title.text,
            objective: _objective.text,
            justification: _justification.text,
            category: _category,
            origin: _origin,
            organizationName: _origin == 'Organization' ? _organization.text : null,
            requestsTerritoryFund: _origin == 'Community' && _fund,
            fundRequestNote: _fundNote.text,
            visibility: _residentsOnly ? 'ResidentsOnly' : 'Public',
          );
      if (!mounted) return;
      showSuccessSnackBar(context, created.status == 'Proposed' ? l10n.projectCreatedProposed : l10n.projectCreated);
      Navigator.of(context).pop(created);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      final message = e is ApiException && e.isForbidden
          ? l10n.projectOnlyResidents
          : (e is ApiException ? e.userMessage : l10n.projectActionError);
      showErrorSnackBar(context, message);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: !_saving,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: ListView(
          shrinkWrap: true,
          padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
          children: [
            Text(l10n.projectNewTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.xs),
            Text(l10n.projectNewLead, style: context.type.bodySm),
            const SizedBox(height: ArahSpace.lg),
            TextField(
              controller: _title,
              enabled: !_saving,
              maxLength: 120,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.projectTitleLabel),
            ),
            TextField(
              controller: _objective,
              enabled: !_saving,
              minLines: 2,
              maxLines: 5,
              maxLength: 2000,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.projectObjectiveLabel, hintText: l10n.projectObjectiveHint, alignLabelWithHint: true),
            ),
            TextField(
              controller: _justification,
              enabled: !_saving,
              minLines: 1,
              maxLines: 4,
              maxLength: 2000,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.projectJustificationLabel, alignLabelWithHint: true),
            ),
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.projectCategoryLabel, style: context.type.label),
            const SizedBox(height: ArahSpace.xs),
            Wrap(
              spacing: ArahSpace.xs,
              runSpacing: ArahSpace.xs,
              children: [
                for (final category in projectCategories)
                  ChoiceChip(
                    label: Text(projectCategoryLabel(l10n, category)),
                    selected: _category == category,
                    onSelected: _saving ? null : (_) => setState(() => _category = category),
                  ),
              ],
            ),
            const SizedBox(height: ArahSpace.md),
            Text(l10n.projectOriginLabel, style: context.type.label),
            const SizedBox(height: ArahSpace.xs),
            ArahSegmented<String>(
              options: [
                ('Personal', l10n.projectOriginPersonal, 'person', ArahTone.canopy),
                ('Organization', l10n.projectOriginOrganization, 'storefront', ArahTone.water),
                ('Community', l10n.projectOriginCommunity, 'groups', ArahTone.event),
              ],
              value: _origin,
              onChanged: (v) {
                if (_saving) return;
                setState(() => _origin = v);
              },
            ),
            if (_origin == 'Organization') ...[
              const SizedBox(height: ArahSpace.sm),
              TextField(
                controller: _organization,
                enabled: !_saving,
                maxLength: 120,
                decoration: InputDecoration(labelText: l10n.projectOrganizationLabel),
              ),
            ],
            if (_origin == 'Community') ...[
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                value: _fund,
                onChanged: _saving ? null : (v) => setState(() => _fund = v),
                title: Text(l10n.projectFundLabel, style: context.type.body),
                subtitle: Text(l10n.projectFundHelp, style: context.type.small),
              ),
              if (_fund)
                TextField(
                  controller: _fundNote,
                  enabled: !_saving,
                  maxLength: 1000,
                  minLines: 1,
                  maxLines: 3,
                  decoration: InputDecoration(labelText: l10n.projectFundNoteLabel),
                ),
            ],
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              value: _residentsOnly,
              onChanged: _saving ? null : (v) => setState(() => _residentsOnly = v),
              title: Text(l10n.projectResidentsOnly, style: context.type.body),
            ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: _origin == 'Community' && _fund ? l10n.projectPropose : l10n.projectPublish,
              symbol: 'forest',
              expand: true,
              loading: _saving,
              onPressed: _saving ? null : _publish,
            ),
          ],
        ),
      ),
    );
  }
}
