import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/material.dart';

/// Primitivas visuais que reproduzem o CSS do handoff
/// (design-system/ui_kits/app/components.jsx, objeto `T`).
///
/// O Flutter e o CSS interpretam gradientes angulares e sombras de forma
/// diferente; estas classes fazem a conversão para que as superfícies fiquem
/// idênticas ao UI kit.

/// Converte o raio de blur do CSS (`box-shadow: x y BLUR`) para o
/// `blurRadius` do Flutter. No CSS o desvio padrão é BLUR/2; no Flutter
/// sigma = blurRadius * 0.57735 + 0.5.
double cssBlur(double blur) => math.max(0, (blur / 2 - 0.5) / 0.57735);

/// `box-shadow` externo do CSS.
BoxShadow cssShadow(double x, double y, double blur, Color color,
        [double spread = 0]) =>
    BoxShadow(
      offset: Offset(x, y),
      blurRadius: cssBlur(blur),
      spreadRadius: spread,
      color: color,
    );

/// `linear-gradient(<angle>deg, ...)` com a mesma geometria do CSS: a linha do
/// gradiente passa pelo centro e tem comprimento |W·sen a| + |H·cos a|, então o
/// resultado não depende da proporção da caixa como no `LinearGradient`.
class CssLinearGradient extends LinearGradient {
  const CssLinearGradient({
    required this.angle,
    required super.colors,
    super.stops,
  });

  /// Ângulo em graus, como no CSS (0 = para cima, 90 = para a direita).
  final double angle;

  @override
  Shader createShader(Rect rect, {TextDirection? textDirection}) {
    final a = angle * math.pi / 180;
    final dir = Offset(math.sin(a), -math.cos(a));
    final half =
        (rect.width * math.sin(a).abs() + rect.height * math.cos(a).abs()) / 2;
    final c = rect.center;
    return ui.Gradient.linear(
      c - dir * half,
      c + dir * half,
      colors,
      stops,
    );
  }
}

/// Tokens de superfície do handoff.
abstract final class HandoffSurface {
  static const Color line = Color(0x12FFFFFF); // rgba(255,255,255,0.07)
  static const Color lineHi = Color(0x21FFFFFF); // rgba(255,255,255,0.13)
  static const Color cardFlat = Color(0xFF191B17);
  static const Color cardHi = Color(0xFF20231E);

  /// `T.cardGrad`
  static const Gradient cardGrad = CssLinearGradient(
    angle: 160,
    colors: [Color(0xFF1C201A), Color(0xFF161814)],
  );

  /// `T.cardHiGrad`
  static const Gradient cardHiGrad = CssLinearGradient(
    angle: 160,
    colors: [Color(0xFF242821), Color(0xFF1C201A)],
  );

  /// `T.greenGrad` (botão primário)
  static const Gradient greenGrad = CssLinearGradient(
    angle: 150,
    colors: [Color(0xFF93D29C), Color(0xFF6FB98C)],
  );

  /// `T.glassGrad`
  static const Gradient glassGrad = CssLinearGradient(
    angle: 160,
    colors: [Color(0xEB20241E), Color(0xE0141712)],
  );

  /// Parte externa de `T.shadowSoft` (a interna é o [InsetTopHighlight]).
  static final List<BoxShadow> shadowSoft = [
    cssShadow(0, 8, 22, const Color(0x4D000000)),
  ];

  /// Parte externa de `T.shadowCard`.
  static final List<BoxShadow> shadowCard = [
    cssShadow(0, 14, 34, const Color(0x66000000)),
  ];

  /// `T.greenGlow`
  static final List<BoxShadow> greenGlow = [
    cssShadow(0, 8, 24, const Color(0x4D81C784)),
  ];
}

/// `box-shadow: 0 1px 0 rgba(255,255,255,0.05) inset`: a linha clara de 1px no
/// topo interno dos cards do handoff.
class InsetTopHighlight extends Decoration {
  const InsetTopHighlight({
    required this.borderRadius,
    this.color = const Color(0x0DFFFFFF),
    this.borderWidth = 1,
  });

  final double borderRadius;
  final Color color;

  /// Largura da borda do card: a sombra inset começa dentro dela.
  final double borderWidth;

  @override
  BoxPainter createBoxPainter([VoidCallback? onChanged]) => _InsetPainter(this);
}

class _InsetPainter extends BoxPainter {
  _InsetPainter(this.d);
  final InsetTopHighlight d;

  @override
  void paint(Canvas canvas, Offset offset, ImageConfiguration configuration) {
    final size = configuration.size;
    if (size == null) return;
    final outer = offset & size;
    final inner = RRect.fromRectAndRadius(
      outer.deflate(d.borderWidth),
      Radius.circular(math.max(0, d.borderRadius - d.borderWidth)),
    );
    // Área da caixa interna menos ela mesma deslocada 1px para baixo.
    final path = Path.combine(
      PathOperation.difference,
      Path()..addRRect(inner),
      Path()..addRRect(inner.shift(const Offset(0, 1))),
    );
    canvas.save();
    canvas.clipRRect(inner);
    canvas.drawPath(path, Paint()..color = d.color);
    canvas.restore();
  }
}

/// `Card` do handoff: gradiente, borda de 1px, raio 20 e `shadowSoft`.
class HandoffCard extends StatelessWidget {
  const HandoffCard({
    super.key,
    required this.child,
    this.padding = EdgeInsets.zero,
    this.hi = false,
    this.glow = false,
    this.radius = 20,
    this.borderColor = HandoffSurface.line,
    this.borderWidth = 1,
    this.onTap,
  });

  final Widget child;
  final EdgeInsetsGeometry padding;
  final bool hi;
  final bool glow;
  final double radius;
  final Color borderColor;
  final double borderWidth;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final shape = BorderRadius.circular(radius);
    // CSS border-box: o conteúdo começa depois da borda + padding. O Chrome
    // usa a borda arredondada para baixo no layout (1.5px ocupa 1px), embora
    // pinte 1.5px; medido no handoff (cards de território do onboarding).
    Widget content = Padding(
      padding: padding.add(EdgeInsets.all(borderWidth.floorToDouble())),
      child: child,
    );
    if (onTap != null) {
      content = Material(
        type: MaterialType.transparency,
        child: InkWell(
          onTap: onTap,
          borderRadius: shape,
          splashFactory: NoSplash.splashFactory,
          highlightColor: Colors.transparent,
          child: content,
        ),
      );
    }
    return DecoratedBox(
      decoration: BoxDecoration(
        gradient: hi ? HandoffSurface.cardHiGrad : HandoffSurface.cardGrad,
        borderRadius: shape,
        border: Border.all(color: borderColor, width: borderWidth),
        boxShadow: glow ? HandoffSurface.shadowCard : HandoffSurface.shadowSoft,
      ),
      position: DecorationPosition.background,
      child: DecoratedBox(
        decoration: InsetTopHighlight(
          borderRadius: radius,
          borderWidth: borderWidth,
        ),
        child: content,
      ),
    );
  }
}

/// `line-height: normal` como o Chrome calcula: ascent e descent da fonte
/// (hhea) arredondados separadamente para pixels inteiros. Ex.: Sora 15px =
/// 15 + 4 = 19px; Geist 12px = 12 + 4 = 16px. Retorna o multiplicador.
double cssNormalLineHeight(String family, double size) {
  final (ascent, descent) =
      family == 'Sora' ? (0.970, 0.290) : (1.005, 0.295); // Geist
  return ((ascent * size).round() + (descent * size).round()) / size;
}

/// Estilo de texto do handoff. Sora e Geist são fontes variáveis: além do
/// [FontWeight] fixamos o eixo `wght`, senão o motor pode sintetizar o negrito.
TextStyle handoffText({
  required String family,
  required double size,
  FontWeight weight = FontWeight.w400,
  Color color = const Color(0xFFF2F4EE),
  double? letterSpacing,
  double? height,
  TextDecoration? decoration,
}) =>
    TextStyle(
      fontFamily: family,
      fontSize: size,
      fontWeight: weight,
      fontVariations: [FontVariation('wght', weight.value.toDouble())],
      color: color,
      // O tema Material define letter-spacing (ex.: 0.25 no bodyMedium); o CSS
      // do handoff usa 0 quando não declara nada.
      letterSpacing: letterSpacing ?? 0,
      wordSpacing: 0,
      // Sem height explícito o Text herdaria o do tema (1.4–1.5).
      height: height ?? cssNormalLineHeight(family, size),
      // CSS distribui o leading metade em cima, metade embaixo.
      leadingDistribution: TextLeadingDistribution.even,
      decoration: decoration,
    );

/// `T.sans` (Geist).
TextStyle hSans(double size,
        {FontWeight weight = FontWeight.w400,
        Color color = const Color(0xFFF2F4EE),
        double? letterSpacing,
        double? height}) =>
    handoffText(
        family: 'Geist',
        size: size,
        weight: weight,
        color: color,
        letterSpacing: letterSpacing,
        height: height);

/// `T.display` (Sora).
TextStyle hDisplay(double size,
        {FontWeight weight = FontWeight.w600,
        Color color = const Color(0xFFF2F4EE),
        double? letterSpacing,
        double? height}) =>
    handoffText(
        family: 'Sora',
        size: size,
        weight: weight,
        color: color,
        letterSpacing: letterSpacing,
        height: height);

/// `radial-gradient(RX% RY% at CX% CY%, ...)` do CSS: elipse com raios em %
/// da largura/altura da caixa (o `RadialGradient` do Flutter só faz círculos
/// relativos ao menor lado).
class CssRadialGradient extends RadialGradient {
  const CssRadialGradient({
    required this.rx,
    required this.ry,
    this.cx = 0.5,
    this.cy = 0.5,
    required super.colors,
    super.stops,
  });

  /// Raios como fração da largura e da altura (1.3 = 130%).
  final double rx;
  final double ry;

  /// Centro como fração da largura e da altura (-0.08 = -8%).
  final double cx;
  final double cy;

  @override
  Shader createShader(Rect rect, {TextDirection? textDirection}) {
    final m = Matrix4.identity()
      ..translate(rect.left + rect.width * cx, rect.top + rect.height * cy)
      ..scale(rect.width * rx, rect.height * ry);
    return ui.Gradient.radial(
      Offset.zero,
      1,
      colors,
      stops,
      TileMode.clamp,
      m.storage,
    );
  }
}

/// Fundo do `Device` do handoff (app.jsx).
const Gradient handoffDeviceBackground = CssRadialGradient(
  rx: 1.3,
  ry: 0.8,
  cy: -0.08,
  colors: [Color(0xFF15201A), Color(0xFF0B0C0A)],
  stops: [0, 0.58],
);

/// Cores do UI kit que não são tokens de marca (design-system/ui_kits/app).
abstract final class HandoffColors {
  static const Color white = Color(0xFFFFFFFF);

  /// Linha superior da barra inferior como o Chrome a pinta no handoff
  /// (sólida, não a `T.line` translúcida sobre o conteúdo).
  static const Color navBorder = Color(0xFF1C1D1B);
  /// fundo do MapCanvas
  static const Color mapBase = Color(0xFF0A120D);
  /// vinheta do mapa (transparente)
  static const Color mapVignetteClear = Color(0x000B120D);
  /// vinheta do mapa rgba(11,18,13,0.55)
  static const Color mapVignette = Color(0x8C0B120D);
  /// preenchimento do contorno do território
  static const Color territoryFill = Color(0x1AA6D6B9);
  /// halo da posição do usuário
  static const Color userHalo = Color(0x40E8A06A);
  /// fundo dos pins do mapa
  static const Color pinFill = Color(0xD9101410);
  /// sombra dos pins
  static const Color pinShadow = Color(0x66000000);
  /// T.greenDim
  static const Color greenDim = Color(0x2181C784);
  /// fundo do selo de visitante
  static const Color visitorBadge = Color(0x1FA6AC9E);
  /// tile do logo na top bar (fim)
  static const Color logoTileEnd = Color(0xFF141A15);
  /// tile do logo na top bar (início)
  static const Color logoTileStart = Color(0xFF1F2A22);
  /// borda do post fixado
  static const Color pinnedBorder = Color(0x47E8A06A);
  /// T.alertDim
  static const Color alertDim = Color(0x24E8A06A);
  /// degradê da foto (transparente)
  static const Color photoScrimClear = Color(0x000B0C0A);
  /// degradê da foto rgba(11,12,10,0.35)
  static const Color photoScrim = Color(0x590B0C0A);
  /// brilho inset do avatar
  static const Color avatarHighlight = Color(0x26FFFFFF);
  /// ícone do selo de morador
  static const Color residentCheck = Color(0xFF0E1F12);
  /// paleta de avatares (data.jsx)
  static const Color avatar1 = Color(0xFF4F956F);
  static const Color avatar2 = Color(0xFFC9962B);
  static const Color avatar3 = Color(0xFF2A6FDB);
  static const Color avatar4 = Color(0xFF377B57);
  static const Color avatar5 = Color(0xFF2B6246);
  static const Color avatar6 = Color(0xFF8A5A9E);

  static const List<Color> avatarPalette = [avatar1, avatar2, avatar3, avatar4, avatar5, avatar6];
}

/// Texto com `line-height` fracionário (ex.: 14.5px × 1.55 = 22.475px).
///
/// O motor de texto do Flutter arredonda a altura de cada linha para pixel
/// inteiro: num parágrafo de 3 linhas as linhas 2 e 3 sobem ~0.5px e ~1px e o
/// bloco fica ~1.4px mais baixo que no CSS, empurrando tudo abaixo. Aqui cada
/// linha é desenhada em `i × line-height` exato e a caixa tem a altura do CSS.
/// A semântica continua sendo o texto inteiro.
class CssLineHeightText extends StatelessWidget {
  const CssLineHeightText(this.text, {super.key, required this.style});

  final String text;
  final TextStyle style;

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, box) {
        final scaler = MediaQuery.textScalerOf(context);
        final direction = Directionality.of(context);
        final painter = TextPainter(
          text: TextSpan(text: text, style: style),
          textDirection: direction,
          textScaler: scaler,
        )..layout(maxWidth: box.maxWidth);
        final lineHeight =
            scaler.scale(style.fontSize ?? 14) * (style.height ?? 1.2);

        // Recorta o texto nas quebras que o próprio Flutter escolheu.
        final lines = <String>[];
        var offset = 0;
        while (offset < text.length) {
          final range = painter.getLineBoundary(TextPosition(offset: offset));
          if (range.end <= offset) break;
          lines.add(text.substring(offset, range.end).trimRight());
          offset = range.end;
          while (offset < text.length && text[offset] == ' ') {
            offset++;
          }
        }
        painter.dispose();

        return SizedBox(
          width: box.maxWidth,
          height: lines.length * lineHeight,
          child: Stack(
            clipBehavior: Clip.none,
            children: [
              // Texto inteiro só para a semântica (leitores de tela e testes).
              Positioned.fill(
                child: Opacity(
                  opacity: 0,
                  alwaysIncludeSemantics: true,
                  child: Text(text, style: style),
                ),
              ),
              for (var i = 0; i < lines.length; i++)
                Positioned(
                  left: 0,
                  right: 0,
                  top: i * lineHeight,
                  child: ExcludeSemantics(
                    child: Text(
                      lines[i],
                      style: style,
                      maxLines: 1,
                      softWrap: false,
                      overflow: TextOverflow.visible,
                    ),
                  ),
                ),
            ],
          ),
        );
      },
    );
  }
}

/// Cores do UI kit que não são tokens de marca (design-system/ui_kits/app).
abstract final class HandoffColors {
  static const Color white = Color(0xFFFFFFFF);
  /// fundo do MapCanvas
  static const Color mapBase = Color(0xFF0A120D);
  /// vinheta do mapa (transparente)
  static const Color mapVignetteClear = Color(0x000B120D);
  /// vinheta do mapa rgba(11,18,13,0.55)
  static const Color mapVignette = Color(0x8C0B120D);
  /// preenchimento do contorno do território
  static const Color territoryFill = Color(0x1AA6D6B9);
  /// halo da posição do usuário
  static const Color userHalo = Color(0x40E8A06A);
  /// fundo dos pins do mapa
  static const Color pinFill = Color(0xD9101410);
  /// sombra dos pins
  static const Color pinShadow = Color(0x66000000);
  /// T.greenDim
  static const Color greenDim = Color(0x2181C784);
  /// fundo do selo de visitante
  static const Color visitorBadge = Color(0x1FA6AC9E);
  /// tile do logo na top bar (fim)
  static const Color logoTileEnd = Color(0xFF141A15);
  /// tile do logo na top bar (início)
  static const Color logoTileStart = Color(0xFF1F2A22);
  /// borda do post fixado
  static const Color pinnedBorder = Color(0x47E8A06A);
  /// T.alertDim
  static const Color alertDim = Color(0x24E8A06A);
  /// degradê da foto (transparente)
  static const Color photoScrimClear = Color(0x000B0C0A);
  /// degradê da foto rgba(11,12,10,0.35)
  static const Color photoScrim = Color(0x590B0C0A);
  /// brilho inset do avatar
  static const Color avatarHighlight = Color(0x26FFFFFF);
  /// ícone do selo de morador
  static const Color residentCheck = Color(0xFF0E1F12);
  /// paleta de avatares (data.jsx)
  static const Color avatar1 = Color(0xFF4F956F);
  static const Color avatar2 = Color(0xFFC9962B);
  static const Color avatar3 = Color(0xFF2A6FDB);
  static const Color avatar4 = Color(0xFF377B57);
  static const Color avatar5 = Color(0xFF2B6246);
  static const Color avatar6 = Color(0xFF8A5A9E);

  static const List<Color> avatarPalette = [avatar1, avatar2, avatar3, avatar4, avatar5, avatar6];
}

/// Texto com `line-height` fracionário (ex.: 14.5px × 1.55 = 22.475px).
///
/// O motor de texto do Flutter arredonda a altura de cada linha para pixel
/// inteiro, então um parágrafo de 3 linhas fica ~1.4px mais baixo que no CSS e
/// tudo abaixo dele sobe. Aqui a caixa tem a altura exata do CSS
/// (linhas × font-size × line-height).
class CssLineHeightText extends StatelessWidget {
  const CssLineHeightText(this.text, {super.key, required this.style});

  final String text;
  final TextStyle style;

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, box) {
        final scaler = MediaQuery.textScalerOf(context);
        final painter = TextPainter(
          text: TextSpan(text: text, style: style),
          textDirection: Directionality.of(context),
          textScaler: scaler,
        )..layout(maxWidth: box.maxWidth);
        final lines = painter.computeLineMetrics().length;
        final lineHeight =
            scaler.scale(style.fontSize ?? 14) * (style.height ?? 1.2);
        return SizedBox(
          width: box.maxWidth,
          height: lines * lineHeight,
          child: OverflowBox(
            alignment: Alignment.topLeft,
            maxHeight: double.infinity,
            child: Text(text, style: style),
          ),
        );
      },
    );
  }
}
