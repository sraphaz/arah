# Desenvolvimento

## Guia para Desenvolvedores

### Quick start (app + stack local)

Para subir API, BFF, seeds e app Flutter em poucos passos:

- **Stack**: na raiz do repositório, execute `.\scripts\run-local-stack.ps1` (PowerShell). O script sobe API (Docker), BFF e aplica os seeds Camburi e Boiçucanga. Use `-ResetDatabase` para recriar o banco.
- **App**: em outro terminal, `cd frontend/Arah.app` e `flutter run`.

O que está no app hoje: **[STATUS_FASES.md](./STATUS_FASES.md)**; funcionalidades por camada: **[FEATURE_MATRIX_API_BFF_APP.md](./FEATURE_MATRIX_API_BFF_APP.md)**.

### Configuração Inicial

1. Clone o repositório
2. Instale dependências:
   ```bash
   dotnet restore
   npm install
   ```

### Estrutura do Projeto

```
backend/
  ├── Arah.Api/          # Controllers e endpoints
  ├── Arah.Application/  # Application services
  ├── Arah.Domain/       # Domain models
  ├── Arah.Infrastructure/ # Database e externos
  └── Arah.Tests/        # Testes

frontend/
  ├── wiki/                  # Documentação interativa
  ├── devportal/             # Portal de desenvolvimento
  └── ...                    # Aplicação principal
```

### Build e Testes

```bash
# Build
dotnet build Arah.sln

# Testes
dotnet test backend/Arah.Tests/Arah.Tests.csproj

# Wiki local
cd frontend/wiki
npm run dev
```

### Padrões de Código

- Usar `Result<T>` para operações que podem falhar
- Validações via FluentValidation
- Repositórios para acesso a dados
- Serviços para lógica de negócio

### Contribuindo

Veja [CONTRIBUTING.md](../CONTRIBUTING.md) para detalhes sobre PRs e commits.
