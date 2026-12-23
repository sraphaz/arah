import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/market_fees.dart';
import '../providers/market_fees_provider.dart';
import '../widgets/market_fee_text.dart';

/// Taxa do território: quanto sai de cada venda confirmada pelo app e para onde vai. No modelo de duas camadas
/// (FASE66), a parte do Arah é igual em todo território e a curadoria eleita muda só a parte do território (0 a
/// 10%), que vai ao fundo. No modelo antigo, a curadoria muda a taxa e a divisão. Os demais veem só a leitura.
class TerritoryFeesScreen extends ConsumerWidget {
  const TerritoryFeesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.territoryFeesTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritoryFirst)),
      );
    }
    final async = ref.watch(marketFeesProvider(territoryId));
    return ArahPage(
      title: l10n.territoryFeesTitle,
      body: async.when(
        loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
        error: (e, _) => ArahPageMessage(
          child: ArahEmptyState(
            symbol: 'warning',
            tone: ArahTone.alert,
            title: e is ApiException ? e.userMessage : l10n.territoryFeesLoadError,
            actionLabel: l10n.tryAgain,
            onAction: () => ref.invalidate(marketFeesProvider(territoryId)),
          ),
        ),
        data: (fees) => _FeesForm(key: ValueKey(territoryId), territoryId: territoryId, fees: fees),
      ),
    );
  }
}

class _FeesForm extends ConsumerStatefulWidget {
  const _FeesForm({super.key, required this.territoryId, required this.fees});

  final String territoryId;
  final MarketFees fees;

  @override
  ConsumerState<_FeesForm> createState() => _FeesFormState();
}

class _FeesFormState extends ConsumerState<_FeesForm> {
  late final TextEditingController _product;
  late final TextEditingController _service;
  late final TextEditingController _implementer;
  late final TextEditingController _fund;
  late final TextEditingController _platform;
  bool _saving = false;

  static String _text(double? v) => v == null ? '' : percentLabel(v, languageCode: 'en');

  @override
  void initState() {
    super.initState();
    final f = widget.fees;
    // Duas camadas: os campos são a parte do território; no modelo antigo, a taxa inteira.
    _product = TextEditingController(
        text: _text(f.hasLayers ? f.territoryPercentFor('PRODUCT') : f.percentFor('PRODUCT')));
    _service = TextEditingController(
        text: _text(f.hasLayers ? f.territoryPercentFor('SERVICE') : f.percentFor('SERVICE')));
    _implementer = TextEditingController(text: _text(f.implementerPercent ?? 40));
    _fund = TextEditingController(text: _text(f.territoryFundPercent ?? 30));
    _platform = TextEditingController(text: _text(f.platformPercent ?? 30));
  }

  @override
  void dispose() {
    _product.dispose();
    _service.dispose();
    _implementer.dispose();
    _fund.dispose();
    _platform.dispose();
    super.dispose();
  }

  static double? _parse(TextEditingController c) => double.tryParse(c.text.trim().replaceAll(',', '.'));

  double get _sum => (_parse(_implementer) ?? 0) + (_parse(_fund) ?? 0) + (_parse(_platform) ?? 0);

  bool get _splitValid {
    final values = [_parse(_implementer), _parse(_fund), _parse(_platform)];
    return values.every((v) => v != null && v >= 0) && (_sum - 100).abs() < 0.001;
  }

  double get _rateMax => widget.fees.hasLayers ? widget.fees.territoryMaxPercent : 50;

  bool _rateValid(TextEditingController c) {
    if (c.text.trim().isEmpty) return true;
    final v = _parse(c);
    return v != null && v >= 0 && v <= _rateMax;
  }

  bool get _valid =>
      (widget.fees.hasLayers || _splitValid) && _rateValid(_product) && _rateValid(_service);

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    final repo = ref.read(marketFeesRepositoryProvider);
    setState(() => _saving = true);
    var splitSaved = false;
    try {
      // A divisão primeiro, e só se mudou: se ela for recusada (piso da plataforma, soma), a taxa não muda;
      // mudar só a taxa não reenvia uma divisão que a curadoria não poderia gravar (ex.: definida pela administração).
      final f = widget.fees;
      final splitChanged = !f.hasLayers &&
          (_parse(_implementer) != f.implementerPercent ||
              _parse(_fund) != f.territoryFundPercent ||
              _parse(_platform) != f.platformPercent);
      if (splitChanged) {
        await repo.updateSplit(
          widget.territoryId,
          implementer: _parse(_implementer)!,
          territoryFund: _parse(_fund)!,
          platform: _parse(_platform)!,
        );
        splitSaved = true;
      }
      await repo.updateRates(
        widget.territoryId,
        productPercent: _product.text.trim().isEmpty ? null : _parse(_product),
        servicePercent: _service.text.trim().isEmpty ? null : _parse(_service),
      );
      if (!mounted) return;
      setState(() => _saving = false);
      ref.invalidate(marketFeesProvider(widget.territoryId));
      showSuccessSnackBar(context, widget.fees.hasLayers ? l10n.territoryFeesLayersSaved : l10n.territoryFeesSaved);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      // Mostra o que ficou valendo de fato (a divisão pode ter sido salva e a taxa não).
      if (splitSaved) ref.invalidate(marketFeesProvider(widget.territoryId));
      final floor = e is ApiException && e.code == 'platform_floor';
      showErrorSnackBar(
        context,
        floor
            ? l10n.territoryFeesFloor(percentLabel(widget.fees.minPlatformPercent, languageCode: Localizations.localeOf(context).languageCode))
            : (e is ApiException ? e.userMessage : l10n.territoryFeesSaveError),
      );
    }
  }

  Widget _field(String label, TextEditingController c, {bool enabled = true}) => ArahField(
        label: label,
        child: TextField(
          controller: c,
          enabled: enabled && !_saving,
          keyboardType: const TextInputType.numberWithOptions(decimal: true),
          inputFormatters: [FilteringTextInputFormatter.allow(RegExp(r'[0-9.,]'))],
          onChanged: (_) => setState(() {}),
        ),
      );

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final fees = widget.fees;
    final lang = Localizations.localeOf(context).languageCode;
    final edit = fees.canEdit;
    final layersText = marketFeeLayersText(context, fees);
    if (fees.hasLayers) return _layers(context, l10n, fees, lang, edit, layersText!);
    return ListView(
      padding: const EdgeInsets.all(ArahSpace.page),
      children: [
        Text(l10n.territoryFeesLead, style: context.type.body),
        const SizedBox(height: ArahSpace.md),
        ArahCard(
          tone: ArahCardTone.outline,
          child: Text(marketFeeSentence(context, fees), style: context.type.bodySm),
        ),
        if (!edit) ...[
          const SizedBox(height: ArahSpace.md),
          if (fees.hasSplit)
            Text(
              l10n.storeFeeSplit(
                percentLabel(fees.territoryFundPercent!, languageCode: lang),
                percentLabel(fees.implementerPercent!, languageCode: lang),
                percentLabel(fees.platformPercent!, languageCode: lang),
              ),
              style: context.type.bodySm,
            ),
          const SizedBox(height: ArahSpace.md),
          Text(l10n.territoryFeesReadOnly, style: context.type.small),
        ] else ...[
          const SizedBox(height: ArahSpace.xl),
          ArahSectionLabel(l10n.territoryFeesRatesTitle, symbol: 'percent'),
          const SizedBox(height: ArahSpace.md),
          _field(l10n.territoryFeesProductPercent, _product),
          const SizedBox(height: ArahSpace.md),
          _field(l10n.territoryFeesServicePercent, _service),
          const SizedBox(height: ArahSpace.xl),
          ArahSectionLabel(l10n.territoryFeesSplitTitle, symbol: 'payments'),
          const SizedBox(height: ArahSpace.md),
          _field(l10n.territoryFeesFund, _fund),
          const SizedBox(height: ArahSpace.md),
          _field(l10n.territoryFeesImplementer, _implementer),
          const SizedBox(height: ArahSpace.md),
          _field(l10n.territoryFeesPlatform, _platform),
          const SizedBox(height: ArahSpace.sm),
          Text(l10n.territoryFeesSum(percentLabel(_sum, languageCode: lang)), style: context.type.small),
          Text(l10n.territoryFeesFloor(percentLabel(fees.minPlatformPercent, languageCode: lang)), style: context.type.small),
          const SizedBox(height: ArahSpace.lg),
          ArahButton(
            label: l10n.territoryFeesSave,
            symbol: 'check',
            expand: true,
            loading: _saving,
            onPressed: _valid && !_saving ? _save : null,
          ),
        ],
      ],
    );
  }

  /// Modelo de duas camadas: a frase da taxa, a divisão (Arah + fundo) e, para a curadoria, só a parte do território.
  Widget _layers(BuildContext context, AppLocalizations l10n, MarketFees fees, String lang, bool edit, String layersText) {
    final product = _parse(_product);
    return ListView(
      padding: const EdgeInsets.all(ArahSpace.page),
      children: [
        Text(l10n.territoryFeesLayersLead, style: context.type.body),
        const SizedBox(height: ArahSpace.md),
        ArahCard(
          tone: ArahCardTone.outline,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(marketFeeSentence(context, fees), style: context.type.bodySm),
              const SizedBox(height: ArahSpace.sm),
              Text(layersText, style: context.type.bodySm),
            ],
          ),
        ),
        if (!edit) ...[
          const SizedBox(height: ArahSpace.md),
          Text(l10n.territoryFeesLayersReadOnly, style: context.type.small),
        ] else ...[
          const SizedBox(height: ArahSpace.xl),
          ArahSectionLabel(l10n.territoryFeesLayerTitle, symbol: 'percent'),
          const SizedBox(height: ArahSpace.sm),
          Text(
            l10n.territoryFeesLayerHint(
              percentLabel(fees.territoryMaxPercent, languageCode: lang),
              percentLabel(fees.platformLayerPercent!, languageCode: lang),
            ),
            style: context.type.small,
          ),
          const SizedBox(height: ArahSpace.md),
          _field(l10n.territoryFeesProductPercent, _product),
          const SizedBox(height: ArahSpace.md),
          _field(l10n.territoryFeesServicePercent, _service),
          if (product != null) ...[
            const SizedBox(height: ArahSpace.sm),
            Text(
              l10n.territoryFeesLayerTotal(percentLabel(product + fees.platformLayerPercent!, languageCode: lang)),
              style: context.type.small,
            ),
          ],
          const SizedBox(height: ArahSpace.lg),
          ArahButton(
            label: l10n.territoryFeesSave,
            symbol: 'check',
            expand: true,
            loading: _saving,
            onPressed: _valid && !_saving ? _save : null,
          ),
        ],
      ],
    );
  }
}
