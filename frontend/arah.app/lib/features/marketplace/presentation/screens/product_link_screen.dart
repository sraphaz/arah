import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../search/search_providers.dart' show searchMarketplaceRepositoryProvider;
import '../../data/models/marketplace_item.dart';
import 'product_detail_screen.dart';

/// Caminho do produto num link: o nome ajuda a busca do Mercado a achá-lo.
String productPath(MarketplaceSearchItem item) => productPathFor(item.id, item.title);

String productPathFor(String id, String title) => Uri(path: '/products/$id', queryParameters: {'q': title}).toString();

typedef ProductLinkKey = ({String territoryId, String itemId, String query});

/// Páginas da busca lidas atrás do produto; com o nome atual, costuma bastar a primeira.
const _pageSize = 50;
const _maxPages = 10;

/// O produto de um link. A busca do Mercado traz loja e fotos, mas não procura por id: pega o nome atual
/// pelo id (o do link pode ter mudado) e segue as páginas até achar. `null` quando não está mais à venda.
final productLinkProvider = FutureProvider.autoDispose.family<MarketplaceSearchItem?, ProductLinkKey>((ref, key) async {
  final repo = ref.watch(searchMarketplaceRepositoryProvider);
  var query = key.query;
  try {
    query = (await repo.getProduct(key.itemId)).title;
  } on ApiException catch (e) {
    if (e.statusCode == 404) return null;
  }
  for (var page = 1; page <= _maxPages; page++) {
    final items = await repo.search(territoryId: key.territoryId, query: query, pageNumber: page, pageSize: _pageSize);
    for (final item in items) {
      if (item.id == key.itemId) return item;
    }
    if (items.length < _pageSize) break;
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
