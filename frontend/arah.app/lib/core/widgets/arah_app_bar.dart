import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../theme/app_design_tokens.dart';
import 'arah_icon_button.dart';

/// Cabeçalho das telas fora das abas, como o `Header kind="back"` do handoff
/// (design-system/ui_kits/app/app.jsx): botão de voltar 40×40 com borda fina,
/// título em Sora 21/600 e ações opcionais, sobre o fundo da tela (sem faixa).
///
/// Substitui o `AppBar` do Material nessas telas: aceita os mesmos `title`,
/// `actions` e `bottom` usados nelas.
class ArahAppBar extends StatelessWidget implements PreferredSizeWidget {
  const ArahAppBar({
    super.key,
    required this.title,
    this.actions,
    this.bottom,
    this.showBack = true,
    this.onBack,
  });

  /// Normalmente um `Text`; recebe o estilo do handoff por herança.
  final Widget title;
  final List<Widget>? actions;
  final PreferredSizeWidget? bottom;
  final bool showBack;

  /// Padrão: volta na pilha ou, sem pilha (link direto), vai para `/home`.
  final VoidCallback? onBack;

  static const double _barHeight = 60;

  @override
  Size get preferredSize =>
      Size.fromHeight(_barHeight + (bottom?.preferredSize.height ?? 0));

  void _defaultBack(BuildContext context) {
    if (context.canPop()) {
      context.pop();
    } else {
      context.go('/home');
    }
  }

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final titleStyle = context.type.displayLg.copyWith(color: colors.onSurface);

    return SafeArea(
      bottom: false,
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          SizedBox(
            height: _barHeight,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(16, 6, 16, 14),
              child: Row(
                children: [
                  if (showBack) ...[
                    ArahIconButton(
                      symbol: 'arrow_back',
                      tooltip: MaterialLocalizations.of(context).backButtonTooltip,
                      onPressed: onBack ?? () => _defaultBack(context),
                    ),
                    const SizedBox(width: 12),
                  ],
                  Expanded(
                    child: DefaultTextStyle(
                      style: titleStyle,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      child: Semantics(header: true, child: title),
                    ),
                  ),
                  if (actions != null)
                    for (final action in actions!) ...[
                      const SizedBox(width: 8),
                      action,
                    ],
                ],
              ),
            ),
          ),
          if (bottom != null) bottom!,
        ],
      ),
    );
  }
}
