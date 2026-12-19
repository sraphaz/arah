import 'package:flutter/material.dart';

/// Em tela larga (navegador no computador), o app fica numa coluna centralizada com largura de
/// celular grande, em vez de esticar botões e listas de ponta a ponta.
/// Telas estreitas (celular, tablet em pé) ficam como estão.
class ArahWideFrame extends StatelessWidget {
  const ArahWideFrame({super.key, required this.child});

  final Widget child;

  /// A partir desta largura a moldura entra.
  static const double breakpoint = 720;

  /// Largura máxima do conteúdo na tela larga.
  static const double maxContentWidth = 560;

  @override
  Widget build(BuildContext context) {
    final media = MediaQuery.of(context);
    if (media.size.width < breakpoint) return child;
    return ColoredBox(
      color: Theme.of(context).scaffoldBackgroundColor,
      child: Center(
        child: SizedBox(
          width: maxContentWidth,
          // Quem mede a tela pelo MediaQuery (layouts fixos do login, folhas) vê a coluna, não a janela.
          child: MediaQuery(
            data: media.copyWith(size: Size(maxContentWidth, media.size.height)),
            child: child,
          ),
        ),
      ),
    );
  }
}
