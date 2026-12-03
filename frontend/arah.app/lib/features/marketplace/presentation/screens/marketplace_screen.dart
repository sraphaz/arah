import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/utils/money.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/marketplace_item.dart';
import '../providers/marketplace_provider.dart';
import '../widgets/my_store_tab.dart';

enum _MarketTab { search, myStore }

/// Mercado (`MarketScreen` do UI kit): seletor em blocos entre o mercado do
/// território e Minha loja, busca, produtos em grade de dois e a sacola.
class MarketplaceScreen extends ConsumerStatefulWidget {
  const MarketplaceScreen({super.key});

  @override
  ConsumerState<MarketplaceScreen> createState() => _MarketplaceScreenState();
}

class _MarketplaceScreenState extends ConsumerState<MarketplaceScreen> {
  final _queryController = TextEditingController();
  _MarketTab _tab = _MarketTab.search;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      ref.read(marketplaceProvider.notifier).search('');
      ref.read(marketplaceProvider.notifier).loadMyStore();
    });
  }

  @override
  void dispose() {
    _queryController.dispose();
    super.dispose();
  }

  int _cartItemCount(Map<String, dynamic>? cart) {
    final items = cart?['items'] as List? ?? [];
    return items.length;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final state = ref.watch(marketplaceProvider);
    final notifier = ref.read(marketplaceProvider.notifier);
    final cartCount = _cartItemCount(state.cart);

    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.marketplace,
        body: ArahPageMessage(
          child: ArahEmptyState(symbol: 'landscape', title: l10n.chooseTerritoryFirst),
        ),
      );
    }

    return ArahPage(
      title: l10n.marketplace,
      body: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(
                ArahSpace.page, 0, ArahSpace.page, ArahSpace.md),
            child: ArahSegmented<_MarketTab>(
              value: _tab,
              onChanged: (tab) => setState(() => _tab = tab),
              options: [
                (_MarketTab.search, l10n.searchTab, 'storefront', ArahTone.canopy),
                (_MarketTab.myStore, l10n.myStore, 'sell', ArahTone.canopy),
              ],
            ),
          ),
          Expanded(
            child: _tab == _MarketTab.search
                ? _SearchTab(
                    queryController: _queryController,
                    state: state,
                    notifier: notifier,
                  )
                : MyStoreTab(state: state, notifier: notifier),
          ),
          if (cartCount > 0)
            SafeArea(
              top: false,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(
                    ArahSpace.page, ArahSpace.sm, ArahSpace.page, ArahSpace.md),
                child: ArahButton(
                  label: l10n.checkoutWithCount(cartCount),
                  symbol: 'shopping_basket',
                  expand: true,
                  onPressed: () => context.push('/checkout-journey'),
                ),
              ),
            ),
        ],
      ),
    );
  }
}

class _SearchTab extends StatelessWidget {
  const _SearchTab({
    required this.queryController,
    required this.state,
    required this.notifier,
  });

  final TextEditingController queryController;
  final MarketplaceState state;
  final MarketplaceNotifier notifier;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return RefreshIndicator(
      onRefresh: () => notifier.search(queryController.text.trim()),
      child: ListView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, 0, ArahSpace.page, ArahSpace.xxl),
        children: [
          TextField(
            controller: queryController,
            textInputAction: TextInputAction.search,
            decoration: InputDecoration(
              hintText: l10n.searchItemsHint,
              // 'search' não está no subconjunto de Material Symbols.
              prefixIcon: const Icon(Icons.search),
            ),
            onSubmitted: (q) => notifier.search(q.trim()),
          ),
          const SizedBox(height: ArahSpace.md),
          ArahNotice(
            symbol: 'auto_awesome',
            tone: ArahTone.event,
            child: Text(l10n.marketNotice, style: context.type.small),
          ),
          const SizedBox(height: ArahSpace.md),
          ..._results(context),
        ],
      ),
    );
  }

  List<Widget> _results(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    if (state.isLoading && state.items.isEmpty) {
      return const [
        Padding(
          padding: EdgeInsets.all(ArahSpace.xl),
          child: Center(child: ArahLoadingIndicator()),
        ),
      ];
    }
    if (state.error != null && state.items.isEmpty) {
      return [
        ArahErrorState(
          message: state.error is ApiException
              ? (state.error as ApiException).userMessage
              : l10n.errorSearchItems,
          retryLabel: l10n.tryAgain,
          onRetry: () => notifier.search(queryController.text.trim()),
        ),
      ];
    }
    if (state.items.isEmpty) {
      return [ArahEmptyState(symbol: 'storefront', title: l10n.noItemsFound)];
    }
    return [
      ArahGrid(
        gap: ArahSpace.md,
        children: [
          for (final item in state.items)
            _ProductCard(
              item: item,
              onAddToCart: () async {
                try {
                  await notifier.addToCart(item.id);
                  if (context.mounted) showSuccessSnackBar(context, l10n.addedToCart);
                } catch (e) {
                  if (context.mounted) {
                    showErrorSnackBar(
                      context,
                      e is ApiException ? e.userMessage : l10n.errorAddToCart,
                    );
                  }
                }
              },
            ),
        ],
      ),
    ];
  }
}

/// Produto em grade do UI kit: capa (foto ou gradiente com ícone), título,
/// loja com avatar, preço em verde e o botão de pôr na sacola.
class _ProductCard extends StatelessWidget {
  const _ProductCard({required this.item, required this.onAddToCart});

  final MarketplaceSearchItem item;
  final VoidCallback onAddToCart;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final price = formatMoney(item.priceAmount,
        currency: item.currency, locale: moneyLocaleOf(context));
    final url = item.primaryImageUrl;
    final cover = url != null && url.isNotEmpty
        ? Image.network(url, fit: BoxFit.cover,
            errorBuilder: (_, __, ___) => const _CoverPlaceholder())
        : const _CoverPlaceholder();

    return ArahCard(
      glow: true,
      padding: EdgeInsets.zero,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          SizedBox(height: 84, child: cover),
          Padding(
            padding: const EdgeInsets.all(ArahSpace.md),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  item.title,
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: context.type.pollOption
                      .copyWith(color: context.appColors.onSurface),
                ),
                const SizedBox(height: ArahSpace.sm),
                Row(
                  children: [
                    ArahAvatar(name: item.storeName, size: 16),
                    const SizedBox(width: ArahSpace.xs),
                    Expanded(
                      child: Text(item.storeName,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: context.type.caption),
                    ),
                  ],
                ),
                const SizedBox(height: ArahSpace.sm),
                Row(
                  children: [
                    Expanded(
                      child: Text(price,
                          style: context.type.pollPercent
                              .copyWith(color: ArahColors.canopy)),
                    ),
                    ArahIconButton(
                      symbol: 'add_shopping_cart',
                      tooltip: l10n.addToCartAction,
                      color: ArahColors.canopy,
                      onPressed: onAddToCart,
                    ),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _CoverPlaceholder extends StatelessWidget {
  const _CoverPlaceholder();

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [
            ArahColors.canopyDeep.withValues(alpha: 0.4),
            ArahColors.canopyDeep.withValues(alpha: 0.13),
          ],
        ),
      ),
      child: const Center(
        child: ArahMaterialSymbol('storefront', size: 34, color: ArahColors.fg),
      ),
    );
  }
}
