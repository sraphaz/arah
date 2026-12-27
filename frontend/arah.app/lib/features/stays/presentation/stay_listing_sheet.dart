import 'package:flutter/foundation.dart' show setEquals;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../demands/presentation/demand_labels.dart' show parseCents;
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/stay.dart';
import 'stay_map.dart';
import 'stay_place_picker.dart';
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// Anunciar (ou editar, com [listing]) uma hospedagem.
Future<StayListing?> showStayListingSheet(BuildContext context, {required String territoryId, StayListing? listing}) {
  return showModalBottomSheet<StayListing>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    // Sem arrastar para fechar: enquanto salva, fechar não pode parecer que cancelou.
    enableDrag: false,
    builder: (_) => StayListingSheet(territoryId: territoryId, listing: listing),
  );
}

class StayListingSheet extends ConsumerStatefulWidget {
  const StayListingSheet({super.key, required this.territoryId, this.listing});

  final String territoryId;
  final StayListing? listing;

  @override
  ConsumerState<StayListingSheet> createState() => _StayListingSheetState();
}

class _StayListingSheetState extends ConsumerState<StayListingSheet> {
  late final _title = TextEditingController(text: widget.listing?.title);
  late final _description = TextEditingController(text: widget.listing?.description);
  late final _rules = TextEditingController(text: widget.listing?.houseRules);
  late final _price = TextEditingController(text: _amountText(widget.listing?.nightlyPriceCents));
  late final _weekPrice = TextEditingController(text: _amountText(widget.listing?.weekPriceCents));
  late final _monthPrice = TextEditingController(text: _amountText(widget.listing?.monthPriceCents));
  late final _cleaning = TextEditingController(
    text: (widget.listing?.cleaningFeeCents ?? 0) == 0 ? '' : _amountText(widget.listing!.cleaningFeeCents),
  );
  late final _instructions = TextEditingController(text: widget.listing?.checkInInstructions);
  late bool _instant = widget.listing?.instantBook ?? false;
  late final _rulesBefore = widget.listing?.instantRules ?? const StayInstantRules();
  late final _maxNights = TextEditingController(text: '${_rulesBefore.maxNights ?? ''}');
  late final _noticeDays = TextEditingController(text: '${_rulesBefore.minNoticeDays ?? ''}');
  late bool _verifiedOnly = _rulesBefore.verifiedOnly;
  late Set<StayAmenity> _amenities = widget.listing?.amenities ?? const {};
  late StayKind _kind = widget.listing?.kind ?? StayKind.wholeHome;
  late int _guests = widget.listing?.maxGuests ?? 2;
  late int _minNights = widget.listing?.minNights ?? 1;
  late final _media = MediaDraft(widget.listing?.media ?? const []);
  late StayLocation? _place = widget.listing?.location;
  bool _placeChanged = false;
  bool _saving = false;

  static String _amountText(int? cents) => cents == null ? '' : (cents / 100).toStringAsFixed(2).replaceAll('.', ',');

  /// O valor de um campo opcional: vazio é 0; null quando não dá para entender.
  static int? _optionalCents(TextEditingController field) => field.text.trim().isEmpty ? 0 : parseCents(field.text);

  /// O número de uma regra opcional: vazio é 0; null fora de 1 a [max].
  static int? _optionalCount(TextEditingController field, int max) {
    final text = field.text.trim();
    if (text.isEmpty) return 0;
    final value = int.tryParse(text);
    return value != null && value >= 1 && value <= max ? value : null;
  }

  @override
  void dispose() {
    for (final c in [_title, _description, _rules, _price, _weekPrice, _monthPrice, _maxNights, _noticeDays, _cleaning, _instructions]) {
      c.dispose();
    }
    _media.dispose();
    super.dispose();
  }

  Future<void> _pickPlace() async {
    final place = await pickStayPlace(context, territoryId: widget.territoryId, initial: _place);
    if (place == null || !mounted) return;
    setState(() {
      _place = place;
      _placeChanged = true;
    });
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    final price = parseCents(_price.text);
    final cleaning = _optionalCents(_cleaning);
    final (week, month) = (_optionalCents(_weekPrice), _optionalCents(_monthPrice));
    if (_title.text.trim().isEmpty || price == null || cleaning == null || week == null || month == null) {
      showErrorSnackBar(context, l10n.stayInvalidForm);
      return;
    }
    // Só o que mudou aqui vai para a API: senão, uma cópia velha desfaria uma mudança de outro aparelho.
    final newWeek = week == (widget.listing?.weekPriceCents ?? 0) ? null : week;
    final newMonth = month == (widget.listing?.monthPriceCents ?? 0) ? null : month;
    if ([newWeek, newMonth].any((long) => long != null && long > 0 && long >= price)) {
      showErrorSnackBar(context, l10n.stayLongStayInvalid);
      return;
    }
    // Com a reserva automática desligada, as regras não aparecem e ficam como estavam.
    final maxNights = _instant ? _optionalCount(_maxNights, StayInstantRules.nightsLimit) : _rulesBefore.maxNights ?? 0;
    final noticeDays = _instant ? _optionalCount(_noticeDays, StayInstantRules.noticeLimit) : _rulesBefore.minNoticeDays ?? 0;
    if (maxNights == null || noticeDays == null) {
      showErrorSnackBar(context, l10n.stayInstantRulesInvalid);
      return;
    }
    setState(() => _saving = true);
    try {
      final saved = await ref.read(staysActionsProvider).save(
            id: widget.listing?.id,
            territoryId: widget.territoryId,
            title: _title.text.trim(),
            description: _description.text,
            kind: _kind,
            maxGuests: _guests,
            nightlyPriceCents: price,
            minNights: _minNights,
            houseRules: _rules.text,
            active: widget.listing?.isActive ?? true,
            cleaningFeeCents: cleaning,
            instantBook: _instant,
            checkInInstructions: _instructions.text,
            // Só se mudou aqui: senão, uma cópia velha apagaria o que foi marcado noutro aparelho.
            amenities: setEquals(_amenities, widget.listing?.amenities ?? const {}) ? null : _amenities,
            weekPriceCents: newWeek,
            monthPriceCents: newMonth,
            instantMaxNights: maxNights == (_rulesBefore.maxNights ?? 0) ? null : maxNights,
            instantMinNoticeDays: noticeDays == (_rulesBefore.minNoticeDays ?? 0) ? null : noticeDays,
            instantVerifiedOnly: !_instant || _verifiedOnly == _rulesBefore.verifiedOnly ? null : _verifiedOnly,
          );
      // O lugar e as fotos vão depois do anúncio salvo; se falharem, o anúncio fica e a pessoa é avisada.
      var placeFailed = false;
      if (_placeChanged) {
        try {
          await ref.read(staysActionsProvider).saveLocation(saved.id, _place);
        } catch (_) {
          placeFailed = true;
        }
      }
      var mediaFailed = false;
      try {
        await ref.read(staysActionsProvider).saveMedia(saved, _media);
      } catch (_) {
        mediaFailed = true;
      }
      if (!mounted) return;
      if (placeFailed || mediaFailed) {
        showErrorSnackBar(context, [if (placeFailed) l10n.stayLocationFailed, if (mediaFailed) l10n.mediaSaveFailed].join(' '));
      } else {
        showSuccessSnackBar(context, widget.listing == null ? l10n.stayCreated : l10n.staySaved);
      }
      Navigator.of(context).pop(saved);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      final forbidden = e is ApiException && e.statusCode == 403;
      showErrorSnackBar(context, forbidden ? l10n.stayOnlyResidents : (e is ApiException ? e.userMessage : l10n.stayActionError));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: !_saving,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(ArahSpace.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(widget.listing == null ? l10n.stayNewTitle : l10n.stayEditTitle, style: context.type.title),
              const SizedBox(height: ArahSpace.md),
              Wrap(
                spacing: ArahSpace.xs,
                runSpacing: ArahSpace.xs,
                children: [
                  for (final kind in StayKind.values)
                    ChoiceChip(
                      label: Text(stayKindLabel(l10n, kind)),
                      selected: _kind == kind,
                      onSelected: _saving ? null : (_) => setState(() => _kind = kind),
                    ),
                ],
              ),
              const SizedBox(height: ArahSpace.md),
              TextField(
                controller: _title,
                enabled: !_saving,
                maxLength: 120,
                textCapitalization: TextCapitalization.sentences,
                decoration: InputDecoration(labelText: l10n.stayTitleLabel),
              ),
              TextField(
                controller: _description,
                enabled: !_saving,
                minLines: 2,
                maxLines: 5,
                maxLength: 2000,
                textCapitalization: TextCapitalization.sentences,
                decoration: InputDecoration(labelText: l10n.stayDescriptionLabel, alignLabelWithHint: true),
              ),
              MediaPickerField(draft: _media, enabled: !_saving),
              const SizedBox(height: ArahSpace.md),
              TextField(
                controller: _price,
                enabled: !_saving,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: InputDecoration(labelText: l10n.stayPriceLabel, prefixText: 'R\$ '),
              ),
              const SizedBox(height: ArahSpace.md),
              TextField(
                controller: _weekPrice,
                enabled: !_saving,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: InputDecoration(labelText: l10n.stayWeekPriceLabel, prefixText: 'R\$ '),
              ),
              const SizedBox(height: ArahSpace.md),
              TextField(
                controller: _monthPrice,
                enabled: !_saving,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: InputDecoration(labelText: l10n.stayMonthPriceLabel, prefixText: 'R\$ ', helperText: l10n.stayLongStayHint),
              ),
              const SizedBox(height: ArahSpace.md),
              TextField(
                controller: _cleaning,
                enabled: !_saving,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: InputDecoration(labelText: l10n.stayCleaningLabel, prefixText: 'R\$ ', helperText: l10n.stayCleaningHint),
              ),
              const SizedBox(height: ArahSpace.md),
              StayCounter(
                label: l10n.stayMaxGuestsLabel,
                value: _guests,
                min: 1,
                max: 30,
                onChanged: (v) => setState(() => _guests = v),
                decreaseLabel: l10n.stayFewerGuests,
                increaseLabel: l10n.stayMoreGuests,
              ),
              const SizedBox(height: ArahSpace.sm),
              StayCounter(
                label: l10n.stayMinNightsLabel,
                value: _minNights,
                min: 1,
                max: 30,
                onChanged: (v) => setState(() => _minNights = v),
                decreaseLabel: l10n.stayFewerNights,
                increaseLabel: l10n.stayMoreNights,
              ),
              const SizedBox(height: ArahSpace.md),
              Text(l10n.stayAmenitiesTitle, style: context.type.cardTitle),
              const SizedBox(height: ArahSpace.xs),
              StayAmenityPicker(
                selected: _amenities,
                onChanged: _saving ? null : (chosen) => setState(() => _amenities = chosen),
              ),
              const SizedBox(height: ArahSpace.md),
              TextField(
                controller: _rules,
                enabled: !_saving,
                minLines: 2,
                maxLines: 5,
                maxLength: 2000,
                textCapitalization: TextCapitalization.sentences,
                decoration: InputDecoration(labelText: l10n.stayRulesLabel, alignLabelWithHint: true),
              ),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                value: _instant,
                onChanged: _saving ? null : (v) => setState(() => _instant = v),
                title: Text(l10n.stayInstantLabel, style: context.type.body),
                subtitle: Text(l10n.stayInstantHint, style: context.type.caption),
              ),
              if (_instant) ...[
                Text(l10n.stayInstantRulesHint, style: context.type.caption),
                const SizedBox(height: ArahSpace.sm),
                TextField(
                  controller: _maxNights,
                  enabled: !_saving,
                  keyboardType: TextInputType.number,
                  decoration: InputDecoration(labelText: l10n.stayInstantMaxNightsLabel),
                ),
                const SizedBox(height: ArahSpace.md),
                TextField(
                  controller: _noticeDays,
                  enabled: !_saving,
                  keyboardType: TextInputType.number,
                  decoration: InputDecoration(labelText: l10n.stayInstantNoticeLabel),
                ),
                SwitchListTile(
                  contentPadding: EdgeInsets.zero,
                  value: _verifiedOnly,
                  onChanged: _saving ? null : (v) => setState(() => _verifiedOnly = v),
                  title: Text(l10n.stayInstantVerifiedLabel, style: context.type.body),
                ),
              ],
              TextField(
                controller: _instructions,
                enabled: !_saving,
                minLines: 2,
                maxLines: 5,
                maxLength: 2000,
                textCapitalization: TextCapitalization.sentences,
                decoration: InputDecoration(labelText: l10n.stayInstructionsLabel, alignLabelWithHint: true),
              ),
              Text(l10n.stayInstructionsHint, style: context.type.caption),
              const SizedBox(height: ArahSpace.md),
              Text(l10n.stayPlaceLabel, style: context.type.cardTitle),
              const SizedBox(height: ArahSpace.xs),
              if (_place case final place?) ...[
                StayLocationMap(location: place, height: 140),
                const SizedBox(height: ArahSpace.xs),
                Text(l10n.stayRegionHost(stayRadiusText(context, place.radiusMeters)), style: context.type.caption),
              ] else
                Text(l10n.stayPlaceHint, style: context.type.caption),
              const SizedBox(height: ArahSpace.sm),
              Wrap(
                spacing: ArahSpace.sm,
                runSpacing: ArahSpace.sm,
                children: [
                  ArahButton(
                    label: _place == null ? l10n.stayMarkPlace : l10n.stayChangePlace,
                    symbol: 'place',
                    kind: ArahButtonKind.secondary,
                    size: ArahButtonSize.sm,
                    onPressed: _saving ? null : _pickPlace,
                  ),
                  if (_place != null)
                    ArahButton(
                      label: l10n.stayRemovePlace,
                      kind: ArahButtonKind.ghost,
                      size: ArahButtonSize.sm,
                      onPressed: _saving
                          ? null
                          : () => setState(() {
                                _place = null;
                                _placeChanged = true;
                              }),
                    ),
                ],
              ),
              const SizedBox(height: ArahSpace.sm),
              Text(l10n.stayPrivacyNote, style: context.type.caption),
              const SizedBox(height: ArahSpace.lg),
              ArahButton(
                label: widget.listing == null ? l10n.stayPublish : l10n.saveChanges,
                symbol: widget.listing == null ? 'cottage' : 'check',
                expand: true,
                loading: _saving,
                onPressed: _saving ? null : _save,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
