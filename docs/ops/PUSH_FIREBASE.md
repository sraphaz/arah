# Push pelo Firebase Cloud Messaging

O app recebe push no Android e no iOS pelo Firebase Cloud Messaging (FCM, API HTTP v1). Cada aviso
que chega em **Avisos** também vai como push para os aparelhos da pessoa, e tocar no push abre o
assunto (o mesmo destino do aviso). Sem a configuração abaixo, nada quebra: os avisos continuam no
app e o push fica desligado.

## 1. Projeto no Firebase

1. Crie (ou use) um projeto em <https://console.firebase.google.com>.
2. Adicione um app **Android** com o pacote `com.arah.arah_app` e um app **iOS** com o bundle
   `com.arah.arahApp` (os do `flutter create` do CD).
3. No iOS, envie a chave de APNs (`.p8`) em *Configurações do projeto → Cloud Messaging*. O app iOS
   também precisa da capability *Push Notifications* no perfil de assinatura.

## 2. Configuração do app (pública, vai no build)

Em *Configurações do projeto → Seus apps*, copie os valores e crie estas **variáveis** do repositório
(GitHub → Settings → Secrets and variables → Actions → *Variables*). Não são segredos:

| Variável | Onde achar |
|---|---|
| `FIREBASE_API_KEY` | "Chave de API da Web" / `apiKey` |
| `FIREBASE_PROJECT_ID` | `projectId` |
| `FIREBASE_MESSAGING_SENDER_ID` | `messagingSenderId` (número do projeto) |
| `FIREBASE_ANDROID_APP_ID` | App ID do app Android (`1:…:android:…`) |
| `FIREBASE_IOS_APP_ID` | App ID do app iOS (`1:…:ios:…`) |

O CD gera `firebase_defines.json` com elas e passa ao `flutter build` (`--dart-define-from-file`).
Rodando local: passe as mesmas chaves com `--dart-define` no `flutter run` (uma por variável da tabela).

## 3. Conta de serviço (segredo, só no deploy da API)

1. *Configurações do projeto → Contas de serviço → Gerar nova chave privada* (baixa um JSON).
2. No deploy da API, defina **uma** destas variáveis de ambiente (nunca no repositório):
   - `Firebase__ServiceAccountJsonBase64` — o JSON em base64 (`base64 -w0 conta.json`), ou
   - `Firebase__ServiceAccountJson` — o JSON inteiro.
3. Opcional: `Firebase__ProjectId` (padrão: o `project_id` do JSON), `Firebase__TimeoutSeconds`
   (padrão 10) e `Firebase__MaxParallelSends` (padrão 8).

Com a conta de serviço presente, a API usa o `FcmPushNotificationProvider`; sem ela, o no-op.

## Como funciona

- O app registra o token real do FCM em `me/devices` ao entrar (e o novo, quando o Firebase troca).
  Se outra conta entrar no mesmo aparelho, o token passa para ela.
- O outbox grava o aviso e, depois de gravar, manda o push com `kind`, `notificationId` e os dados
  do assunto. Uma nova tentativa da mensagem não manda push repetido.
- Token que o FCM diz não existir mais (app desinstalado) desativa o aparelho até o app registrar
  um token novo.
- Sair da conta tira o aparelho do push dela (`DELETE me/devices/{id}` e o token apagado no Firebase).
- Tipos de aviso configurados sem o canal "Push" (`NotificationConfig`) ficam só no app.
- Web: sem push por enquanto (exige service worker e chave VAPID).
