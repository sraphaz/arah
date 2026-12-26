import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../search/search_providers.dart' show searchMarketplaceRepositoryProvider;
import '../../data/models/marketplace_item.dart';
import 'product_detail_screen.dart';

/// Caminho do produto num link: o nome ajuda a busca do Mercado a achá-lo.
String productPath(MarketplaceSearchItem item) =>
    Uri(path: '/products/${item.id}', queryParameters: {'q': item.title}).toString();

typedef ProductLinkKey = ({String territoryId, String itemId, String query});

/// O produto de um link, na busca do Mercado (que só traz o que está à venda).
final productLinkProvider = FutureProvider.autoDispose.family<MarketplaceSearchItem?, ProductLinkKey>((ref, key) async {
  final repo = ref.watch(searchMarketplaceRepositoryProvider);
  final byName = await repo.search(territoryId: key.territoryId, query: key.query, pageSize: 50);
  for (final item in byName) {
    if (item.id == key.itemId) return item;
  }
  // O nome pode ter mudado depois do link.
  for (final item in await repo.search(territoryId: key.territoryId, pageSize: 50)) {
    if (item.id == key.itemId) return item;
  }
  return null;
});

/// `/products/{id}?q=nome`: abre o detalhe de um produto compartilhado.
class ProductLinkScreen extends ConsumerWidget {
  const ProductLinkScreen({super.key, required this.itemId, this.query = ''});

  final String itemId;
  final String query;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    if (territoryId.isEmpty) {
      return ArahPage(title: l10n.productDetailTitle, body: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory));
    }
    final key = (territoryId: territoryId, itemId: itemId, query: query);
    return ref.watch(productLinkProvider(key)).when(
          loading: () => ArahPage(title: l10n.productDetailTitle, body: const Center(child: CircularProgressIndicator())),
          error: (_, __) => ArahPage(
            title: l10n.productDetailTitle,
            body: ArahErrorState(
              message: l10n.errorLoad,
              retryLabel: l10n.tryAgain,
              onRetry: () => ref.invalidate(productLinkProvider(key)),
            ),
          ),
          data: (item) => item == null
              ? ArahPage(
                  title: l10n.productDetailTitle,
                  body: ArahEmptyState(symbol: 'storefront', title: l10n.productLinkMissing),
                )
              : ProductDetailScreen(item: item),
        );
  }
}
