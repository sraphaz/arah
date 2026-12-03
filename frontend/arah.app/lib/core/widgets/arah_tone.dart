import 'package:flutter/material.dart';

import '../theme/arah_tokens.g.dart';

/// Tom semântico dos componentes: a cor forte e a versão "dim" de fundo,
/// como os pares `T.green/T.greenDim`, `T.alert/T.alertDim` do UI kit.
enum ArahTone {
  canopy(ArahColors.canopy, ArahColors.canopyDim),
  alert(ArahColors.alert, ArahColors.alertDim),
  event(ArahColors.event, ArahColors.eventDim),
  water(ArahColors.water, ArahColors.waterDim),
  danger(ArahColors.danger, ArahColors.dangerDim),
  neutral(ArahColors.fg2, ArahColors.neutralDim);

  const ArahTone(this.color, this.dim);

  final Color color;
  final Color dim;
}
