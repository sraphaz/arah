import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_journey_shell.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

typedef WalletGrant = ({String toUserId, int amount, String reason, String idempotencyKey});

/// Os textos que mudam entre dar um crédito e usar a caixa comum.
typedef WalletGrantTexts = ({
  String title,
  String toWhom,
  String howMuch,
  String available,
  String reason,
  String reasonHint,
  String isPublic,
  String confirm,
  String conflict,
});

/// A curadoria destina um valor a alguém em três passos: para quem, quanto e por quê, e confirmar.
/// De onde o valor sai (créditos do mês ou caixa comum) quem abre a jornada decide em [onConfirm].
class WalletGrantJourney extends StatefulWidget {
  const WalletGrantJourney({
    super.key,
    required this.territoryId,
    required this.symbol,
    required this.max,
    required this.presets,
    required this.texts,
    required this.backRoute,
    required this.onConfirm,
  });

  final String territoryId;
  final String symbol;
  final int max;

  /// Atalhos de valor; os que passam de [max] não aparecem.
  final List<int> presets;
  final WalletGrantTexts texts;

  /// Para onde ir ao fechar quando a jornada foi aberta por um link.
  final String backRoute;
  final Future<void> Function(WalletGrant grant) onConfirm;

  @override
  State<WalletGrantJourney> createState() => _WalletGrantJourneyState();
}

class _WalletGrantJourneyState extends State<WalletGrantJourney> {
  int _step = 0;
  WalletRecipient? _to;
  int? _amountChosen;
  final _reason = TextEditingController();
  bool _sending = false;

  /// Não deu para saber se foi: não dá para voltar e mudar o pedido, só repetir o mesmo.
  bool _unconfirmed = false;

  /// A mesma chave em novas tentativas: se a rede cair depois de confirmar, não lança duas vezes.
  final String _key = newWalletKey();

  @override
  void dispose() {
    _reason.dispose();
    super.dispose();
  }

  void _close() {
    if (_sending) return;
    if (context.canPop()) {
      context.pop();
    } else {
      context.go(widget.backRoute);
    }
  }

  Future<void> _confirm(int amount) async {
    final l10n = AppLocalizations.of(context)!;
    final to = _to;
    if (to == null) return;
    setState(() {
      _sending = true;
      // O valor confirmado não muda mais, mesmo que os atalhos mudem com o saldo novo.
      _amountChosen = amount;
    });
    try {
      await widget.onConfirm((toUserId: to.userId, amount: amount, reason: _reason.text, idempotencyKey: _key));
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.walletCreditGiven(formatArata(context, amount, symbol: widget.symbol), to.displayName));
      _sending = false;
      _close();
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _sending = false;
        _unconfirmed = isWalletWriteUnconfirmed(e);
      });
      showErrorSnackBar(context, switch (e) {
        _ when _unconfirmed => l10n.walletUnconfirmed,
        ApiException(statusCode: 409) => widget.texts.conflict,
        ApiException(statusCode: 403) => l10n.walletCuratorsOnly,
        ApiException(:final userMessage) => userMessage,
        _ => l10n.walletSendError,
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final texts = widget.texts;
    final symbol = widget.symbol;
    final presets = widget.presets.where((p) => p <= widget.max).toList();
    final amount = _amountChosen ?? (presets.isNotEmpty ? presets.first : 0);
    final reason = _reason.text.trim();
    final canContinue = switch (_step) {
      0 => _to != null,
      1 => amount > 0 && amount <= widget.max && reason.length >= 3,
      _ => true,
    };

    return PopScope(
      canPop: !_sending,
      child: ArahJourneyShell(
        title: texts.title,
        currentStep: _step,
        totalSteps: 3,
        onClose: _close,
        onBack: _step > 0 && !_sending && !_unconfirmed ? () => setState(() => _step -= 1) : null,
        primaryActionLabel: _step < 2 ? l10n.continueButton : texts.confirm,
        primaryEnabled: !_sending && canContinue,
        primaryLoading: _sending,
        onPrimaryAction: !canContinue || _sending ? null : () => _step < 2 ? setState(() => _step += 1) : _confirm(amount),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: switch (_step) {
            0 => [
                Text(texts.toWhom, style: context.type.title),
                const SizedBox(height: ArahSpace.lg),
                WalletRecipientPicker(
                  territoryId: widget.territoryId,
                  selected: _to,
                  onSelected: (p) => setState(() => _to = p),
                ),
              ],
            1 => [
                Text(texts.howMuch, style: context.type.title),
                const SizedBox(height: ArahSpace.xxs),
                Text(texts.available, style: context.type.caption),
                WalletAmountPicker(
                  value: amount,
                  onChanged: (v) => setState(() => _amountChosen = v),
                  presets: presets,
                  max: widget.max,
                  symbol: symbol,
                ),
                const SizedBox(height: ArahSpace.md),
                TextField(
                  controller: _reason,
                  maxLength: 140,
                  textCapitalization: TextCapitalization.sentences,
                  decoration: InputDecoration(labelText: texts.reason, helperText: texts.reasonHint),
                  onChanged: (_) => setState(() {}),
                ),
              ],
            _ => [
                Text(l10n.walletConfirmTitle, style: context.type.title),
                const SizedBox(height: ArahSpace.lg),
                ArahCard(
                  padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
                  child: Column(
                    children: [
                      WalletReviewRow(symbol: 'account_circle', label: l10n.walletReceiver, value: _to?.displayName ?? ''),
                      WalletReviewRow(symbol: 'payments', label: l10n.walletAmount, value: formatArata(context, amount, symbol: symbol)),
                      WalletReviewRow(symbol: 'chat', label: texts.reason, value: reason),
                    ],
                  ),
                ),
                const SizedBox(height: ArahSpace.md),
                ArahNotice(
                  symbol: 'visibility',
                  tone: ArahTone.water,
                  child: Text(texts.isPublic, style: context.type.bodySm),
                ),
              ],
          },
        ),
      ),
    );
  }
}
