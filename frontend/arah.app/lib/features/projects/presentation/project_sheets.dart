import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../media/presentation/media_draft.dart';
import '../../map/data/models/map_pin.dart';
import '../../marketplace/presentation/widgets/place_picker.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/project.dart';
import 'project_labels.dart';
import 'projects_providers.dart';

/// Mensagem de erro das ações de projeto, no idioma do app.
String projectErrorMessage(AppLocalizations l10n, Object error, {String? conflict}) {
  if (error is ApiException) {
    if (error.isForbidden) return l10n.projectOnlyResidents;
    if (error.statusCode == 409) return conflict ?? l10n.projectConflict;
    if (error.statusCode == 404) return l10n.projectNotFound;
    return error.userMessage;
  }
  return l10n.projectActionError;
}

Future<T?> _sheet<T>(BuildContext context, Widget child) => showModalBottomSheet<T>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      // Sem arrastar para fechar: enquanto envia, fechar não pode parecer que cancelou.
      enableDrag: false,
      builder: (_) => child,
    );

/// Escolher onde o projeto acontece entre os lugares do mapa do território.
Future<ProjectLocation?> showProjectPlaceSheet(BuildContext context) async {
  final pin = await showModalBottomSheet<MapPin>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    showDragHandle: true,
    builder: (_) => const _ProjectPlaceSheet(),
  );
  if (pin == null) return null;
  return ProjectLocation(latitude: pin.latitude, longitude: pin.longitude, label: projectPlaceLabel(pin.title));
}

class _ProjectPlaceSheet extends StatefulWidget {
  const _ProjectPlaceSheet();

  @override
  State<_ProjectPlaceSheet> createState() => _ProjectPlaceSheetState();
}

class _ProjectPlaceSheetState extends State<_ProjectPlaceSheet> {
  String _query = '';

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.projectPlaceTitle, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.xs),
          Text(l10n.projectPlaceLead, style: context.type.bodySm),
          const SizedBox(height: ArahSpace.md),
          PlacePicker(
            query: _query,
            selectedId: null,
            onQuery: (v) => setState(() => _query = v),
            onPick: (pin) => Navigator.of(context).pop(pin),
          ),
        ],
      ),
    );
  }
}

/// Propor um projeto; devolve o projeto criado (ou null).
Future<ProjectDetail?> showCreateProjectSheet(BuildContext context, {required String territoryId}) =>
    _sheet(context, CreateProjectSheet(territoryId: territoryId));

/// Oferecer ajuda a uma necessidade; devolve o compromisso (ou null).
Future<ProjectCommitment?> showOfferHelpSheet(BuildContext context, {required String projectId, required ProjectNeed need}) =>
    _sheet(context, OfferHelpSheet(projectId: projectId, need: need));

/// A organização acrescenta uma necessidade.
Future<ProjectDetail?> showAddNeedSheet(BuildContext context, {required String projectId}) =>
    _sheet(context, AddNeedSheet(projectId: projectId));

class _SheetBody extends StatelessWidget {
  const _SheetBody({required this.saving, required this.children});

  final bool saving;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) => PopScope(
        canPop: !saving,
        child: Padding(
          padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
          child: ListView(
            shrinkWrap: true,
            padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
            children: children,
          ),
        ),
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
  final _goal = TextEditingController();
  final _steps = TextEditingController();
  final _media = MediaDraft();
  ProjectLocation? _location;
  String _area = 'Regeneration';
  bool _saving = false;

  @override
  void dispose() {
    _title.dispose();
    _goal.dispose();
    _steps.dispose();
    _media.dispose();
    super.dispose();
  }

  /// Uma etapa por linha; a primeira é a de agora.
  List<ProjectStep> get _parsedSteps {
    final lines = _steps.text.split('\n').map((l) => l.trim()).where((l) => l.isNotEmpty).take(12).toList();
    return [for (var i = 0; i < lines.length; i++) ProjectStep(title: lines[i], status: i == 0 ? 'Now' : 'Planned')];
  }

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context)!;
    if (_title.text.trim().isEmpty || _goal.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.requiredField);
      return;
    }
    setState(() => _saving = true);
    try {
      final created = await ref.read(projectsActionsProvider).create(
            territoryId: widget.territoryId,
            title: _title.text,
            goal: _goal.text,
            area: _area,
            steps: _parsedSteps,
            location: _location,
          );
      // As fotos sobem depois do projeto criado; se falharem, o projeto fica e a pessoa é avisada.
      var mediaFailed = false;
      try {
        await ref.read(projectsActionsProvider).saveMedia(created.project.id, _media);
      } catch (_) {
        mediaFailed = true;
      }
      if (!mounted) return;
      if (mediaFailed) {
        showErrorSnackBar(context, l10n.mediaSaveFailed);
      } else {
        showSuccessSnackBar(context, l10n.projectCreated);
      }
      Navigator.of(context).pop(created);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, projectErrorMessage(l10n, e));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return _SheetBody(
      saving: _saving,
      children: [
        Text(l10n.projectProposeTitle, style: context.type.cardTitle),
        const SizedBox(height: ArahSpace.xs),
        Text(l10n.projectProposeLead, style: context.type.bodySm),
        const SizedBox(height: ArahSpace.lg),
        TextField(
          key: const ValueKey('project-title'),
          controller: _title,
          enabled: !_saving,
          maxLength: 120,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(labelText: l10n.projectTitleLabel),
        ),
        TextField(
          key: const ValueKey('project-goal'),
          controller: _goal,
          enabled: !_saving,
          minLines: 2,
          maxLines: 4,
          maxLength: 500,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(labelText: l10n.projectGoalLabel, alignLabelWithHint: true),
        ),
        const SizedBox(height: ArahSpace.sm),
        Text(l10n.projectAreaLabel, style: context.type.caption),
        const SizedBox(height: ArahSpace.xs),
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final area in projectAreas)
              ChoiceChip(
                label: Text(projectAreaLabel(l10n, area)),
                selected: _area == area,
                onSelected: _saving ? null : (_) => setState(() => _area = area),
              ),
          ],
        ),
        const SizedBox(height: ArahSpace.md),
        TextField(
          key: const ValueKey('project-steps'),
          controller: _steps,
          enabled: !_saving,
          minLines: 3,
          maxLines: 8,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(
            labelText: l10n.projectStepsLabel,
            hintText: l10n.projectStepsHint,
            alignLabelWithHint: true,
          ),
        ),
        const SizedBox(height: ArahSpace.sm),
        Text(l10n.projectPlaceLabel, style: context.type.caption),
        const SizedBox(height: ArahSpace.xs),
        ProjectPlaceField(
          location: _location,
          enabled: !_saving,
          onPick: () async {
            final picked = await showProjectPlaceSheet(context);
            if (picked != null && mounted) setState(() => _location = picked);
          },
          onClear: () => setState(() => _location = null),
        ),
        const SizedBox(height: ArahSpace.md),
        Text(l10n.projectPhotosLabel, style: context.type.caption),
        const SizedBox(height: ArahSpace.xs),
        MediaPickerField(draft: _media, enabled: !_saving),
        const SizedBox(height: ArahSpace.md),
        ArahNotice(
          symbol: 'groups',
          tone: ArahTone.neutral,
          child: Text(l10n.projectFormingNotice, style: context.type.bodySm),
        ),
        const SizedBox(height: ArahSpace.md),
        ArahButton(
          key: const ValueKey('project-submit'),
          label: l10n.projectPropose,
          symbol: 'handshake',
          expand: true,
          loading: _saving,
          onPressed: _saving ? null : _submit,
        ),
      ],
    );
  }
}

class OfferHelpSheet extends ConsumerStatefulWidget {
  const OfferHelpSheet({super.key, required this.projectId, required this.need});

  final String projectId;
  final ProjectNeed need;

  @override
  ConsumerState<OfferHelpSheet> createState() => _OfferHelpSheetState();
}

class _OfferHelpSheetState extends ConsumerState<OfferHelpSheet> {
  final _quantity = TextEditingController(text: '1');
  final _note = TextEditingController();
  bool _saving = false;

  @override
  void dispose() {
    _quantity.dispose();
    _note.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context)!;
    final quantity = int.tryParse(_quantity.text.trim());
    if (quantity == null || quantity <= 0) {
      showErrorSnackBar(context, l10n.projectQuantityInvalid);
      return;
    }
    setState(() => _saving = true);
    try {
      final commitment = await ref
          .read(projectsActionsProvider)
          .commit(widget.projectId, widget.need.id, quantity: quantity, note: _note.text);
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.projectHelpOffered);
      Navigator.of(context).pop(commitment);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, projectErrorMessage(l10n, e, conflict: l10n.projectAlreadyOffered));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final need = widget.need;
    return _SheetBody(
      saving: _saving,
      children: [
        Text(l10n.projectOfferHelpTitle, style: context.type.cardTitle),
        const SizedBox(height: ArahSpace.xs),
        Text(need.title, style: context.type.body),
        if (need.requested > 0)
          Text(l10n.projectNeedMissing('${need.missing}', need.unit), style: context.type.caption),
        const SizedBox(height: ArahSpace.lg),
        TextField(
          key: const ValueKey('offer-quantity'),
          controller: _quantity,
          enabled: !_saving,
          keyboardType: TextInputType.number,
          inputFormatters: [FilteringTextInputFormatter.digitsOnly],
          decoration: InputDecoration(labelText: l10n.projectQuantityLabel, suffixText: need.unit.isEmpty ? null : need.unit),
        ),
        const SizedBox(height: ArahSpace.sm),
        TextField(
          key: const ValueKey('offer-note'),
          controller: _note,
          enabled: !_saving,
          maxLength: 300,
          minLines: 1,
          maxLines: 3,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(labelText: l10n.projectNoteLabel, hintText: l10n.projectNoteHint),
        ),
        const SizedBox(height: ArahSpace.sm),
        Text(l10n.projectOfferPrivacy, style: context.type.caption),
        const SizedBox(height: ArahSpace.md),
        ArahButton(
          key: const ValueKey('offer-submit'),
          label: l10n.projectOfferHelp,
          symbol: 'volunteer_activism',
          expand: true,
          loading: _saving,
          onPressed: _saving ? null : _submit,
        ),
      ],
    );
  }
}

class AddNeedSheet extends ConsumerStatefulWidget {
  const AddNeedSheet({super.key, required this.projectId});

  final String projectId;

  @override
  ConsumerState<AddNeedSheet> createState() => _AddNeedSheetState();
}

class _AddNeedSheetState extends ConsumerState<AddNeedSheet> {
  final _title = TextEditingController();
  final _requested = TextEditingController();
  final _unit = TextEditingController();
  String _kind = 'Material';
  bool _saving = false;

  @override
  void dispose() {
    _title.dispose();
    _requested.dispose();
    _unit.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context)!;
    final requested = int.tryParse(_requested.text.trim());
    if (_title.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.requiredField);
      return;
    }
    if (requested == null || requested <= 0) {
      showErrorSnackBar(context, l10n.projectQuantityInvalid);
      return;
    }
    setState(() => _saving = true);
    try {
      final detail = await ref
          .read(projectsActionsProvider)
          .addNeed(widget.projectId, title: _title.text, kind: _kind, requested: requested, unit: _unit.text);
      if (!mounted) return;
      Navigator.of(context).pop(detail);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, projectErrorMessage(l10n, e));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return _SheetBody(
      saving: _saving,
      children: [
        Text(l10n.projectAddNeed, style: context.type.cardTitle),
        const SizedBox(height: ArahSpace.lg),
        TextField(
          controller: _title,
          enabled: !_saving,
          maxLength: 120,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(labelText: l10n.projectNeedTitleLabel),
        ),
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final kind in projectNeedKinds)
              ChoiceChip(
                label: Text(projectNeedKindLabel(l10n, kind)),
                selected: _kind == kind,
                onSelected: _saving ? null : (_) => setState(() => _kind = kind),
              ),
          ],
        ),
        const SizedBox(height: ArahSpace.md),
        Row(
          children: [
            Expanded(
              child: TextField(
                controller: _requested,
                enabled: !_saving,
                keyboardType: TextInputType.number,
                inputFormatters: [FilteringTextInputFormatter.digitsOnly],
                decoration: InputDecoration(labelText: l10n.projectQuantityLabel),
              ),
            ),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: TextField(
                controller: _unit,
                enabled: !_saving,
                maxLength: 30,
                decoration: InputDecoration(labelText: l10n.projectUnitLabel, hintText: l10n.projectUnitHint, counterText: ''),
              ),
            ),
          ],
        ),
        const SizedBox(height: ArahSpace.lg),
        ArahButton(
          label: l10n.projectAddNeed,
          symbol: 'add',
          expand: true,
          loading: _saving,
          onPressed: _saving ? null : _submit,
        ),
      ],
    );
  }
}


/// O local escolhido (ou o convite a escolher), com "tirar".
class ProjectPlaceField extends StatelessWidget {
  const ProjectPlaceField({super.key, required this.location, required this.onPick, this.onClear, this.enabled = true});

  final ProjectLocation? location;
  final VoidCallback onPick;
  final VoidCallback? onClear;
  final bool enabled;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final place = location;
    return ArahListItem(
      key: const ValueKey('project-place'),
      leading: ArahIconTile(symbol: 'place', tone: place == null ? ArahTone.neutral : ArahTone.canopy),
      title: place == null ? l10n.projectPlaceChoose : (place.label ?? l10n.projectPlaceUnnamed),
      subtitle: place == null ? l10n.projectPlaceHint : l10n.projectPlaceOnMap,
      onTap: enabled ? onPick : null,
      trailing: place != null && onClear != null
          ? IconButton(
              key: const ValueKey('project-place-clear'),
              tooltip: l10n.projectPlaceRemove,
              onPressed: enabled ? onClear : null,
              icon: ArahMaterialSymbol('close', size: 20, color: context.appColors.onSurface),
            )
          : (enabled ? const ArahChevron() : null),
    );
  }
}

/// O nome do lugar guardado no projeto tem até [kProjectPlaceLabelMax] letras (a API recusa mais).
const kProjectPlaceLabelMax = 120;

String? projectPlaceLabel(String? name) {
  final trimmed = name?.trim();
  if (trimmed == null || trimmed.isEmpty) return null;
  final chars = trimmed.characters;
  if (chars.length <= kProjectPlaceLabelMax) return trimmed;
  return '${chars.take(kProjectPlaceLabelMax - 1).toString().trimRight()}…';
}
