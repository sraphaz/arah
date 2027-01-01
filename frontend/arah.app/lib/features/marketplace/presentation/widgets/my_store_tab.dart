import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/utils/money.dart';
import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../../core/utils/status_words.dart';
import '../../data/models/market_fees.dart';
import '../../data/models/store_product.dart';
import '../providers/market_fees_provider.dart';
import '../providers/marketplace_provider.dart';
import '../../data/place_claims.dart';
import 'market_fee_text.dart';
import 'place_picker.dart';
import 'store_activity_section.dart';
import '../../../fiscal/presentation/merchant_fiscal_providers.dart';
import '../../../fiscal/presentation/merchant_fiscal_screen.dart';
import '../../../numbers/presentation/owner_numbers_section.dart';

/// Minha loja (`StoreScreen` do UI kit): sem loja, o convite para abrir; com
/// loja, o cabeçalho com o saldo, pagamento, produtos e os dados da loja.
class MyStoreTab extends ConsumerStatefulWidget {
  const MyStoreTab({super.key, required this.state, required this.notifier});

  final MarketplaceState state;
  final MarketplaceNotifier notifier;

  @override
  ConsumerState<MyStoreTab> createState() => _MyStoreTabState();
}

class _MyStoreTabState extends ConsumerState<MyStoreTab> {
  late final TextEditingController _name;
  late final TextEditingController _description;

  @override
  void initState() {
    super.initState();
    _name = TextEditingController(text: widget.state.myStore?.displayName ?? '');
    _description =
        TextEditingController(text: widget.state.myStore?.description ?? '');
  }

  @override
  void didUpdateWidget(covariant MyStoreTab oldWidget) {
    super.didUpdateWidget(oldWidget);
    final store = widget.state.myStore;
    if (store?.displayName != oldWidget.state.myStore?.displayName) {
      _name.text = store?.displayName ?? '';
    }
    if (store?.description != oldWidget.state.myStore?.description) {
      _description.text = store?.description ?? '';
    }
  }

  @override
  void dispose() {
    _name.dispose();
    _description.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    final isNew = widget.state.myStore == null;
    final name = _name.text.trim();
    if (name.isEmpty) {
      showErrorSnackBar(context, l10n.informStoreName);
      return;
    }
    final description = _description.text.trim();
    try {
      await widget.notifier.saveMyStore(
        displayName: name,
        description: description.isEmpty ? null : description,
      );
      if (mounted) {
        showSuccessSnackBar(context, isNew ? l10n.storeCreated : l10n.storeUpdated);
      }
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(
            context, e is ApiException ? e.userMessage : l10n.errorSaveStore);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    if (widget.state.isStoreLoading && widget.state.myStore == null) {
      return const Center(child: ArahLoadingIndicator());
    }
    final store = widget.state.myStore;
    final children = store == null ? _openStore(context) : _dashboard(context);
    return ListView(
      padding: const EdgeInsets.fromLTRB(
          ArahSpace.page, ArahSpace.md, ArahSpace.page, ArahSpace.xxl),
      children: children,
    );
  }

  List<Widget> _form(BuildContext context, {required String action}) {
    final l10n = AppLocalizations.of(context)!;
    return [
      ArahField(
        label: l10n.storeNameLabel,
        child: TextField(controller: _name, textInputAction: TextInputAction.next),
      ),
      const SizedBox(height: ArahSpace.md),
      ArahField(
        label: l10n.descriptionLabel,
        child: TextField(controller: _description, maxLines: 3),
      ),
      const SizedBox(height: ArahSpace.lg),
      ArahButton(
        label: action,
        symbol: widget.state.myStore == null ? 'add_business' : 'check',
        size: widget.state.myStore == null ? ArahButtonSize.lg : ArahButtonSize.md,
        kind: widget.state.myStore == null ? ArahButtonKind.primary : ArahButtonKind.dark,
        expand: true,
        onPressed: _save,
      ),
    ];
  }

  /// Sem loja: convite do UI kit (ícone, título, benefícios) e o formulário.
  List<Widget> _openStore(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final benefits = [
      ('sell', l10n.storeBenefitListTitle, l10n.storeBenefitListBody),
      ('account_balance_wallet', l10n.storeBenefitPixTitle, l10n.storeBenefitPixBody),
      ('verified_user', l10n.storeBenefitLocalTitle, l10n.storeBenefitLocalBody),
      ('savings', l10n.storeBenefitNoFeeTitle, l10n.storeBenefitNoFeeBody),
    ];
    return [
      ArahCard(
        glow: true,
        padding: const EdgeInsets.all(ArahSpace.xl),
        child: Column(
          children: [
            const ArahIconTile(symbol: 'storefront', size: 64),
            const SizedBox(height: ArahSpace.md),
            Text(l10n.openStoreTitle,
                textAlign: TextAlign.center, style: context.type.displayMd),
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.openStoreLead,
                textAlign: TextAlign.center, style: context.type.body.copyWith(
                  color: context.appColors.onSurfaceVariant,
                )),
          ],
        ),
      ),
      const SizedBox(height: ArahSpace.lg),
      for (final (symbol, title, body) in benefits) ...[
        Row(
          children: [
            ArahIconTile(symbol: symbol, size: 40),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(title, style: context.type.itemTitle.copyWith(
                    color: context.appColors.onSurface,
                  )),
                  const SizedBox(height: ArahSpace.xxs),
                  Text(body, style: context.type.small),
                ],
              ),
            ),
          ],
        ),
        const SizedBox(height: ArahSpace.md),
      ],
      const SizedBox(height: ArahSpace.md),
      ArahButton(
        label: l10n.openMyStore,
        symbol: 'add_business',
        size: ArahButtonSize.lg,
        expand: true,
        onPressed: () => context.push('/open-store-journey'),
      ),
    ];
  }

  /// Com loja: cabeçalho com saldo, pagamento, produtos e dados da loja.
  List<Widget> _dashboard(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final store = widget.state.myStore!;
    final territory = ref.watch(currentTerritoryNameProvider);
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    // "Loja ativa" só com status ACTIVE: pausada/arquivada não aparece na
    // busca do território, então o cabeçalho mostra o status real.
    final isActive = store.status.toUpperCase() == 'ACTIVE';
    final balance = widget.state.sellerBalance;
    final balanceUnavailable = widget.state.balanceLoadFailed;
    String money(int? cents) => balance == null || cents == null
        ? '—'
        : balance.formatCents(cents, locale: moneyLocaleOf(context));

    return [
      ArahCard(
        tone: ArahCardTone.hi,
        glow: true,
        padding: const EdgeInsets.all(ArahSpace.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                const _StoreMark(),
                const SizedBox(width: ArahSpace.md),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(store.displayName, style: context.type.cardTitle),
                      const SizedBox(height: ArahSpace.xxs),
                      Row(
                        children: [
                          ArahMaterialSymbol('circle',
                              size: 9,
                              color: isActive
                                  ? ArahColors.canopy
                                  : ArahColors.fg3,
                              fill: 1),
                          const SizedBox(width: ArahSpace.xs),
                          Flexible(
                            child: Text(
                              isActive && territory != null && territory.isNotEmpty
                                  ? l10n.storeActiveIn(territory)
                                  : l10n.statusLabel(statusWord(l10n, store.status)),
                              style: context.type.small.copyWith(
                                color: isActive ? ArahColors.canopy : null,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: ArahSpace.md),
            if (widget.state.isBalanceLoading)
              const Center(child: ArahLoadingIndicator())
            else if (balanceUnavailable)
              Text(l10n.sellerBalanceLoadError, style: context.type.small)
            else
              Row(
                children: [
                  Expanded(
                    child: ArahStatCard(
                      value: money(balance?.readyForPayoutAmountInCents ?? 0),
                      label: l10n.sellerBalanceReady,
                    ),
                  ),
                  const SizedBox(width: ArahSpace.sm),
                  Expanded(
                    child: ArahStatCard(
                      value: money(balance?.pendingAmountInCents ?? 0),
                      label: l10n.sellerBalancePending,
                    ),
                  ),
                ],
              ),
          ],
        ),
      ),
      const SizedBox(height: ArahSpace.xl),
      ArahSettingsGroup(
        title: l10n.storePaymentsTitle,
        children: [
          ArahSettingsRow(
            symbol: 'payments',
            tone: ArahTone.water,
            label: l10n.storePaymentsEnabled,
            trailing: Switch(
              value: store.paymentsEnabled,
              onChanged: (value) => _setPayments(value),
            ),
          ),
          if (territoryId != null && territoryId.isNotEmpty) _FeeRow(territoryId: territoryId),
          _FiscalRow(storeId: store.id),
          ArahSettingsRow(
            symbol: 'account_balance_wallet',
            tone: ArahTone.water,
            label: l10n.receivingTitle,
            detail: l10n.receivingSettingsDetail,
            onTap: () => context.push('/receiving-account'),
          ),
          ArahSettingsRow(
            symbol: 'account_balance',
            tone: ArahTone.neutral,
            label: l10n.sellerBalancePaid,
            detail: balanceUnavailable ? '—' : money(balance?.paidAmountInCents ?? 0),
          ),
        ],
      ),
      if (territoryId != null && territoryId.isNotEmpty) ...[
        const SizedBox(height: ArahSpace.xl),
        StoreNumbersSection(territoryId: territoryId),
      ],
      const SizedBox(height: ArahSpace.xl),
      Row(
        children: [
          Expanded(child: ArahSectionLabel(l10n.myProductsTitle, symbol: 'inventory_2')),
          ArahButton(
            label: l10n.addProduct,
            symbol: 'add',
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: () => context.push('/add-product-journey'),
          ),
        ],
      ),
      const SizedBox(height: ArahSpace.md),
      if (widget.state.isProductsLoading)
        const Padding(
          padding: EdgeInsets.all(ArahSpace.lg),
          child: Center(child: ArahLoadingIndicator()),
        )
      else if (widget.state.myProducts.isEmpty)
        ArahCard(
          tone: ArahCardTone.outline,
          child: Text(l10n.myProductsEmpty, style: context.type.bodySm),
        )
      else
        for (final product in widget.state.myProducts) ...[
          _ProductRow(product: product, onArchive: () => _archive(product)),
          const SizedBox(height: ArahSpace.sm),
        ],
      if (territoryId != null && territoryId.isNotEmpty) ...[
        const SizedBox(height: ArahSpace.xl),
        StoreActivitySection(
          territoryId: territoryId,
          products: widget.state.myProducts,
        ),
      ],
      const SizedBox(height: ArahSpace.xl),
      ArahSettingsGroup(
        title: l10n.producersTitle,
        children: [
          ArahSettingsRow(
            symbol: 'eco',
            label: l10n.storeProducesLocally,
            detail: l10n.storeProducesLocallyDetail,
            trailing: Switch(value: store.producesLocally, onChanged: _setProducesLocally),
          ),
        ],
      ),
      if (territoryId != null && territoryId.isNotEmpty) ...[
        const SizedBox(height: ArahSpace.xl),
        ArahSettingsGroup(
          title: l10n.placeClaimsTitle,
          children: [_PlaceClaimRow(territoryId: territoryId)],
        ),
      ],
      const SizedBox(height: ArahSpace.xl),
      ArahSectionLabel(l10n.storeDetailsTitle, symbol: 'edit'),
      const SizedBox(height: ArahSpace.md),
      ..._form(context, action: l10n.saveChanges),
    ];
  }

  Future<void> _setPayments(bool value) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      await widget.notifier.setPaymentsEnabled(value);
      if (mounted) {
        showSuccessSnackBar(context,
            value ? l10n.storePaymentsEnabledHint : l10n.storePaymentsDisabledHint);
      }
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(
            context, e is ApiException ? e.userMessage : l10n.errorSaveStore);
      }
    }
  }

  Future<void> _setProducesLocally(bool value) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      await widget.notifier.setProducesLocally(value);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorSaveStore);
    }
  }

  Future<void> _archive(StoreProduct product) async {
    final l10n = AppLocalizations.of(context)!;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.archiveProduct),
        content: Text(l10n.archiveProductConfirm),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          FilledButton(
              onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.archive)),
        ],
      ),
    );
    if (ok != true || !mounted) return;
    try {
      await widget.notifier.archiveProduct(product.id);
      if (mounted) showSuccessSnackBar(context, l10n.productArchived);
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(
            context, e is ApiException ? e.userMessage : l10n.errorSaveProduct);
      }
    }
  }
}

/// Selo da loja: quadrado com o gradiente verde e a vitrine.
class _StoreMark extends StatelessWidget {
  const _StoreMark();

  @override
  Widget build(BuildContext context) {
    return SizedBox.square(
      dimension: 52,
      child: DecoratedBox(
        decoration: BoxDecoration(
          gradient: ArahGradients.green,
          borderRadius: BorderRadius.circular(ArahRadius.button),
        ),
        child: const Center(
          child: ArahMaterialSymbol('storefront',
              size: 26, color: ArahColors.onAccent, fill: 1),
        ),
      ),
    );
  }
}

class _ProductRow extends StatelessWidget {
  const _ProductRow({required this.product, required this.onArchive});

  final StoreProduct product;
  final VoidCallback onArchive;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final url = product.primaryImageUrl?.trim();
    final thumb = url == null || url.isEmpty
        ? const ArahIconTile(symbol: 'inventory_2', size: 48)
        : ClipRRect(
            borderRadius: BorderRadius.circular(ArahRadius.icon),
            child: Image.network(
              url,
              width: 48,
              height: 48,
              fit: BoxFit.cover,
              errorBuilder: (_, __, ___) =>
                  const ArahIconTile(symbol: 'inventory_2', size: 48),
            ),
          );
    return ArahListItem(
      leading: thumb,
      title: product.title,
      subtitle: [
        product.priceLabelFor(moneyLocaleOf(context)),
        if (product.isSoldOut)
          l10n.productSoldOut
        else if (product.stockQuantity != null)
          l10n.productStockLeft('${product.stockQuantity}'),
      ].join(' · '),
      onTap: () => context.push('/add-product-journey?itemId=${product.id}'),
      trailing: IconButton(
        tooltip: l10n.archiveProduct,
        onPressed: onArchive,
        icon: Icon(Icons.archive_outlined, color: context.appColors.onSurfaceVariant),
      ),
    );
  }
}

/// Cadastro fiscal da loja em Minha loja: aparece quando o território exige ou quando já foi enviado.
/// Taxa do Mercado no território: sem mensalidade, só sobre venda confirmada pelo app.
/// Toque abre a divisão da taxa. Sem resposta do servidor, a linha não aparece.
class _FeeRow extends ConsumerWidget {
  const _FeeRow({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final fees = ref.watch(marketFeesProvider(territoryId)).valueOrNull;
    if (fees == null) return const SizedBox.shrink();
    return ArahSettingsRow(
      symbol: 'percent',
      tone: ArahTone.canopy,
      label: l10n.storeFeeTitle,
      detail: marketFeeSentence(context, fees),
      onTap: () => _explain(context, fees),
    );
  }

  void _explain(BuildContext context, MarketFees fees) {
    final l10n = AppLocalizations.of(context)!;
    final lang = Localizations.localeOf(context).languageCode;
    final sentence = marketFeeSentence(context, fees);
    showModalBottomSheet<void>(
      context: context,
      showDragHandle: true,
      builder: (ctx) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, ArahSpace.xl),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(l10n.storeFeeTitle, style: ctx.type.cardTitle),
              const SizedBox(height: ArahSpace.md),
              Text(sentence, style: ctx.type.body),
              if (marketFeeLayersText(context, fees) case final layers?) ...[
                const SizedBox(height: ArahSpace.sm),
                Text(layers, style: ctx.type.body),
              ] else if (fees.hasSplit) ...[
                const SizedBox(height: ArahSpace.sm),
                Text(
                  l10n.storeFeeSplit(
                    percentLabel(fees.territoryFundPercent!, languageCode: lang),
                    percentLabel(fees.implementerPercent!, languageCode: lang),
                    percentLabel(fees.platformPercent!, languageCode: lang),
                  ),
                  style: ctx.type.body,
                ),
              ],
              const SizedBox(height: ArahSpace.sm),
              Text(l10n.storeFeeOffApp, style: ctx.type.small),
            ],
          ),
        ),
      ),
    );
  }
}

/// Lugar do mapa ligado à loja: o pedido mais recente e o que a curadoria decidiu. Toque abre a escolha
/// do lugar (sem pedido ou recusado). Sem resposta do servidor, a linha não aparece.
class _PlaceClaimRow extends ConsumerWidget {
  const _PlaceClaimRow({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final claims = ref.watch(myPlaceClaimsProvider(territoryId)).valueOrNull;
    if (claims == null) return const SizedBox.shrink();
    final latest = claims.isEmpty ? null : claims.first;
    final detail = switch (latest) {
      null => l10n.placeClaimNoneDetail,
      final c when c.isApproved => l10n.placeClaimApprovedDetail(c.placeName),
      final c when c.isPending => l10n.placeClaimPendingDetail(c.placeName),
      final c => l10n.placeClaimRejectedDetail(c.placeName),
    };
    final canClaim = latest == null || (!latest.isApproved && !latest.isPending);
    return ArahSettingsRow(
      symbol: 'place',
      tone: latest?.isApproved == true ? ArahTone.canopy : ArahTone.water,
      label: l10n.placeClaimRowTitle,
      detail: detail,
      onTap: canClaim ? () => showPlaceClaimSheet(context, territoryId) : null,
    );
  }
}

class _FiscalRow extends ConsumerWidget {
  const _FiscalRow({required this.storeId});

  final String storeId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(merchantFiscalProvider(storeId));
    final status = async.valueOrNull;
    // Sem resposta (erro ao carregar): a linha fica, com "tentar de novo", para quem precisa se cadastrar
    // não perder o caminho. Some só quando o servidor confirma que não é exigido e não há cadastro.
    if (status == null && async.hasError) {
      return ArahSettingsRow(
        symbol: 'receipt_long',
        tone: ArahTone.alert,
        label: l10n.fiscalTitle,
        detail: l10n.fiscalLoadError,
        onTap: () => ref.invalidate(merchantFiscalProvider(storeId)),
      );
    }
    if (status == null || (!status.required && status.profile == null)) return const SizedBox.shrink();
    final needsAction = status.required && !status.canSell && !(status.profile?.isPending ?? false);
    return ArahSettingsRow(
      symbol: 'receipt_long',
      tone: needsAction ? ArahTone.alert : ArahTone.water,
      label: l10n.fiscalTitle,
      detail: merchantFiscalStatusLabel(l10n, status),
      onTap: () => context.push('/store-fiscal?storeId=${Uri.encodeQueryComponent(storeId)}'),
    );
  }
}
