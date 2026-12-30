import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/utils/money.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/marketplace_item.dart';
import '../providers/marketplace_provider.dart';
import '../widgets/market_demo_button.dart';
import '../widgets/product_cover.dart';
import 'product_detail_screen.dart';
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
          if (state.disabled) ...[
            Expanded(child: _MarketDisabled(territoryName: ref.watch(currentTerritoryNameProvider))),
            MarketDemoButton(territoryId: territoryId),
          ]
          else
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

/// Mercado desligado no território: explica e leva às funções do território, onde a curadoria liga.
class _MarketDisabled extends StatelessWidget {
  const _MarketDisabled({required this.territoryName});

  final String? territoryName;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final name = territoryName;
    return ArahPageMessage(
      child: ArahEmptyState(
        symbol: 'storefront',
        title: name == null || name.isEmpty ? l10n.marketDisabledTitle : l10n.marketDisabledTitleIn(name),
        description: l10n.marketDisabledBody,
        actionLabel: l10n.marketDisabledAction,
        onAction: () => context.push('/territory-features'),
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
          for (final item in withPhotosFirst(state.items))
            _ProductCard(
              item: item,
              onOpen: () => Navigator.of(context).push(MaterialPageRoute<void>(
                builder: (_) => ProductDetailScreen(item: item),
              )),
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
  const _ProductCard({
    required this.item,
    required this.onAddToCart,
    required this.onOpen,
  });

  final MarketplaceSearchItem item;
  final VoidCallback onAddToCart;
  final VoidCallback onOpen;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final price = formatMoney(item.priceAmount,
        currency: item.currency, locale: moneyLocaleOf(context));

    return ArahCard(
      glow: true,
      padding: EdgeInsets.zero,
      onTap: onOpen,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          SizedBox(height: 84, child: ProductCover(url: item.primaryImageUrl)),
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
                    // Esgotado não vai para a sacola: o aviso fica no lugar do botão.
                    if (item.isSoldOut)
                      Text(l10n.productSoldOut, style: context.type.caption)
                    else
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
