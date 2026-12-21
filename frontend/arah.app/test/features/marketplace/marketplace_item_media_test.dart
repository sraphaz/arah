import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('produto da busca traz a foto principal e as demais, nessa ordem', () {
    final item = MarketplaceSearchItem.fromJson({
      'item': {'id': 'i1', 'title': 'Mel de florada', 'priceAmount': 35},
      'store': {'name': 'Sítio Boa Vista'},
      'media': {
        'primaryImageUrl': 'https://x/1.jpg',
        'imageUrls': ['https://x/2.jpg', '', null, 'https://x/3.jpg'],
      },
    });

    expect(item.primaryImageUrl, 'https://x/1.jpg');
    expect(item.allImageUrls, ['https://x/1.jpg', 'https://x/2.jpg', 'https://x/3.jpg']);
  });

  test('sem fotos, a lista fica vazia', () {
    final item = MarketplaceSearchItem.fromJson({
      'item': {'id': 'i2', 'title': 'Pão'},
      'media': {'primaryImageUrl': null, 'imageUrls': []},
    });
    expect(item.allImageUrls, isEmpty);
  });
}
