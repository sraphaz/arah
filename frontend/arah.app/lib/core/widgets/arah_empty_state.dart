import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import 'arah_button.dart';
import 'arah_list_item.dart';
import 'arah_tone.dart';

/// Estado vazio padronizado: ícone em quadrado de tom, título, frase e ação.
class ArahEmptyState extends StatelessWidget {
  const ArahEmptyState({
    super.key,
    this.icon,
    this.symbol,
    required this.title,
    this.description,
    this.actionLabel,
    this.onAction,
    this.tone = ArahTone.canopy,
  }) : assert(icon != null || symbol != null);

  /// Ícone Material antigo; prefira [symbol].
  final IconData? icon;

  /// Nome do Material Symbols (ex.: `'event'`).
  final String? symbol;
  final String title;
  final String? description;
  final String? actionLabel;
  final VoidCallback? onAction;
  final ArahTone tone;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Center(
      child: Padding(
        padding: const EdgeInsets.symmetric(
            horizontal: ArahSpace.xxl, vertical: ArahSpace.xl),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (symbol != null)
              ArahIconTile(symbol: symbol!, tone: tone, size: 56)
            else
              SizedBox.square(
                dimension: 56,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    color: tone.dim,
                    borderRadius: BorderRadius.circular(ArahRadius.tile),
                  ),
                  child: Icon(icon, size: 28, color: tone.color),
                ),
              ),
            const SizedBox(height: ArahSpace.lg),
            Text(
              title,
              textAlign: TextAlign.center,
              style: context.type.displayMd.copyWith(color: colors.onSurface),
            ),
            if (description != null) ...[
              const SizedBox(height: ArahSpace.sm),
              Text(
                description!,
                textAlign: TextAlign.center,
                style: context.type.bodySm.copyWith(color: colors.onSurfaceVariant),
              ),
            ],
            if (actionLabel != null && onAction != null) ...[
              const SizedBox(height: ArahSpace.xl),
              ArahButton(
                label: actionLabel!,
                onPressed: onAction,
                kind: ArahButtonKind.secondary,
                size: ArahButtonSize.sm,
              ),
            ],
          ],
        ),
      ),
    );
  }
}
