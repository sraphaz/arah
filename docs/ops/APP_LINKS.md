# App Links (Android) e Universal Links (iOS)

Os links que o Arah manda para fora (e-mails de pedido, evento, alerta e nova senha; o QR de "Receber" da carteira)
apontam para `https://<domínio do app>/...`. Com isto configurado, abrem o **app instalado**; sem o app, abrem o site.
Nada fica fixo no código: tudo vem das variáveis do repositório. Nenhum destes valores é segredo.

## 1. Variáveis do repositório (Settings → Secrets and variables → Actions → Variables)

| Variável | Exemplo | Para quê |
| --- | --- | --- |
| `APP_LINK_HOST` | `app.seudominio.com` | Domínio público do app (o mesmo do `BaseUrl` da API, sem `https://`). Sem ela, o app sobe sem App Links. |
| `APP_LINK_ANDROID_SHA256` | `AB:CD:...` (32 pares) | Impressão SHA-256 de cada certificado que assina o app, separadas por vírgula: o da Play (Play Console → Integridade do app → Assinatura) e o da chave de release usada nos APKs fora da Play. |
| `APP_LINK_IOS_TEAM_ID` | `ABCDE12345` | Team ID da conta Apple Developer. |

**Assinatura do APK do CD:** hoje o APK gerado no CD é assinado com a chave de depuração do Flutter, que muda a
cada máquina, então o App Link não é verificado nesse APK. Vale para o app instalado pela Play (com a impressão da
Play) ou para um APK assinado com uma chave de release fixa (a impressão dela entra na mesma variável).

O CD (`.github/workflows/cd.yml`) roda `tool/configure_app_links.py` depois do `flutter create`: põe o
intent-filter com `autoVerify` no Android e o entitlement `applinks:<domínio>` no iOS. No iOS, o App ID também
precisa ter a capacidade *Associated Domains* ligada no portal da Apple.

## 2. Arquivos do site

O mesmo script gera, na pasta `web/.well-known/`, os arquivos que provam ao Android e ao iOS que o domínio é do app.
O CD já faz isso no job **App Web**: o artefato `arah-app-web` (e o `arah-web.zip` da release) traz o site com a pasta
`.well-known`. O que falta é publicar esse conteúdo no domínio. Para gerar à mão:

```
cd frontend/arah.app
python3 tool/configure_app_links.py --host "$APP_LINK_HOST" \
  --android-sha256 "$APP_LINK_ANDROID_SHA256" --ios-team-id "$APP_LINK_IOS_TEAM_ID"
flutter build web
```

No servidor do site:

- servir `https://<domínio>/.well-known/assetlinks.json` e `https://<domínio>/.well-known/apple-app-site-association`
  com `Content-Type: application/json`, sem redirecionamento;
- devolver o `index.html` do app para os caminhos dos links (`/reset-password`, `/events/…`, `/orders/…`,
  `/alerts/…`, `/wallet/send`, `/stays/…` e os demais do app).

## 3. Conferir (no aparelho, depois de publicar)

- Android: `adb shell pm get-app-links com.arah.arah_app` mostra o domínio como `verified`.
- iOS: em Ajustes → Desenvolvedor → Universal Links → Diagnostics, colar um link do domínio.
- O app abre a tela certa: caminhos sem tela própria vão para a seção mais próxima (`/events/{id}` → Eventos,
  `/orders/{id}` → Mercado, `/alerts/{id}` → Alertas).
