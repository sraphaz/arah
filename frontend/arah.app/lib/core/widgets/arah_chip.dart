import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import 'arah_material_symbol.dart';
import 'arah_tone.dart';

/// `Chip` do UI kit: pílula com borda fina; ativo ganha o fundo "dim" do tom.
class ArahChip extends StatelessWidget {
  const ArahChip({
    super.key,
    required this.label,
    this.active = false,
    this.onTap,
    this.symbol,
    this.tone = ArahTone.canopy,
    this.symbolColor,
  });

  final String label;
  final bool active;
  final VoidCallback? onTap;
  final String? symbol;
  final ArahTone tone;

  /// Cor fixa do ícone (ativo ou não), para o chip casar com a cor do pin no mapa.
  final Color? symbolColor;

  @override
  Widget build(BuildContext context) {
    final fg = active ? tone.color : context.appColors.onSurfaceVariant;
    final pill = DecoratedBox(
      decoration: BoxDecoration(
        color: active ? tone.dim : Colors.transparent,
        borderRadius: BorderRadius.circular(ArahRadius.pill),
        border: Border.all(
          color: active ? Colors.transparent : ArahColors.line,
        ),
      ),
      child: Padding(
        // 7/13 do CSS + 1px de borda (border-box).
        padding: const EdgeInsets.symmetric(vertical: 8, horizontal: 14),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (symbol != null) ...[
              ArahMaterialSymbol(symbol!,
                  size: 15, color: symbolColor ?? fg, fill: active || symbolColor != null ? 1 : 0),
              const SizedBox(width: 6),
            ],
            Text(label, style: context.type.chip.copyWith(color: fg)),
          ],
        ),
      ),
    );

    return Semantics(
      button: true,
      selected: active,
      child: Material(
        type: MaterialType.transparency,
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(ArahRadius.pill),
          child: ConstrainedBox(
            constraints: const BoxConstraints(minHeight: ArahSpace.touch),
            child: Center(widthFactor: 1, heightFactor: 1, child: pill),
          ),
        ),
      ),
    );
  }
}
