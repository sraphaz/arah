#!/usr/bin/env bash
# Imprime a configuração PÚBLICA dos apps Firebase do projeto (a mesma que vai dentro de todo app
# publicado: chave de API do cliente, IDs do app e do remetente). Não imprime segredos.
# Uso: PROJECT_ID=arah-piloto bash firebase-public-config.sh
set -euo pipefail
: "${PROJECT_ID:?defina PROJECT_ID}"
python3 - "$PROJECT_ID" <<'PY'
import base64, json, subprocess, sys, urllib.request
project = sys.argv[1]
token = subprocess.check_output(["gcloud", "auth", "print-access-token"]).decode().strip()
def get(path):
    req = urllib.request.Request("https://firebase.googleapis.com/v1beta1/" + path,
        headers={"Authorization": "Bearer " + token, "x-goog-user-project": project})
    return json.load(urllib.request.urlopen(req))
android = get(f"projects/{project}/androidApps")["apps"][0]
web = get(f"projects/{project}/webApps")["apps"][0]
services = json.loads(base64.b64decode(get(android["name"] + "/config")["configFileContents"]))
web_config = get(web["name"] + "/config")
# Nomes que o build do app usa (cd.yml / firebase_config.dart). O app lê um FIREBASE_API_KEY só:
# no build Android use a chave Android; no build web, a chave web (FIREBASE_WEB_API_KEY abaixo).
print(json.dumps({
    "FIREBASE_API_KEY": services["client"][0]["api_key"][0]["current_key"],
    "FIREBASE_PROJECT_ID": project,
    "FIREBASE_MESSAGING_SENDER_ID": services["project_info"]["project_number"],
    "FIREBASE_ANDROID_APP_ID": android["appId"],
    "FIREBASE_WEB_APP_ID": web["appId"],
    "FIREBASE_WEB_API_KEY": web_config["apiKey"],
    "FIREBASE_AUTH_DOMAIN": web_config.get("authDomain", ""),
}, indent=1))
PY
