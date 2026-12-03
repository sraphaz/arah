import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/handoff_paint.dart';
import 'arah_material_symbol.dart';

enum HandoffButtonKind { primary, secondary, ghost, dark }

enum HandoffButtonSize { sm, md, lg }

/// `Btn` do handoff (components.jsx): mesmo padding, raio 14, Geist 600,
/// letter-spacing -0.1 e ícone Material Symbols de tamanho fonte + 4.
class HandoffButton extends StatelessWidget {
  const HandoffButton({
    super.key,
    required this.label,
    this.onPressed,
    this.icon,
    this.iconEnd,
    this.kind = HandoffButtonKind.primary,
    this.size = HandoffButtonSize.md,
    this.full = false,
  });

  final String label;
  final VoidCallback? onPressed;
  final String? icon;
  final String? iconEnd;
  final HandoffButtonKind kind;
  final HandoffButtonSize size;
  final bool full;

  double get _fontSize => switch (size) {
        HandoffButtonSize.lg => 16,
        HandoffButtonSize.sm => 13.5,
        HandoffButtonSize.md => 15,
      };

  EdgeInsets get _padding => switch (size) {
        HandoffButtonSize.lg =>
          const EdgeInsets.symmetric(vertical: 15, horizontal: 22),
        HandoffButtonSize.sm =>
          const EdgeInsets.symmetric(vertical: 8, horizontal: 14),
        HandoffButtonSize.md =>
          const EdgeInsets.symmetric(vertical: 12, horizontal: 18),
      };

  Color get _fg => switch (kind) {
        HandoffButtonKind.primary => AppDesignTokens.textOnAccent,
        HandoffButtonKind.ghost => AppDesignTokens.primary,
        _ => AppDesignTokens.onSurface,
      };

  @override
  Widget build(BuildContext context) {
    final fs = _fontSize;
    final fg = _fg;
    final iconFill = kind == HandoffButtonKind.primary ? 1 : 0;
    const radius = BorderRadius.all(Radius.circular(14));

    Widget glyph(String name) => ArahMaterialSymbol(
          name,
          size: fs + 4,
          color: fg,
          fill: iconFill,
          weight: 500,
        );

    final row = Row(
      mainAxisSize: full ? MainAxisSize.max : MainAxisSize.min,
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        if (icon != null) ...[glyph(icon!), const SizedBox(width: 8)],
        Flexible(
          child: Text(
            label,
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
            style: hSans(fs,
                weight: FontWeight.w600, letterSpacing: -0.1, color: fg),
          ),
        ),
        if (iconEnd != null) ...[const SizedBox(width: 8), glyph(iconEnd!)],
      ],
    );

    final decoration = switch (kind) {
      HandoffButtonKind.primary => BoxDecoration(
          gradient: HandoffSurface.greenGrad,
          borderRadius: radius,
          boxShadow: HandoffSurface.greenGlow,
        ),
      HandoffButtonKind.secondary => BoxDecoration(
          borderRadius: radius,
          border: Border.all(color: HandoffSurface.lineHi),
        ),
      HandoffButtonKind.dark => BoxDecoration(
          color: HandoffSurface.cardFlat,
          borderRadius: radius,
          border: Border.all(color: HandoffSurface.line),
        ),
      HandoffButtonKind.ghost => const BoxDecoration(borderRadius: radius),
    };

    // Com borda, o CSS (border-box) soma a borda ao padding.
    final hasBorder = kind == HandoffButtonKind.secondary ||
        kind == HandoffButtonKind.dark;

    final visual = DecoratedBox(
      decoration: decoration,
      child: Padding(
        padding: hasBorder ? _padding + const EdgeInsets.all(1) : _padding,
        child: row,
      ),
    );

    // Alvo de toque de no mínimo 44px; o desenho do `sm` (34px) fica centrado.
    return Opacity(
      opacity: onPressed == null ? 0.65 : 1,
      child: Material(
        type: MaterialType.transparency,
        child: InkWell(
          onTap: onPressed,
          borderRadius: radius,
          child: ConstrainedBox(
            constraints: const BoxConstraints(minHeight: 44),
            child: Center(heightFactor: 1, widthFactor: full ? null : 1, child: visual),
          ),
        ),
      ),
    );
  }
}
