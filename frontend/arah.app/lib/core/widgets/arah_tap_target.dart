import 'package:flutter/material.dart';

import '../theme/arah_tokens.g.dart';

/// Deixa um trecho tocável sem mudar o desenho: foco de teclado com destaque,
/// Enter/Espaço ativam, área mínima de toque e rótulo de botão para leitores
/// de tela. Sem [onTap], devolve o [child] como está.
class ArahTapTarget extends StatelessWidget {
  const ArahTapTarget({
    super.key,
    required this.child,
    required this.onTap,
    this.semanticLabel,
    this.minWidth = 44,
    this.minHeight = 44,
    this.alignment = Alignment.centerLeft,
    this.focusable = true,
  });

  final Widget child;
  final VoidCallback? onTap;

  /// Rótulo do botão (ex.: "Ver perfil de Ana"); sem ele, vale o texto do filho.
  final String? semanticLabel;
  final double minWidth;
  final double minHeight;

  /// Onde o filho fica quando é menor que a área mínima.
  final AlignmentGeometry alignment;

  /// Falso para um segundo alvo da mesma ação: nem o Tab nem o leitor de tela
  /// passam por ele, só o dedo.
  final bool focusable;

  @override
  Widget build(BuildContext context) {
    if (onTap == null) return child;
    final target = InkWell(
      onTap: onTap,
      canRequestFocus: focusable,
      excludeFromSemantics: true,
      borderRadius: BorderRadius.circular(ArahRadius.xs),
      child: ConstrainedBox(
        constraints: BoxConstraints(minWidth: minWidth, minHeight: minHeight),
        child: Align(alignment: alignment, widthFactor: 1, heightFactor: 1, child: child),
      ),
    );
    if (!focusable) return target;
    return Semantics(button: true, label: semanticLabel, onTap: onTap, child: target);
  }
}
