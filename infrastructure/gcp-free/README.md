# Piloto gratuito no Google Cloud (TE-25.3)

API e BFF no **Cloud Run** (escala a zero), Postgres 16 numa **e2-micro** gratuita, tarefas periódicas pelo **Cloud Scheduler**, backup no **Cloud Storage**. Tudo em `us-east1`. Decisão e limites no documento do piloto gratuito da expansão territorial (PR #576, `docs/handoff/territorial-expansion/FREE_TIER_PILOT.md`, ainda não mesclado).

> Nada aqui é executado pelo CI. Cada comando cria recursos na conta de quem roda. Confira a conta de faturamento: a cota grátis é **por conta de faturamento**, somando todos os projetos dela.

## 0. Variáveis

```bash
export PROJECT_ID=<seu-projeto>          # projeto dedicado ao Arah
export REGION=us-east1
export ZONE=us-east1-b
export BUCKET=${PROJECT_ID}-arah-backups
export WEB_ORIGIN=https://<onde-a-versao-web-do-app-fica>   # ex.: Firebase Hosting
gcloud config set project "$PROJECT_ID"
```

## 1. APIs e alerta de orçamento

```bash
gcloud services enable run.googleapis.com compute.googleapis.com artifactregistry.googleapis.com \
  secretmanager.googleapis.com cloudscheduler.googleapis.com iamcredentials.googleapis.com
```

Crie no console um orçamento de **US$ 1** com alertas em 50/90/100 % (Faturamento → Orçamentos e alertas).

## 2. Rede (banco só com IP interno)

```bash
gcloud compute networks create arah-vpc --subnet-mode=custom
gcloud compute networks subnets create arah-subnet --network=arah-vpc --region="$REGION" --range=10.10.0.0/24
# Postgres aceita só a própria sub-rede (onde o Cloud Run entra por Direct VPC egress)
gcloud compute firewall-rules create arah-allow-pg-internal --network=arah-vpc \
  --allow=tcp:5432 --source-ranges=10.10.0.0/24 --target-tags=arah-db
# SSH só pelo IAP do Google (sem porta 22 aberta para a internet)
gcloud compute firewall-rules create arah-allow-iap-ssh --network=arah-vpc \
  --allow=tcp:22 --source-ranges=35.235.240.0/20 --target-tags=arah-db
```

## 3. Segredos (Secret Manager)

```bash
DB_PASSWORD=$(openssl rand -base64 30 | tr -d '/+=')
printf '%s' "$DB_PASSWORD" | gcloud secrets create arah-db-password --data-file=-
openssl rand -base64 48 | tr -d '\n' | gcloud secrets create arah-jwt-signing-key --data-file=-
openssl rand -hex 32 | tr -d '\n' | gcloud secrets create arah-jobs-token --data-file=-
```

A connection string (`arah-db-connection`) é criada no passo 5, quando o IP interno da VM existir.

### Fotos e anexos (obrigatório)

O disco do Cloud Run é temporário: o que a API grava localmente some quando a instância é trocada. Use um bucket compatível com S3 — recomendado **Cloudflare R2** (10 GB e saída grátis). No painel da Cloudflare, crie o bucket e um token de API R2 com permissão de leitura e escrita só nesse bucket, e guarde as chaves:

```bash
printf '%s' '<access-key-id>' | gcloud secrets create arah-media-access-key --data-file=-
printf '%s' '<secret-access-key>' | gcloud secrets create arah-media-secret-key --data-file=-
```

Variáveis no GitHub: `ARAH_MEDIA_BUCKET=<bucket>` e `ARAH_MEDIA_S3_ENDPOINT=https://<account-id>.r2.cloudflarestorage.com`. O deploy falha se faltarem. Antes do go-live, teste um upload e um download de foto: se o R2 recusar os cabeçalhos de checksum do AWS SDK, use o bucket do Cloud Storage pela interoperabilidade S3 (chaves HMAC).

São 6 segredos, exatamente a faixa gratuita de 6 versões ativas: ao trocar um segredo, desative a versão antiga.

## 4. Backup bucket

```bash
gcloud storage buckets create "gs://$BUCKET" --location="$REGION" --uniform-bucket-level-access
gcloud storage buckets update "gs://$BUCKET" --lifecycle-file=infrastructure/gcp-free/backup-lifecycle.json
```

## 5. VM do Postgres (e2-micro gratuita)

```bash
gcloud iam service-accounts create arah-db-vm
SA_DB=arah-db-vm@$PROJECT_ID.iam.gserviceaccount.com
gcloud secrets add-iam-policy-binding arah-db-password --member="serviceAccount:$SA_DB" --role=roles/secretmanager.secretAccessor
gcloud storage buckets add-iam-policy-binding "gs://$BUCKET" --member="serviceAccount:$SA_DB" --role=roles/storage.objectCreator

gcloud compute instances create arah-db --zone="$ZONE" --machine-type=e2-micro \
  --image-family=debian-12 --image-project=debian-cloud \
  --boot-disk-size=30GB --boot-disk-type=pd-standard \
  --subnet=arah-subnet --tags=arah-db --no-address \
  --service-account="$SA_DB" --scopes=cloud-platform \
  --metadata=arah-backup-bucket="$BUCKET",arah-db-name=arah,arah-db-user=arah \
  --metadata-from-file=startup-script=infrastructure/gcp-free/postgres-vm-startup.sh

DB_IP=$(gcloud compute instances describe arah-db --zone="$ZONE" --format='value(networkInterfaces[0].networkIP)')
printf 'Host=%s;Port=5432;Database=arah;Username=arah;Password=%s;Pooling=true;Maximum Pool Size=10;Timeout=15' \
  "$DB_IP" "$(gcloud secrets versions access latest --secret=arah-db-password)" \
  | gcloud secrets create arah-db-connection --data-file=-
```

Disco `pd-standard` de 30 GB e a própria e2-micro estão na faixa gratuita **somente** em us-west1, us-central1 e us-east1.

`--no-address`: a VM fica sem IP público (IPv4 externo é cobrado à parte). Para ela baixar pacotes e a imagem do Postgres, ative o **Private Google Access** e um **Cloud NAT** só durante a instalação, e remova o NAT depois (o NAT é cobrado por hora):

```bash
gcloud compute networks subnets update arah-subnet --region="$REGION" --enable-private-ip-google-access
gcloud compute routers create arah-router --network=arah-vpc --region="$REGION"
gcloud compute routers nats create arah-nat --router=arah-router --region="$REGION" \
  --auto-allocate-nat-external-ips --nat-all-subnet-ip-ranges
# ... depois que o startup script terminar (docker ps mostra arah-postgres):
gcloud compute routers nats delete arah-nat --router=arah-router --region="$REGION" --quiet
```

Com o NAT removido, backups e leitura de segredos continuam pelo Private Google Access; atualizações de pacotes exigem recriar o NAT temporariamente.

## 6. Artifact Registry e conta de deploy (sem chave estática)

```bash
gcloud artifacts repositories create arah --repository-format=docker --location="$REGION"
# Mantém só as 2 versões mais recentes (cota gratuita de 0,5 GB)
gcloud artifacts repositories set-cleanup-policies arah --location="$REGION" \
  --policy=infrastructure/gcp-free/artifact-cleanup-policy.json --no-dry-run

gcloud iam service-accounts create arah-deployer
SA_DEPLOY=arah-deployer@$PROJECT_ID.iam.gserviceaccount.com
for role in roles/run.admin roles/artifactregistry.writer roles/iam.serviceAccountUser; do
  gcloud projects add-iam-policy-binding "$PROJECT_ID" --member="serviceAccount:$SA_DEPLOY" --role=$role
done
# O Cloud Run roda com a conta padrão do Compute; ela precisa ler os segredos da API
SA_RUN=$(gcloud projects describe "$PROJECT_ID" --format='value(projectNumber)')-compute@developer.gserviceaccount.com
for s in arah-db-connection arah-jwt-signing-key arah-jobs-token arah-media-access-key arah-media-secret-key; do
  gcloud secrets add-iam-policy-binding $s --member="serviceAccount:$SA_RUN" --role=roles/secretmanager.secretAccessor
done

# Workload Identity Federation: só o repositório sraphaz/arah pode assumir a conta
gcloud iam workload-identity-pools create github --location=global
gcloud iam workload-identity-pools providers create-oidc github --location=global --workload-identity-pool=github \
  --issuer-uri=https://token.actions.githubusercontent.com \
  --attribute-mapping=google.subject=assertion.sub,attribute.repository=assertion.repository \
  --attribute-condition="assertion.repository=='sraphaz/arah'"
POOL=$(gcloud iam workload-identity-pools describe github --location=global --format='value(name)')
gcloud iam service-accounts add-iam-policy-binding "$SA_DEPLOY" --role=roles/iam.workloadIdentityUser \
  --member="principalSet://iam.googleapis.com/$POOL/attribute.repository/sraphaz/arah"
echo "GCP_WIF_PROVIDER=$POOL/providers/github"; echo "GCP_DEPLOY_SA=$SA_DEPLOY"
```

No GitHub (Settings → Secrets and variables → Actions → **Variables**): `GCP_PROJECT_ID`, `GCP_REGION=us-east1`, `GCP_WIF_PROVIDER`, `GCP_DEPLOY_SA`, `GCP_VPC_NETWORK=arah-vpc`, `GCP_VPC_SUBNET=arah-subnet`, `ARAH_WEB_ORIGIN`, `ARAH_MEDIA_BUCKET`, `ARAH_MEDIA_S3_ENDPOINT`. Crie também o ambiente `gcp-free` com aprovação obrigatória.

## 7. Deploy

Actions → **Deploy piloto GCP gratuito** → `confirm=DEPLOY`. O workflow copia as imagens do GHCR para o Artifact Registry, implanta por digest, verifica `/health` da API e mostra a URL do BFF no resumo. Use essa URL em `--dart-define=BFF_BASE_URL=...`.

## 8. Agendador das tarefas periódicas

```bash
API_URL=$(gcloud run services describe arah-api --region="$REGION" --format='value(status.url)')
gcloud scheduler jobs create http arah-jobs --location="$REGION" --schedule="*/2 * * * *" \
  --uri="$API_URL/api/v1/internal/jobs/run" --http-method=POST \
  --headers="X-Arah-Jobs-Token=$(gcloud secrets versions access latest --secret=arah-jobs-token)"
```

Um job só (de 3 gratuitos por conta). O token fica visível para quem tem acesso de leitura ao Scheduler do projeto: mantenha o projeto restrito.

## 9. Restore (testar antes do go-live — TE-25.5)

```bash
# Rode na sua máquina (sua conta lê o bucket; a conta da VM só grava backups, não lê)
gcloud storage ls "gs://$BUCKET/postgres/" | tail -1        # escolher o dump
gcloud storage cat "gs://$BUCKET/postgres/<arquivo>.dump" \
  | gcloud compute ssh arah-db --zone="$ZONE" --tunnel-through-iap -- \
      "sudo docker exec -i arah-postgres pg_restore -U arah -d arah --clean --if-exists"
```

Registre o tempo total no PR do TE-25.5.

## Limites e riscos conhecidos

- Uma VM sem alta disponibilidade; RPO ≈ 1 h (backup horário).
- Tráfego interno entre Cloud Run e VM sem TLS no Postgres (rede privada da VPC); TLS no banco fica para depois do piloto.
- `max-instances=1`: o executor de tarefas guarda o último horário em memória (ver PR #580).
- Saída de dados para fora da América do Norte acima da cota é cobrada; o alerta de US$ 1 avisa.
