import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/arah_motion.dart';
import '../theme/handoff_paint.dart';
import 'arah_material_symbol.dart';

/// Tipos do `Btn` do UI kit.
enum ArahButtonKind {
  /// Degradê verde com brilho: a ação principal da tela.
  primary,

  /// Contorno fino: ação alternativa.
  secondary,

  /// Só o texto verde.
  ghost,

  /// Card chapado: ação neutra sobre fundo escuro.
  dark,
}

enum ArahButtonSize { sm, md, lg }

/// Nomes antigos (antes do UI kit). Mapeiam para [ArahButtonKind].
enum ArahButtonVariant { primary, secondary, text }

/// Botão do design system (`Btn` em components.jsx): raio 14, Geist 600,
/// ícone Material Symbols, alvo de toque mínimo de 44px e escala no toque.
class ArahButton extends StatefulWidget {
  const ArahButton({
    super.key,
    required this.label,
    required this.onPressed,
    this.kind,
    this.variant,
    this.size = ArahButtonSize.md,
    this.symbol,
    this.symbolEnd,
    this.icon,
    this.loading = false,
    this.expand = false,
  });

  final String label;
  final VoidCallback? onPressed;
  final ArahButtonKind? kind;

  /// Compatibilidade com o nome antigo; prefira [kind].
  final ArahButtonVariant? variant;
  final ArahButtonSize size;

  /// Nome do ícone Material Symbols antes do texto (ex.: `'add'`).
  final String? symbol;
  final String? symbolEnd;

  /// Ícone Material antigo; prefira [symbol].
  final IconData? icon;
  final bool loading;

  /// Ocupa a largura toda (`full` no UI kit).
  final bool expand;

  ArahButtonKind get resolvedKind =>
      kind ??
      switch (variant) {
        ArahButtonVariant.secondary => ArahButtonKind.secondary,
        ArahButtonVariant.text => ArahButtonKind.ghost,
        _ => ArahButtonKind.primary,
      };

  @override
  State<ArahButton> createState() => _ArahButtonState();
}

class _ArahButtonState extends State<ArahButton> {
  bool _pressed = false;

  bool get _enabled => widget.onPressed != null && !widget.loading;

  double get _fontSize => switch (widget.size) {
        ArahButtonSize.lg => 16,
        ArahButtonSize.sm => 13.5,
        ArahButtonSize.md => 15,
      };

  EdgeInsets get _padding => switch (widget.size) {
        ArahButtonSize.lg =>
          const EdgeInsets.symmetric(vertical: 15, horizontal: 22),
        ArahButtonSize.sm =>
          const EdgeInsets.symmetric(vertical: 8, horizontal: 14),
        ArahButtonSize.md =>
          const EdgeInsets.symmetric(vertical: 12, horizontal: 18),
      };

  @override
  Widget build(BuildContext context) {
    final kind = widget.resolvedKind;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final colors = context.appColors;
    final fs = _fontSize;
    final fg = switch (kind) {
      ArahButtonKind.primary => ArahColors.onAccent,
      ArahButtonKind.ghost => colors.primary,
      _ => colors.onSurface,
    };
    final iconFill = kind == ArahButtonKind.primary ? 1 : 0;
    const radius = BorderRadius.all(Radius.circular(ArahRadius.button));

    Widget glyph(String name) => ArahMaterialSymbol(
          name,
          size: fs + 4,
          color: fg,
          fill: iconFill,
          weight: 500,
        );

    final Widget row = widget.loading
        ? SizedBox.square(
            dimension: fs + 4,
            child: CircularProgressIndicator(strokeWidth: 2, color: fg),
          )
        : Row(
            mainAxisSize:
                widget.expand ? MainAxisSize.max : MainAxisSize.min,
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              if (widget.symbol != null) ...[
                glyph(widget.symbol!),
                const SizedBox(width: 8),
              ] else if (widget.icon != null) ...[
                Icon(widget.icon, size: fs + 4, color: fg),
                const SizedBox(width: 8),
              ],
              Flexible(
                child: Text(
                  widget.label,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: handoffText(
                    family: ArahFonts.sans,
                    size: fs,
                    weight: FontWeight.w600,
                    letterSpacing: -0.1,
                    color: fg,
                  ),
                ),
              ),
              if (widget.symbolEnd != null) ...[
                const SizedBox(width: 8),
                glyph(widget.symbolEnd!),
              ],
            ],
          );

    final decoration = switch (kind) {
      ArahButtonKind.primary => isDark
          ? BoxDecoration(
              gradient: ArahGradients.green,
              borderRadius: radius,
              boxShadow: ArahShadows.greenGlow,
            )
          : BoxDecoration(color: colors.primary, borderRadius: radius),
      ArahButtonKind.secondary => BoxDecoration(
          borderRadius: radius,
          border:
              Border.all(color: isDark ? ArahColors.lineHi : colors.outline),
        ),
      ArahButtonKind.dark => BoxDecoration(
          color: isDark ? ArahColors.card : colors.surfaceContainer,
          borderRadius: radius,
          border: Border.all(color: isDark ? ArahColors.line : colors.outline),
        ),
      ArahButtonKind.ghost => const BoxDecoration(borderRadius: radius),
    };

    // Com borda, o CSS (border-box) soma a borda ao padding.
    final hasBorder =
        kind == ArahButtonKind.secondary || kind == ArahButtonKind.dark;

    final visual = DecoratedBox(
      decoration: decoration,
      child: Padding(
        padding: hasBorder ? _padding + const EdgeInsets.all(1) : _padding,
        child: row,
      ),
    );

    final button = Semantics(
      button: true,
      enabled: _enabled,
      child: Opacity(
        opacity: widget.onPressed == null ? 0.65 : 1,
        child: Material(
          type: MaterialType.transparency,
          child: InkWell(
            onTap: _enabled
                ? () {
                    ArahMotion.lightTap();
                    widget.onPressed!();
                  }
                : null,
            onHighlightChanged: (v) => setState(() => _pressed = v),
            borderRadius: radius,
            // Alvo de toque de no mínimo 44px; o desenho do `sm` fica centrado.
            child: ConstrainedBox(
              constraints:
                  const BoxConstraints(minHeight: ArahSpace.touch),
              child: Center(
                heightFactor: 1,
                widthFactor: widget.expand ? null : 1,
                child: visual,
              ),
            ),
          ),
        ),
      ),
    );

    return AnimatedScale(
      scale: _pressed && _enabled ? ArahMotion.pressScale : 1,
      duration: ArahMotion.resolve(context, ArahMotion.fast),
      curve: ArahMotion.emphasized,
      child: widget.expand
          ? SizedBox(width: double.infinity, child: button)
          : button,
    );
  }
}
