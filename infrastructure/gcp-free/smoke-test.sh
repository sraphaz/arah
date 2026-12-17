#!/usr/bin/env bash
# Teste de fumaça do piloto: saúde, login social protegido, cadastro, envio e leitura de foto no
# armazenamento, e exclusão da conta de teste (LGPD). Uso: API=https://... [WEB=https://...] bash smoke-test.sh
set -uo pipefail
: "${API:?defina API}"
ok() { printf '  \033[32mOK\033[0m %s\n' "$*"; }; ko() { printf '  \033[31mFALHOU\033[0m %s\n' "$*"; FAIL=1; }
FAIL=0
code=$(curl -s -o /dev/null -w '%{http_code}' "$API/health"); [ "$code" = 200 ] && ok "health" || ko "health ($code)"
code=$(curl -s -o /dev/null -w '%{http_code}' -X POST -H 'Content-Type: application/json' \
  -d '{"authProvider":"google","externalId":"x","displayName":"x","foreignDocument":"google"}' "$API/api/v1/auth/social")
[ "$code" = 401 ] || [ "$code" = 503 ] && ok "login social sem ID token recusado ($code)" || ko "login social sem token ($code)"
EMAIL="smoke-$(date +%s)@example.org"; PASS=$(openssl rand -hex 16)
TOKEN=$(curl -s -X POST -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL\",\"displayName\":\"Teste automatico\",\"password\":\"$PASS\"}" "$API/api/v1/auth/signup" \
  | python3 -c 'import json,sys;print(json.load(sys.stdin).get("token",""))' 2>/dev/null)
unset PASS
[ -n "$TOKEN" ] && ok "cadastro por e-mail" || { ko "cadastro por e-mail"; exit 1; }
python3 -c "import base64;open('/tmp/arah-smoke.png','wb').write(base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=='))"
UP=$(curl -s -w '\n%{http_code}' -H "Authorization: Bearer $TOKEN" -F "file=@/tmp/arah-smoke.png;type=image/png" "$API/api/v1/media/upload")
code=$(echo "$UP" | tail -1); ID=$(echo "$UP" | head -1 | python3 -c 'import json,sys;print(json.load(sys.stdin).get("id",""))' 2>/dev/null)
[ "$code" = 201 ] && [ -n "$ID" ] && ok "envio de foto" || ko "envio de foto ($code: $(echo "$UP" | head -1 | head -c 200))"
if [ -n "$ID" ]; then
  code=$(curl -s -L -o /dev/null -w '%{http_code}' -H "Authorization: Bearer $TOKEN" "$API/api/v1/media/$ID")
  [ "$code" = 200 ] && ok "leitura da foto" || ko "leitura da foto ($code)"
  code=$(curl -s -o /dev/null -w '%{http_code}' "$API/api/v1/media/$ID")
  [ "$code" = 401 ] && ok "foto sem login recusada" || ko "foto sem login ($code)"
fi
# App web (opcional, WEB=https://...): cabeçalhos de segurança.
if [ -n "${WEB:-}" ]; then
  H=$(curl -sI "$WEB/" | tr -d '\r')
  for h in content-security-policy x-frame-options x-content-type-options referrer-policy permissions-policy; do
    echo "$H" | grep -qi "^$h:" && ok "web: $h" || ko "web sem $h"
  done
  # Sem blob: em connect-src o navegador não deixa o app ler a foto escolhida na galeria.
  echo "$H" | grep -i "^content-security-policy:" | grep -qE "connect-src [^;]*blob:" && ok "web: CSP lê fotos (blob:)" || ko "web: CSP sem blob: em connect-src"
fi
code=$(curl -s -o /dev/null -w '%{http_code}' -X DELETE -H "Authorization: Bearer $TOKEN" "$API/api/v1/users/me")
case "$code" in 200|202|204) ok "conta de teste excluída";; *) ko "exclusão da conta de teste ($code)";; esac
exit $FAIL
