class MarketplaceSearchItem {
  const MarketplaceSearchItem({
    required this.id,
    required this.title,
    required this.description,
    required this.priceAmount,
    required this.currency,
    required this.storeName,
    this.primaryImageUrl,
    this.imageUrls = const [],
    this.stockQuantity,
    this.territoryId,
  });

  factory MarketplaceSearchItem.fromJson(Map<String, dynamic> json) {
    final item = json['item'] as Map<String, dynamic>? ?? {};
    final store = json['store'] as Map<String, dynamic>? ?? {};
    final media = json['media'] as Map<String, dynamic>? ?? {};
    return MarketplaceSearchItem(
      id: item['id']?.toString() ?? '',
      title: item['title']?.toString() ?? 'Item',
      description: item['description']?.toString() ?? '',
      priceAmount: (item['priceAmount'] as num?)?.toDouble() ?? 0,
      currency: item['currency']?.toString() ?? 'BRL',
      storeName: store['name']?.toString() ?? store['ownerDisplayName']?.toString() ?? 'Loja',
      primaryImageUrl: media['primaryImageUrl']?.toString(),
      imageUrls: [
        for (final u in (media['imageUrls'] as List? ?? const []))
          if ((u?.toString() ?? '').isNotEmpty) u.toString(),
      ],
      stockQuantity: (item['stockQuantity'] as num?)?.toInt(),
      territoryId: item['territoryId']?.toString(),
    );
  }

  final String id;
  final String title;
  final String description;
  final double priceAmount;
  final String currency;
  final String storeName;
  final String? primaryImageUrl;

  /// Fotos além da principal (a busca traz até 10 por produto).
  final List<String> imageUrls;

  /// Todas as fotos, a principal primeiro.
  List<String> get allImageUrls => [
        if ((primaryImageUrl ?? '').isNotEmpty) primaryImageUrl!,
        ...imageUrls,
      ];

  /// Unidades à venda; `null` quando a loja não controla estoque.
  final int? stockQuantity;

  bool get isSoldOut => stockQuantity == 0;

  /// Território do produto, quando conhecido (ex.: aberto pelos Salvos).
  final String? territoryId;
}

/// Quem tem foto aparece primeiro; dentro de cada grupo, a ordem da busca continua.
List<MarketplaceSearchItem> withPhotosFirst(List<MarketplaceSearchItem> items) => [
      ...items.where((i) => i.allImageUrls.isNotEmpty),
      ...items.where((i) => i.allImageUrls.isEmpty),
    ];
