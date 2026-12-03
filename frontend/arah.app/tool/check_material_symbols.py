#!/usr/bin/env python3
"""Confere se todo ícone usado no app está no subconjunto de Material Symbols.

A fonte do app é um subconjunto (tool/gen_material_symbols.py). Um nome fora
dele só quebra em tempo de execução (assert em ArahMaterialSymbol), então este
check pega antes: varre lib/ atrás de nomes de ícone e compara com
lib/core/widgets/material_symbols_codepoints.g.dart.

Onde procura nomes:
  - ArahMaterialSymbol('nome' ...)
  - symbol: / symbolEnd: / leadingSymbol: 'nome' (também com ternário: c ? 'a' : 'b')
  - opções de ArahSegmented: (valor, rótulo, 'nome', ArahTone.x)
  - `return 'nome';` em funções `String ...Symbol(...)` (ex.: mapPinSymbol)

Uso (na pasta frontend/arah.app):
  python3 tool/check_material_symbols.py
Se faltar ícone: escolha um que já existe ou gere o subconjunto de novo com
tool/gen_material_symbols.py.
"""
from __future__ import annotations

import pathlib
import re
import sys

APP = pathlib.Path(__file__).resolve().parents[1]
CODEPOINTS = APP / 'lib' / 'core' / 'widgets' / 'material_symbols_codepoints.g.dart'

# Expressão que entrega o nome do ícone, até a próxima vírgula ou parêntese
# fora de aspas (cobre o ternário `cond ? 'a' : 'b'`).
_CALL = re.compile(
    r"(?:ArahMaterialSymbol\(\s*|\b(?:symbol|symbolEnd|leadingSymbol)\s*:\s*)"
    r"((?:'[^']*'|[^,)\n])+)"
)
_SEGMENT = re.compile(r"'([a-z0-9_]+)'\s*,\s*ArahTone\.")
# Funções que devolvem nome de ícone (`String xxxSymbol(...)`): todos os
# `return 'nome';` do corpo.
_SYMBOL_FN = re.compile(r"String\s+\w*[Ss]ymbol\w*\([^)]*\)\s*\{(.*?)\n\}", re.S)
_RETURN = re.compile(r"return\s+'([a-z0-9_]+)'")
_NAME = re.compile(r"'([a-z0-9_]+)'")


def available() -> set[str]:
    return set(re.findall(r"'([a-z0-9_]+)'\s*:", CODEPOINTS.read_text(encoding='utf-8')))


def used_in(text: str) -> list[tuple[int, str]]:
    found = []
    for pattern, group_names in ((_CALL, True), (_SEGMENT, False)):
        for match in pattern.finditer(text):
            line = text.count('\n', 0, match.start()) + 1
            names = _NAME.findall(match.group(1)) if group_names else [match.group(1)]
            found += [(line, name) for name in names]
    for match in _SYMBOL_FN.finditer(text):
        for ret in _RETURN.finditer(match.group(1)):
            line = text.count('\n', 0, match.start(1) + ret.start()) + 1
            found.append((line, ret.group(1)))
    return found


def main() -> int:
    known = available()
    missing = []
    for path in sorted((APP / 'lib').rglob('*.dart')):
        if path == CODEPOINTS:
            continue
        for line, name in used_in(path.read_text(encoding='utf-8')):
            if name not in known:
                missing.append(f'{path.relative_to(APP)}:{line}: ícone "{name}" fora do subconjunto')
    if missing:
        print('\n'.join(missing))
        print(
            f'{len(missing)} ícone(s) fora do subconjunto de Material Symbols — use um que já existe '
            'ou rode tool/gen_material_symbols.py com a fonte completa.'
        )
        return 1
    print(f'ícones em dia ({len(known)} no subconjunto)')
    return 0


if __name__ == '__main__':
    sys.exit(main())
