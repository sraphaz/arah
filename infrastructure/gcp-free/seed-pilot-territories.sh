#!/usr/bin/env bash
# Cadastra os territórios do piloto: Socorro/SP (contorno oficial do município, malha IBGE, pelo mesmo
# fluxo do app) e Camburi (bairro de São Sebastião/SP, polígono do seed do sistema). Idempotente.
# Usa uma conta de operação temporária: recebe administrador só durante o cadastro, depois perde
# a permissão e é excluída. Uso: PROJECT_ID=arah-piloto API=https://... bash seed-pilot-territories.sh
set -euo pipefail
: "${PROJECT_ID:?defina PROJECT_ID}"; : "${API:?defina API}"
ZONE="${ZONE:-us-east1-b}"
EMAIL="operacao-$(date +%s)@example.org"; PASS=$(openssl rand -hex 16)

psql_vm() {
  gcloud compute ssh arah-db --project "$PROJECT_ID" --zone "$ZONE" --tunnel-through-iap --quiet \
    --command "sudo docker exec -i arah-postgres psql -U arah -d arah -v ON_ERROR_STOP=1 -q -t" 2>/dev/null
}

TOKEN=$(curl -fsS -X POST -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL\",\"displayName\":\"Operacao do piloto\",\"password\":\"$PASS\"}" "$API/api/v1/auth/signup" \
  | python3 -c 'import json,sys;print(json.load(sys.stdin)["token"])')
unset PASS
cleanup() {
  local status=$? problems=0
  if ! psql_vm <<<"UPDATE system_permissions SET \"RevokedAtUtc\" = now() WHERE \"RevokedAtUtc\" IS NULL AND \"UserId\" IN (SELECT \"Id\" FROM users WHERE lower(\"Email\") = lower('$EMAIL'));" >/dev/null; then
    echo "ATENÇÃO: não revoguei o administrador de $EMAIL — revogue em system_permissions." >&2; problems=1
  fi
  if ! curl -fsS -o /dev/null -X DELETE -H "Authorization: Bearer $TOKEN" "$API/api/v1/users/me"; then
    echo "ATENÇÃO: não excluí a conta $EMAIL — exclua manualmente." >&2; problems=1
  fi
  [ "$problems" = 0 ] && echo "conta de operação temporária revogada e excluída"
  [ "$status" = 0 ] && status=$problems
  exit "$status"
}
trap cleanup EXIT

psql_vm <<<"INSERT INTO system_permissions (\"Id\",\"UserId\",\"PermissionType\",\"GrantedAtUtc\") SELECT gen_random_uuid(), \"Id\", 1, now() FROM users WHERE lower(\"Email\") = lower('$EMAIL');" >/dev/null

echo "== Camburi (São Sebastião/SP)"
curl -sS --fail-with-body -X POST -H "Authorization: Bearer $TOKEN" "$API/api/v1/admin/seed/territories/camburi"; echo

echo "== Socorro/SP (malha IBGE do município)"
curl -sS --fail-with-body -X POST -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"latitude":-22.5911,"longitude":-46.5289,"city":"Socorro","state":"SP"}' \
  "$API/api/v2/journeys/onboarding/suggest-municipality"; echo

echo "== Territórios ativos"
curl -sS "$API/api/v1/territories" | python3 -c 'import json,sys;[print(" -",t["name"],"/",t.get("city"),t.get("state"),"·",t.get("status"),"·",len(t.get("boundaryPolygon") or []),"pontos") for t in json.load(sys.stdin)]'
