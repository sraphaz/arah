import 'package:flutter/material.dart';

import '../../../../core/design_system.dart';

/// Capa do produto: a foto, ou o gradiente verde com o ícone da loja quando
/// não há foto (ou ela não carrega).
class ProductCover extends StatelessWidget {
  const ProductCover({super.key, this.url, this.iconSize = 34});

  final String? url;
  final double iconSize;

  @override
  Widget build(BuildContext context) {
    final image = url;
    if (image == null || image.isEmpty) return _placeholder();
    return Image.network(
      image,
      fit: BoxFit.cover,
      errorBuilder: (_, __, ___) => _placeholder(),
    );
  }

  Widget _placeholder() => DecoratedBox(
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
        child: Center(
          child: ArahMaterialSymbol('storefront', size: iconSize, color: ArahColors.fg),
        ),
      );
}
