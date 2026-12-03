import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import 'arah_material_symbol.dart';

/// Botão quadrado 40×40 dos cabeçalhos do UI kit (`topIconBtn`): borda fina,
/// raio 12, ícone 21–22px e ponto verde opcional de "novidade".
class ArahIconButton extends StatelessWidget {
  const ArahIconButton({
    super.key,
    required this.symbol,
    required this.onPressed,
    this.tooltip,
    this.color,
    this.badge = false,
  });

  final String symbol;
  final VoidCallback? onPressed;
  final String? tooltip;
  final Color? color;

  /// Ponto verde no canto (há algo novo).
  final bool badge;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final shape = BorderRadius.circular(ArahRadius.icon);
    Widget button = Material(
      type: MaterialType.transparency,
      child: InkWell(
        onTap: onPressed,
        borderRadius: shape,
        // Desenho de 40px (UI kit) dentro de um alvo de toque de 44px.
        child: Padding(
          padding: const EdgeInsets.all((ArahSpace.touch - 40) / 2),
          child: Ink(
          width: 40,
          height: 40,
          decoration: BoxDecoration(
            borderRadius: shape,
            border: Border.all(
              color: isDark ? ArahColors.line : colors.outline,
            ),
          ),
          child: Stack(
            alignment: Alignment.center,
            children: [
              ArahMaterialSymbol(
                symbol,
                size: 22,
                color: color ?? colors.onSurface,
              ),
              if (badge)
                const Positioned(
                  top: 8,
                  right: 8,
                  child: SizedBox.square(
                    dimension: 7,
                    child: DecoratedBox(
                      decoration: BoxDecoration(
                        color: ArahColors.canopy,
                        shape: BoxShape.circle,
                      ),
                    ),
                  ),
                ),
            ],
          ),
        ),
        ),
      ),
    );
    if (tooltip != null) button = Tooltip(message: tooltip!, child: button);
    return Semantics(button: true, label: tooltip, child: button);
  }
}
