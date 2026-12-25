import 'dart:math' as math;
import 'dart:ui' show ImageFilter;

import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/handoff_paint.dart';
import 'arah_material_symbol.dart';

/// Pin de entidade no [ArahMapCanvas], posicionado em % da caixa.
class ArahMapPin {
  const ArahMapPin({
    required this.x,
    required this.y,
    required this.icon,
    required this.color,
  });

  final double x;
  final double y;
  final String icon;
  final Color color;
}

/// Porta do `MapCanvas` do handoff (screens4.jsx): grade 3x3 de tiles OSM no
/// zoom 13 centrada no tile da posição, com o mesmo filtro escuro do CSS,
/// vinheta, contorno do território, posição do usuário e pins.
class ArahMapCanvas extends StatelessWidget {
  const ArahMapCanvas({
    super.key,
    required this.height,
    this.latitude,
    this.longitude,
    this.fallbackTile = const (x: 3057, y: 4652),
    this.pins = const [],
    this.showUser = true,
    this.tileUrlTemplate = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
  });

  final double height;
  final double? latitude;
  final double? longitude;
  final ({int x, int y}) fallbackTile;
  final List<ArahMapPin> pins;
  final bool showUser;
  final String tileUrlTemplate;

  static const int _zoom = 13;
  static const double _tile = 256;

  static ({int x, int y}) tileFor(double lat, double lng, int z) {
    final n = math.pow(2, z).toDouble();
    final x = ((lng + 180) / 360 * n).floor();
    final r = lat * math.pi / 180;
    final y =
        ((1 - math.log(math.tan(r) + 1 / math.cos(r)) / math.pi) / 2 * n)
            .floor();
    return (x: x, y: y);
  }

  @override
  Widget build(BuildContext context) {
    final center = latitude != null && longitude != null
        ? tileFor(latitude!, longitude!, _zoom)
        : fallbackTile;

    Widget grid = SizedBox(
      width: _tile * 3,
      height: _tile * 3,
      child: Column(
        children: [
          for (var dy = -1; dy <= 1; dy++)
            Row(
              children: [
                for (var dx = -1; dx <= 1; dx++)
                  Image.network(
                    tileUrlTemplate
                        .replaceAll('{z}', '$_zoom')
                        .replaceAll('{x}', '${center.x + dx}')
                        .replaceAll('{y}', '${center.y + dy}'),
                    width: _tile,
                    height: _tile,
                    fit: BoxFit.fill,
                    gaplessPlayback: true,
                    filterQuality: FilterQuality.medium,
                    errorBuilder: (_, __, ___) =>
                        const SizedBox(width: _tile, height: _tile),
                  ),
              ],
            ),
        ],
      ),
    );
    grid = ArahMapStyle.darken(grid);

    final ring = height * 0.7;
    return SizedBox(
      height: height,
      child: LayoutBuilder(
        builder: (context, box) {
          final w = box.maxWidth;
          return ClipRect(
            child: Stack(
              clipBehavior: Clip.hardEdge,
              children: [
                const Positioned.fill(
                  child: ColoredBox(color: HandoffColors.mapBase),
                ),
                Positioned(
                  left: (w - _tile * 3) / 2,
                  top: (height - _tile * 3) / 2,
                  child: grid,
                ),
                const Positioned.fill(child: ArahMapVignette()),
                Center(
                  child: Container(
                    width: ring,
                    height: ring,
                    decoration: BoxDecoration(
                      shape: BoxShape.circle,
                      color: HandoffColors.territoryFill,
                      border: Border.all(color: AppDesignTokens.primary, width: 2),
                    ),
                  ),
                ),
                if (showUser) const Center(child: ArahMapUserDot()),
                for (final p in pins)
                  Positioned(
                    left: w * p.x / 100 - 17,
                    top: height * p.y / 100 - 34,
                    child: ArahMapPinMarker(symbol: p.icon, color: p.color),
                  ),
              ],
            ),
          );
        },
      ),
    );
  }
}

/// Estilo do mapa escuro do handoff, para o canvas fixo e para o mapa
/// interativo (flutter_map) usarem o mesmo filtro, vinheta, pins e usuário.
abstract final class ArahMapStyle {
  // filter: invert(0.91) hue-rotate(165deg) saturate(0.55) brightness(0.92)
  // contrast(0.98). Um ColorFiltered por função, porque o navegador limita
  // cada etapa a [0, 1] antes da próxima.
  static List<List<double>> get _cssFilterChain {
    List<double> scale(double v, double o) => [
          v, 0, 0, 0, o * 255, //
          0, v, 0, 0, o * 255,
          0, 0, v, 0, o * 255,
          0, 0, 0, 1, 0,
        ];
    List<double> rgb(List<List<double>> m) => [
          m[0][0], m[0][1], m[0][2], 0, 0, //
          m[1][0], m[1][1], m[1][2], 0, 0,
          m[2][0], m[2][1], m[2][2], 0, 0,
          0, 0, 0, 1, 0,
        ];
    final c = math.cos(165 * math.pi / 180);
    final s = math.sin(165 * math.pi / 180);
    final hue = rgb([
      [0.213 + c * 0.787 - s * 0.213, 0.715 - c * 0.715 - s * 0.715, 0.072 - c * 0.072 + s * 0.928],
      [0.213 - c * 0.213 + s * 0.143, 0.715 + c * 0.285 + s * 0.140, 0.072 - c * 0.072 - s * 0.283],
      [0.213 - c * 0.213 - s * 0.787, 0.715 - c * 0.715 + s * 0.715, 0.072 + c * 0.928 + s * 0.072],
    ]);
    const sv = 0.55;
    final sat = rgb([
      [0.213 + 0.787 * sv, 0.715 - 0.715 * sv, 0.072 - 0.072 * sv],
      [0.213 - 0.213 * sv, 0.715 + 0.285 * sv, 0.072 - 0.072 * sv],
      [0.213 - 0.213 * sv, 0.715 - 0.715 * sv, 0.072 + 0.928 * sv],
    ]);
    return [
      scale(1 - 2 * 0.91, 0.91), // invert
      hue,
      sat,
      scale(0.92, 0), // brightness
      scale(0.98, 0.5 - 0.5 * 0.98), // contrast
    ];
  }

  /// Aplica o filtro escuro do handoff a tiles OSM claros.
  static Widget darken(Widget child) {
    var out = child;
    for (final m in _cssFilterChain) {
      out = ColorFiltered(colorFilter: ColorFilter.matrix(m), child: out);
    }
    return out;
  }
}

/// Vinheta do mapa: `radial-gradient(120% 100% at 50% 50%, transparent 40%,
/// rgba(11,18,13,0.55))` com `mix-blend-mode: multiply`. Não recebe toques.
class ArahMapVignette extends StatelessWidget {
  const ArahMapVignette({super.key});

  @override
  Widget build(BuildContext context) {
    return const IgnorePointer(
      child: DecoratedBox(
        decoration: BoxDecoration(
          backgroundBlendMode: BlendMode.multiply,
          gradient: CssRadialGradient(
            rx: 1.2,
            ry: 1,
            colors: [HandoffColors.mapVignetteClear, HandoffColors.mapVignette],
            stops: [0.4, 1],
          ),
        ),
      ),
    );
  }
}

/// Posição do usuário: ponto laranja com borda branca e halo.
class ArahMapUserDot extends StatelessWidget {
  const ArahMapUserDot({super.key});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 16,
      height: 16,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        color: AppDesignTokens.warning,
        border: Border.all(color: HandoffColors.white, width: 3),
        boxShadow: const [
          BoxShadow(color: HandoffColors.userHalo, spreadRadius: 6),
        ],
      ),
    );
  }
}

/// Pin em gota do handoff (34×34, ponta embaixo), preenchido com a cor do grupo e ícone escuro,
/// como no Google Maps: o tipo do lugar se lê pela cor mesmo de longe.
class ArahMapPinMarker extends StatelessWidget {
  const ArahMapPinMarker({super.key, required this.symbol, required this.color});

  /// Girada, a ponta passa do quadrado de 34px: a gota sobe esse tanto e a ponta fica na base dele, que é onde
  /// os mapas põem a coordenada.
  static const double _tipOverhang = 6;

  final String symbol;
  final Color color;

  @override
  Widget build(BuildContext context) {
    // Gota do handoff (três cantos redondos e um de 2px, girada 45°), com a ponta para baixo: no CSS do
    // handoff ela saía para o lado, e o pino não apontava o lugar.
    return SizedBox(
      width: 34,
      height: 34,
      child: Transform.translate(
        offset: const Offset(0, -_tipOverhang),
        child: Transform.rotate(
          angle: math.pi / 4,
          child: Container(
            decoration: BoxDecoration(
              color: color,
              borderRadius: const BorderRadius.only(
                topLeft: Radius.circular(17),
                topRight: Radius.circular(17),
                bottomRight: Radius.circular(2),
                bottomLeft: Radius.circular(17),
              ),
              border: Border.all(color: ArahColors.mapPinRing, width: 1.5),
              boxShadow: const [
                BoxShadow(
                  color: HandoffColors.pinShadow,
                  offset: Offset(0, 6),
                  blurRadius: 11.256,
                ),
              ],
            ),
            alignment: Alignment.center,
            child: Transform.rotate(
              angle: -math.pi / 4,
              child: ArahMaterialSymbol(symbol, size: 16, color: ArahColors.mapGlyph, fill: 1),
            ),
          ),
        ),
      ),
    );
  }
}

/// Superfície de vidro sobre o mapa (botão de localizar, legenda, detalhe).
class ArahMapGlass extends StatelessWidget {
  const ArahMapGlass({
    super.key,
    required this.child,
    this.radius = ArahRadius.card,
    this.padding = const EdgeInsets.all(ArahSpace.lg),
  });

  final Widget child;
  final double radius;
  final EdgeInsetsGeometry padding;

  @override
  Widget build(BuildContext context) {
    final shape = BorderRadius.circular(radius);
    return DecoratedBox(
      decoration: BoxDecoration(
        borderRadius: shape,
        boxShadow: const [
          BoxShadow(color: ArahColors.pinShadow, offset: Offset(0, 12), blurRadius: 30),
        ],
      ),
      child: ClipRRect(
        borderRadius: shape,
        child: BackdropFilter(
          filter: ImageFilter.blur(sigmaX: 16, sigmaY: 16),
          child: DecoratedBox(
            decoration: BoxDecoration(
              gradient: ArahGradients.glass,
              borderRadius: shape,
              border: Border.all(color: ArahColors.lineHi),
            ),
            child: Padding(padding: padding, child: child),
          ),
        ),
      ),
    );
  }
}

/// Botão de 44px em vidro sobre o mapa (localizar, camadas).
class ArahMapControl extends StatelessWidget {
  const ArahMapControl({
    super.key,
    required this.symbol,
    required this.tooltip,
    required this.onPressed,
    this.active = false,
  });

  final String symbol;
  final String tooltip;
  final VoidCallback? onPressed;

  /// Ícone verde e preenchido (ex.: localização encontrada).
  final bool active;

  @override
  Widget build(BuildContext context) {
    return Tooltip(
      message: tooltip,
      // InkWell: foco, Enter/Espaço e destaque de foco (web e desktop).
      child: ArahMapGlass(
        radius: ArahRadius.button,
        padding: EdgeInsets.zero,
        child: Material(
          type: MaterialType.transparency,
          child: InkWell(
            onTap: onPressed,
            borderRadius: BorderRadius.circular(ArahRadius.button),
            child: Semantics(
              button: true,
              enabled: onPressed != null,
              label: tooltip,
              excludeSemantics: true,
              child: SizedBox.square(
                dimension: ArahSpace.touch,
                child: Center(
                  child: ArahMaterialSymbol(
                    symbol,
                    size: 22,
                    color: active ? ArahColors.canopy : ArahColors.fg,
                    fill: active ? 1 : 0,
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
