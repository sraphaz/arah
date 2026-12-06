#!/usr/bin/env python3
"""Confere links relativos nos documentos vivos (README, docs/ e subpastas principais).

Ignora blocos de código, links externos e âncoras. Documentos arquivados
(docs/_archive) e avisos de redirecionamento (status: deprecated) ficam de fora:
são retratos antigos. Sai com código 1 se algum link apontar para arquivo que
não existe.

Uso: python3 scripts/agents/check_doc_links.py [arquivos...]
"""
from __future__ import annotations

import os
import re
import sys
import urllib.parse

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

# Pastas cujos .md são mantidos em dia (o resto pode ser histórico).
LIVING_DIRS = ("docs", "docs/funcional", "docs/api", "docs/backend", "docs/product", "docs/ops")
LIVING_FILES = ("README.md", "docs/backlog-api/README.md")

_CODE = re.compile(r"```.*?```", re.S)
_LINK = re.compile(r"\]\(([^)\s]+)\)")


def is_redirect_stub(text: str) -> bool:
    head = text[:400]
    return head.startswith("---") and re.search(r"(?m)^status:\s*deprecated\s*$", head) is not None


def living_docs(root: str = ROOT) -> list[str]:
    files = [os.path.join(root, f) for f in LIVING_FILES]
    for d in LIVING_DIRS:
        full = os.path.join(root, d)
        if not os.path.isdir(full):
            continue
        for name in sorted(os.listdir(full)):
            # INDEX.generated.md é refeito pelo CI (agents-docs) a partir do disco.
            if name.endswith(".md") and not name.endswith(".generated.md"):
                files.append(os.path.join(full, name))
    return [f for f in files if os.path.isfile(f)]


def broken_links(path: str) -> list[str]:
    with open(path, encoding="utf-8-sig") as fh:
        text = fh.read()
    if is_redirect_stub(text):
        return []
    text = _CODE.sub("", text)
    base = os.path.dirname(path)
    out = []
    for m in _LINK.finditer(text):
        url = m.group(1)
        if url.startswith(("http://", "https://", "mailto:", "#")):
            continue
        target = urllib.parse.unquote(url.split("#")[0])
        if "/" not in target and "." not in target:
            continue  # página da wiki do GitHub (ex.: Onboarding-Público)
        if target and not os.path.exists(os.path.normpath(os.path.join(base, target))):
            out.append(url)
    return out


def main(argv: list[str]) -> int:
    files = [os.path.abspath(a) for a in argv] or living_docs()
    total = 0
    for f in files:
        for url in broken_links(f):
            print(f"{os.path.relpath(f, ROOT)}: {url}")
            total += 1
    print(f"{len(files)} documentos, {total} links quebrados")
    return 1 if total else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
