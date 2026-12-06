#!/usr/bin/env bash
# Dá a permissão de administrador do sistema (SystemAdmin) a uma conta JÁ CADASTRADA no app,
# pelo e-mail. Roda o SQL dentro do container do Postgres na VM, via SSH pelo IAP (sem porta aberta).
# Uso: PROJECT_ID=arah-piloto ADMIN_EMAIL=pessoa@exemplo.org bash grant-admin.sh
set -euo pipefail
: "${PROJECT_ID:?defina PROJECT_ID}"; : "${ADMIN_EMAIL:?defina ADMIN_EMAIL}"
ZONE="${ZONE:-us-east1-b}"
case "$ADMIN_EMAIL" in *\'*|*\;*|*' '*) echo "e-mail inválido"; exit 1;; esac
SQL="INSERT INTO system_permissions (\"Id\",\"UserId\",\"PermissionType\",\"GrantedAtUtc\")
SELECT gen_random_uuid(), u.\"Id\", 1, now() FROM users u
WHERE lower(u.\"Email\") = lower('${ADMIN_EMAIL}')
  AND NOT EXISTS (SELECT 1 FROM system_permissions p WHERE p.\"UserId\" = u.\"Id\" AND p.\"PermissionType\" = 1 AND p.\"RevokedAtUtc\" IS NULL)
RETURNING \"UserId\";
SELECT count(*) AS administradores_ativos FROM system_permissions p JOIN users u ON u.\"Id\" = p.\"UserId\"
WHERE lower(u.\"Email\") = lower('${ADMIN_EMAIL}') AND p.\"PermissionType\" = 1 AND p.\"RevokedAtUtc\" IS NULL;"
gcloud compute ssh arah-db --project "$PROJECT_ID" --zone "$ZONE" --tunnel-through-iap --quiet \
  --command "sudo docker exec -i arah-postgres psql -U arah -d arah -v ON_ERROR_STOP=1" <<<"$SQL"
