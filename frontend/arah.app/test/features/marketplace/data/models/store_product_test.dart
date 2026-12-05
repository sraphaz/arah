import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:arah_app/features/marketplace/data/models/store_product.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('StoreProduct.fromJson e priceLabel', () {
    final product = StoreProduct.fromJson({
      'id': 'p1',
      'territoryId': 't1',
      'storeId': 's1',
      'type': 'Product',
      'title': 'Mel local',
      'pricingType': 'Fixed',
      'priceAmount': 12.5,
      'currency': 'BRL',
      'status': 'Active',
    });

    expect(product.id, 'p1');
    expect(product.storeId, 's1');
    expect(product.isArchived, isFalse);
    expect(product.priceLabelFor('pt').replaceAll('\u00a0', ' '), 'R\$ 12,50');
  });

  test('StoreProduct reconhece archived', () {
    final product = StoreProduct.fromJson({
      'id': 'p2',
      'territoryId': 't1',
      'storeId': 's1',
      'type': 'Product',
      'title': 'X',
      'pricingType': 'Free',
      'status': 'ARCHIVED',
    });
    expect(product.isArchived, isTrue);
  });

  test('estoque: sem controle, com unidades e esgotado', () {
    Map<String, dynamic> base(Object? stock, String status) => {
          'id': 'p3', 'territoryId': 't1', 'storeId': 's1', 'type': 'Product', 'title': 'Cesto',
          'pricingType': 'Fixed', 'status': status, 'stockQuantity': stock,
        };
    expect(StoreProduct.fromJson(base(null, 'ACTIVE')).stockQuantity, isNull);
    expect(StoreProduct.fromJson(base(null, 'ACTIVE')).isSoldOut, isFalse);
    expect(StoreProduct.fromJson(base(3, 'ACTIVE')).stockQuantity, 3);
    expect(StoreProduct.fromJson(base(0, 'OUTOFSTOCK')).isSoldOut, isTrue);

    final item = MarketplaceSearchItem.fromJson({
      'item': {'id': 'i1', 'title': 'Cesto', 'priceAmount': 80, 'stockQuantity': 0},
      'store': {'name': 'Ateliê'},
    });
    expect(item.isSoldOut, isTrue);
  });
}
