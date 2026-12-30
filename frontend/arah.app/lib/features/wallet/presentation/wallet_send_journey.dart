import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_journey_shell.dart';
import '../../../core/widgets/arah_loading_indicator.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// Enviar Aratá em três passos, como o `WalletSendJourney` do handoff: quanto, para quem e confirmar.
/// [initialRecipient] e [territoryId] vêm do QR de "Receber": o envio é na moeda do território do
/// link, mesmo que outro território esteja escolhido no app.
class WalletSendJourney extends ConsumerStatefulWidget {
  const WalletSendJourney({super.key, this.initialRecipient, this.territoryId});

  final WalletRecipient? initialRecipient;
  final String? territoryId;

  @override
  ConsumerState<WalletSendJourney> createState() => _WalletSendJourneyState();
}

class _WalletSendJourneyState extends ConsumerState<WalletSendJourney> {
  int _step = 0;
  int? _amountChosen;
  late WalletRecipient? _to = widget.initialRecipient;
  final _note = TextEditingController();
  bool _sending = false;

  /// Não deu para saber se foi: não dá para voltar e mudar o envio, só repetir o mesmo.
  bool _unconfirmed = false;

  /// A mesma chave em novas tentativas: se a rede cair depois de enviar, não envia duas vezes.
  final String _key = newWalletKey();

  @override
  void dispose() {
    _note.dispose();
    super.dispose();
  }

  void _close() {
    if (_sending) return;
    if (context.canPop()) {
      context.pop();
    } else {
      context.go('/wallet');
    }
  }

  Future<void> _send(String territoryId, WalletSummary summary, int amount) async {
    final l10n = AppLocalizations.of(context)!;
    final to = _to;
    if (to == null) return;
    setState(() => _sending = true);
    try {
      await ref.read(walletActionsProvider).transfer(
            territoryId: territoryId,
            toUserId: to.userId,
            amount: amount,
            note: _note.text,
            idempotencyKey: _key,
          );
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.walletSent(formatArata(context, amount, symbol: summary.currencySymbol), to.displayName));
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
        ApiException(statusCode: 409) => l10n.walletInsufficient,
        ApiException(statusCode: 404) => l10n.walletRecipientGone,
        ApiException(:final userMessage) => userMessage,
        _ => l10n.walletSendError,
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final linked = widget.territoryId?.trim();
    final territoryId = linked != null && linked.isNotEmpty ? linked : ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final summaryAsync = ref.watch(walletSummaryProvider(territoryId));
    // Sem o saldo carregado não dá para escolher valor: "Disponível 0" e "passa do saldo" seriam falsos.
    final summaryReady = summaryAsync.hasValue;
    final summary = summaryAsync.valueOrNull ?? WalletSummary(territoryId: territoryId);
    final symbol = summary.currencySymbol;
    final limits = summary.limits;
    final presets = limits.transferPresets;
    final amount = _amountChosen ?? (presets.isNotEmpty ? presets[presets.length > 1 ? 1 : 0] : 0).clamp(0, limits.maxTransfer);
    final overBalance = amount > summary.balance;
    final canContinue = switch (_step) {
      0 => summaryReady && amount > 0 && amount <= limits.maxTransfer && !overBalance,
      1 => _to != null,
      _ => true,
    };

    return PopScope(
      canPop: !_sending,
      child: ArahJourneyShell(
        title: l10n.walletSendTitle(summary.currencyName),
        currentStep: _step,
        totalSteps: 3,
        onClose: _close,
        onBack: _step > 0 && !_sending && !_unconfirmed ? () => setState(() => _step -= 1) : null,
        primaryActionLabel: _step < 2 ? l10n.continueButton : l10n.walletConfirmSend,
        primaryEnabled: !_sending && canContinue,
        primaryLoading: _sending,
        onPrimaryAction: !canContinue || _sending
            ? null
            : () => _step < 2 ? setState(() => _step += 1) : _send(territoryId, summary, amount),
        child: switch (_step) {
          0 when !summaryReady => summaryAsync.hasError
              ? ArahErrorState(
                  message: summaryAsync.error is ApiException
                      ? (summaryAsync.error as ApiException).userMessage
                      : l10n.errorLoad,
                  retryLabel: l10n.tryAgain,
                  onRetry: () => ref.invalidate(walletSummaryProvider(territoryId)),
                )
              : const Padding(
                  padding: EdgeInsets.all(ArahSpace.xl),
                  child: Center(child: ArahLoadingIndicator()),
                ),
          0 => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.walletHowMuch, style: context.type.title),
                const SizedBox(height: ArahSpace.xxs),
                Text(l10n.walletAvailable(formatArata(context, summary.balance, symbol: symbol)), style: context.type.caption),
                WalletAmountPicker(
                  value: amount,
                  onChanged: (v) => setState(() => _amountChosen = v),
                  presets: presets,
                  max: limits.maxTransfer,
                  symbol: symbol,
                ),
                if (overBalance) ...[
                  const SizedBox(height: ArahSpace.md),
                  ArahNotice(
                    symbol: 'warning',
                    tone: ArahTone.alert,
                    child: Text(l10n.walletOverBalance, style: context.type.bodySm),
                  ),
                ],
              ],
            ),
          1 => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.walletToWhom, style: context.type.title),
                const SizedBox(height: ArahSpace.lg),
                WalletRecipientPicker(
                  territoryId: territoryId,
                  selected: _to,
                  onSelected: (p) => setState(() => _to = p),
                ),
                const SizedBox(height: ArahSpace.md),
                TextField(
                  controller: _note,
                  maxLength: 140,
                  textCapitalization: TextCapitalization.sentences,
                  decoration: InputDecoration(labelText: l10n.walletNoteLabel),
                ),
              ],
            ),
          _ => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.walletConfirmTitle, style: context.type.title),
                const SizedBox(height: ArahSpace.lg),
                ArahCard(
                  padding: const EdgeInsets.all(ArahSpace.xl),
                  child: Column(
                    children: [
                      FittedBox(
                        fit: BoxFit.scaleDown,
                        child: Text(
                          formatArata(context, amount, symbol: symbol),
                          style: context.type.hero.copyWith(color: context.appColors.primary),
                        ),
                      ),
                      Text('≈ ${formatArataInReais(context, amount)}', style: context.type.caption),
                      const SizedBox(height: ArahSpace.lg),
                      Row(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          ArahAvatar(name: _to?.displayName ?? '?', size: 32),
                          const SizedBox(width: ArahSpace.sm),
                          Flexible(child: Text(l10n.walletToName(_to?.displayName ?? ''), style: context.type.body)),
                        ],
                      ),
                    ],
                  ),
                ),
                if (_note.text.trim().isNotEmpty) ...[
                  const SizedBox(height: ArahSpace.md),
                  ArahCard(
                    padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
                    child: WalletReviewRow(symbol: 'chat', label: l10n.walletNote, value: _note.text.trim()),
                  ),
                ],
                const SizedBox(height: ArahSpace.md),
                Text(l10n.walletStaysInTerritory, style: context.type.caption, textAlign: TextAlign.center),
              ],
            ),
        },
      ),
    );
  }
}
