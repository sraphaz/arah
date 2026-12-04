import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_journey_shell.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// A curadoria dá um crédito comunitário em três passos: para quem, quanto e por quê, e confirmar.
/// O crédito entra na lista pública e respeita o teto do mês do território.
class WalletGiveCreditJourney extends ConsumerStatefulWidget {
  const WalletGiveCreditJourney({super.key});

  @override
  ConsumerState<WalletGiveCreditJourney> createState() => _WalletGiveCreditJourneyState();
}

class _WalletGiveCreditJourneyState extends ConsumerState<WalletGiveCreditJourney> {
  int _step = 0;
  WalletRecipient? _to;
  int? _amountChosen;
  final _reason = TextEditingController();
  bool _sending = false;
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
      context.go('/wallet/credits');
    }
  }

  Future<void> _give(String territoryId, WalletSummary summary, int amount) async {
    final l10n = AppLocalizations.of(context)!;
    final to = _to;
    if (to == null) return;
    setState(() => _sending = true);
    try {
      await ref.read(walletActionsProvider).credit(
            territoryId: territoryId,
            toUserId: to.userId,
            amount: amount,
            reason: _reason.text,
            idempotencyKey: _key,
          );
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.walletCreditGiven(formatArata(context, amount, symbol: summary.currencySymbol), to.displayName));
      _sending = false;
      _close();
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      final message = e is ApiException && e.statusCode == 409
          ? l10n.walletCapReached
          : e is ApiException && e.statusCode == 403
              ? l10n.walletCuratorsOnly
              : (e is ApiException ? e.userMessage : l10n.walletSendError);
      showErrorSnackBar(context, message);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final summary = ref.watch(walletSummaryProvider(territoryId)).valueOrNull ?? WalletSummary(territoryId: territoryId);
    final symbol = summary.currencySymbol;
    final max = summary.limits.maxCredit < summary.creditLeftThisMonth || summary.monthlyCreditCap == 0
        ? summary.limits.maxCredit
        : summary.creditLeftThisMonth;
    final presets = summary.limits.creditPresets.where((p) => p <= max).toList();
    final amount = _amountChosen ?? (presets.isNotEmpty ? presets.first : 0);
    final reason = _reason.text.trim();
    final canContinue = switch (_step) {
      0 => _to != null,
      1 => amount > 0 && amount <= max && reason.length >= 3,
      _ => true,
    };

    return PopScope(
      canPop: !_sending,
      child: ArahJourneyShell(
        title: l10n.walletGiveCredit,
        currentStep: _step,
        totalSteps: 3,
        onClose: _close,
        onBack: _step > 0 && !_sending ? () => setState(() => _step -= 1) : null,
        primaryActionLabel: _step < 2 ? l10n.continueButton : l10n.walletConfirmCredit,
        primaryEnabled: !_sending && canContinue,
        primaryLoading: _sending,
        onPrimaryAction: !canContinue || _sending
            ? null
            : () => _step < 2 ? setState(() => _step += 1) : _give(territoryId, summary, amount),
        child: switch (_step) {
          0 => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.walletCreditToWhom, style: context.type.title),
                const SizedBox(height: ArahSpace.lg),
                WalletRecipientPicker(
                  territoryId: territoryId,
                  selected: _to,
                  onSelected: (p) => setState(() => _to = p),
                ),
              ],
            ),
          1 => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.walletCreditHowMuch, style: context.type.title),
                const SizedBox(height: ArahSpace.xxs),
                Text(
                  l10n.walletCreditLeft(formatArata(context, summary.creditLeftThisMonth, symbol: symbol)),
                  style: context.type.caption,
                ),
                WalletAmountPicker(
                  value: amount,
                  onChanged: (v) => setState(() => _amountChosen = v),
                  presets: presets,
                  max: max,
                  symbol: symbol,
                ),
                const SizedBox(height: ArahSpace.md),
                TextField(
                  controller: _reason,
                  maxLength: 140,
                  textCapitalization: TextCapitalization.sentences,
                  decoration: InputDecoration(labelText: l10n.walletCreditReason, helperText: l10n.walletCreditReasonHint),
                  onChanged: (_) => setState(() {}),
                ),
              ],
            ),
          _ => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.walletConfirmTitle, style: context.type.title),
                const SizedBox(height: ArahSpace.lg),
                ArahCard(
                  padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
                  child: Column(
                    children: [
                      WalletReviewRow(symbol: 'account_circle', label: l10n.walletReceiver, value: _to?.displayName ?? ''),
                      WalletReviewRow(symbol: 'payments', label: l10n.walletAmount, value: formatArata(context, amount, symbol: symbol)),
                      WalletReviewRow(symbol: 'chat', label: l10n.walletCreditReason, value: reason),
                    ],
                  ),
                ),
                const SizedBox(height: ArahSpace.md),
                ArahNotice(
                  symbol: 'visibility',
                  tone: ArahTone.water,
                  child: Text(l10n.walletCreditIsPublic, style: context.type.bodySm),
                ),
              ],
            ),
        },
      ),
    );
  }
}
