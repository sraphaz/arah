#!/usr/bin/env python3
"""Gate de design (DSG-08) em Python — mesmas regras de design-gate-check.ps1.

Existe para agentes e máquinas sem PowerShell rodarem o gate antes do push.
O CI (agents-gates.yml) roda as duas versões; se mudar uma regra, mude nas
duas (o teste scripts/agents/tests/test_design_gate_check.py cobre esta).

Uso:
  python3 scripts/agents/design_gate_check.py                 # diff contra origin/main
  python3 scripts/agents/design_gate_check.py --base origin/x
  python3 scripts/agents/design_gate_check.py arquivo1 arquivo2
"""
from __future__ import annotations

import argparse
import fnmatch
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]

# Arquivos onde literais de cor são a fonte de verdade (definição de tokens/tema).
TOKEN_FILE_GLOBS = (
    'frontend/shared/styles/*',
    'frontend/*/tailwind.config.ts',
    'frontend/arah.app/lib/core/theme/*',
    'frontend/wiki/lib/mermaid-theme.ts',
)

WEB_EXT = re.compile(r'^\.(tsx|ts|jsx|js|html)$')
CSS_EXT = re.compile(r'^\.(css|scss)$')

FEATURES = 'frontend/arah.app/lib/features/'
ESCAPE = re.compile(r'//\s*design-gate:\s*ok')


def is_token_file(path: str) -> bool:
    return any(fnmatch.fnmatchcase(path, glob) for glob in TOKEN_FILE_GLOBS)


def check_line(path: str, ext: str, line: str) -> list[str]:
    """Violações de uma linha (mensagens iguais às do .ps1)."""
    found: list[str] = []
    if WEB_EXT.match(ext):
        if re.search(r'\[#[0-9a-fA-F]{3,8}\]', line) or re.search(r'\[rgba?\(', line):
            found.append('Tailwind arbitrária com cor — use classe configurada ou var(--...)')
        if re.search(r'''(?i)(color|background)\s*:\s*['"]?#[0-9a-fA-F]{3,8}''', line):
            found.append('cor hex inline — use var(--...) ou token')
    elif CSS_EXT.match(ext):
        if not re.match(r'(?i)^\s*--[\w-]+\s*:', line) and (
            re.search(r'(?i)#[0-9a-f]{3,8}\b', line) or re.search(r'(?i)\brgba?\(', line)
        ):
            found.append('cor literal em CSS fora de definição de token — use var(--...)')
    elif ext == '.dart':
        if re.search(r'Color\(0x[0-9a-fA-F]{8}\)', line):
            found.append('Color(0x...) fora do tema — use AppDesignTokens/AppColors')
        if re.search(r'\bColors\.(?!transparent\b)\w+', line):
            found.append('Colors.* fora do tema — use AppDesignTokens/AppColors')
        if path.startswith(FEATURES) and not ESCAPE.search(line):
            if re.search(r'\b(hSans|hDisplay|handoffText)\(', line):
                found.append('estilo do handoff à mão — use ArahType.* ou um componente')
            if re.search(r'\bHandoff(Surface|Colors)\.', line):
                found.append('superfície do handoff à mão — use ArahCard/ArahButton ou ArahColors')
            if re.search(r'\bfontSize\s*:', line) or re.search(r'\bTextStyle\(', line):
                found.append(
                    'tamanho/estilo de texto à mão — use ArahType.* ou Theme.of(context).textTheme'
                )
    return found


def check_file(path: str, text: str) -> list[str]:
    path = path.replace('\\', '/').strip()
    ext = pathlib.PurePosixPath(path).suffix.lower()
    violations = []
    for number, line in enumerate(text.splitlines(), start=1):
        for message in check_line(path, ext, line):
            violations.append(f'{path}:{number}: {message}')
    return violations


def changed_files(base: str) -> list[str]:
    result = subprocess.run(
        ['git', 'diff', '--name-only', f'{base}...HEAD'],
        cwd=ROOT, capture_output=True, text=True,
    )
    if result.returncode != 0:
        sys.exit(
            f"design-gate-check: não foi possível resolver o diff contra '{base}' "
            '— falhando por segurança (fail closed)'
        )
    return [line for line in result.stdout.splitlines() if line.strip()]


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('files', nargs='*', help='arquivos (padrão: diff contra --base)')
    parser.add_argument('--base', default='origin/main')
    args = parser.parse_args(argv)

    files = args.files or changed_files(args.base)
    violations: list[str] = []
    for file in files:
        normalized = file.replace('\\', '/').strip()
        if not normalized.startswith('frontend/') or is_token_file(normalized):
            continue
        full = ROOT / normalized
        if not full.is_file():
            continue
        violations += check_file(normalized, full.read_text(encoding='utf-8', errors='ignore'))

    if violations:
        print(f'design-gate-check: {len(violations)} violação(ões) do design system (LIC-001/LIC-002):')
        for violation in violations:
            print(f'  {violation}')
        print(
            'design-gate-check FALHOU — cores, tipografia e superfícies devem vir dos tokens e '
            'componentes (docs/CURSOR_DESIGN_RULES.md, frontend/arah.app/lib/core/design_system.dart)'
        )
        return 1
    print('design-gate-check — OK (sem cor, tipografia ou superfície à mão nos arquivos de frontend alterados)')
    return 0


if __name__ == '__main__':
    sys.exit(main())
