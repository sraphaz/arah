#!/usr/bin/env python3
"""Gera lib/core/theme/arah_tokens.g.dart a partir de design-system/tokens/app.tokens.json.

O JSON espelha o objeto `T` do UI kit (design-system/ui_kits/app/components.jsx).
Cores com chave "css" precisam bater com a variável de mesmo nome em
design-system/colors_and_type.css; o gerador falha se divergirem.

Uso:
    python3 tool/gen_design_tokens.py          # escreve o arquivo
    python3 tool/gen_design_tokens.py --check  # falha se o arquivo estiver desatualizado
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

APP = Path(__file__).resolve().parents[1]
REPO = APP.parents[1]
SRC = REPO / "design-system" / "tokens" / "app.tokens.json"
CSS = REPO / "design-system" / "colors_and_type.css"
OUT = APP / "lib" / "core" / "theme" / "arah_tokens.g.dart"


def parse_color(value: str) -> int:
    v = value.strip()
    m = re.fullmatch(r"#([0-9a-fA-F]{6})", v)
    if m:
        return 0xFF000000 | int(m.group(1), 16)
    m = re.fullmatch(r"rgba?\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*(?:,\s*([\d.]+)\s*)?\)", v)
    if m:
        r, g, b = (int(m.group(i)) for i in (1, 2, 3))
        a = float(m.group(4)) if m.group(4) is not None else 1.0
        return (int(a * 255 + 0.5) << 24) | (r << 16) | (g << 8) | b
    raise ValueError(f"cor não reconhecida: {value}")


def dart_color(value: str) -> str:
    return f"Color(0x{parse_color(value):08X})"


def num(x: float) -> str:
    return str(int(x)) if float(x).is_integer() else repr(float(x))


def camel_to_doc(note: str | None) -> str:
    return f"  /// {note}\n" if note else ""


def check_css(tokens: dict) -> list[str]:
    css = CSS.read_text(encoding="utf-8")
    errors = []
    for name, spec in tokens["color"].items():
        var = spec.get("css")
        if not var:
            continue
        m = re.search(rf"{re.escape(var)}\s*:\s*([^;]+);", css)
        if not m:
            errors.append(f"{name}: {var} não existe em colors_and_type.css")
            continue
        css_value = m.group(1).split("/*")[0].strip()
        if parse_color(css_value) != parse_color(spec["value"]):
            errors.append(f"{name}: {spec['value']} difere de {var} = {css_value}")
    return errors


def render(tokens: dict) -> str:
    out: list[str] = []
    w = out.append
    w("// GERADO por tool/gen_design_tokens.py a partir de")
    w("// design-system/tokens/app.tokens.json. Não edite à mão: mude o JSON e rode")
    w("// `python3 tool/gen_design_tokens.py`.")
    w("// ignore_for_file: constant_identifier_names")
    w("")
    w("import 'package:flutter/material.dart';")
    w("")
    w("import 'handoff_paint.dart';")
    w("")

    w("/// Cores do UI kit (`T`).")
    w("abstract final class ArahColors {")
    for name, spec in tokens["color"].items():
        doc = spec.get("note")
        if doc:
            w(f"  /// {doc}")
        w(f"  static const Color {name} = {dart_color(spec['value'])};")
    w("}")
    w("")

    w("/// Degradês do UI kit, com a geometria do `linear-gradient` do CSS.")
    w("abstract final class ArahGradients {")
    for name, spec in tokens["gradient"].items():
        if spec.get("note"):
            w(f"  /// {spec['note']}")
        colors = ", ".join(dart_color(c) for c in spec["stops"])
        w(f"  static const Gradient {name} =")
        w(f"      CssLinearGradient(angle: {num(spec['angle'])}, colors: [{colors}]);")
    w("}")
    w("")

    w("/// Sombras do UI kit (parte externa; a linha clara interna é o `InsetTopHighlight`).")
    w("abstract final class ArahShadows {")
    for name, spec in tokens["shadow"].items():
        m = re.fullmatch(r"(-?[\d.]+)(?:px)?\s+(-?[\d.]+)(?:px)?\s+([\d.]+)(?:px)?\s+(rgba?\([^)]*\))", spec["value"].strip())
        if not m:
            raise ValueError(f"sombra não reconhecida: {spec['value']}")
        x, y, blur, color = m.groups()
        w(f"  static final List<BoxShadow> {name} = [")
        w(f"    cssShadow({num(float(x))}, {num(float(y))}, {num(float(blur))}, const {dart_color(color)}),")
        w("  ];")
    w("}")
    w("")

    w("abstract final class ArahRadius {")
    for name, v in tokens["radius"].items():
        w(f"  static const double {name} = {num(v)};")
    w("}")
    w("")

    w("abstract final class ArahSpace {")
    for name, v in tokens["space"].items():
        w(f"  static const double {name} = {num(v)};")
    w("}")
    w("")

    fonts = tokens["font"]
    w("abstract final class ArahFonts {")
    for name, v in fonts.items():
        w(f"  static const String {name} = '{v}';")
    w("}")
    w("")

    roles = sorted({spec.get("color", "fg") for spec in tokens["type"].values()})
    w("/// Papel de cor de cada estilo de texto. A cor final depende do tema:")
    w("/// [ArahTypeSet.dark] usa a paleta do UI kit; o tema claro troca os papéis")
    w("/// pelas cores claras (ver `context.type` em app_design_tokens.dart).")
    w("enum ArahTextRole { " + ", ".join(roles) + " }")
    w("")
    w("/// Escala de tipo do app: família, peso, tamanho, tracking e altura de linha")
    w("/// como no CSS, com a cor resolvida por papel ([ArahTextRole]).")
    w("class ArahTypeSet {")
    w("  ArahTypeSet(Color Function(ArahTextRole role) color)")
    names = list(tokens["type"].keys())
    for i, (name, spec) in enumerate(tokens["type"].items()):
        family = fonts[spec["font"]]
        args = [
            f"family: '{family}'",
            f"size: {num(spec['size'])}",
            f"weight: FontWeight.w{spec['weight']}",
            f"color: color(ArahTextRole.{spec.get('color', 'fg')})",
        ]
        if "tracking" in spec:
            args.append(f"letterSpacing: {num(spec['tracking'])}")
        if "lineHeight" in spec:
            args.append(f"height: {num(spec['lineHeight'])}")
        lead = "      : " if i == 0 else "        "
        end = ";" if i == len(names) - 1 else ","
        w(f"{lead}{name} = handoffText({', '.join(args)}){end}")
    w("")
    for name, spec in tokens["type"].items():
        if spec.get("note"):
            w(f"  /// {spec['note']}")
        w(f"  final TextStyle {name};")
    w("")
    w("  /// Paleta escura do UI kit (padrão do app).")
    w("  static final ArahTypeSet dark = ArahTypeSet((role) => switch (role) {")
    for r in roles:
        w(f"        ArahTextRole.{r} => ArahColors.{r},")
    w("      });")
    w("}")
    w("")
    w("/// Atalho para os estilos na paleta escura. Em widgets, prefira")
    w("/// `context.type`, que segue o tema claro/escuro.")
    w("abstract final class ArahType {")
    for name in names:
        w(f"  static TextStyle get {name} => ArahTypeSet.dark.{name};")
    w("}")
    w("")
    return "\n".join(out)


def main() -> int:
    tokens = json.loads(SRC.read_text(encoding="utf-8"))
    errors = check_css(tokens)
    if errors:
        print("Tokens divergem de colors_and_type.css:", *errors, sep="\n  ", file=sys.stderr)
        return 1
    text = render(tokens)
    if "--check" in sys.argv:
        current = OUT.read_text(encoding="utf-8") if OUT.exists() else ""
        if current != text:
            print(f"{OUT.relative_to(REPO)} está desatualizado: rode python3 tool/gen_design_tokens.py", file=sys.stderr)
            return 1
        print("tokens em dia")
        return 0
    OUT.write_text(text, encoding="utf-8")
    print(f"escrito {OUT.relative_to(REPO)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
