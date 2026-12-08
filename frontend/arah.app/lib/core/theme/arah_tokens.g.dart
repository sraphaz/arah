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
  /// véu sobre imagem/mapa, lado do texto
  static const Color scrimStrong = Color(0xD90B0C0A);
  /// véu sobre imagem/mapa, lado aberto
  static const Color scrimSoft = Color(0x330B0C0A);
  /// texto sobre foto e avatar
  static const Color white = Color(0xFFFFFFFF);
  /// linha superior da barra inferior (sólida, como o Chrome pinta)
  static const Color navBorder = Color(0xFF1C1D1B);
  /// borda do post fixado
  static const Color pinnedBorder = Color(0x47E8A06A);
  /// degradê sobre foto
  static const Color photoScrim = Color(0x590B0C0A);
  /// degradê sobre foto (transparente)
  static const Color photoScrimClear = Color(0x000B0C0A);
  /// brilho interno do avatar
  static const Color avatarHighlight = Color(0x26FFFFFF);
  /// ícone do selo de morador
  static const Color residentCheck = Color(0xFF0E1F12);
  /// tile do logo na top bar (início)
  static const Color logoTileStart = Color(0xFF1F2A22);
  /// tile do logo na top bar (fim)
  static const Color logoTileEnd = Color(0xFF141A15);
  /// fundo do mapa
  static const Color mapBase = Color(0xFF0A120D);
  /// vinheta do mapa
  static const Color mapVignette = Color(0x8C0B120D);
  /// vinheta do mapa (transparente)
  static const Color mapVignetteClear = Color(0x000B120D);
  /// preenchimento do contorno do território
  static const Color territoryFill = Color(0x1AA6D6B9);
  /// halo da posição do usuário
  static const Color userHalo = Color(0x40E8A06A);
  /// fundo dos pins do mapa
  static const Color pinFill = Color(0xD9101410);
  /// sombra dos pins
  static const Color pinShadow = Color(0x66000000);
  /// mapa: natureza (parque, pico, mirante, reserva)
  static const Color mapNature = Color(0xFF5BBF73);
  /// mapa: água (cachoeira, rio, nascente, praia)
  static const Color mapWater = Color(0xFF3EC6D8);
  /// mapa: comer
  static const Color mapFood = Color(0xFFF7C548);
  /// mapa: hospedagem e camping
  static const Color mapLodging = Color(0xFFB07CE8);
  /// mapa: compras
  static const Color mapShopping = Color(0xFF3F7EEB);
  /// mapa: saúde
  static const Color mapHealth = Color(0xFFE5534B);
  /// mapa: serviços (escola, banco, governo, templo)
  static const Color mapServices = Color(0xFF9AA4B2);
  /// mapa: passeios (atração, esporte)
  static const Color mapTours = Color(0xFFE05FA8);
  /// ícone sobre o pin colorido
  static const Color mapGlyph = Color(0xFF0B0C0A);
  /// contorno do pin colorido
  static const Color mapPinRing = Color(0x8C0B0C0A);
  /// paleta de avatares (data.jsx)
  static const Color avatar1 = Color(0xFF4F956F);
  static const Color avatar2 = Color(0xFFC9962B);
  static const Color avatar3 = Color(0xFF2A6FDB);
  static const Color avatar4 = Color(0xFF377B57);
  static const Color avatar5 = Color(0xFF2B6246);
  static const Color avatar6 = Color(0xFF8A5A9E);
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

/// Papel de cor de cada estilo de texto. A cor final depende do tema:
/// [ArahTypeSet.dark] usa a paleta do UI kit; o tema claro troca os papéis
/// pelas cores claras (ver `context.type` em app_design_tokens.dart).
enum ArahTextRole { canopy, fg, fg2, fg3 }

/// Escala de tipo do app: família, peso, tamanho, tracking e altura de linha
/// como no CSS, com a cor resolvida por papel ([ArahTextRole]).
class ArahTypeSet {
  ArahTypeSet(Color Function(ArahTextRole role) color)
      : displayXl = handoffText(family: 'Sora', size: 28, weight: FontWeight.w700, color: color(ArahTextRole.fg), letterSpacing: -0.6),
        displayLg = handoffText(family: 'Sora', size: 21, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.4),
        displayMd = handoffText(family: 'Sora', size: 17, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.3),
        displaySm = handoffText(family: 'Sora', size: 14.5, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.2, height: 1.3),
        title = handoffText(family: 'Sora', size: 15.5, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.2, height: 1.3),
        bodyLg = handoffText(family: 'Geist', size: 15, weight: FontWeight.w400, color: color(ArahTextRole.fg), height: 1.5),
        body = handoffText(family: 'Geist', size: 14, weight: FontWeight.w400, color: color(ArahTextRole.fg), height: 1.5),
        bodySm = handoffText(family: 'Geist', size: 13, weight: FontWeight.w400, color: color(ArahTextRole.fg2), height: 1.45),
        caption = handoffText(family: 'Geist', size: 11.5, weight: FontWeight.w400, color: color(ArahTextRole.fg3)),
        meta = handoffText(family: 'Geist', size: 12.5, weight: FontWeight.w400, color: color(ArahTextRole.fg3)),
        tag = handoffText(family: 'Geist', size: 10.5, weight: FontWeight.w600, color: color(ArahTextRole.fg3), letterSpacing: 0.8),
        label = handoffText(family: 'Geist', size: 12.5, weight: FontWeight.w600, color: color(ArahTextRole.fg2), letterSpacing: 0.1),
        button = handoffText(family: 'Geist', size: 15, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.1),
        chip = handoffText(family: 'Geist', size: 13, weight: FontWeight.w500, color: color(ArahTextRole.fg), letterSpacing: -0.1),
        eyebrow = handoffText(family: 'Geist', size: 11, weight: FontWeight.w600, color: color(ArahTextRole.canopy), letterSpacing: 1.4),
        numeral = handoffText(family: 'Sora', size: 21, weight: FontWeight.w700, color: color(ArahTextRole.canopy), height: 1),
        section = handoffText(family: 'Sora', size: 16, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.2),
        tile = handoffText(family: 'Geist', size: 13.5, weight: FontWeight.w500, color: color(ArahTextRole.fg), height: 1.2),
        badge = handoffText(family: 'Geist', size: 10, weight: FontWeight.w700, color: color(ArahTextRole.canopy), letterSpacing: 0.2),
        stat = handoffText(family: 'Sora', size: 19, weight: FontWeight.w700, color: color(ArahTextRole.fg)),
        itemTitle = handoffText(family: 'Geist', size: 13.5, weight: FontWeight.w600, color: color(ArahTextRole.fg)),
        small = handoffText(family: 'Geist', size: 12, weight: FontWeight.w400, color: color(ArahTextRole.fg3)),
        pill = handoffText(family: 'Geist', size: 11.5, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: 0.2),
        pillTight = handoffText(family: 'Geist', size: 11.5, weight: FontWeight.w600, color: color(ArahTextRole.fg)),
        postTitle = handoffText(family: 'Sora', size: 17, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.3, height: 1.3),
        postBody = handoffText(family: 'Geist', size: 14.5, weight: FontWeight.w400, color: color(ArahTextRole.fg2), height: 1.55),
        action = handoffText(family: 'Geist', size: 13.5, weight: FontWeight.w500, color: color(ArahTextRole.fg)),
        name = handoffText(family: 'Sora', size: 15, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.2),
        cardTitle = handoffText(family: 'Sora', size: 15, weight: FontWeight.w600, color: color(ArahTextRole.fg)),
        hero = handoffText(family: 'Sora', size: 25, weight: FontWeight.w700, color: color(ArahTextRole.fg), letterSpacing: -0.5),
        navLabel = handoffText(family: 'Geist', size: 10.5, weight: FontWeight.w500, color: color(ArahTextRole.fg3), letterSpacing: 0.1),
        loginEyebrow = handoffText(family: 'Geist', size: 11, weight: FontWeight.w600, color: color(ArahTextRole.canopy), letterSpacing: 1.4, height: 1.4285714285714286),
        loginTitle = handoffText(family: 'Sora', size: 44, weight: FontWeight.w700, color: color(ArahTextRole.fg), letterSpacing: -1.2, height: 1.02),
        loginLead = handoffText(family: 'Geist', size: 16, weight: FontWeight.w400, color: color(ArahTextRole.fg2), height: 1.5),
        loginFooter = handoffText(family: 'Geist', size: 13, weight: FontWeight.w400, color: color(ArahTextRole.fg3), height: 1.3076923076923077),
        buttonLg = handoffText(family: 'Geist', size: 16, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.1),
        commentName = handoffText(family: 'Sora', size: 13.5, weight: FontWeight.w600, color: color(ArahTextRole.fg), letterSpacing: -0.1),
        bubble = handoffText(family: 'Geist', size: 14.5, weight: FontWeight.w400, color: color(ArahTextRole.fg), height: 1.45),
        pollOption = handoffText(family: 'Sora', size: 14, weight: FontWeight.w600, color: color(ArahTextRole.fg)),
        pollPercent = handoffText(family: 'Sora', size: 15, weight: FontWeight.w700, color: color(ArahTextRole.fg));

  /// título de jornada / hero
  final TextStyle displayXl;
  /// cabeçalho de tela
  final TextStyle displayLg;
  /// título de card destacado
  final TextStyle displayMd;
  /// título de linha de lista
  final TextStyle displaySm;
  /// título de card de conteúdo (evento, produto)
  final TextStyle title;
  /// campos e texto corrido
  final TextStyle bodyLg;
  final TextStyle body;
  final TextStyle bodySm;
  /// hora, metadado
  final TextStyle caption;
  /// linha de metadados com ícone (hora, lugar)
  final TextStyle meta;
  /// categoria em maiúsculas sobre o título
  final TextStyle tag;
  /// rótulo de campo
  final TextStyle label;
  final TextStyle button;
  final TextStyle chip;
  /// maiúsculas
  final TextStyle eyebrow;
  /// número em destaque (dia, contagem)
  final TextStyle numeral;
  /// rótulo de seção com ícone (SectionLabel)
  final TextStyle section;
  /// rótulo de atalho em grade
  final TextStyle tile;
  /// selo curto (Novo, No ar, Em breve)
  final TextStyle badge;
  /// número de estatística
  final TextStyle stat;
  /// título curto em linha (banner, cartão de local)
  final TextStyle itemTitle;
  /// texto auxiliar pequeno
  final TextStyle small;
  /// selo de tipo do post (Aviso)
  final TextStyle pill;
  /// selo compacto (Fixado)
  final TextStyle pillTight;
  /// título do post no feed
  final TextStyle postTitle;
  /// texto do post no feed
  final TextStyle postBody;
  /// ação de texto com ícone (curtir, comentar)
  final TextStyle action;
  /// nome de pessoa ou território em card
  final TextStyle name;
  /// título de card de seleção
  final TextStyle cardTitle;
  /// título de etapa (onboarding)
  final TextStyle hero;
  /// rótulo da barra inferior
  final TextStyle navLabel;
  /// eyebrow do login (altura medida no alinhamento pixel a pixel)
  final TextStyle loginEyebrow;
  /// marca no login
  final TextStyle loginTitle;
  /// texto de apoio do login
  final TextStyle loginLead;
  /// rodapé do login (criar conta)
  final TextStyle loginFooter;
  /// rótulo de botão grande
  final TextStyle buttonLg;
  /// nome do autor num comentário
  final TextStyle commentName;
  /// texto de mensagem no chat
  final TextStyle bubble;
  /// opção de votação
  final TextStyle pollOption;
  /// porcentagem do resultado de uma votação
  final TextStyle pollPercent;

  /// Paleta escura do UI kit (padrão do app).
  static final ArahTypeSet dark = ArahTypeSet((role) => switch (role) {
        ArahTextRole.canopy => ArahColors.canopy,
        ArahTextRole.fg => ArahColors.fg,
        ArahTextRole.fg2 => ArahColors.fg2,
        ArahTextRole.fg3 => ArahColors.fg3,
      });
}

/// Atalho para os estilos na paleta escura. Em widgets, prefira
/// `context.type`, que segue o tema claro/escuro.
abstract final class ArahType {
  static TextStyle get displayXl => ArahTypeSet.dark.displayXl;
  static TextStyle get displayLg => ArahTypeSet.dark.displayLg;
  static TextStyle get displayMd => ArahTypeSet.dark.displayMd;
  static TextStyle get displaySm => ArahTypeSet.dark.displaySm;
  static TextStyle get title => ArahTypeSet.dark.title;
  static TextStyle get bodyLg => ArahTypeSet.dark.bodyLg;
  static TextStyle get body => ArahTypeSet.dark.body;
  static TextStyle get bodySm => ArahTypeSet.dark.bodySm;
  static TextStyle get caption => ArahTypeSet.dark.caption;
  static TextStyle get meta => ArahTypeSet.dark.meta;
  static TextStyle get tag => ArahTypeSet.dark.tag;
  static TextStyle get label => ArahTypeSet.dark.label;
  static TextStyle get button => ArahTypeSet.dark.button;
  static TextStyle get chip => ArahTypeSet.dark.chip;
  static TextStyle get eyebrow => ArahTypeSet.dark.eyebrow;
  static TextStyle get numeral => ArahTypeSet.dark.numeral;
  static TextStyle get section => ArahTypeSet.dark.section;
  static TextStyle get tile => ArahTypeSet.dark.tile;
  static TextStyle get badge => ArahTypeSet.dark.badge;
  static TextStyle get stat => ArahTypeSet.dark.stat;
  static TextStyle get itemTitle => ArahTypeSet.dark.itemTitle;
  static TextStyle get small => ArahTypeSet.dark.small;
  static TextStyle get pill => ArahTypeSet.dark.pill;
  static TextStyle get pillTight => ArahTypeSet.dark.pillTight;
  static TextStyle get postTitle => ArahTypeSet.dark.postTitle;
  static TextStyle get postBody => ArahTypeSet.dark.postBody;
  static TextStyle get action => ArahTypeSet.dark.action;
  static TextStyle get name => ArahTypeSet.dark.name;
  static TextStyle get cardTitle => ArahTypeSet.dark.cardTitle;
  static TextStyle get hero => ArahTypeSet.dark.hero;
  static TextStyle get navLabel => ArahTypeSet.dark.navLabel;
  static TextStyle get loginEyebrow => ArahTypeSet.dark.loginEyebrow;
  static TextStyle get loginTitle => ArahTypeSet.dark.loginTitle;
  static TextStyle get loginLead => ArahTypeSet.dark.loginLead;
  static TextStyle get loginFooter => ArahTypeSet.dark.loginFooter;
  static TextStyle get buttonLg => ArahTypeSet.dark.buttonLg;
  static TextStyle get commentName => ArahTypeSet.dark.commentName;
  static TextStyle get bubble => ArahTypeSet.dark.bubble;
  static TextStyle get pollOption => ArahTypeSet.dark.pollOption;
  static TextStyle get pollPercent => ArahTypeSet.dark.pollPercent;
}
