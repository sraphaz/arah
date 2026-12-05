#!/usr/bin/env python3
"""Testes do configure_platform_permissions.py (`python3 tool/test_configure_platform_permissions.py`)."""
import pathlib
import plistlib
import sys
import tempfile
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import configure_platform_permissions as cpp  # noqa: E402

MANIFEST = """<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <application android:label="arah_app">
        <activity android:name=".MainActivity" android:exported="true"/>
    </application>
</manifest>
"""


class AndroidTests(unittest.TestCase):
    def test_adds_all_permissions_before_application(self):
        out = cpp.configure_android_manifest(MANIFEST)
        for permission in cpp.ANDROID_PERMISSIONS:
            self.assertIn(f'<uses-permission android:name="{permission}"/>', out)
            self.assertLess(out.index(permission), out.index("<application"))

    def test_is_idempotent(self):
        once = cpp.configure_android_manifest(MANIFEST)
        self.assertEqual(once, cpp.configure_android_manifest(once))

    def test_does_not_request_microphone_or_camera(self):
        out = cpp.configure_android_manifest(MANIFEST)
        self.assertNotIn("RECORD_AUDIO", out)
        self.assertNotIn("android.permission.CAMERA", out)


class IosTests(unittest.TestCase):
    def test_adds_usage_texts_without_overwriting(self):
        data = cpp.configure_ios_plist({"NSCameraUsageDescription": "texto existente"})
        self.assertEqual(data["NSCameraUsageDescription"], "texto existente")
        self.assertIn("NSLocationWhenInUseUsageDescription", data)

    def test_main_updates_generated_projects(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            manifest = root / "android/app/src/main/AndroidManifest.xml"
            manifest.parent.mkdir(parents=True)
            manifest.write_text(MANIFEST, encoding="utf-8")
            plist = root / "ios/Runner/Info.plist"
            plist.parent.mkdir(parents=True)
            with plist.open("wb") as f:
                plistlib.dump({"CFBundleName": "arah"}, f)
            cpp.main(root)
            self.assertIn("ACCESS_FINE_LOCATION", manifest.read_text(encoding="utf-8"))
            with plist.open("rb") as f:
                self.assertIn("NSLocationWhenInUseUsageDescription", plistlib.load(f))


if __name__ == "__main__":
    unittest.main()
