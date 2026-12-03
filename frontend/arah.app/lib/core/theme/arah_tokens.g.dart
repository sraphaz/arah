// GERADO por tool/gen_design_tokens.py a partir de
// design-system/tokens/app.tokens.json. Não edite à mão: mude o JSON e rode
// `python3 tool/gen_design_tokens.py`.
// ignore_for_file: constant_identifier_names

import 'package:flutter/material.dart';

import 'handoff_paint.dart';

/// Cores do UI kit (`T`).
abstract final class ArahColors {
  /// base mais profunda
  static const Color bg = Color(0xFF0B0C0A);
  static const Color surface = Color(0xFF0E100D);
  static const Color card = Color(0xFF191B17);
  static const Color cardHi = Color(0xFF20231E);
  static const Color line = Color(0x12FFFFFF);
  static const Color lineHi = Color(0x21FFFFFF);
  static const Color fg = Color(0xFFF2F4EE);
  /// texto secundário
  static const Color fg2 = Color(0xFFA6AC9E);
  /// texto sutil
  static const Color fg3 = Color(0xFF6B7164);
  /// acento verde
  static const Color canopy = Color(0xFFA6D6B9);
  static const Color canopySolid = Color(0xFF81C784);
  static const Color canopyDeep = Color(0xFF2B6246);
  static const Color canopyDim = Color(0x2181C784);
  /// borda de item não lido
  static const Color canopyLine = Color(0x2EA6D6B9);
  /// texto sobre o verde
  static const Color onAccent = Color(0xFF0C1B10);
  static const Color alert = Color(0xFFE8A06A);
  static const Color alertDim = Color(0x24E8A06A);
  static const Color event = Color(0xFF86AEEA);
  static const Color eventDim = Color(0x2486AEEA);
  static const Color water = Color(0xFF6FC5D6);
  static const Color waterDim = Color(0x246FC5D6);
  static const Color danger = Color(0xFFE07A7A);
  static const Color dangerDim = Color(0x24E07A7A);
  static const Color neutralDim = Color(0x1FA6AC9E);
}

/// Degradês do UI kit, com a geometria do `linear-gradient` do CSS.
abstract final class ArahGradients {
  static const Gradient card =
      CssLinearGradient(angle: 160, colors: [Color(0xFF1C201A), Color(0xFF161814)]);
  static const Gradient cardHi =
      CssLinearGradient(angle: 160, colors: [Color(0xFF242821), Color(0xFF1C201A)]);
  /// botão primário
  static const Gradient green =
      CssLinearGradient(angle: 150, colors: [Color(0xFF93D29C), Color(0xFF6FB98C)]);
  static const Gradient glass =
      CssLinearGradient(angle: 160, colors: [Color(0xEB20241E), Color(0xE0141712)]);
}

/// Sombras do UI kit (parte externa; a linha clara interna é o `InsetTopHighlight`).
abstract final class ArahShadows {
  static final List<BoxShadow> soft = [
    cssShadow(0, 8, 22, const Color(0x4D000000)),
  ];
  static final List<BoxShadow> card = [
    cssShadow(0, 14, 34, const Color(0x66000000)),
  ];
  static final List<BoxShadow> float = [
    cssShadow(0, 18, 44, const Color(0x80000000)),
  ];
  static final List<BoxShadow> greenGlow = [
    cssShadow(0, 8, 24, const Color(0x4D81C784)),
  ];
}

abstract final class ArahRadius {
  static const double xs = 8;
  static const double icon = 12;
  static const double button = 14;
  static const double input = 14;
  static const double tile = 16;
  static const double card = 20;
  static const double sheet = 24;
  static const double pill = 999;
}

abstract final class ArahSpace {
  static const double xxs = 2;
  static const double xs = 4;
  static const double sm = 8;
  static const double md = 12;
  static const double lg = 16;
  static const double xl = 24;
  static const double xxl = 32;
  static const double page = 18;
  static const double touch = 44;
}

abstract final class ArahFonts {
  static const String display = 'Sora';
  static const String sans = 'Geist';
}

/// Escala de tipo do app. Cada estilo já traz família, peso, tamanho,
/// tracking e altura de linha como no CSS; use `.copyWith(color: ...)`
/// só para trocar a cor.
abstract final class ArahType {
  /// título de jornada / hero
  static final TextStyle displayXl = handoffText(
    family: 'Sora',
    size: 28,
    weight: FontWeight.w700,
    color: ArahColors.fg,
    letterSpacing: -0.6,
  );
  /// cabeçalho de tela
  static final TextStyle displayLg = handoffText(
    family: 'Sora',
    size: 21,
    weight: FontWeight.w600,
    color: ArahColors.fg,
    letterSpacing: -0.4,
  );
  /// título de card destacado
  static final TextStyle displayMd = handoffText(
    family: 'Sora',
    size: 17,
    weight: FontWeight.w600,
    color: ArahColors.fg,
    letterSpacing: -0.3,
  );
  /// título de linha de lista
  static final TextStyle displaySm = handoffText(
    family: 'Sora',
    size: 14.5,
    weight: FontWeight.w600,
    color: ArahColors.fg,
    letterSpacing: -0.2,
    height: 1.3,
  );
  /// título de card de conteúdo (evento, produto)
  static final TextStyle title = handoffText(
    family: 'Sora',
    size: 15.5,
    weight: FontWeight.w600,
    color: ArahColors.fg,
    letterSpacing: -0.2,
    height: 1.3,
  );
  /// campos e texto corrido
  static final TextStyle bodyLg = handoffText(
    family: 'Geist',
    size: 15,
    weight: FontWeight.w400,
    color: ArahColors.fg,
    height: 1.5,
  );
  static final TextStyle body = handoffText(
    family: 'Geist',
    size: 14,
    weight: FontWeight.w400,
    color: ArahColors.fg,
    height: 1.5,
  );
  static final TextStyle bodySm = handoffText(
    family: 'Geist',
    size: 13,
    weight: FontWeight.w400,
    color: ArahColors.fg2,
    height: 1.45,
  );
  /// hora, metadado
  static final TextStyle caption = handoffText(
    family: 'Geist',
    size: 11.5,
    weight: FontWeight.w400,
    color: ArahColors.fg3,
  );
  /// linha de metadados com ícone (hora, lugar)
  static final TextStyle meta = handoffText(
    family: 'Geist',
    size: 12.5,
    weight: FontWeight.w400,
    color: ArahColors.fg3,
  );
  /// categoria em maiúsculas sobre o título
  static final TextStyle tag = handoffText(
    family: 'Geist',
    size: 10.5,
    weight: FontWeight.w600,
    color: ArahColors.fg3,
    letterSpacing: 0.8,
  );
  /// rótulo de campo
  static final TextStyle label = handoffText(
    family: 'Geist',
    size: 12.5,
    weight: FontWeight.w600,
    color: ArahColors.fg2,
    letterSpacing: 0.1,
  );
  static final TextStyle button = handoffText(
    family: 'Geist',
    size: 15,
    weight: FontWeight.w600,
    color: ArahColors.fg,
    letterSpacing: -0.1,
  );
  static final TextStyle chip = handoffText(
    family: 'Geist',
    size: 13,
    weight: FontWeight.w500,
    color: ArahColors.fg,
    letterSpacing: -0.1,
  );
  /// maiúsculas
  static final TextStyle eyebrow = handoffText(
    family: 'Geist',
    size: 11,
    weight: FontWeight.w600,
    color: ArahColors.canopy,
    letterSpacing: 1.4,
  );
  /// número em destaque (dia, contagem)
  static final TextStyle numeral = handoffText(
    family: 'Sora',
    size: 21,
    weight: FontWeight.w700,
    color: ArahColors.canopy,
    height: 1,
  );
}
