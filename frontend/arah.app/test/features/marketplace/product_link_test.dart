import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:arah_app/features/marketplace/data/models/store_product.dart';
import 'package:arah_app/features/marketplace/data/repositories/marketplace_repository.dart';
import 'package:arah_app/features/marketplace/presentation/screens/product_link_screen.dart';
import 'package:arah_app/features/search/search_providers.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

MarketplaceSearchItem _item(String id) =>
    MarketplaceSearchItem(id: id, title: 'Mel', description: '', priceAmount: 1, currency: 'BRL', storeName: 'Loja');

class _FakeMarket implements MarketplaceRepository {
  final searches = <String>[];

  @override
  Future<StoreProduct> getProduct(String itemId) async {
    if (itemId == 'sumiu') throw ApiException('HTTP 404', statusCode: 404);
    return StoreProduct.fromJson({'id': itemId, 'title': 'Mel de jataí'});
  }

  @override
  Future<List<MarketplaceSearchItem>> search({
    required String territoryId,
    String? query,
    int pageNumber = 1,
    int pageSize = 20,
  }) async {
    searches.add('$query:$pageNumber');
    return pageNumber == 1 ? List.generate(pageSize, (i) => _item('outro$i')) : [_item('p1')];
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  test('o link acha o produto renomeado, mesmo fora da primeira página', () async {
    final market = _FakeMarket();
    final container = ProviderContainer(overrides: [searchMarketplaceRepositoryProvider.overrideWithValue(market)]);
    addTearDown(container.dispose);

    final found = await container.read(productLinkProvider((territoryId: 't1', itemId: 'p1', query: 'Nome antigo')).future);
    expect(found?.id, 'p1');
    expect(market.searches, ['Mel de jataí:1', 'Mel de jataí:2']);
  });

  test('produto que não existe mais não procura à toa', () async {
    final market = _FakeMarket();
    final container = ProviderContainer(overrides: [searchMarketplaceRepositoryProvider.overrideWithValue(market)]);
    addTearDown(container.dispose);

    expect(await container.read(productLinkProvider((territoryId: 't1', itemId: 'sumiu', query: '')).future), isNull);
    expect(market.searches, isEmpty);
  });
}
