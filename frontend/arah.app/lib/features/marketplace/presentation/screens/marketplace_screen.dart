import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/utils/money.dart';
import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_empty_state.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../core/widgets/arah_app_bar.dart';
import '../../../../core/widgets/arah_scaffold.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/marketplace_item.dart';
import '../providers/marketplace_provider.dart';
import '../widgets/my_store_tab.dart';

class MarketplaceScreen extends ConsumerStatefulWidget {
  const MarketplaceScreen({super.key});

  @override
  ConsumerState<MarketplaceScreen> createState() => _MarketplaceScreenState();
}

class _MarketplaceScreenState extends ConsumerState<MarketplaceScreen>
    with SingleTickerProviderStateMixin {
  final _queryController = TextEditingController();
  late final TabController _tabController;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      ref.read(marketplaceProvider.notifier).search('');
      ref.read(marketplaceProvider.notifier).loadMyStore();
    });
  }

  @override
  void dispose() {
    _queryController.dispose();
    _tabController.dispose();
    super.dispose();
  }

  int _cartItemCount(Map<String, dynamic>? cart) {
    final items = cart?['items'] as List? ?? [];
    return items.length;
  }

  void _openCheckoutJourney() => context.push('/checkout-journey');

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final state = ref.watch(marketplaceProvider);
    final notifier = ref.read(marketplaceProvider.notifier);
    final cartCount = _cartItemCount(state.cart);

    if (territoryId == null || territoryId.isEmpty) {
      return ArahScaffold(
        appBar: ArahAppBar(title: Text(l10n.marketplace)),
        body: ArahEmptyState(
          icon: Icons.terrain_outlined,
          title: l10n.chooseTerritoryFirst,
        ),
      );
    }

    return ArahScaffold(
      appBar: ArahAppBar(
        title: Text(l10n.marketplace),
        bottom: TabBar(
          controller: _tabController,
          tabs: [
            Tab(text: l10n.searchTab),
            Tab(text: l10n.myStore),
          ],
        ),
      ),
      body: Column(
        children: [
          if (cartCount > 0)
            _CartBar(
              count: cartCount,
              label: l10n.checkoutWithCount(cartCount),
              onCheckout: _openCheckoutJourney,
              colors: colors,
            ),
          Expanded(
            child: TabBarView(
              controller: _tabController,
              children: [
                _SearchTab(
                  queryController: _queryController,
                  state: state,
                  notifier: notifier,
                ),
                MyStoreTab(state: state, notifier: notifier),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _CartBar extends StatelessWidget {
  const _CartBar({
    required this.count,
    required this.label,
    required this.onCheckout,
    required this.colors,
  });

  final int count;
  final String label;
  final VoidCallback onCheckout;
  final AppColors colors;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: colors.accentSubtle,
      child: InkWell(
        onTap: onCheckout,
        child: Padding(
          padding: const EdgeInsets.symmetric(
            horizontal: AppConstants.spacingMd,
            vertical: AppConstants.spacingSm,
          ),
          child: Row(
            children: [
              Icon(Icons.shopping_cart_outlined, color: colors.primary, size: AppConstants.iconSizeMd),
              const SizedBox(width: AppConstants.spacingSm),
              Expanded(
                child: Text(
                  label,
                  style: Theme.of(context).textTheme.labelLarge?.copyWith(
                        color: colors.onSurface,
                      ),
                ),
              ),
              Container(
                padding: const EdgeInsets.symmetric(
                  horizontal: AppConstants.spacingSm,
                  vertical: AppConstants.spacingXs,
                ),
                decoration: BoxDecoration(
                  color: colors.primary.withValues(alpha: 0.15),
                  borderRadius: BorderRadius.circular(AppConstants.radiusSm),
                  border: Border.all(color: colors.accentBorder),
                ),
                child: Text(
                  '$count',
                  style: Theme.of(context).textTheme.labelMedium?.copyWith(
                        color: colors.primary,
                        fontWeight: FontWeight.w600,
                      ),
                ),
              ),
              const SizedBox(width: AppConstants.spacingSm),
              Icon(Icons.shopping_cart_checkout, color: colors.primary, size: AppConstants.iconSizeMd),
            ],
          ),
        ),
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
    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.all(AppConstants.spacingMd),
          child: TextField(
            controller: queryController,
            decoration: InputDecoration(
              hintText: l10n.searchItemsHint,
              prefixIcon: const Icon(Icons.search),
              border: const OutlineInputBorder(),
              suffixIcon: IconButton(
                icon: const Icon(Icons.search),
                onPressed: () => notifier.search(queryController.text.trim()),
              ),
            ),
            onSubmitted: notifier.search,
          ),
        ),
        Expanded(child: _buildList(context)),
      ],
    );
  }

  Widget _buildList(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    if (state.isLoading && state.items.isEmpty) {
      return const Center(child: ArahLoadingIndicator());
    }
    if (state.error != null && state.items.isEmpty) {
      return ArahEmptyState(
        icon: Icons.error_outline,
        title: state.error is ApiException
            ? (state.error as ApiException).userMessage
            : l10n.errorSearchItems,
        actionLabel: l10n.tryAgain,
        onAction: () => notifier.search(queryController.text.trim()),
      );
    }
    if (state.items.isEmpty) {
      return ArahEmptyState(
        icon: Icons.storefront_outlined,
        title: l10n.noItemsFound,
      );
    }
    return ListView.separated(
      padding: const EdgeInsets.fromLTRB(
        AppConstants.spacingMd,
        0,
        AppConstants.spacingMd,
        AppConstants.spacingXl,
      ),
      itemCount: state.items.length,
      separatorBuilder: (_, __) => const SizedBox(height: AppConstants.spacingSm),
      itemBuilder: (context, index) {
        final item = state.items[index];
        return _ProductCard(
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
        );
      },
    );
  }
}

class _ProductCard extends StatelessWidget {
  const _ProductCard({
    required this.item,
    required this.onAddToCart,
  });

  final MarketplaceSearchItem item;
  final VoidCallback onAddToCart;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final price = formatMoney(item.priceAmount,
        currency: item.currency, locale: moneyLocaleOf(context));

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppConstants.spacingMd),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              width: AppConstants.avatarSizeLg,
              height: AppConstants.avatarSizeLg,
              decoration: BoxDecoration(
                color: colors.surfaceElevated,
                borderRadius: BorderRadius.circular(AppConstants.radiusMd),
                border: Border.all(color: colors.outlineSubtle),
              ),
              clipBehavior: Clip.antiAlias,
              child: item.primaryImageUrl != null && item.primaryImageUrl!.isNotEmpty
                  ? Image.network(
                      item.primaryImageUrl!,
                      fit: BoxFit.cover,
                      errorBuilder: (_, __, ___) => Icon(
                        Icons.inventory_2_outlined,
                        color: colors.onSurfaceSubtle,
                      ),
                    )
                  : Icon(
                      Icons.inventory_2_outlined,
                      color: colors.onSurfaceSubtle,
                    ),
            ),
            const SizedBox(width: AppConstants.spacingMd),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    item.title,
                    style: Theme.of(context).textTheme.titleMedium,
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                  ),
                  const SizedBox(height: AppConstants.spacingXs),
                  Text(
                    item.storeName,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                          color: colors.onSurfaceVariant,
                        ),
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                  ),
                  const SizedBox(height: AppConstants.spacingSm),
                  Text(
                    price,
                    style: Theme.of(context).textTheme.titleSmall?.copyWith(
                          color: colors.primary,
                          fontWeight: FontWeight.w600,
                        ),
                  ),
                ],
              ),
            ),
            const SizedBox(width: AppConstants.spacingSm),
            IconButton(
              onPressed: onAddToCart,
              style: IconButton.styleFrom(
                backgroundColor: colors.primary.withValues(alpha: 0.12),
                foregroundColor: colors.primary,
              ),
              icon: const Icon(Icons.add_shopping_cart_outlined),
              tooltip: l10n.addedToCart,
            ),
          ],
        ),
      ),
    );
  }
}
