"""Testes do conferidor de links dos documentos vivos (scripts/agents/check_doc_links.py)."""
import importlib.util
import os
import tempfile
import unittest

_HERE = os.path.dirname(os.path.abspath(__file__))
_SPEC = importlib.util.spec_from_file_location(
    "check_doc_links", os.path.join(_HERE, "..", "check_doc_links.py"))
cdl = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(cdl)


def _write(root, rel, text):
    path = os.path.join(root, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as fh:
        fh.write(text)
    return path


class BrokenLinksTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = self.tmp.name
        _write(self.root, "docs/existe.md", "# ok\n")

    def tearDown(self):
        self.tmp.cleanup()

    def test_link_valido_nao_e_reportado(self):
        f = _write(self.root, "docs/a.md", "[x](./existe.md#secao) [y](existe.md)")
        self.assertEqual(cdl.broken_links(f), [])

    def test_link_para_arquivo_inexistente_e_reportado(self):
        f = _write(self.root, "docs/a.md", "[x](./sumiu.md)")
        self.assertEqual(cdl.broken_links(f), ["./sumiu.md"])

    def test_ignora_externos_ancoras_wiki_e_codigo(self):
        text = ("[a](https://exemplo.org) [b](#topo) [c](mailto:x@y.z) [d](Onboarding-Público)\n"
                "```\n[e](./sumiu.md)\n```\n")
        f = _write(self.root, "docs/a.md", text)
        self.assertEqual(cdl.broken_links(f), [])

    def test_nome_com_acento_codificado(self):
        _write(self.root, "docs/LÓGICA.md", "# ok\n")
        f = _write(self.root, "docs/a.md", "[x](./L%C3%93GICA.md)")
        self.assertEqual(cdl.broken_links(f), [])

    def test_aviso_de_redirecionamento_e_ignorado(self):
        stub = "---\ntitle: Antigo\nstatus: deprecated\nredirect: ../_archive/x.md\n---\n[x](./sumiu.md)"
        f = _write(self.root, "docs/a.md", stub)
        self.assertEqual(cdl.broken_links(f), [])

    def test_living_docs_pula_arquivos_gerados(self):
        _write(self.root, "README.md", "# raiz\n")
        _write(self.root, "docs/INDEX.generated.md", "[x](./sumiu.md)")
        names = [os.path.basename(p) for p in cdl.living_docs(self.root)]
        self.assertIn("README.md", names)
        self.assertNotIn("INDEX.generated.md", names)


class RepositoryDocsTests(unittest.TestCase):
    def test_documentos_vivos_do_repositorio_sem_links_quebrados(self):
        broken = {os.path.relpath(f, cdl.ROOT): cdl.broken_links(f) for f in cdl.living_docs()}
        broken = {k: v for k, v in broken.items() if v}
        self.assertEqual(broken, {}, "Links quebrados nos documentos vivos")


if __name__ == "__main__":
    unittest.main()
