/// Design system do app Arah: um import para tokens, tema e componentes.
///
/// - Tokens: `ArahColors`, `ArahGradients`, `ArahShadows`, `ArahRadius`,
///   `ArahSpace`, `ArahType` (gerados de design-system/tokens/app.tokens.json).
/// - Tema: `AppTheme` aplica os tokens aos widgets do Material (botões,
///   campos, abas, chips, diálogos…), então eles já saem no visual do UI kit.
/// - Componentes: os equivalentes do UI kit (`Card`, `Btn`, `Chip`, `Eyebrow`,
///   `Header`…) e o molde de página `ArahPage`.
///
/// Telas em lib/features não escrevem cor, tamanho de fonte nem estilo do
/// handoff à mão (design-gate): usam o que está aqui.
library;

export 'theme/app_design_tokens.dart';
export 'theme/app_theme.dart';
export 'widgets/arah_app_bar.dart';
export 'widgets/arah_button.dart';
export 'widgets/arah_card.dart';
export 'widgets/arah_chip.dart';
export 'widgets/arah_conversation.dart';
export 'widgets/arah_empty_state.dart';
export 'widgets/arah_error_state.dart';
export 'widgets/arah_icon_button.dart';
export 'widgets/arah_list_item.dart';
export 'widgets/arah_list_skeleton.dart';
export 'widgets/arah_material_symbol.dart';
export 'widgets/arah_page.dart';
export 'widgets/arah_poll.dart';
export 'widgets/arah_role_badge.dart';
export 'widgets/arah_scaffold.dart';
export 'widgets/arah_tap_target.dart';
export 'widgets/arah_text_blocks.dart';
export 'widgets/arah_tiles.dart';
export 'widgets/arah_tone.dart';
