# Autenticação e Cadastro - API Arah

**Parte de**: [API Arah - Lógica de Negócio e Usabilidade](./60_API_LÓGICA_NEGÓCIO_INDEX.md)  
**Versão**: 2.0  
**Data**: 2025-01-20  
**Atualizado**: 2026-12-05

---

## 🔐 Autenticação e Cadastro

### Login Social (`POST /api/v1/auth/social`)

**Descrição**: Autentica ou cadastra um usuário via login social.

**Como usar**:
- Envie Provider (ex: "google", "facebook"), ExternalId, DisplayName
- Forneça CPF (formato: "123.456.789-00" ou "12345678900") OU ForeignDocument
- Campos opcionais: Email, PhoneNumber, Address

**Regras de negócio**:
- Se o usuário já existir (mesmo Provider + ExternalId), retorna token existente
- Se não existir, cria novo usuário e retorna token
- CPF e ForeignDocument são mutuamente exclusivos (não pode enviar ambos)
- CPF aceita formatação (pontos e hífen) ou apenas dígitos
- O token JWT retornado deve ser incluído em todas as requisições subsequentes no header `Authorization: Bearer {token}`

**Rate Limiting**:
- **Limite**: 5 requisições por minuto por IP/usuário
- **Resposta quando excedido**: `429 Too Many Requests` com header `Retry-After`

**Resposta**:
- **200 OK**: Token JWT e dados do usuário
- **400 Bad Request**: Validação falhou (campos obrigatórios ausentes, CPF inválido, etc.)
- **429 Too Many Requests**: Rate limit excedido

### Cadastro e login por e-mail

- `POST /api/v1/auth/check-email` — diz se o e-mail já tem conta (o app escolhe entre entrar e criar conta).
- `POST /api/v1/auth/signup` — cria conta com nome, e-mail, senha e CPF (ou documento estrangeiro).
- `POST /api/v1/auth/login` — entra com e-mail e senha.
- Mesmo limite de 5 requisições por minuto.

### Sessões (`POST /api/v1/auth/refresh`)

- Login e cadastro devolvem um token de acesso curto e um **refresh token**.
- Os refresh tokens ficam no banco (tabela `refresh_tokens`) e valem entre instâncias da API.
- Cada refresh token é de uso único: renovar troca o par. Um token revogado, expirado ou de conta excluída retorna **401**.
- Spec: [F05-sessoes-persistentes](../specs/features/F05-sessoes-persistentes.spec.yaml)

### Recuperação de senha

- `POST /api/v1/auth/forgot-password` — sempre responde igual, exista ou não a conta (não revela cadastro). Se existir, envia por e-mail um **link assinado** (HMAC) com validade configurável.
- `POST /api/v1/auth/reset-password` — troca a senha com o link. O link é de **uso único**, e pedidos simultâneos da mesma pessoa são serializados por uma trava. Senha só com espaços é recusada.
- A troca encerra as sessões antigas.
- O link abre o app quando os App Links estão configurados no deploy ([F13-app-links](../specs/features/F13-app-links.spec.yaml)).
- Spec: [F13-recuperacao-senha](../specs/features/F13-recuperacao-senha.spec.yaml)

### Verificação em duas etapas

`POST /api/v1/auth/2fa/setup` · `2fa/confirm` · `2fa/verify` · `2fa/recover` · `2fa/disable`

---

## 📚 Documentação Relacionada

- **[Visão Geral](./60_00_API_VISAO_GERAL.md)** - Princípios fundamentais e segurança
- **[Territórios](./60_02_API_TERRITORIOS.md)** - Próximo passo após autenticação
- **DevPortal**: [Autenticação](../../frontend/devportal/) (seção de autenticação) - Exemplos práticos de código

---

**Voltar para**: [Índice da Documentação da API](./60_API_LÓGICA_NEGÓCIO_INDEX.md)

