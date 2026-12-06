#!/usr/bin/env bash
# Links relativos dos documentos vivos (README e docs/). Só precisa de Python.
# Usado pelo harness da spec agent-operation-harness e por agentes antes do push.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root"
python3 scripts/agents/check_doc_links.py
