import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_journey_shell.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../map/presentation/providers/map_pins_provider.dart';
import '../../data/models/market_fees.dart';
import '../../data/place_claims.dart';
import '../providers/market_fees_provider.dart';
import '../providers/marketplace_provider.dart';
import '../widgets/market_fee_text.dart';
import '../widgets/place_picker.dart';

/// Abrir uma loja em quatro passos: por onde começar (do zero ou a partir de um lugar do mapa), os dados
/// da loja, como receber (combinar pelo chat ou pelo app, sem mensalidade) e a revisão. No fim a loja está
/// no ar; quem escolheu um lugar do mapa já tem o pedido na curadoria.
class OpenStoreJourneyScreen extends ConsumerStatefulWidget {
  const OpenStoreJourneyScreen({super.key, this.placeId, this.placeName});

  /// Lugar do mapa já escolhido (entrada pela folha do pin).
  final String? placeId;
  final String? placeName;

  @override
  ConsumerState<OpenStoreJourneyScreen> createState() => _OpenStoreJourneyScreenState();
}

enum _Receive { chat, app }

class _OpenStoreJourneyScreenState extends ConsumerState<OpenStoreJourneyScreen> {
  static const int _totalSteps = 4;

  int _step = 0;
  bool _fromMap = false;
  String? _placeId;
  String? _placeName;
  String _query = '';
  _Receive _receive = _Receive.chat;
  bool _submitting = false;
  bool _done = false;
  bool? _claimSent;

  final _name = TextEditingController();
  final _description = TextEditingController();
  final _whatsapp = TextEditingController();
  final _phone = TextEditingController();
  final _instagram = TextEditingController();

  @override
  void initState() {
    super.initState();
    if (widget.placeId != null && widget.placeId!.isNotEmpty) {
      _fromMap = true;
      WidgetsBinding.instance.addPostFrameCallback((_) => _pickPlace(widget.placeId!, widget.placeName ?? ''));
    }
  }

  @override
  void dispose() {
    _name.dispose();
    _description.dispose();
    _whatsapp.dispose();
    _phone.dispose();
    _instagram.dispose();
    super.dispose();
  }

  String? get _territoryId => ref.read(selectedTerritoryIdValueProvider);

  /// Escolhe o lugar e preenche o que as fontes abertas sabem dele (nome, telefone, descrição).
  Future<void> _pickPlace(String id, String name) async {
    setState(() {
      _placeId = id;
      _placeName = name;
      if (name.isNotEmpty) _name.text = name;
    });
    final territoryId = _territoryId;
    if (territoryId == null || territoryId.isEmpty) return;
    final details = await ref.read(mapPlaceDetailsProvider((territoryId, id)).future);
    if (!mounted || details == null || _placeId != id) return;
    setState(() {
      if (_phone.text.isEmpty && (details.phone ?? '').isNotEmpty) _phone.text = details.phone!;
      if (_description.text.isEmpty && (details.description ?? '').isNotEmpty) _description.text = details.description!;
    });
  }

  bool get _canContinue => switch (_step) {
        0 => !_fromMap || _placeId != null,
        1 => _name.text.trim().isNotEmpty,
        _ => true,
      };

  void _close() => context.canPop() ? context.pop() : context.go('/marketplace');

  Future<void> _primary() async {
    if (_done) {
      context.pushReplacement('/add-product-journey');
      return;
    }
    if (_step < _totalSteps - 1) {
      setState(() => _step += 1);
      return;
    }
    await _create();
  }

  Future<void> _create() async {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = _territoryId;
    if (territoryId == null || territoryId.isEmpty) return;
    setState(() => _submitting = true);
    try {
      final description = _description.text.trim();
      await ref.read(marketplaceProvider.notifier).saveMyStore(
            displayName: _name.text.trim(),
            description: description.isEmpty ? null : description,
            phone: _phone.text,
            whatsapp: _whatsapp.text,
            instagram: _instagram.text,
          );
    } catch (e) {
      if (!mounted) return;
      setState(() => _submitting = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorSaveStore);
      return;
    }
    bool? claimSent;
    if (_placeId != null) {
      try {
        await ref.read(placeClaimsRepositoryProvider).claim(territoryId, _placeId!);
        claimSent = true;
      } catch (_) {
        claimSent = false;
      }
    }
    if (!mounted) return;
    setState(() {
      _submitting = false;
      _done = true;
      _claimSent = claimSent;
    });
  }

  void _setupReceiving() {
    final storeId = ref.read(marketplaceProvider).myStore?.id;
    if (storeId == null) {
      context.pushReplacement('/receiving-account');
      return;
    }
    context.pushReplacement('/store-fiscal?storeId=${Uri.encodeQueryComponent(storeId)}');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    if (_done) {
      return ArahJourneyShell(
        title: l10n.openMyStore,
        currentStep: _totalSteps - 1,
        totalSteps: _totalSteps,
        onClose: _close,
        primaryActionLabel: l10n.osFirstProduct,
        onPrimaryAction: _primary,
        secondaryActionLabel: _receive == _Receive.app ? l10n.osSetupReceiving : l10n.osLater,
        onSecondaryAction: _receive == _Receive.app ? _setupReceiving : _close,
        child: _DoneStep(placeName: _placeName, claimSent: _claimSent),
      );
    }
    return ArahJourneyShell(
      title: l10n.openMyStore,
      currentStep: _step,
      totalSteps: _totalSteps,
      onClose: _close,
      onBack: _step > 0 && !_submitting ? () => setState(() => _step -= 1) : null,
      primaryActionLabel: _step == _totalSteps - 1 ? l10n.openMyStore : l10n.continueButton,
      onPrimaryAction: _canContinue && !_submitting ? _primary : null,
      primaryEnabled: _canContinue && !_submitting,
      primaryLoading: _submitting,
      child: switch (_step) {
        0 => _startStep(l10n),
        1 => _detailsStep(l10n),
        2 => _receiveStep(l10n),
        _ => _reviewStep(l10n),
      },
    );
  }

  Widget _option({
    required String symbol,
    required String title,
    required String body,
    required bool selected,
    required VoidCallback onTap,
  }) {
    return ArahCard(
      tone: selected ? ArahCardTone.hi : ArahCardTone.outline,
      onTap: onTap,
      child: Row(
        children: [
          ArahIconTile(symbol: symbol, tone: selected ? ArahTone.canopy : ArahTone.neutral),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: context.type.itemTitle),
                const SizedBox(height: ArahSpace.xxs),
                Text(body, style: context.type.small),
              ],
            ),
          ),
          const SizedBox(width: ArahSpace.sm),
          ArahMaterialSymbol(
            selected ? 'radio_button_checked' : 'radio_button_unchecked',
            size: 22,
            color: selected ? context.appColors.primary : context.appColors.onSurfaceVariant,
          ),
        ],
      ),
    );
  }

  Widget _startStep(AppLocalizations l10n) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.osStartTitle, style: context.type.displayMd),
        const SizedBox(height: ArahSpace.sm),
        Text(l10n.osStartEligibility, style: context.type.bodySm),
        const SizedBox(height: ArahSpace.lg),
        _option(
          symbol: 'storefront',
          title: l10n.osFromScratch,
          body: l10n.osFromScratchBody,
          selected: !_fromMap,
          onTap: () => setState(() {
            // Do zero: esquece o lugar escolhido (não manda pedido de lugar nem mostra na revisão).
            _fromMap = false;
            _placeId = null;
            _placeName = null;
          }),
        ),
        const SizedBox(height: ArahSpace.md),
        _option(
          symbol: 'map',
          title: l10n.osFromMap,
          body: l10n.osFromMapBody,
          selected: _fromMap,
          onTap: () => setState(() => _fromMap = true),
        ),
        if (_fromMap) ...[
          const SizedBox(height: ArahSpace.lg),
          PlacePicker(
            query: _query,
            selectedId: _placeId,
            onQuery: (v) => setState(() => _query = v),
            onPick: (pin) => _pickPlace(pin.entityId!, pin.title),
          ),
        ],
      ],
    );
  }

  Widget _detailsStep(AppLocalizations l10n) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.osDetailsTitle, style: context.type.displayMd),
        const SizedBox(height: ArahSpace.lg),
        ArahField(
          label: l10n.storeNameLabel,
          child: TextField(controller: _name, textInputAction: TextInputAction.next, onChanged: (_) => setState(() {})),
        ),
        const SizedBox(height: ArahSpace.md),
        ArahField(label: l10n.descriptionLabel, child: TextField(controller: _description, maxLines: 3)),
        const SizedBox(height: ArahSpace.md),
        ArahField(
          label: l10n.osWhatsapp,
          child: TextField(controller: _whatsapp, keyboardType: TextInputType.phone, textInputAction: TextInputAction.next),
        ),
        const SizedBox(height: ArahSpace.md),
        ArahField(
          label: l10n.osPhone,
          child: TextField(controller: _phone, keyboardType: TextInputType.phone, textInputAction: TextInputAction.next),
        ),
        const SizedBox(height: ArahSpace.md),
        ArahField(label: l10n.osInstagram, child: TextField(controller: _instagram)),
      ],
    );
  }

  Widget _receiveStep(AppLocalizations l10n) {
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final MarketFees? fees =
        territoryId == null || territoryId.isEmpty ? null : ref.watch(marketFeesProvider(territoryId)).valueOrNull;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.osReceiveTitle, style: context.type.displayMd),
        const SizedBox(height: ArahSpace.lg),
        _option(
          symbol: 'chat',
          title: l10n.osReceiveChat,
          body: l10n.osReceiveChatBody,
          selected: _receive == _Receive.chat,
          onTap: () => setState(() => _receive = _Receive.chat),
        ),
        const SizedBox(height: ArahSpace.md),
        _option(
          symbol: 'payments',
          title: l10n.osReceiveApp,
          body: l10n.osReceiveAppBody,
          selected: _receive == _Receive.app,
          onTap: () => setState(() => _receive = _Receive.app),
        ),
        const SizedBox(height: ArahSpace.lg),
        Text(fees == null ? l10n.storeFeeDetailNoRate : marketFeeSentence(context, fees), style: context.type.small),
      ],
    );
  }

  Widget _reviewStep(AppLocalizations l10n) {
    final lines = <(String, String)>[
      ('storefront', _name.text.trim()),
      if (_description.text.trim().isNotEmpty) ('edit', _description.text.trim()),
      if (_whatsapp.text.trim().isNotEmpty) ('chat', '${l10n.osWhatsapp}: ${_whatsapp.text.trim()}'),
      if (_phone.text.trim().isNotEmpty) ('chat', '${l10n.osPhone}: ${_phone.text.trim()}'),
      if (_instagram.text.trim().isNotEmpty) ('photo_camera', '${l10n.osInstagram}: ${_instagram.text.trim()}'),
      if (_placeName != null && _placeName!.isNotEmpty) ('place', l10n.osReviewPlace(_placeName!)),
      ('payments', _receive == _Receive.app ? l10n.osReceiveApp : l10n.osReceiveChat),
    ];
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.osReviewTitle, style: context.type.displayMd),
        const SizedBox(height: ArahSpace.lg),
        ArahCard(
          tone: ArahCardTone.outline,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              for (final (symbol, text) in lines)
                Padding(
                  padding: const EdgeInsets.symmetric(vertical: ArahSpace.xs),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      ArahMaterialSymbol(symbol, size: 20, color: context.appColors.onSurfaceVariant),
                      const SizedBox(width: ArahSpace.md),
                      Expanded(child: Text(text, style: context.type.body)),
                    ],
                  ),
                ),
            ],
          ),
        ),
      ],
    );
  }
}

class _DoneStep extends StatelessWidget {
  const _DoneStep({required this.placeName, required this.claimSent});

  final String? placeName;
  final bool? claimSent;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      children: [
        const SizedBox(height: ArahSpace.xl),
        const ArahIconTile(symbol: 'storefront', size: 72),
        const SizedBox(height: ArahSpace.lg),
        Text(l10n.osDoneTitle, textAlign: TextAlign.center, style: context.type.displayMd),
        const SizedBox(height: ArahSpace.sm),
        Text(l10n.osDoneBody, textAlign: TextAlign.center, style: context.type.body),
        if (claimSent != null) ...[
          const SizedBox(height: ArahSpace.lg),
          ArahCard(
            tone: ArahCardTone.outline,
            child: Text(
              claimSent! ? l10n.osDoneClaim(placeName ?? '') : l10n.osDoneClaimFailed,
              style: context.type.bodySm,
            ),
          ),
        ],
      ],
    );
  }
}
