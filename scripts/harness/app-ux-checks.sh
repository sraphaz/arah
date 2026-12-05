#!/usr/bin/env bash
# Checks do design system do app que rodam só com Python (sem Flutter nem
# PowerShell). Usado pelo harness da spec app-ux-handoff e por agentes antes
# do push. O design-gate sobre o diff roda no Agents Gates.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root/frontend/arah.app"
python3 tool/gen_design_tokens.py --check
python3 tool/check_material_symbols.py
python3 tool/test_configure_app_links.py
cd "$root"
python3 -m unittest discover -s scripts/agents/tests -p 'test_*.py'
