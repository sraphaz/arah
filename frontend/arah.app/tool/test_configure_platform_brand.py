import json
import struct
import tempfile
import unittest
from pathlib import Path
from configure_platform_brand import APP, MASTER, apply, polygons, render

class BrandTest(unittest.TestCase):
    def test_matrix_and_dimensions(self):
        self.assertEqual(len(polygons()),2)
        self.assertEqual(struct.unpack('>II',render(48)[16:24]),(48,48))
        self.assertEqual((APP/'assets/images/arah-icon.svg').read_bytes(),MASTER.read_bytes())
        for size in (192,512):
            for prefix in ('Icon-', 'Icon-maskable-'):
                self.assertEqual(struct.unpack('>II',(APP/f'web/icons/{prefix}{size}.png').read_bytes()[16:24]),(size,size))
    def test_generated_platforms(self):
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp)
            (root/'android/app/src/main').mkdir(parents=True)
            ios=root/'ios/Runner/Assets.xcassets/AppIcon.appiconset'
            ios.mkdir(parents=True)
            (ios/'Contents.json').write_text(json.dumps({'images':[{'size':'60x60','scale':'2x','filename':'icon.png'}]}))
            (root/'web').mkdir()
            apply(root)
            self.assertTrue((root/'android/app/src/main/res/mipmap-mdpi/ic_launcher.png').exists())
            self.assertEqual(struct.unpack('>II',(ios/'icon.png').read_bytes()[16:24]),(120,120))
            self.assertTrue((root/'web/icons/Icon-maskable-512.png').exists())

if __name__ == '__main__':
    unittest.main()
