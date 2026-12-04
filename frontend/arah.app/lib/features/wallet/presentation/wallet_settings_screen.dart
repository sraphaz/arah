import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';

/// Lê "20, 50 80" como [20, 50, 80] (ignora o que não for número positivo).
List<int> parseWalletPresets(String text) => text
    .split(RegExp(r'[,;\s]+'))
    .map((v) => int.tryParse(v.trim()) ?? 0)
    .where((v) => v > 0)
    .toSet()
    .toList()
  ..sort();

/// A curadoria ajusta a moeda do território: nome, símbolo, teto de créditos do mês, máximos por
/// envio e por crédito e os atalhos de valor. Sem ajuste, valem os padrões do deploy.
class WalletSettingsScreen extends ConsumerWidget {
  const WalletSettingsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final async = ref.watch(walletSettingsProvider(territoryId));
    return async.when(
      loading: () => ArahPage(title: l10n.walletSettingsTitle, body: const Center(child: CircularProgressIndicator())),
      error: (e, _) => ArahPage(
        title: l10n.walletSettingsTitle,
        body: ArahPageMessage(
          child: ArahErrorState(
            message: e is ApiException ? e.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(walletSettingsProvider(territoryId)),
          ),
        ),
      ),
      data: (settings) => _WalletSettingsForm(key: ValueKey(settings.updatedAt), territoryId: territoryId, settings: settings),
    );
  }
}

class _WalletSettingsForm extends ConsumerStatefulWidget {
  const _WalletSettingsForm({super.key, required this.territoryId, required this.settings});

  final String territoryId;
  final WalletSettings settings;

  @override
  ConsumerState<_WalletSettingsForm> createState() => _WalletSettingsFormState();
}

class _WalletSettingsFormState extends ConsumerState<_WalletSettingsForm> {
  late final _name = TextEditingController(text: widget.settings.currencyName);
  late final _symbol = TextEditingController(text: widget.settings.currencySymbol);
  late final _cap = TextEditingController(text: '${widget.settings.monthlyCreditCap}');
  late final _maxTransfer = TextEditingController(text: '${widget.settings.limits.maxTransfer}');
  late final _maxCredit = TextEditingController(text: '${widget.settings.limits.maxCredit}');
  late final _transferPresets = TextEditingController(text: widget.settings.limits.transferPresets.join(', '));
  late final _creditPresets = TextEditingController(text: widget.settings.limits.creditPresets.join(', '));
  bool _saving = false;

  @override
  void dispose() {
    for (final c in [_name, _symbol, _cap, _maxTransfer, _maxCredit, _transferPresets, _creditPresets]) {
      c.dispose();
    }
    super.dispose();
  }

  int _int(TextEditingController c) => int.tryParse(c.text.trim()) ?? -1;

  /// Mensagem do primeiro problema do formulário (null: pode salvar).
  String? _problem(AppLocalizations l10n) {
    if (_name.text.trim().isEmpty || _name.text.trim().length > 40) return l10n.walletSettingsNameInvalid;
    if (_symbol.text.trim().isEmpty || _symbol.text.trim().length > 6) return l10n.walletSettingsSymbolInvalid;
    final maxTransfer = _int(_maxTransfer);
    final maxCredit = _int(_maxCredit);
    if (_int(_cap) < 0 || maxTransfer < 1 || maxCredit < 1) return l10n.walletSettingsAmountsInvalid;
    final transfer = parseWalletPresets(_transferPresets.text);
    final credit = parseWalletPresets(_creditPresets.text);
    if (transfer.length > 6 || credit.length > 6 || transfer.any((v) => v > maxTransfer) || credit.any((v) => v > maxCredit)) {
      return l10n.walletSettingsPresetsInvalid;
    }
    return null;
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    final problem = _problem(l10n);
    if (problem != null) {
      showErrorSnackBar(context, problem);
      return;
    }
    setState(() => _saving = true);
    try {
      await ref.read(walletActionsProvider).updateSettings(
            territoryId: widget.territoryId,
            currencyName: _name.text,
            currencySymbol: _symbol.text,
            monthlyCreditCap: _int(_cap),
            maxTransfer: _int(_maxTransfer),
            maxCredit: _int(_maxCredit),
            transferPresets: parseWalletPresets(_transferPresets.text),
            creditPresets: parseWalletPresets(_creditPresets.text),
          );
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.walletSettingsSaved);
      if (context.canPop()) {
        context.pop();
      } else {
        setState(() => _saving = false);
      }
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(
        context,
        e is ApiException && e.statusCode == 403 ? l10n.walletCuratorsOnly : (e is ApiException ? e.userMessage : l10n.errorSave),
      );
    }
  }

  Widget _number(TextEditingController c, String label, {String? helper}) => TextField(
        controller: c,
        enabled: !_saving,
        keyboardType: TextInputType.number,
        inputFormatters: [FilteringTextInputFormatter.digitsOnly],
        decoration: InputDecoration(labelText: label, helperText: helper),
      );

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahPage(
      title: l10n.walletSettingsTitle,
      body: ArahPageList(
        gap: ArahSpace.md,
        children: [
          ArahNotice(
            symbol: 'tune',
            tone: ArahTone.water,
            child: Text(
              widget.settings.customized ? l10n.walletSettingsCustomized : l10n.walletSettingsDefaults,
              style: context.type.bodySm,
            ),
          ),
          ArahEyebrow(l10n.walletSettingsCurrency),
          TextField(
            controller: _name,
            enabled: !_saving,
            maxLength: 40,
            decoration: InputDecoration(labelText: l10n.walletSettingsName),
          ),
          TextField(
            controller: _symbol,
            enabled: !_saving,
            maxLength: 6,
            decoration: InputDecoration(labelText: l10n.walletSettingsSymbol),
          ),
          ArahEyebrow(l10n.walletSettingsLimits),
          _number(_cap, l10n.walletSettingsMonthlyCap, helper: l10n.walletSettingsMonthlyCapHint),
          _number(_maxTransfer, l10n.walletSettingsMaxTransfer),
          _number(_maxCredit, l10n.walletSettingsMaxCredit),
          ArahEyebrow(l10n.walletSettingsShortcuts),
          TextField(
            controller: _transferPresets,
            enabled: !_saving,
            decoration: InputDecoration(labelText: l10n.walletSettingsTransferPresets, helperText: l10n.walletSettingsPresetsHint),
          ),
          TextField(
            controller: _creditPresets,
            enabled: !_saving,
            decoration: InputDecoration(labelText: l10n.walletSettingsCreditPresets, helperText: l10n.walletSettingsPresetsHint),
          ),
          const SizedBox(height: ArahSpace.sm),
          ArahButton(label: l10n.save, expand: true, loading: _saving, onPressed: _saving ? null : _save),
        ],
      ),
    );
  }
}
