#!/usr/bin/env bash
# Piloto gratuito do Arah no Google Cloud (TE-25.3) — execução única no Cloud Shell.
# Cria (se não existir) projeto, orçamento, rede, segredos, buckets, VM do Postgres,
# Artifact Registry, serviços Cloud Run e agendador. Idempotente: pode rodar de novo.
#
# Uso:  PROJECT_ID=arah-piloto-xxxx BILLING_ACCOUNT=XXXXXX-XXXXXX-XXXXXX IMAGE_SHA=<sha de main> bash bootstrap.sh
set -euo pipefail

: "${PROJECT_ID:?defina PROJECT_ID}"
: "${BILLING_ACCOUNT:?defina BILLING_ACCOUNT}"
: "${IMAGE_SHA:?defina IMAGE_SHA (commit de main com imagens no GHCR)}"
REGION="${REGION:-us-east1}"
ZONE="${ZONE:-us-east1-b}"
REPO_RAW="${REPO_RAW:-https://raw.githubusercontent.com/sraphaz/arah/${SCRIPTS_REF:-main}/infrastructure/gcp-free}"
BACKUP_BUCKET="${PROJECT_ID}-arah-backups"
MEDIA_BUCKET="${PROJECT_ID}-arah-media"
WEB_ORIGIN="${WEB_ORIGIN:-https://${PROJECT_ID}.web.app}"
BUDGET_AMOUNT="${BUDGET_AMOUNT:-5BRL}"
# Projeto Firebase do login com Google. Vazio: login social desligado em produção (e-mail e senha funcionam).
FIREBASE_PROJECT_ID="${FIREBASE_PROJECT_ID:-}"

step() { printf '\n\033[1;36m== %s\033[0m\n' "$*"; }
exists() { "$@" >/dev/null 2>&1; }
secret_create() { # nome, valor via stdin
  if exists gcloud secrets describe "$1" --project "$PROJECT_ID"; then cat >/dev/null; echo "segredo $1 já existe"; 
  else gcloud secrets create "$1" --project "$PROJECT_ID" --replication-policy=automatic --data-file=- >/dev/null; echo "segredo $1 criado"; fi
}

step "Projeto e faturamento"
exists gcloud projects describe "$PROJECT_ID" || gcloud projects create "$PROJECT_ID" --name="Arah piloto"
gcloud billing projects link "$PROJECT_ID" --billing-account="$BILLING_ACCOUNT" >/dev/null
gcloud config set project "$PROJECT_ID" >/dev/null

step "APIs"
gcloud services enable compute.googleapis.com run.googleapis.com artifactregistry.googleapis.com \
  secretmanager.googleapis.com cloudscheduler.googleapis.com billingbudgets.googleapis.com \
  iam.googleapis.com iamcredentials.googleapis.com cloudresourcemanager.googleapis.com storage.googleapis.com

step "Orçamento com alerta (${BUDGET_AMOUNT})"
if ! gcloud billing budgets list --billing-account="$BILLING_ACCOUNT" --format='value(displayName)' | grep -qx "arah-piloto"; then
  gcloud billing budgets create --billing-account="$BILLING_ACCOUNT" --display-name=arah-piloto \
    --budget-amount="$BUDGET_AMOUNT" --filter-projects="projects/${PROJECT_ID}" \
    --threshold-rule=percent=0.5 --threshold-rule=percent=0.9 --threshold-rule=percent=1.0
fi

step "Rede privada e firewall"
exists gcloud compute networks describe arah-vpc || gcloud compute networks create arah-vpc --subnet-mode=custom
exists gcloud compute networks subnets describe arah-subnet --region="$REGION" || \
  gcloud compute networks subnets create arah-subnet --network=arah-vpc --region="$REGION" --range=10.10.0.0/24 --enable-private-ip-google-access
exists gcloud compute firewall-rules describe arah-allow-pg-internal || \
  gcloud compute firewall-rules create arah-allow-pg-internal --network=arah-vpc --allow=tcp:5432 --source-ranges=10.10.0.0/24 --target-tags=arah-db
exists gcloud compute firewall-rules describe arah-allow-iap-ssh || \
  gcloud compute firewall-rules create arah-allow-iap-ssh --network=arah-vpc --allow=tcp:22 --source-ranges=35.235.240.0/20 --target-tags=arah-db

step "Segredos"
openssl rand -base64 30 | tr -d '/+=\n' | secret_create arah-db-password
openssl rand -base64 48 | tr -d '\n' | secret_create arah-jwt-signing-key
openssl rand -hex 32 | tr -d '\n' | secret_create arah-jobs-token
# Chave BFF -> API: prova o IP de quem chamou o BFF (limites por pessoa, não um balde só para todos).
openssl rand -hex 32 | tr -d '\n' | secret_create arah-bff-ip-key

step "Buckets (backup e mídia)"
exists gcloud storage buckets describe "gs://$BACKUP_BUCKET" || \
  gcloud storage buckets create "gs://$BACKUP_BUCKET" --location="$REGION" --uniform-bucket-level-access
curl -fsSL "$REPO_RAW/backup-lifecycle.json" -o /tmp/backup-lifecycle.json
gcloud storage buckets update "gs://$BACKUP_BUCKET" --lifecycle-file=/tmp/backup-lifecycle.json >/dev/null
exists gcloud storage buckets describe "gs://$MEDIA_BUCKET" || \
  gcloud storage buckets create "gs://$MEDIA_BUCKET" --location="$REGION" --uniform-bucket-level-access --public-access-prevention

step "Conta e chave HMAC da mídia (S3 compatível)"
SA_MEDIA="arah-media@${PROJECT_ID}.iam.gserviceaccount.com"
exists gcloud iam service-accounts describe "$SA_MEDIA" || { gcloud iam service-accounts create arah-media --display-name="Arah mídia"; sleep 20; }
gcloud storage buckets add-iam-policy-binding "gs://$MEDIA_BUCKET" --member="serviceAccount:$SA_MEDIA" --role=roles/storage.objectAdmin >/dev/null
if ! exists gcloud secrets describe arah-media-access-key; then
  HMAC_JSON=$(gcloud storage hmac create "$SA_MEDIA" --format=json)
  printf '%s' "$(echo "$HMAC_JSON" | python3 -c 'import json,sys;print(json.load(sys.stdin)["metadata"]["accessId"],end="")')" | secret_create arah-media-access-key
  printf '%s' "$(echo "$HMAC_JSON" | python3 -c 'import json,sys;print(json.load(sys.stdin)["secret"],end="")')" | secret_create arah-media-secret-key
  unset HMAC_JSON
fi

step "VM e2-micro do Postgres"
SA_DB="arah-db-vm@${PROJECT_ID}.iam.gserviceaccount.com"
exists gcloud iam service-accounts describe "$SA_DB" || { gcloud iam service-accounts create arah-db-vm --display-name="Arah VM do banco"; sleep 20; }
gcloud secrets add-iam-policy-binding arah-db-password --member="serviceAccount:$SA_DB" --role=roles/secretmanager.secretAccessor >/dev/null
gcloud storage buckets add-iam-policy-binding "gs://$BACKUP_BUCKET" --member="serviceAccount:$SA_DB" --role=roles/storage.objectCreator >/dev/null
# "gcloud storage cp" consulta o objeto antes de gravar (storage.objects.get); sem leitura o backup falha.
# Sem permissão de apagar: a VM não consegue destruir backups antigos.
gcloud storage buckets add-iam-policy-binding "gs://$BACKUP_BUCKET" --member="serviceAccount:$SA_DB" --role=roles/storage.objectViewer >/dev/null
curl -fsSL "$REPO_RAW/postgres-vm-startup.sh" -o /tmp/postgres-vm-startup.sh
if ! exists gcloud compute instances describe arah-db --zone="$ZONE"; then
  # IP externo efêmero: sem custo na e2-micro da faixa gratuita; só SSH via IAP e 5432 da sub-rede passam no firewall.
  gcloud compute instances create arah-db --zone="$ZONE" --machine-type=e2-micro \
    --image-family=debian-12 --image-project=debian-cloud \
    --boot-disk-size=30GB --boot-disk-type=pd-standard \
    --subnet=arah-subnet --tags=arah-db \
    --service-account="$SA_DB" --scopes=cloud-platform \
    --metadata=arah-backup-bucket="$BACKUP_BUCKET",arah-db-name=arah,arah-db-user=arah \
    --metadata-from-file=startup-script=/tmp/postgres-vm-startup.sh
fi
DB_IP=$(gcloud compute instances describe arah-db --zone="$ZONE" --format='value(networkInterfaces[0].networkIP)')
if ! exists gcloud secrets describe arah-db-connection; then
  printf 'Host=%s;Port=5432;Database=arah;Username=arah;Password=%s;Pooling=true;Maximum Pool Size=10;Timeout=15;Command Timeout=60' \
    "$DB_IP" "$(gcloud secrets versions access latest --secret=arah-db-password)" | secret_create arah-db-connection
fi

step "Aguardando o Postgres na VM (até 8 min)"
# Sem SSH: lê o console serial da VM até o startup script terminar.
for i in $(seq 1 48); do
  if gcloud compute instances get-serial-port-output arah-db --zone="$ZONE" 2>/dev/null | grep -q 'Finished running startup scripts'; then
    echo "startup script concluído"; sleep 20; break
  fi
  sleep 10
done

step "Artifact Registry remoto do GHCR (Cloud Run fixa o digest em cada revisão)"
# Repositório remoto: o Artifact Registry busca a imagem pública do GHCR sob demanda, sem docker push.
if ! exists gcloud artifacts repositories describe ghcr --location="$REGION"; then
  gcloud artifacts repositories create ghcr --repository-format=docker --location="$REGION" \
    --mode=remote-repository --remote-repo-config-desc="GHCR sraphaz/arah" --remote-docker-repo=https://ghcr.io
fi
curl -fsSL "$REPO_RAW/artifact-cleanup-policy.json" -o /tmp/artifact-cleanup-policy.json
gcloud artifacts repositories set-cleanup-policies ghcr --location="$REGION" --policy=/tmp/artifact-cleanup-policy.json --no-dry-run >/dev/null || true
AR="${REGION}-docker.pkg.dev/${PROJECT_ID}/ghcr/sraphaz/arah"
declare -A DIGEST
DIGEST[arah-api]="${AR}/arah-api:${IMAGE_SHA}"
DIGEST[arah-bff]="${AR}/arah-bff:${IMAGE_SHA}"

step "Permissões do Cloud Run nos segredos"
SA_RUN="$(gcloud projects describe "$PROJECT_ID" --format='value(projectNumber)')-compute@developer.gserviceaccount.com"
for s in arah-db-connection arah-jwt-signing-key arah-jobs-token arah-media-access-key arah-media-secret-key arah-bff-ip-key; do
  gcloud secrets add-iam-policy-binding $s --member="serviceAccount:$SA_RUN" --role=roles/secretmanager.secretAccessor >/dev/null
done

# Confirmação de e-mail das contas com senha: só exigida quando houver envio de e-mail (SMTP) configurado,
# senão ninguém conseguiria confirmar. Para exigir: EMAIL_CONFIRMATION_REQUIRED=true (e o Email__* do SMTP).
EMAIL_CONFIRMATION_REQUIRED="${EMAIL_CONFIRMATION_REQUIRED:-false}"

step "Cloud Run: API"
gcloud run deploy arah-api --region "$REGION" --image "${DIGEST[arah-api]}" \
  --port 8080 --cpu 1 --memory 1Gi --min-instances 0 --max-instances 1 --concurrency 40 --timeout 300 \
  --network arah-vpc --subnet arah-subnet --vpc-egress private-ranges-only --allow-unauthenticated \
  --set-env-vars "ASPNETCORE_ENVIRONMENT=Production,Persistence__Provider=Postgres,Persistence__ApplyMigrations=true,BackgroundJobs__Mode=Scheduled,Cors__AllowedOrigins__0=${WEB_ORIGIN},RateLimiting__TrustForwardedFor=true,RateLimiting__TrustAnyProxy=true,Auth__EmailConfirmation__Required=${EMAIL_CONFIRMATION_REQUIRED},MediaStorage__Provider=S3,MediaStorage__EnableAsyncProcessing=false,MediaStorage__S3BucketName=${MEDIA_BUCKET},MediaStorage__S3Prefix=media/,MediaStorage__S3ServiceUrl=https://storage.googleapis.com,MediaStorage__S3Region=auto,MediaStorage__S3ForcePathStyle=true,Storage__Provider=S3,Storage__S3__Bucket=${MEDIA_BUCKET},Storage__S3__ServiceUrl=https://storage.googleapis.com,Storage__S3__Region=auto,Storage__S3__ForcePathStyle=true${FIREBASE_PROJECT_ID:+,Auth__Firebase__ProjectId=${FIREBASE_PROJECT_ID}}" \
  --set-secrets "ConnectionStrings__Postgres=arah-db-connection:latest,JWT__SIGNINGKEY=arah-jwt-signing-key:latest,BackgroundJobs__TriggerToken=arah-jobs-token:latest,MediaStorage__S3AccessKeyId=arah-media-access-key:latest,MediaStorage__S3SecretAccessKey=arah-media-secret-key:latest,Storage__S3__AccessKey=arah-media-access-key:latest,Storage__S3__SecretKey=arah-media-secret-key:latest,RateLimiting__BffClientIpKey=arah-bff-ip-key:latest"
API_URL=$(gcloud run services describe arah-api --region "$REGION" --format='value(status.url)')

step "Cloud Run: BFF"
gcloud run deploy arah-bff --region "$REGION" --image "${DIGEST[arah-bff]}" \
  --port 5001 --cpu 1 --memory 512Mi --min-instances 0 --max-instances 1 --concurrency 80 --allow-unauthenticated \
  --service-account "$SA_RUN" \
  --set-env-vars "ASPNETCORE_ENVIRONMENT=Production,Bff__ApiBaseUrl=${API_URL},Bff__AllowedOrigins__0=${WEB_ORIGIN},Bff__TrustForwardedFor=true" \
  --set-secrets "Bff__ClientIpKey=arah-bff-ip-key:latest"
BFF_URL=$(gcloud run services describe arah-bff --region "$REGION" --format='value(status.url)')

step "Agendador das tarefas periódicas (a cada 2 min)"
if ! exists gcloud scheduler jobs describe arah-jobs --location="$REGION"; then
  gcloud scheduler jobs create http arah-jobs --location="$REGION" --schedule="*/2 * * * *" \
    --uri="${API_URL}/api/v1/internal/jobs/run" --http-method=POST \
    --headers="X-Arah-Jobs-Token=$(gcloud secrets versions access latest --secret=arah-jobs-token)" >/dev/null
fi

step "Verificação"
curl -s -o /dev/null -w 'API /health: %{http_code}\n' --retry 5 --retry-delay 10 --retry-all-errors "${API_URL}/health" || true
curl -s -o /dev/null -w 'BFF /bff/journeys: %{http_code}\n' "${BFF_URL}/bff/journeys" || true
echo; echo "API: ${API_URL}"; echo "BFF (BFF_BASE_URL do app): ${BFF_URL}"; echo "Web (CORS): ${WEB_ORIGIN}"
