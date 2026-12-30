#!/usr/bin/env python3
"""Publica a versão web do app (arah-web.zip da última release) no Firebase Hosting do projeto,
pela API REST do Hosting, com o token do gcloud. Sem firebase-tools e sem chave guardada.

Uso (Cloud Shell):  python3 deploy-web-hosting.py <PROJECT_ID> [url-do-zip] [--site <SITE_ID>]

Pré-requisito: o projeto precisa ser um projeto Firebase (console do Firebase → adicionar projeto
existente do Google Cloud). O site padrão é <PROJECT_ID>, isto é, https://<PROJECT_ID>.web.app.
"""
import gzip
import hashlib
import io
import json
import subprocess
import sys
import urllib.error
import urllib.request
import zipfile

API = "https://firebasehosting.googleapis.com/v1beta1"
DEFAULT_ZIP = "https://github.com/sraphaz/arah/releases/latest/download/arah-web.zip"
# Cabeçalhos de segurança de todas as respostas (auditoria 08/12, B5). A CSP libera só o que o app usa:
# CanvasKit e Firebase em www.gstatic.com, login Google (apis/accounts.google.com, *.firebaseapp.com),
# fotos assinadas e mapas por https (connect/img), workers em blob:, e WebAssembly ('wasm-unsafe-eval').
CSP = "; ".join([
    "default-src 'self'",
    "script-src 'self' 'wasm-unsafe-eval' https://www.gstatic.com https://apis.google.com https://accounts.google.com",
    "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://accounts.google.com",
    "font-src 'self' data: https://fonts.gstatic.com https://www.gstatic.com",
    "img-src 'self' data: blob: https:",
    "media-src 'self' data: blob: https:",
    # blob:/data: — o app lê as fotos escolhidas na galeria por um endereço blob: (XFile.readAsBytes);
    # sem isso o navegador bloqueia a leitura e nenhuma foto entra no post.
    "connect-src 'self' https: wss: blob: data:",
    "frame-src https://accounts.google.com https://apis.google.com https://*.firebaseapp.com",
    "worker-src 'self' blob:",
    "manifest-src 'self'",
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
])
SECURITY_HEADERS = {
    "Content-Security-Policy": CSP,
    "X-Frame-Options": "DENY",
    "X-Content-Type-Options": "nosniff",
    "Referrer-Policy": "strict-origin-when-cross-origin",
    "Permissions-Policy": "geolocation=(self), camera=(self), microphone=(self), payment=(), usb=(), interest-cohort=()",
}

# SPA: toda rota volta para o index. O Flutter não põe hash no nome do main.dart.js nem do
# flutter_bootstrap.js: com cache longo, o navegador seguia rodando a versão anterior depois de
# cada publicação. Eles e os manifestos são revalidados a cada abertura (no-cache usa ETag, então
# só baixa de novo quando mudou); o resto (fontes, imagens, canvaskit) fica em cache por 1 h.
CONFIG = {
    "rewrites": [
        # Páginas públicas (FASE67): HTML da API, para abrir sem conta e ter prévia nas conversas.
        {"glob": "/p/**", "run": {"serviceId": "arah-api", "region": "us-east1"}},
        {"glob": "**", "path": "/index.html"},
    ],
    "headers": [
        {"glob": "**", "headers": SECURITY_HEADERS},
        {"glob": "**/*.@(js|wasm|css|png|svg|ttf|otf|woff2|json)", "headers": {"Cache-Control": "public, max-age=3600"}},
        {"glob": "/index.html", "headers": {"Cache-Control": "no-cache"}},
        {"glob": "/flutter_service_worker.js", "headers": {"Cache-Control": "no-cache"}},
        {"glob": "/@(main.dart.js|flutter_bootstrap.js|flutter.js|version.json|manifest.json)", "headers": {"Cache-Control": "no-cache"}},
        {"glob": "/assets/*.@(json|bin)", "headers": {"Cache-Control": "no-cache"}},
    ],
}


def token():
    return subprocess.check_output(["gcloud", "auth", "print-access-token"]).decode().strip()


def call(method, url, project, body=None, raw=None, content_type="application/json"):
    data = raw if raw is not None else (json.dumps(body).encode() if body is not None else None)
    req = urllib.request.Request(url, data=data, method=method, headers={
        "Authorization": "Bearer " + token(), "x-goog-user-project": project, "Content-Type": content_type})
    try:
        with urllib.request.urlopen(req) as resp:
            text = resp.read().decode() or "{}"
            return json.loads(text) if text.strip().startswith("{") else {}
    except urllib.error.HTTPError as err:
        raise SystemExit(f"{method} {url} -> {err.code}: {err.read().decode()[:500]}")


def main():
    args = sys.argv[1:]
    site = None
    if "--site" in args:
        i = args.index("--site")
        site = args[i + 1]
        del args[i:i + 2]
    if not args:
        raise SystemExit(__doc__)
    project = args[0]
    zip_url = args[1] if len(args) > 1 else DEFAULT_ZIP
    site = site or project
    subprocess.run(["gcloud", "services", "enable", "firebase.googleapis.com", "firebasehosting.googleapis.com",
                    "--project", project], check=True)

    req = urllib.request.Request(f"https://firebase.googleapis.com/v1beta1/projects/{project}", headers={
        "Authorization": "Bearer " + token(), "x-goog-user-project": project})
    try:
        urllib.request.urlopen(req).close()
    except urllib.error.HTTPError:
        raise SystemExit(f"{project} ainda não é um projeto Firebase: adicione-o no console do Firebase e rode de novo.")

    # Só publica no site pedido (padrão: o site com o nome do projeto); nunca escolhe outro site por conta própria.
    sites = {s["name"].split("/")[-1] for s in call("GET", f"{API}/projects/{project}/sites", project).get("sites", [])}
    if site not in sites:
        call("POST", f"{API}/projects/{project}/sites?siteId={site}", project, {})
    print(f"site: {site}")

    with urllib.request.urlopen(zip_url) as resp:
        archive = zipfile.ZipFile(io.BytesIO(resp.read()))
    files = {}
    for info in archive.infolist():
        if info.is_dir():
            continue
        gz = gzip.compress(archive.read(info), mtime=0)
        files["/" + info.filename] = (hashlib.sha256(gz).hexdigest(), gz)
    print(f"arquivos: {len(files)}")

    version = call("POST", f"{API}/sites/{site}/versions", project, {"config": CONFIG})["name"]
    by_hash = {h: gz for h, gz in files.values()}
    upload_url, required = None, set()
    items = list(files.items())
    for i in range(0, len(items), 1000):
        res = call("POST", f"{API}/{version}:populateFiles", project, {"files": {p: h for p, (h, _) in items[i:i + 1000]}})
        upload_url = res.get("uploadUrl", upload_url)
        required.update(res.get("uploadRequiredHashes", []))
    for h in required:
        call("POST", f"{upload_url}/{h}", project, raw=by_hash[h], content_type="application/octet-stream")
    print(f"enviados: {len(required)}")

    call("PATCH", f"{API}/{version}?update_mask=status", project, {"status": "FINALIZED"})
    call("POST", f"{API}/sites/{site}/releases?versionName={version}", project, {"message": "arah web"})
    print(f"publicado: https://{site}.web.app")


if __name__ == "__main__":
    main()
