#!/usr/bin/env python3
"""Liga os App Links (Android) e os Universal Links (iOS) do app para um domínio.

Os links dos e-mails e do QR da carteira (`https://<domínio>/...`) passam a abrir o app instalado; sem o app,
abrem o site. Nada fica fixo no código: domínio, impressões do certificado Android e Team ID da Apple vêm dos
argumentos (no CD, das variáveis do repositório). Nenhum desses valores é segredo.

O que faz (só o que tiver dados para fazer):
  - android/app/src/main/AndroidManifest.xml: intent-filter https com autoVerify para o domínio e deep linking do
    Flutter ligado. Precisa de `flutter create` antes (as pastas de plataforma não ficam no repositório).
  - ios/Runner: entitlement `applinks:<domínio>` (Runner.entitlements + CODE_SIGN_ENTITLEMENTS) e
    FlutterDeepLinkingEnabled no Info.plist.
  - web/.well-known/assetlinks.json (com --android-sha256) e web/.well-known/apple-app-site-association (com
    --ios-team-id): o `flutter build web` copia para o site, que precisa servi-los em
    https://<domínio>/.well-known/ com Content-Type application/json.

Uso (na pasta frontend/arah.app):
  python3 tool/configure_app_links.py --host app.exemplo.com \
      [--android-package com.arah.arah_app] [--android-sha256 AA:BB:...,CC:DD:...] \
      [--ios-bundle com.arah.arahApp] [--ios-team-id ABCDE12345]
Sem --host, não faz nada (o app segue sem App Links).
"""
from __future__ import annotations

import argparse
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent

# Caminhos que o app sabe abrir (o resto do site continua no navegador).
APP_PATHS = ["/reset-password", "/events", "/alerts", "/events/*", "/alerts/*", "/orders/*", "/wallet/send*", "/chat/*", "/stays/*",
             "/group-buys/*", "/deliveries/*", "/demands/*", "/people/*"]

LABEL_RE = re.compile(r"^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$")


def valid_host(host: str) -> bool:
    labels = host.split(".")
    return (len(host) <= 253 and len(labels) >= 2 and all(LABEL_RE.match(label) for label in labels)
            and re.match(r"^[a-z]{2,}$", labels[-1]) is not None)
FINGERPRINT_RE = re.compile(r"^([0-9A-F]{2}:){31}[0-9A-F]{2}$")
TEAM_RE = re.compile(r"^[A-Z0-9]{10}$")


def configure_android(root: pathlib.Path, host: str) -> bool:
    manifest = root / "android/app/src/main/AndroidManifest.xml"
    if not manifest.exists():
        return False
    text = manifest.read_text(encoding="utf-8")
    marker = "<!-- arah:app-links -->"
    if marker in text:
        text = re.sub(r"\s*<!-- arah:app-links -->.*?<!-- /arah:app-links -->", "", text, flags=re.S)
    block = (
        f"\n            {marker}\n"
        '            <meta-data android:name="flutter_deeplinking_enabled" android:value="true" />\n'
        '            <intent-filter android:autoVerify="true">\n'
        '                <action android:name="android.intent.action.VIEW" />\n'
        '                <category android:name="android.intent.category.DEFAULT" />\n'
        '                <category android:name="android.intent.category.BROWSABLE" />\n'
        f'                <data android:scheme="https" android:host="{host}" />\n'
        "            </intent-filter>\n"
        "            <!-- /arah:app-links -->"
    )
    activity = re.search(r'(<activity\b[^>]*android:name="\.MainActivity"[^>]*>)', text, flags=re.S)
    if not activity:
        raise SystemExit("MainActivity não encontrada no AndroidManifest.xml")
    text = text[: activity.end()] + block + text[activity.end():]
    manifest.write_text(text, encoding="utf-8")
    return True


def configure_ios(root: pathlib.Path, host: str) -> bool:
    runner = root / "ios/Runner"
    if not runner.exists():
        return False
    entitlements = runner / "Runner.entitlements"
    entitlements.write_text(
        '<?xml version="1.0" encoding="UTF-8"?>\n'
        '<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">\n'
        '<plist version="1.0">\n<dict>\n'
        "\t<key>com.apple.developer.associated-domains</key>\n"
        f"\t<array>\n\t\t<string>applinks:{host}</string>\n\t</array>\n"
        "</dict>\n</plist>\n",
        encoding="utf-8",
    )
    plist = runner / "Info.plist"
    text = plist.read_text(encoding="utf-8")
    if "FlutterDeepLinkingEnabled" not in text:
        text = text.replace("<dict>", "<dict>\n\t<key>FlutterDeepLinkingEnabled</key>\n\t<true/>", 1)
        plist.write_text(text, encoding="utf-8")
    project = root / "ios/Runner.xcodeproj/project.pbxproj"
    if project.exists():
        text = project.read_text(encoding="utf-8")
        if "CODE_SIGN_ENTITLEMENTS" not in text:
            # Só nas configurações do alvo Runner (as que têm o bundle id do app).
            text = re.sub(r"^(\t+)(PRODUCT_BUNDLE_IDENTIFIER = ([^;\n]*);)$",
                          lambda m: m.group(0) if m.group(3).endswith("RunnerTests")
                          else f"{m.group(1)}CODE_SIGN_ENTITLEMENTS = Runner/Runner.entitlements;\n{m.group(0)}",
                          text, flags=re.M)
            project.write_text(text, encoding="utf-8")
    return True


def write_well_known(root: pathlib.Path, android_package: str, fingerprints: list[str], ios_app_id: str | None) -> list[str]:
    out = root / "web/.well-known"
    written: list[str] = []
    if fingerprints:
        out.mkdir(parents=True, exist_ok=True)
        (out / "assetlinks.json").write_text(json.dumps([{
            "relation": ["delegate_permission/common.handle_all_urls"],
            "target": {"namespace": "android_app", "package_name": android_package, "sha256_cert_fingerprints": fingerprints},
        }], indent=2) + "\n", encoding="utf-8")
        written.append("assetlinks.json")
    if ios_app_id:
        out.mkdir(parents=True, exist_ok=True)
        (out / "apple-app-site-association").write_text(json.dumps({
            "applinks": {"details": [{"appIDs": [ios_app_id], "components": [{"/": p} for p in APP_PATHS]}]},
        }, indent=2) + "\n", encoding="utf-8")
        written.append("apple-app-site-association")
    return written


def main(argv: list[str] | None = None, root: pathlib.Path = ROOT) -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--host", default="")
    parser.add_argument("--android-package", default="com.arah.arah_app")
    parser.add_argument("--android-sha256", default="", help="Impressões SHA-256 do certificado, separadas por vírgula")
    parser.add_argument("--ios-bundle", default="com.arah.arahApp")
    parser.add_argument("--ios-team-id", default="")
    args = parser.parse_args(argv)

    host = args.host.strip().lower().removeprefix("https://").rstrip("/")
    if not host:
        print("app-links: sem --host; nada a fazer.")
        return 0
    if not valid_host(host):
        print(f"app-links: domínio inválido: {host}", file=sys.stderr)
        return 2
    fingerprints = [f.strip().upper() for f in args.android_sha256.split(",") if f.strip()]
    bad = [f for f in fingerprints if not FINGERPRINT_RE.match(f)]
    if bad:
        print(f"app-links: impressão SHA-256 inválida: {bad[0]}", file=sys.stderr)
        return 2
    team = args.ios_team_id.strip().upper()
    if team and not TEAM_RE.match(team):
        print(f"app-links: Team ID inválido: {team}", file=sys.stderr)
        return 2

    done = []
    if configure_android(root, host):
        done.append("android")
    if configure_ios(root, host):
        done.append("ios")
    done += write_well_known(root, args.android_package, fingerprints, f"{team}.{args.ios_bundle}" if team else None)
    print(f"app-links: {host} -> {', '.join(done) or 'nada (sem pastas de plataforma nem dados do site)'}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
