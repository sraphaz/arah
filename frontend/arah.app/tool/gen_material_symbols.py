#!/usr/bin/env python3
"""Gera o subconjunto de Material Symbols Rounded usado pelo app.

Por quê: o handoff (design-system/ui_kits/app) desenha os ícones com a fonte
variável Material Symbols Rounded (FILL/wght/GRAD/opsz). Para o Flutter bater
com o handoff precisamos da MESMA fonte, mas a fonte completa tem ~15 MB.

O script:
  1. coleta os nomes de ícones usados no UI kit (literais nos .jsx) e no app
     (chamadas ArahMaterialSymbol('nome'));
  2. resolve cada nome para o codepoint via ligatures (GSUB) + cmap;
  3. grava assets/fonts/MaterialSymbolsRounded-Subset.ttf (eixos preservados);
  4. gera lib/core/widgets/material_symbols_codepoints.g.dart.

Uso (na pasta frontend/arah.app):
  python3 tool/gen_material_symbols.py MaterialSymbolsRounded[FILL,GRAD,opsz,wght].ttf

A fonte completa vem de https://github.com/google/material-design-icons
(variablefont/). Rode de novo sempre que usar um ícone novo.
"""
import pathlib
import re
import sys

from fontTools import subset
from fontTools.ttLib import TTFont

APP = pathlib.Path(__file__).resolve().parents[1]
REPO = APP.parents[1]
UI_KIT = REPO / 'design-system' / 'ui_kits' / 'app'
OUT_FONT = APP / 'assets' / 'fonts' / 'MaterialSymbolsRounded-Subset.ttf'
OUT_DART = APP / 'lib' / 'core' / 'widgets' / 'material_symbols_codepoints.g.dart'


def ligature_map(font):
    """nome do ícone -> nome do glifo (ligatures do GSUB)."""
    cmap = font.getBestCmap()
    char_of = {g: chr(cp) for cp, g in cmap.items() if cp < 0x80}
    out = {}
    for lookup in font['GSUB'].table.LookupList.Lookup:
        for st in lookup.SubTable:
            if lookup.LookupType == 7:
                st = st.ExtSubTable
            for first, ligs in getattr(st, 'ligatures', {}).items():
                for lig in ligs:
                    glyphs = [first, *lig.Component]
                    if all(g in char_of for g in glyphs):
                        out[''.join(char_of[g] for g in glyphs)] = lig.LigGlyph
    return out


def used_names(known):
    names = set()
    for jsx in UI_KIT.glob('*.jsx'):
        names.update(re.findall(r"['\"]([a-z0-9_]+)['\"]", jsx.read_text(encoding='utf-8')))
    for dart in (APP / 'lib').rglob('*.dart'):
        names.update(re.findall(r"ArahMaterialSymbol\(\s*'([a-z0-9_]+)'", dart.read_text(encoding='utf-8')))
        names.update(re.findall(r"MaterialSymbols\.([a-z0-9_]+)", dart.read_text(encoding='utf-8')))
        # Componentes do design system recebem o nome como parâmetro.
        names.update(re.findall(r"\b(?:symbol|symbolEnd|icon|iconEnd)\s*:\s*'([a-z0-9_]+)'", dart.read_text(encoding='utf-8')))
        # Opções em tupla (rótulo, ícone, tom), como as do ArahSegmented.
        names.update(re.findall(r"'([a-z0-9_]+)',\s*ArahTone\.", dart.read_text(encoding='utf-8')))
    return sorted(n for n in names if n in known)


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    src = pathlib.Path(sys.argv[1])
    font = TTFont(src)
    ligs = ligature_map(font)
    cp_of = {}
    for cp, g in sorted(font.getBestCmap().items()):
        cp_of.setdefault(g, cp)
    names = [n for n in used_names(ligs) if ligs[n] in cp_of]
    codepoints = {n: cp_of[ligs[n]] for n in names}

    opts = subset.Options()
    opts.layout_features = []          # sem ligatures: o app usa codepoints
    opts.notdef_outline = True
    opts.name_IDs = ['*']
    sub = subset.Subsetter(opts)
    sub.populate(unicodes=sorted(set(codepoints.values())))
    sub.subset(font)
    font.save(OUT_FONT)

    lines = [
        '// GERADO por tool/gen_material_symbols.py — não edite à mão.',
        '// ignore_for_file: constant_identifier_names',
        "import 'package:flutter/widgets.dart';",
        '',
        "const String kMaterialSymbolsFamily = 'MaterialSymbolsRounded';",
        '',
        '/// Ícones Material Symbols Rounded usados pelo handoff e pelo app.',
        'abstract final class MaterialSymbols {',
    ]
    for n in names:
        ident = n if not n[0].isdigit() else f'i_{n}'
        lines.append(f"  static const IconData {ident} = IconData(0x{codepoints[n]:x}, fontFamily: kMaterialSymbolsFamily);")
    lines += ['', '  static const Map<String, IconData> byName = {']
    for n in names:
        ident = n if not n[0].isdigit() else f'i_{n}'
        lines.append(f"    '{n}': {ident},")
    lines += ['  };', '}', '']
    OUT_DART.write_text('\n'.join(lines), encoding='utf-8')
    print(f'{len(names)} ícones, fonte {OUT_FONT.stat().st_size // 1024} KB')


if __name__ == '__main__':
    main()
