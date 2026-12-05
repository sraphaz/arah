import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../demands/presentation/demand_labels.dart' show parseCents;
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/wellness.dart';
import 'wellness_providers.dart';
import 'wellness_widgets.dart';

Future<T?> _sheet<T>(BuildContext context, Widget child) => showModalBottomSheet<T>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      // Sem arrastar para fechar: enquanto salva, fechar não pode parecer que cancelou.
      enableDrag: false,
      builder: (_) => child,
    );

/// Cadastrar (ou editar, com [space]) um espaço.
Future<WellnessSpace?> showWellnessSpaceSheet(BuildContext context, {required String territoryId, WellnessSpace? space}) =>
    _sheet(context, WellnessSpaceSheet(territoryId: territoryId, space: space));

/// Oferecer (ou editar, com [offering]) um serviço; [spaceId] já escolhe o espaço.
Future<WellnessOffering?> showWellnessOfferingSheet(
  BuildContext context, {
  required String territoryId,
  WellnessOffering? offering,
  String? spaceId,
}) =>
    _sheet(context, WellnessOfferingSheet(territoryId: territoryId, offering: offering, spaceId: spaceId));

/// Abrir um horário para um serviço.
Future<WellnessSession?> showWellnessSessionSheet(BuildContext context, {required String territoryId, required WellnessOffering offering}) =>
    _sheet(context, WellnessSessionSheet(territoryId: territoryId, offering: offering));

String _apiError(AppLocalizations l10n, Object e) {
  if (e is ApiException && e.statusCode == 403) return l10n.wellnessOnlyResidents;
  return e is ApiException ? e.userMessage : l10n.wellnessActionError;
}

class _SheetFrame extends StatelessWidget {
  const _SheetFrame({required this.saving, required this.children});

  final bool saving;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: !saving,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(ArahSpace.lg),
          child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: children),
        ),
      ),
    );
  }
}

class WellnessSpaceSheet extends ConsumerStatefulWidget {
  const WellnessSpaceSheet({super.key, required this.territoryId, this.space});

  final String territoryId;
  final WellnessSpace? space;

  @override
  ConsumerState<WellnessSpaceSheet> createState() => _WellnessSpaceSheetState();
}

class _WellnessSpaceSheetState extends ConsumerState<WellnessSpaceSheet> {
  late final _name = TextEditingController(text: widget.space?.name);
  late final _description = TextEditingController(text: widget.space?.description);
  late final _address = TextEditingController(text: widget.space?.address);
  late final Set<String> _categories = {...?widget.space?.categories};
  late bool _open = widget.space?.openToProviders ?? false;
  late bool _active = widget.space?.isActive ?? true;
  late final _media = MediaDraft(widget.space?.media ?? const []);
  bool _saving = false;

  @override
  void dispose() {
    for (final c in [_name, _description, _address]) {
      c.dispose();
    }
    _media.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    if (_name.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.wellnessInvalidForm);
      return;
    }
    setState(() => _saving = true);
    try {
      final saved = await ref.read(wellnessActionsProvider).saveSpace(
            id: widget.space?.id,
            territoryId: widget.territoryId,
            name: _name.text,
            description: _description.text,
            address: _address.text,
            categories: _categories.toList(),
            openToProviders: _open,
            active: _active,
          );
      // As fotos sobem depois do espaço salvo; se falharem, o espaço fica e a pessoa é avisada.
      final mediaOk = await _saveMedia(() => ref.read(wellnessActionsProvider).saveMedia(spaceId: saved.id, draft: _media));
      if (!mounted) return;
      if (mediaOk) showSuccessSnackBar(context, l10n.wellnessSaved);
      Navigator.of(context).pop(saved);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, _apiError(l10n, e));
    }
  }

  Future<bool> _saveMedia(Future<void> Function() save) async {
    try {
      await save();
      return true;
    } catch (_) {
      if (mounted) showErrorSnackBar(context, AppLocalizations.of(context)!.mediaSaveFailed);
      return false;
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final categories = ref.watch(wellnessSettingsProvider).valueOrNull?.categories ?? const <String>[];
    return _SheetFrame(saving: _saving, children: [
      Text(widget.space == null ? l10n.wellnessNewSpace : l10n.wellnessEditSpace, style: context.type.title),
      const SizedBox(height: ArahSpace.md),
      TextField(
        controller: _name,
        enabled: !_saving,
        maxLength: 120,
        textCapitalization: TextCapitalization.words,
        decoration: InputDecoration(labelText: l10n.wellnessSpaceName),
      ),
      TextField(
        controller: _description,
        enabled: !_saving,
        minLines: 2,
        maxLines: 5,
        maxLength: 2000,
        textCapitalization: TextCapitalization.sentences,
        decoration: InputDecoration(labelText: l10n.wellnessDescription, alignLabelWithHint: true),
      ),
      TextField(
        controller: _address,
        enabled: !_saving,
        maxLength: 200,
        decoration: InputDecoration(labelText: l10n.wellnessAddress, helperText: l10n.wellnessAddressHint),
      ),
      const SizedBox(height: ArahSpace.sm),
      Text(l10n.wellnessCategories, style: context.type.caption),
      const SizedBox(height: ArahSpace.xs),
      Wrap(
        spacing: ArahSpace.xs,
        runSpacing: ArahSpace.xs,
        children: [
          for (final c in {...categories, ..._categories})
            FilterChip(
              label: Text(c),
              selected: _categories.contains(c),
              onSelected: _saving
                  ? null
                  : (on) => setState(() => on && _categories.length < 8 ? _categories.add(c) : _categories.remove(c)),
            ),
        ],
      ),
      const SizedBox(height: ArahSpace.sm),
      Text(l10n.wellnessPhotos, style: context.type.caption),
      const SizedBox(height: ArahSpace.xs),
      MediaPickerField(draft: _media, enabled: !_saving),
      const SizedBox(height: ArahSpace.sm),
      SwitchListTile(
        contentPadding: EdgeInsets.zero,
        value: _open,
        onChanged: _saving ? null : (v) => setState(() => _open = v),
        title: Text(l10n.wellnessOpenToProvidersLabel, style: context.type.body),
        subtitle: Text(l10n.wellnessOpenToProvidersHint, style: context.type.caption),
      ),
      if (widget.space != null)
        SwitchListTile(
          contentPadding: EdgeInsets.zero,
          value: _active,
          onChanged: _saving ? null : (v) => setState(() => _active = v),
          title: Text(l10n.wellnessActiveLabel, style: context.type.body),
        ),
      const SizedBox(height: ArahSpace.md),
      ArahButton(label: l10n.wellnessSave, expand: true, loading: _saving, onPressed: _saving ? null : _save),
    ]);
  }
}

class WellnessOfferingSheet extends ConsumerStatefulWidget {
  const WellnessOfferingSheet({super.key, required this.territoryId, this.offering, this.spaceId});

  final String territoryId;
  final WellnessOffering? offering;
  final String? spaceId;

  @override
  ConsumerState<WellnessOfferingSheet> createState() => _WellnessOfferingSheetState();
}

class _WellnessOfferingSheetState extends ConsumerState<WellnessOfferingSheet> {
  late final _title = TextEditingController(text: widget.offering?.title);
  late final _description = TextEditingController(text: widget.offering?.description);
  late final _price = TextEditingController(
    text: (widget.offering?.priceCents ?? 0) == 0 ? '' : (widget.offering!.priceCents / 100).toStringAsFixed(2).replaceAll('.', ','),
  );
  late String? _category = widget.offering?.category;
  late WellnessFormat _format = widget.offering?.format ?? WellnessFormat.group;
  late WellnessPaymentMode _payment = widget.offering?.paymentMode ?? WellnessPaymentMode.inApp;
  late WellnessAudience _audience = widget.offering?.audience ?? WellnessAudience.residentsAndVisitors;
  late int _duration = widget.offering?.durationMinutes ?? 60;
  late int _capacity = widget.offering?.capacity ?? 8;
  late int? _cancellationHours = widget.offering?.cancellationHours;
  late String? _spaceId = widget.offering?.spaceId ?? widget.spaceId;
  late bool _active = widget.offering?.isActive ?? true;
  late final _media = MediaDraft(widget.offering?.media ?? const []);
  bool _saving = false;

  @override
  void dispose() {
    for (final c in [_title, _description, _price]) {
      c.dispose();
    }
    _media.dispose();
    super.dispose();
  }

  Future<void> _save(WellnessSettings settings) async {
    final l10n = AppLocalizations.of(context)!;
    final price = _payment == WellnessPaymentMode.free ? 0 : parseCents(_price.text);
    if (_title.text.trim().isEmpty || _category == null || price == null || (_payment != WellnessPaymentMode.free && price <= 0)) {
      showErrorSnackBar(context, l10n.wellnessInvalidForm);
      return;
    }
    if (price > settings.maxPriceCents) {
      showErrorSnackBar(context, l10n.wellnessPriceTooHigh(wellnessPrice(context, settings.maxPriceCents)));
      return;
    }
    setState(() => _saving = true);
    try {
      final saved = await ref.read(wellnessActionsProvider).saveOffering(
            id: widget.offering?.id,
            territoryId: widget.territoryId,
            spaceId: _spaceId,
            title: _title.text,
            category: _category!,
            description: _description.text,
            format: _format,
            durationMinutes: _duration,
            // O que a tela mostra é o que vai: dentro do teto da configuração.
            capacity: _capacity.clamp(1, settings.maxCapacity).toInt(),
            priceCents: price,
            paymentMode: _payment,
            audience: _audience,
            cancellationHours: _cancellationHours ?? settings.defaultCancellationHours,
            active: _active,
          );
      var mediaOk = true;
      try {
        await ref.read(wellnessActionsProvider).saveMedia(offeringId: saved.id, draft: _media);
      } catch (_) {
        mediaOk = false;
      }
      if (!mounted) return;
      showSuccessSnackBar(context, saved.spaceApproval == WellnessSpaceApproval.pending ? l10n.wellnessSavedAwaitingSpace : l10n.wellnessSaved);
      if (!mediaOk) showErrorSnackBar(context, l10n.mediaSaveFailed);
      Navigator.of(context).pop(saved);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      final needsAccount = e is ApiException && e.statusCode == 409 && _payment == WellnessPaymentMode.inApp;
      showErrorSnackBar(context, needsAccount ? l10n.wellnessNeedsReceivingAccount : _apiError(l10n, e));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final settingsAsync = ref.watch(wellnessSettingsProvider);
    final spaces = ref.watch(wellnessSpacesProvider((territoryId: widget.territoryId, mine: false))).items;
    final mySpaces = ref.watch(wellnessSpacesProvider((territoryId: widget.territoryId, mine: true))).items;
    return settingsAsync.when(
      loading: () => const Padding(padding: EdgeInsets.all(ArahSpace.xl), child: Center(child: CircularProgressIndicator())),
      error: (e, _) => Padding(
        padding: const EdgeInsets.all(ArahSpace.lg),
        child: ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(wellnessSettingsProvider),
        ),
      ),
      data: (settings) {
        final cancellation = _cancellationHours ?? settings.defaultCancellationHours;
        // Espaços onde posso marcar: os meus e os abertos a outros profissionais.
        final options = <String, String>{
          for (final s in mySpaces.where((s) => s.isActive)) s.id: s.name,
          for (final s in spaces.where((s) => s.openToProviders)) s.id: s.name,
        };
        if (_spaceId != null && !options.containsKey(_spaceId)) {
          options[_spaceId!] = widget.offering?.spaceName ?? l10n.wellnessSelectedSpace;
        }
        final fee = settings.feeFor(parseCents(_price.text) ?? 0);
        return _SheetFrame(saving: _saving, children: [
          Text(widget.offering == null ? l10n.wellnessNewService : l10n.wellnessEditService, style: context.type.title),
          const SizedBox(height: ArahSpace.md),
          TextField(
            controller: _title,
            enabled: !_saving,
            maxLength: 120,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(labelText: l10n.wellnessServiceTitle, hintText: l10n.wellnessServiceTitleHint),
          ),
          Text(l10n.wellnessCategory, style: context.type.caption),
          const SizedBox(height: ArahSpace.xs),
          Wrap(
            spacing: ArahSpace.xs,
            runSpacing: ArahSpace.xs,
            children: [
              for (final c in {...settings.categories, if (_category != null) _category!})
                ChoiceChip(label: Text(c), selected: _category == c, onSelected: _saving ? null : (_) => setState(() => _category = c)),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          TextField(
            controller: _description,
            enabled: !_saving,
            minLines: 2,
            maxLines: 5,
            maxLength: 2000,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(labelText: l10n.wellnessDescription, alignLabelWithHint: true),
          ),
          DropdownButtonFormField<String?>(
            value: _spaceId,
            decoration: InputDecoration(labelText: l10n.wellnessPlace),
            items: [
              DropdownMenuItem<String?>(value: null, child: Text(l10n.wellnessPlaceToArrange)),
              for (final e in options.entries) DropdownMenuItem<String?>(value: e.key, child: Text(e.value)),
            ],
            onChanged: _saving ? null : (v) => setState(() => _spaceId = v),
          ),
          if (_spaceId != null && settings.requireSpaceApproval && !mySpaces.any((s) => s.id == _spaceId))
            Padding(
              padding: const EdgeInsets.only(top: ArahSpace.xs),
              child: Text(l10n.wellnessSpaceApprovalHint, style: context.type.caption),
            ),
          const SizedBox(height: ArahSpace.md),
          SegmentedButton<WellnessFormat>(
            segments: [
              for (final f in WellnessFormat.values) ButtonSegment(value: f, label: Text(wellnessFormatLabel(l10n, f))),
            ],
            selected: {_format},
            onSelectionChanged: _saving ? null : (v) => setState(() => _format = v.first),
          ),
          const SizedBox(height: ArahSpace.md),
          _Stepper(
            label: l10n.wellnessDurationLabel,
            value: _duration,
            display: wellnessDuration(_duration),
            min: settings.minDurationMinutes,
            max: settings.maxDurationMinutes,
            step: 15,
            onChanged: _saving ? null : (v) => setState(() => _duration = v),
          ),
          if (_format == WellnessFormat.group) ...[
            const SizedBox(height: ArahSpace.sm),
            _Stepper(
              label: l10n.wellnessCapacityLabel,
              value: _capacity.clamp(1, settings.maxCapacity).toInt(),
              display: '${_capacity.clamp(1, settings.maxCapacity).toInt()}',
              min: 1,
              max: settings.maxCapacity,
              onChanged: _saving ? null : (v) => setState(() => _capacity = v),
            ),
          ],
          const SizedBox(height: ArahSpace.md),
          Text(l10n.wellnessHowToPay, style: context.type.caption),
          const SizedBox(height: ArahSpace.xs),
          Wrap(
            spacing: ArahSpace.xs,
            runSpacing: ArahSpace.xs,
            children: [
              for (final m in WellnessPaymentMode.values)
                ChoiceChip(
                  label: Text(wellnessPaymentModeLabel(l10n, m)),
                  selected: _payment == m,
                  onSelected: _saving ? null : (_) => setState(() => _payment = m),
                ),
            ],
          ),
          if (_payment != WellnessPaymentMode.free) ...[
            const SizedBox(height: ArahSpace.sm),
            TextField(
              controller: _price,
              enabled: !_saving,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              onChanged: (_) => setState(() {}),
              decoration: InputDecoration(labelText: l10n.wellnessPriceLabel, prefixText: 'R\$ '),
            ),
          ],
          if (_payment == WellnessPaymentMode.inApp) ...[
            Text(
              l10n.wellnessFeeInfo(settings.platformFeePercent.toStringAsFixed(settings.platformFeePercent % 1 == 0 ? 0 : 1),
                  wellnessPrice(context, (parseCents(_price.text) ?? 0) - fee)),
              style: context.type.caption,
            ),
            const SizedBox(height: ArahSpace.sm),
            _Stepper(
              label: l10n.wellnessCancellationLabel,
              value: cancellation,
              display: cancellation == 0 ? l10n.wellnessCancelAnytime : l10n.wellnessHoursBefore('$cancellation'),
              min: 0,
              max: settings.maxCancellationHours,
              step: cancellation >= 24 ? 12 : 1,
              onChanged: _saving ? null : (v) => setState(() => _cancellationHours = v),
            ),
          ],
          const SizedBox(height: ArahSpace.md),
          Text(l10n.wellnessWhoCanBook, style: context.type.caption),
          const SizedBox(height: ArahSpace.xs),
          Wrap(
            spacing: ArahSpace.xs,
            runSpacing: ArahSpace.xs,
            children: [
              for (final a in WellnessAudience.values)
                if (a == WellnessAudience.residentsOnly || settings.allowVisitorAudience || _audience == a)
                  ChoiceChip(
                    label: Text(wellnessAudienceLabel(l10n, a)),
                    selected: _audience == a,
                    onSelected: _saving ? null : (_) => setState(() => _audience = a),
                  ),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          Text(l10n.wellnessPhotos, style: context.type.caption),
          const SizedBox(height: ArahSpace.xs),
          MediaPickerField(draft: _media, enabled: !_saving),
          if (widget.offering != null)
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              value: _active,
              onChanged: _saving ? null : (v) => setState(() => _active = v),
              title: Text(l10n.wellnessActiveLabel, style: context.type.body),
            ),
          const SizedBox(height: ArahSpace.md),
          ArahButton(label: l10n.wellnessSave, expand: true, loading: _saving, onPressed: _saving ? null : () => _save(settings)),
        ]);
      },
    );
  }
}

class WellnessSessionSheet extends ConsumerStatefulWidget {
  const WellnessSessionSheet({super.key, required this.territoryId, required this.offering});

  final String territoryId;
  final WellnessOffering offering;

  @override
  ConsumerState<WellnessSessionSheet> createState() => _WellnessSessionSheetState();
}

class _WellnessSessionSheetState extends ConsumerState<WellnessSessionSheet> {
  late DateTime _day = DateTime.now().add(const Duration(days: 1));
  TimeOfDay _time = const TimeOfDay(hour: 7, minute: 0);
  int _weeks = 1;
  bool _saving = false;

  DateTime get _startsAt => DateTime(_day.year, _day.month, _day.day, _time.hour, _time.minute);

  Future<void> _pickDay(int maxDaysAhead) async {
    final now = DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: _day,
      firstDate: DateTime(now.year, now.month, now.day),
      lastDate: now.add(Duration(days: maxDaysAhead)),
    );
    if (picked != null && mounted) setState(() => _day = picked);
  }

  Future<void> _pickTime() async {
    final picked = await showTimePicker(context: context, initialTime: _time);
    if (picked != null && mounted) setState(() => _time = picked);
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      final batch = await ref.read(wellnessActionsProvider).addSessions(widget.territoryId, widget.offering, _startsAt, _weeks);
      if (!mounted) return;
      if (batch.created.isEmpty) {
        setState(() => _saving = false);
        showErrorSnackBar(context, l10n.wellnessSlotOverlap);
        return;
      }
      showSuccessSnackBar(
        context,
        batch.skipped == 0
            ? (batch.created.length == 1 ? l10n.wellnessSlotOpened : l10n.wellnessSlotsOpened('${batch.created.length}'))
            : l10n.wellnessSlotsOpenedSkipped('${batch.created.length}', '${batch.skipped}'),
      );
      Navigator.of(context).pop(batch.created.first);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      final conflict = e is ApiException && e.statusCode == 409;
      showErrorSnackBar(context, conflict ? l10n.wellnessSlotOverlap : _apiError(l10n, e));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final settings = ref.watch(wellnessSettingsProvider).valueOrNull;
    return _SheetFrame(saving: _saving, children: [
      Text(l10n.wellnessOpenSlot, style: context.type.title),
      Text('${widget.offering.title} · ${wellnessDuration(widget.offering.durationMinutes)}', style: context.type.caption),
      const SizedBox(height: ArahSpace.lg),
      ArahCard(
        onTap: _saving ? null : () => _pickDay(settings?.maxDaysAhead ?? 120),
        padding: const EdgeInsets.all(ArahSpace.lg),
        child: Row(
          children: [
            const ArahIconTile(symbol: 'calendar_month', tone: ArahTone.event),
            const SizedBox(width: ArahSpace.md),
            Expanded(child: Text(wellnessDayTitle(context, _day), style: context.type.cardTitle)),
          ],
        ),
      ),
      const SizedBox(height: ArahSpace.sm),
      ArahCard(
        onTap: _saving ? null : _pickTime,
        padding: const EdgeInsets.all(ArahSpace.lg),
        child: Row(
          children: [
            const ArahIconTile(symbol: 'schedule', tone: ArahTone.water),
            const SizedBox(width: ArahSpace.md),
            Expanded(child: Text(wellnessTime(context, _startsAt), style: context.type.cardTitle)),
          ],
        ),
      ),
      if ((settings?.maxRecurringWeeks ?? 1) > 1) ...[
        const SizedBox(height: ArahSpace.sm),
        _Stepper(
          label: l10n.wellnessRepeatWeekly,
          value: _weeks,
          display: _weeks == 1 ? l10n.wellnessOnlyOnce : l10n.wellnessWeeksCount('$_weeks'),
          min: 1,
          max: settings!.maxRecurringWeeks,
          onChanged: _saving ? null : (v) => setState(() => _weeks = v),
        ),
      ],
      const SizedBox(height: ArahSpace.lg),
      ArahButton(label: l10n.wellnessOpenSlot, symbol: 'event_available', expand: true, loading: _saving, onPressed: _saving ? null : _save),
    ]);
  }
}

/// − valor + com rótulo (duração, vagas, prazo de cancelamento).
class _Stepper extends StatelessWidget {
  const _Stepper({
    required this.label,
    required this.value,
    required this.display,
    required this.min,
    required this.max,
    required this.onChanged,
    this.step = 1,
  });

  final String label;
  final int value;
  final String display;
  final int min;
  final int max;
  final int step;
  final ValueChanged<int>? onChanged;

  @override
  Widget build(BuildContext context) {
    final color = context.appColors.onSurface;
    return ArahCard(
      padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
      child: Row(
        children: [
          Expanded(child: Text(label, style: context.type.body)),
          IconButton(
            tooltip: '−',
            onPressed: onChanged == null || value <= min ? null : () => onChanged!((value - step).clamp(min, max).toInt()),
            icon: Icon(Icons.remove, color: color),
          ),
          Text(display, style: context.type.cardTitle),
          IconButton(
            tooltip: '+',
            onPressed: onChanged == null || value >= max ? null : () => onChanged!((value + step).clamp(min, max).toInt()),
            icon: Icon(Icons.add, color: color),
          ),
        ],
      ),
    );
  }
}
