import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/arah_motion.dart';
import '../theme/handoff_paint.dart';

/// Superfícies de card do UI kit (`Card` em components.jsx).
enum ArahCardTone {
  /// `T.cardGrad` + borda fina + `shadowSoft`.
  base,

  /// `T.cardHiGrad`: um degrau acima, para destaque.
  hi,

  /// Cor chapada `T.cardFlat`, sem sombra: blocos dentro de outro card.
  flat,

  /// Só a borda fina, fundo transparente: item lido, lista discreta.
  outline,

  /// `cardGrad` com borda verde suave: item não lido, selecionado.
  highlight,
}

/// Card do design system. Raio 20, borda de 1px, degradê e sombra do UI kit,
/// com a linha clara interna no topo.
class ArahCard extends StatefulWidget {
  const ArahCard({
    super.key,
    required this.child,
    this.padding = const EdgeInsets.all(ArahSpace.lg),
    this.margin,
    this.onTap,
    this.tone = ArahCardTone.base,
    this.glow = false,
    this.radius = ArahRadius.card,
    this.borderColor,
    this.borderWidth = 1,
  });

  final Widget child;
  final EdgeInsetsGeometry padding;
  final EdgeInsetsGeometry? margin;
  final VoidCallback? onTap;
  final ArahCardTone tone;

  /// `T.shadowCard`, mais funda que a padrão.
  final bool glow;
  final double radius;

  /// Sobrescreve a cor da borda do [tone].
  final Color? borderColor;
  final double borderWidth;

  @override
  State<ArahCard> createState() => _ArahCardState();
}

class _ArahCardState extends State<ArahCard> {
  bool _pressed = false;

  BoxDecoration _decoration(bool isDark, AppColors colors) {
    final shape = BorderRadius.circular(widget.radius);
    if (!isDark) {
      return BoxDecoration(
        color: widget.tone == ArahCardTone.outline
            ? Colors.transparent
            : colors.surfaceContainer,
        borderRadius: shape,
        border: Border.all(
          color: widget.borderColor ?? colors.outlineSubtle,
          width: widget.borderWidth,
        ),
      );
    }
    final border = widget.borderColor ??
        (widget.tone == ArahCardTone.highlight
            ? ArahColors.canopyLine
            : ArahColors.line);
    final shadow = switch (widget.tone) {
      ArahCardTone.flat || ArahCardTone.outline => null,
      _ => widget.glow ? ArahShadows.card : ArahShadows.soft,
    };
    return BoxDecoration(
      gradient: switch (widget.tone) {
        ArahCardTone.hi => ArahGradients.cardHi,
        ArahCardTone.base || ArahCardTone.highlight => ArahGradients.card,
        _ => null,
      },
      color: widget.tone == ArahCardTone.flat ? ArahColors.card : null,
      borderRadius: shape,
      border: Border.all(color: border, width: widget.borderWidth),
      boxShadow: shadow,
    );
  }

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final shape = BorderRadius.circular(widget.radius);
    final hasInset = isDark &&
        widget.tone != ArahCardTone.flat &&
        widget.tone != ArahCardTone.outline;

    // CSS border-box: o conteúdo começa depois da borda + padding. O Chrome
    // usa a borda arredondada para baixo no layout (1.5px ocupa 1px).
    Widget content = Padding(
      padding: widget.padding
          .add(EdgeInsets.all(widget.borderWidth.floorToDouble())),
      child: widget.child,
    );
    if (widget.onTap != null) {
      content = Material(
        type: MaterialType.transparency,
        child: InkWell(
          onTap: () {
            ArahMotion.lightTap();
            widget.onTap!();
          },
          onHighlightChanged: (v) => setState(() => _pressed = v),
          borderRadius: shape,
          splashFactory: NoSplash.splashFactory,
          highlightColor: Colors.transparent,
          child: content,
        ),
      );
    }

    Widget card = DecoratedBox(
      decoration: _decoration(isDark, context.appColors),
      position: DecorationPosition.background,
      child: hasInset
          ? DecoratedBox(
              decoration: InsetTopHighlight(
                borderRadius: widget.radius,
                borderWidth: widget.borderWidth,
              ),
              child: content,
            )
          : content,
    );

    if (widget.onTap != null) {
      card = AnimatedScale(
        scale: _pressed ? ArahMotion.pressScale : 1,
        duration: ArahMotion.resolve(context, ArahMotion.fast),
        curve: ArahMotion.emphasized,
        child: card,
      );
    }
    final margin = widget.margin;
    return margin == null ? card : Padding(padding: margin, child: card);
  }
}
