#!/usr/bin/env python3
"""Declara as permissões que o app usa nos projetos gerados pelo `flutter create` (o repositório não
versiona android/ e ios/). Sem isto, o Android não deixa pedir localização (o geolocator lança
"No location permissions are defined in the manifest") e o iOS fecha o app ao pedir.

Permissões e por quê:
  - Internet e estado da rede: falar com o BFF.
  - Localização aproximada e precisa (só com o app em uso): achar territórios próximos e confirmar
    presença no território (residência, eventos).
  - Notificações (Android 13+): avisos do território (push).
Câmera e galeria usam o seletor do sistema (image_picker): no Android não exigem permissão própria;
no iOS exigem os textos NSCamera/NSPhotoLibrary. O app não grava áudio: microfone não é pedido.
"""
import pathlib
import plistlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent

ANDROID_PERMISSIONS = [
    "android.permission.INTERNET",
    "android.permission.ACCESS_NETWORK_STATE",
    "android.permission.ACCESS_COARSE_LOCATION",
    "android.permission.ACCESS_FINE_LOCATION",
    "android.permission.POST_NOTIFICATIONS",
]

IOS_USAGE = {
    "NSLocationWhenInUseUsageDescription": "Para mostrar os territórios perto de você, confirmar sua presença no território e, se você quiser, mostrar onde está durante uma entrega.",
    "NSCameraUsageDescription": "Para fotografar e anexar imagens às publicações do território.",
    "NSPhotoLibraryUsageDescription": "Para escolher imagens da galeria e anexar às publicações do território.",
}


def configure_android_manifest(text: str) -> str:
    missing = [p for p in ANDROID_PERMISSIONS if f'android:name="{p}"' not in text]
    if not missing:
        return text
    lines = "".join(f'    <uses-permission android:name="{p}"/>\n' for p in missing)
    marker = text.find("<application")
    if marker < 0:
        raise SystemExit("<application> não encontrado no AndroidManifest.xml")
    return text[:marker] + lines.lstrip(" ") + "    " + text[marker:]


def configure_ios_plist(data: dict) -> dict:
    for key, value in IOS_USAGE.items():
        data.setdefault(key, value)
    return data


def main(root: pathlib.Path = ROOT) -> int:
    manifest = root / "android/app/src/main/AndroidManifest.xml"
    if manifest.exists():
        manifest.write_text(configure_android_manifest(manifest.read_text(encoding="utf-8")), encoding="utf-8")
        print(f"Android: permissões declaradas em {manifest.relative_to(root)}")
    plist = root / "ios/Runner/Info.plist"
    if plist.exists():
        with plist.open("rb") as f:
            data = plistlib.load(f)
        with plist.open("wb") as f:
            plistlib.dump(configure_ios_plist(data), f)
        print(f"iOS: textos de permissão em {plist.relative_to(root)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
