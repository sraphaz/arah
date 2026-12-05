#!/usr/bin/env bash
# Startup script da VM e2-micro (Debian 12) que hospeda o Postgres do piloto gratuito (TE-25.3).
# Idempotente: roda a cada boot. Segredos vêm do Secret Manager pela conta de serviço da VM;
# nada sensível fica neste arquivo nem nos metadados.
set -euo pipefail

meta() { curl -fsS -H 'Metadata-Flavor: Google' "http://metadata.google.internal/computeMetadata/v1/instance/attributes/$1"; }
PROJECT_ID="$(curl -fsS -H 'Metadata-Flavor: Google' http://metadata.google.internal/computeMetadata/v1/project/project-id)"
BACKUP_BUCKET="$(meta arah-backup-bucket)"
DB_NAME="$(meta arah-db-name || echo arah)"
DB_USER="$(meta arah-db-user || echo arah)"
INTERNAL_IP="$(curl -fsS -H 'Metadata-Flavor: Google' http://metadata.google.internal/computeMetadata/v1/instance/network-interfaces/0/ip)"

# 1 GB de RAM: swap de 1 GB evita OOM em picos (pg_dump, migrações).
if [ ! -f /swapfile ]; then
  fallocate -l 1G /swapfile && chmod 600 /swapfile && mkswap /swapfile
  echo '/swapfile none swap sw 0 0' >> /etc/fstab
fi
swapon -a || true

if ! command -v docker >/dev/null; then
  apt-get update -y
  apt-get install -y docker.io
  systemctl enable --now docker
fi

# Senha só no ambiente deste script, repassada ao container sem aparecer na linha de comando.
export POSTGRES_PASSWORD=$(gcloud secrets versions access latest --secret=arah-db-password --project="$PROJECT_ID")

mkdir -p /var/lib/arah/pgdata
if ! docker ps -a --format '{{.Names}}' | grep -qx arah-postgres; then
  # Porta publicada só no IP interno: o banco não fica exposto à internet.
  docker run -d --name arah-postgres --restart unless-stopped \
    -p "${INTERNAL_IP}:5432:5432" \
    -e POSTGRES_DB="$DB_NAME" -e POSTGRES_USER="$DB_USER" -e POSTGRES_PASSWORD \
    -v /var/lib/arah/pgdata:/var/lib/postgresql/data \
    postgres:16 \
    -c shared_buffers=96MB -c effective_cache_size=256MB -c work_mem=2MB \
    -c maintenance_work_mem=32MB -c max_connections=30 -c ssl=off
fi
unset POSTGRES_PASSWORD

# Backup lógico de hora em hora para o Cloud Storage (retenção pela regra de ciclo de vida do bucket).
cat > /usr/local/bin/arah-backup.sh <<SCRIPT
#!/usr/bin/env bash
set -euo pipefail
STAMP=\$(date -u +%Y%m%dT%H%M%SZ)
TMP=\$(mktemp /var/tmp/arah-dump.XXXXXX)
trap 'rm -f "\$TMP"' EXIT
# Só publica dump completo: pg_dump grava num arquivo local, é validado, e só então sobe.
docker exec arah-postgres pg_dump -U "$DB_USER" -d "$DB_NAME" -Fc > "\$TMP"
docker exec -i arah-postgres pg_restore --list < "\$TMP" > /dev/null
gcloud storage cp "\$TMP" "gs://${BACKUP_BUCKET}/postgres/${DB_NAME}-\${STAMP}.dump"
SCRIPT
chmod 700 /usr/local/bin/arah-backup.sh
echo '17 * * * * root /usr/local/bin/arah-backup.sh >> /var/log/arah-backup.log 2>&1' > /etc/cron.d/arah-backup
