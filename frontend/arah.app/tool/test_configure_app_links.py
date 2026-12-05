#!/usr/bin/env python3
"""Testes do configure_app_links.py (rodam com `python3 tool/test_configure_app_links.py`)."""
import json
import pathlib
import sys
import tempfile
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import configure_app_links as cal  # noqa: E402

MANIFEST = """<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <application android:label="arah_app">
        <activity
            android:name=".MainActivity"
            android:exported="true">
            <intent-filter>
                <action android:name="android.intent.action.MAIN"/>
            </intent-filter>
        </activity>
    </application>
</manifest>
"""

PLIST = """<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0">
<dict>
\t<key>CFBundleName</key>
\t<string>arah_app</string>
</dict>
</plist>
"""

PBX = "\t\t\t\tPRODUCT_BUNDLE_IDENTIFIER = com.arah.arahApp;\n\t\t\t\tPRODUCT_BUNDLE_IDENTIFIER = com.arah.arahApp.RunnerTests;\n"
FP = ":".join(["AB"] * 32)


class ConfigureAppLinksTest(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = pathlib.Path(self.tmp.name)
        (self.root / "android/app/src/main").mkdir(parents=True)
        (self.root / "android/app/src/main/AndroidManifest.xml").write_text(MANIFEST)
        (self.root / "ios/Runner").mkdir(parents=True)
        (self.root / "ios/Runner/Info.plist").write_text(PLIST)
        (self.root / "ios/Runner.xcodeproj").mkdir(parents=True)
        (self.root / "ios/Runner.xcodeproj/project.pbxproj").write_text(PBX)

    def tearDown(self):
        self.tmp.cleanup()

    def run_tool(self, *args):
        return cal.main(list(args), root=self.root)

    def test_configures_every_platform_and_is_idempotent(self):
        for _ in range(2):
            self.assertEqual(0, self.run_tool("--host", "https://App.Exemplo.com/", "--android-sha256", FP.lower(), "--ios-team-id", "abcde12345"))
        manifest = (self.root / "android/app/src/main/AndroidManifest.xml").read_text()
        self.assertEqual(1, manifest.count('android:host="app.exemplo.com"'))
        self.assertIn('android:autoVerify="true"', manifest)
        self.assertIn("flutter_deeplinking_enabled", manifest)
        self.assertIn("applinks:app.exemplo.com", (self.root / "ios/Runner/Runner.entitlements").read_text())
        self.assertEqual(1, (self.root / "ios/Runner/Info.plist").read_text().count("FlutterDeepLinkingEnabled"))
        pbx = (self.root / "ios/Runner.xcodeproj/project.pbxproj").read_text()
        self.assertEqual(1, pbx.count("CODE_SIGN_ENTITLEMENTS"))
        links = json.loads((self.root / "web/.well-known/assetlinks.json").read_text())
        self.assertEqual([FP], links[0]["target"]["sha256_cert_fingerprints"])
        aasa = json.loads((self.root / "web/.well-known/apple-app-site-association").read_text())
        self.assertEqual(["ABCDE12345.com.arah.arahApp"], aasa["applinks"]["details"][0]["appIDs"])
        paths = [c["/"] for c in aasa["applinks"]["details"][0]["components"]]
        self.assertIn("/events", paths)
        self.assertIn("/alerts", paths)

    def test_without_host_does_nothing_and_bad_values_fail(self):
        self.assertEqual(0, self.run_tool())
        self.assertNotIn("autoVerify", (self.root / "android/app/src/main/AndroidManifest.xml").read_text())
        self.assertEqual(2, self.run_tool("--host", "not a host"))
        self.assertEqual(2, self.run_tool("--host", "app..exemplo.com"))
        self.assertEqual(2, self.run_tool("--host=-app.exemplo.com"))
        self.assertEqual(2, self.run_tool("--host", "app.exemplo.c0m"))
        self.assertEqual(2, self.run_tool("--host", "app.exemplo.com", "--android-sha256", "12:34"))
        self.assertEqual(2, self.run_tool("--host", "app.exemplo.com", "--ios-team-id", "short"))


if __name__ == "__main__":
    unittest.main()
