#Requires -Version 5.1
<#
.SYNOPSIS
  Gate leve de regressão de IA do app Flutter (APP-DS-13).
.DESCRIPTION
  Verifica contratos estruturais do shell alinhados ao ADR-021 / ADR-026 / UI kit:
  - MainShell com aba Meu Território (ADR-026; não Notificações na 4ª posição)
  - Botão central abre a folha de intenção (Criar)
  - ArahTopBar presente e ações de chat/notificações
  - Hub Serviços e JourneyShell existem
  - Primária premium floresta (canopy) ativa
  Falha o PR se algum contrato quebrar.
.EXAMPLE
  ./design-ia-gate-check.ps1
#>
param(
    [string]$AppRoot = 'frontend/arah.app'
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$failures = @()

function Assert-FileMatches {
    param(
        [string]$RelPath,
        [string]$Pattern,
        [string]$Hint
    )
    $full = Join-Path $Root $RelPath
    if (-not (Test-Path $full)) {
        $script:failures += "ausente: $RelPath ($Hint)"
        return
    }
    $text = Get-Content -Raw -LiteralPath $full
    if ($text -notmatch $Pattern) {
        $script:failures += "${RelPath}: esperado /$Pattern/ — $Hint"
    }
}

# 4ª aba do shell: IndexedStack alimentado por _buildScreens com MyTerritoryScreen (ADR-026)
Assert-FileMatches `
    -RelPath "$AppRoot/lib/features/home/presentation/screens/main_shell_screen.dart" `
    -Pattern '(?s)IndexedStack\([\s\S]*?children:\s*_buildScreens\(\)' `
    -Hint 'MainShell deve usar IndexedStack com _buildScreens()'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/features/home/presentation/screens/main_shell_screen.dart" `
    -Pattern '(?s)_buildScreens\(\)[\s\S]*?const\s+MyTerritoryScreen\(\)' `
    -Hint 'MyTerritoryScreen deve estar em _buildScreens (ADR-026)'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/features/home/presentation/screens/main_shell_screen.dart" `
    -Pattern '(?s)bottomNavigationBar:\s*_MainShellBottomNav\([\s\S]*?post:\s*l10n\.navCreate[\s\S]*?services:\s*l10n\.navTerritory' `
    -Hint 'bottom-nav canônica Criar/Território (ADR-026)'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/features/home/presentation/screens/main_shell_screen.dart" `
    -Pattern 'showCreateIntentSheet\(' `
    -Hint 'botão central abre a folha de intenção (ADR-026)'

# Diretório completo continua acessível em /services (ADR-026)
Assert-FileMatches `
    -RelPath "$AppRoot/lib/app_router.dart" `
    -Pattern "path:\s*'/services'[\s\S]*?ServicesHubScreen\(\)" `
    -Hint 'rota /services com o diretório completo'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/features/home/presentation/screens/main_shell_screen.dart" `
    -Pattern '(?m)^\s*const\s+ArahTopBar\(\),?\s*$' `
    -Hint 'ArahTopBar instanciada no body do MainShell'

# TopBar: ações ligadas a rotas (não só strings soltas em comentários)
Assert-FileMatches `
    -RelPath "$AppRoot/lib/core/widgets/arah_top_bar.dart" `
    -Pattern "context\.push\(\s*'/notifications'\s*\)" `
    -Hint 'TopBar deve navegar para /notifications'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/core/widgets/arah_top_bar.dart" `
    -Pattern "context\.push\(\s*'/chat'\s*\)" `
    -Hint 'TopBar deve navegar para /chat'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/features/services/presentation/screens/services_hub_screen.dart" `
    -Pattern '(?m)^\s*class\s+ServicesHubScreen\b' `
    -Hint 'ServicesHubScreen deve existir'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/features/services/presentation/screens/services_hub_screen.dart" `
    -Pattern '\b(statusLive|statusSoon)\b' `
    -Hint 'Hub Serviços com selos live/soon'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/core/widgets/arah_journey_shell.dart" `
    -Pattern '(?m)^\s*class\s+ArahJourneyShell\s+extends\b' `
    -Hint 'ArahJourneyShell deve ser uma classe Widget'

# Primária ativa = canopy (não só menção em comentário)
Assert-FileMatches `
    -RelPath "$AppRoot/lib/core/theme/arah_tokens.g.dart" `
    -Pattern '(?m)^\s*static\s+const\s+Color\s+canopy\s*=\s*Color\(0xFFA6D6B9\)' `
    -Hint 'token canopy gerado de design-system/tokens/app.tokens.json'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/core/theme/app_design_tokens.dart" `
    -Pattern '(?m)^\s*static\s+const\s+Color\s+primary\s*=\s*ArahColors\.canopy\s*;' `
    -Hint 'primária premium floresta (canopy) como Color primary ativa'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/core/theme/arah_motion.dart" `
    -Pattern '(?m)^\s*static\s+const\s+Curve\s+emphasized\s*=\s*Cubic\(0\.16,\s*1\.0,\s*0\.3,\s*1\.0\)[ \t]*;[ \t]*$' `
    -Hint 'easing canônico cubic-bezier(0.16,1,0.3,1)'

Assert-FileMatches `
    -RelPath "$AppRoot/lib/core/theme/arah_motion.dart" `
    -Pattern '(?m)^\s*static\s+const\s+double\s+pressScale\s*=\s*0\.975[ \t]*;[ \t]*$' `
    -Hint 'press scale 0.975 do UI kit'

if ($failures.Count -gt 0) {
    Write-Warning "design-ia-gate-check: $($failures.Count) falha(s) de contrato de IA:"
    $failures | ForEach-Object { Write-Warning "  $_" }
    Write-Error 'design-ia-gate-check FALHOU — shell/IA divergiu do ADR-021/ADR-026'
    exit 1
}

Write-Output 'design-ia-gate-check — OK (contratos de IA do app Flutter)'
exit 0
