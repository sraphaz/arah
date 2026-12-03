"""Testes do gate de design em Python (mesmas regras do .ps1).

Rodar: python3 -m unittest discover -s scripts/agents/tests -p 'test_*.py'
"""
import pathlib
import sys
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))

from design_gate_check import check_file, is_token_file  # noqa: E402

FEATURE = 'frontend/arah.app/lib/features/feed/x.dart'
CORE = 'frontend/arah.app/lib/core/widgets/x.dart'


class DesignGateTest(unittest.TestCase):
    def test_dart_color_literal(self):
        self.assertTrue(check_file(CORE, 'final c = Color(0xFF112233);'))
        self.assertFalse(check_file(CORE, 'final c = Color(0xFF000000 | value);'))

    def test_material_colors_case_sensitive(self):
        self.assertTrue(check_file(CORE, 'color: Colors.red,'))
        self.assertFalse(check_file(CORE, 'color: Colors.transparent,'))
        self.assertFalse(check_file(CORE, 'color: colors.primary,'))

    def test_typography_only_in_features(self):
        self.assertTrue(check_file(FEATURE, 'style: TextStyle(fontSize: 12),'))
        self.assertTrue(check_file(FEATURE, 'hSans(size: 12)'))
        self.assertTrue(check_file(FEATURE, 'HandoffColors.fg'))
        self.assertFalse(check_file(CORE, 'style: TextStyle(fontSize: 12),'))

    def test_escape_comment(self):
        self.assertFalse(check_file(FEATURE, 'TextStyle(height: 1) // design-gate: ok motivo'))

    def test_web_and_css(self):
        self.assertTrue(check_file('frontend/wiki/a.tsx', '<div className="bg-[#4dd4a8]" />'))
        self.assertTrue(check_file('frontend/wiki/a.tsx', "style={{ color: '#fff' }}"))
        self.assertTrue(check_file('frontend/wiki/a.css', '.a { color: #FFF; }'))
        self.assertFalse(check_file('frontend/wiki/a.css', '  --brand: #fff;'))

    def test_token_files(self):
        self.assertTrue(is_token_file('frontend/arah.app/lib/core/theme/arah_tokens.g.dart'))
        self.assertTrue(is_token_file('frontend/wiki/tailwind.config.ts'))
        self.assertFalse(is_token_file(FEATURE))


if __name__ == '__main__':
    unittest.main()
