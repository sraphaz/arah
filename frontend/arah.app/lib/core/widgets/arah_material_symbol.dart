import 'package:flutter/material.dart';

import 'material_symbols_codepoints.g.dart';

/// Glifo Material Symbols Rounded, a mesma fonte variável do handoff
/// (`Icon` em design-system/ui_kits/app/components.jsx).
///
/// Usa o codepoint (não a ligature) de um subconjunto da fonte gerado por
/// `tool/gen_material_symbols.py`, e aplica os eixos FILL/wght/GRAD/opsz como o
/// `font-variation-settings` do CSS. A caixa é [size] x [size], igual ao
/// `display: inline-flex; line-height: 1` do handoff.
class ArahMaterialSymbol extends StatelessWidget {
  const ArahMaterialSymbol(
    this.name, {
    super.key,
    required this.size,
    required this.color,
    this.fill = 0,
    this.weight = 400,
    this.grade = 0,
    this.opticalSize = 24,
  });

  final String name;
  final double size;
  final Color color;
  final int fill;
  final double weight;
  final double grade;
  final double opticalSize;

  @override
  Widget build(BuildContext context) {
    final icon = MaterialSymbols.byName[name];
    assert(icon != null, 'Ícone "$name" fora do subconjunto: rode tool/gen_material_symbols.py');
    return SizedBox.square(
      dimension: size,
      child: Icon(
        icon ?? Icons.circle_outlined,
        size: size,
        color: color,
        fill: fill.toDouble(),
        weight: weight,
        grade: grade,
        opticalSize: opticalSize,
      ),
    );
  }
}
