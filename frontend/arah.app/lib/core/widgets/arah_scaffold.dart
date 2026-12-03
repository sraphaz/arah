import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/handoff_paint.dart';
import 'arah_watermark.dart';

/// Scaffold com o fundo do design system.
///
/// No tema escuro usa o mesmo fundo do `Device` do handoff (o mesmo da
/// MainShell), para as telas secundárias não destoarem das abas. A cor de
/// superfície vem numa camada própria: em `BoxDecoration` a `color` é
/// ignorada quando há `gradient`, e o gradiente sozinho é quase transparente.
class ArahScaffold extends StatelessWidget {
  const ArahScaffold({
    super.key,
    required this.body,
    this.appBar,
    this.bottomNavigationBar,
    this.floatingActionButton,
    this.extendBody = false,
    this.showWatermark = true,
  });

  final Widget body;
  final PreferredSizeWidget? appBar;
  final Widget? bottomNavigationBar;
  final Widget? floatingActionButton;
  final bool extendBody;
  final bool showWatermark;

  @override
  Widget build(BuildContext context) {
    final surface = context.appColors.surface;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    return ColoredBox(
      color: surface,
      child: DecoratedBox(
        decoration: BoxDecoration(
          gradient: isDark
              ? handoffDeviceBackground
              : RadialGradient(
                  center: const Alignment(-0.6, -0.4),
                  radius: 1.2,
                  colors: AppDesignTokens.scaffoldGradientColors,
                  stops: const [0.0, 0.45, 0.75, 1.0],
                ),
        ),
        child: Stack(
          children: [
            if (showWatermark) const ArahWatermark(),
            Scaffold(
              backgroundColor: Colors.transparent,
              extendBody: extendBody,
              appBar: appBar,
              body: body,
              bottomNavigationBar: bottomNavigationBar,
              floatingActionButton: floatingActionButton,
            ),
          ],
        ),
      ),
    );
  }
}
