import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/utils/money.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_loading_indicator.dart';
import '../../../l10n/app_localizations.dart';
import '../data/purchases.dart';

/// Minhas compras pagas. Quem comprou confirma "recebi o pedido": a venda fica confirmada e a loja
/// recebe no próximo repasse, sem esperar o prazo de reclamação.
class PurchasesScreen extends ConsumerStatefulWidget {
  const PurchasesScreen({super.key});

  @override
  ConsumerState<PurchasesScreen> createState() => _PurchasesScreenState();
}

class _PurchasesScreenState extends ConsumerState<PurchasesScreen> {
  final Set<String> _confirmed = {};
  String? _sending;

  Future<void> _confirm(Purchase purchase) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = purchase.id);
    try {
      await ref.read(purchasesRepositoryProvider).confirmReceived(purchase.id);
      if (!mounted) return;
      setState(() {
        _sending = null;
        _confirmed.add(purchase.id);
      });
      showSuccessSnackBar(context, l10n.purchaseReceivedThanks);
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = null);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.purchaseReceivedError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(myPurchasesProvider);
    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'warning',
          tone: ArahTone.alert,
          title: e is ApiException ? e.userMessage : l10n.purchasesLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(myPurchasesProvider),
        ),
      ),
      data: (list) {
        if (list.isEmpty) {
          return ArahPageMessage(
            child: ArahEmptyState(
              symbol: 'shopping_basket',
              title: l10n.purchasesEmpty,
              actionLabel: l10n.checkoutBackToMarket,
              onAction: () => context.push('/marketplace'),
            ),
          );
        }
        return RefreshIndicator(
          onRefresh: () async {
            _confirmed.clear();
            ref.invalidate(myPurchasesProvider);
            await ref.read(myPurchasesProvider.future);
          },
          child: ListView.separated(
            padding: const EdgeInsets.all(ArahSpace.page),
            itemCount: list.length,
            separatorBuilder: (_, __) => const SizedBox(height: ArahSpace.md),
            itemBuilder: (context, i) {
              final p = _confirmed.contains(list[i].id) ? list[i].copyWith(awaitingReceipt: false) : list[i];
              return _PurchaseCard(
                purchase: p,
                sending: _sending == p.id,
                onConfirm: () => _confirm(p),
              );
            },
          ),
        );
      },
    );
    return ArahPage(title: l10n.purchasesTitle, body: body);
  }
}

class _PurchaseCard extends StatelessWidget {
  const _PurchaseCard({required this.purchase, required this.sending, required this.onConfirm});

  final Purchase purchase;
  final bool sending;
  final VoidCallback onConfirm;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final total = formatMoney(purchase.totalAmount, currency: purchase.currency, locale: moneyLocaleOf(context));
    return ArahCard(
      tone: ArahCardTone.outline,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              ArahIconTile(
                symbol: purchase.awaitingReceipt ? 'shopping_basket' : 'check_circle',
                tone: purchase.awaitingReceipt ? ArahTone.event : ArahTone.canopy,
              ),
              const SizedBox(width: ArahSpace.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(purchase.storeName ?? l10n.purchaseStoreFallback, style: context.type.itemTitle),
                    const SizedBox(height: ArahSpace.xxs),
                    Text('$total · ${relativeTimeLabel(context, purchase.createdAt)}', style: context.type.small),
                  ],
                ),
              ),
              if (!purchase.awaitingReceipt)
                Text(l10n.purchaseReceivedDone, style: context.type.small),
            ],
          ),
          if (purchase.awaitingReceipt) ...[
            const SizedBox(height: ArahSpace.md),
            Text(l10n.purchaseReceivedHint, style: context.type.small),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: l10n.purchaseReceivedButton,
              symbol: 'check',
              expand: true,
              loading: sending,
              onPressed: sending ? null : onConfirm,
            ),
          ],
        ],
      ),
    );
  }
}
