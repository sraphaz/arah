#Requires -Version 5.1
<#
.SYNOPSIS
  Prova que o harness e a varredura de segredos ficam vermelhos quando devem.
.DESCRIPTION
  Sem Pester e sem .NET: monta um repositório temporário e troca o "dotnet" por
  uma função falsa. A parte de segredos precisa do gitleaks e avisa se ele faltar.
#>
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) -Parent
$script:pass = 0
$script:fail = 0

function Assert-True {
    param([bool]$Condition, [string]$Name)
    if ($Condition) { $script:pass++; Write-Host "  [ok] $Name" }
    else { $script:fail++; Write-Host "  [FAIL] $Name" }
}

$tmp = Join-Path ([IO.Path]::GetTempPath()) ("arah-harness-" + [guid]::NewGuid().ToString('N'))
$global:fakeDotnetCalls = @()
$global:fakeDotnetOutput = ''
$global:fakeDotnetExit = 0
function global:dotnet {
    $global:fakeDotnetCalls += , @($args)
    $global:LASTEXITCODE = $global:fakeDotnetExit
    $global:fakeDotnetOutput
}

function Invoke-TestHarness {
    param([string[]]$Commands = @(), [string[]]$Scripts = @())
    $lines = @('id: SPEC-TESTE', 'version: "1.0.0"', 'status: active', 'harness:')
    if ($Scripts.Count) { $lines += '  scripts:'; $lines += ($Scripts | ForEach-Object { "    - $_" }) }
    if ($Commands.Count) { $lines += '  commands:'; $lines += ($Commands | ForEach-Object { "    - $_" }) }
    Set-Content -Path (Join-Path $tmp 'docs/specs/teste.spec.yaml') -Value $lines -Encoding UTF8
    $global:fakeDotnetCalls = @()
    & (Join-Path $tmp 'scripts/harness/run-harness.ps1') -Json | Out-Null
    return (Get-Content (Join-Path $tmp 'harness-report.json') -Raw | ConvertFrom-Json)
}

$passed = 'Passed!  - Failed:     0, Passed:     3, Skipped:     0, Total:     3, Duration: 1 s - T.dll (net8.0)'
$allSkipped = 'Skipped! - Failed:     0, Passed:     0, Skipped:     2, Total:     2, Duration: 1 s - T.dll (net8.0)'
$noMatch = 'No test matches the given testcase filter `X` in T.dll'

try {
    foreach ($d in 'docs/specs', 'scripts/harness', 'scripts/agents') {
        New-Item -ItemType Directory -Force -Path (Join-Path $tmp $d) | Out-Null
    }
    Copy-Item (Join-Path $repoRoot 'scripts/harness/run-harness.ps1') (Join-Path $tmp 'scripts/harness')
    foreach ($stub in 'scripts/harness/validate-specs.ps1', 'scripts/harness/validate-agent-graph.ps1',
        'scripts/harness/stop-arah-local-processes.ps1', 'scripts/agents/validate-manifests.ps1', 'scripts/agents/ok.ps1') {
        Set-Content (Join-Path $tmp $stub) 'exit 0'
    }
    Set-Content (Join-Path $tmp 'scripts/agents/quebra.ps1') 'exit 3'

    Write-Host 'dotnet test'
    $global:fakeDotnetOutput = $passed
    $quoted = '"dotnet test a/T.csproj --configuration Release --filter \"FullyQualifiedName~A|FullyQualifiedName~B\""'
    $r = Invoke-TestHarness -Commands $quoted
    Assert-True $r.ok 'teste que passou deixa o harness verde'
    Assert-True ($global:fakeDotnetCalls[0][-1] -eq 'FullyQualifiedName~A|FullyQualifiedName~B') 'aspas escapadas do YAML não chegam ao filtro'

    $global:fakeDotnetOutput = $noMatch
    Assert-True (-not (Invoke-TestHarness -Commands $quoted).ok) 'filtro sem teste nenhum falha'
    $global:fakeDotnetOutput = $allSkipped
    Assert-True (-not (Invoke-TestHarness -Commands $quoted).ok) 'tudo ignorado falha'
    $global:fakeDotnetOutput = $passed
    $global:fakeDotnetExit = 1
    Assert-True (-not (Invoke-TestHarness -Commands $quoted).ok) 'dotnet com erro falha'
    $global:fakeDotnetExit = 0

    Write-Host 'sem trabalho repetido'
    $r = Invoke-TestHarness -Commands @('"dotnet test a/T.csproj --configuration Release --filter N~A"',
        '"dotnet test a/T.csproj --configuration Release --filter N~A"', '"dotnet test a/T.csproj --configuration Release --filter N~B"')
    Assert-True ($r.ok -and $global:fakeDotnetCalls.Count -eq 2) 'comando igual roda uma vez só'
    Assert-True ($global:fakeDotnetCalls[0] -notcontains '--no-build' -and $global:fakeDotnetCalls[1] -contains '--no-build') 'projeto já compilado não recompila'
    $global:fakeDotnetOutput = $noMatch
    $r = Invoke-TestHarness -Commands @($quoted, $quoted)
    Assert-True (@($r.steps | Where-Object { -not $_.ok }).Count -eq 2) 'falha guardada continua falha na segunda spec'

    Write-Host 'scripts'
    Assert-True (Invoke-TestHarness -Scripts 'scripts/agents/ok.ps1').ok 'script com saída 0 passa'
    Assert-True (-not (Invoke-TestHarness -Scripts 'scripts/agents/quebra.ps1').ok) 'script com saída 3 falha'
    if (-not ($env:OS -eq 'Windows_NT')) {
        $sh = Join-Path $tmp 'scripts/harness/quebra.sh'
        Set-Content $sh "#!/usr/bin/env bash`nexit 1"
        chmod +x $sh
        Assert-True (-not (Invoke-TestHarness -Commands '"scripts/harness/quebra.sh"').ok) '.sh com erro falha'
    }

    Write-Host 'segredos'
    $scan = Join-Path $repoRoot 'scripts/agents/secrets-scan.ps1'
    if (Get-Command gitleaks -ErrorAction SilentlyContinue) {
        $repo = Join-Path $tmp 'repo'
        git init -q $repo
        git -C $repo config user.email 'teste@example.invalid'
        git -C $repo config user.name 'teste'
        git -C $repo commit -q --allow-empty -m base
        git -C $repo branch base
        Set-Content (Join-Path $repo 'a.txt') 'texto comum'
        git -C $repo add . ; git -C $repo commit -q -m limpo
        $ok = $true
        try { & $scan -BaseRef base -RepoPath $repo } catch { $ok = $false }
        Assert-True $ok 'commit limpo passa'
        # Montado em pedaços e sorteado aqui para não existir chave no repositório.
        $chars = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789'.ToCharArray()
        $fake = 'gh' + 'p_' + (-join (1..36 | ForEach-Object { $chars | Get-Random }))
        Set-Content (Join-Path $repo 'b.txt') "token: $fake"
        git -C $repo add . ; git -C $repo commit -q -m 'com chave'
        git -C $repo rm -q b.txt ; git -C $repo commit -q -m 'chave removida'
        $ok = $true
        try { & $scan -BaseRef base -RepoPath $repo } catch { $ok = $false }
        Assert-True (-not $ok) 'chave que entrou e saiu no mesmo PR falha'
        $ok = $true
        try { & $scan -BaseRef 'nao-existe' -RepoPath $repo } catch { $ok = $false }
        Assert-True (-not $ok) 'base inexistente falha em vez de passar'
    } else {
        Write-Warning 'gitleaks ausente: testes de segredos não rodaram'
        if ($env:CI) { Assert-True $false 'gitleaks precisa estar instalado no CI' }
    }
} finally {
    Remove-Item function:global:dotnet -ErrorAction SilentlyContinue
    Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
}

Write-Host "Resultado: $script:pass ok, $script:fail falha(s)"
if ($script:fail -gt 0) { exit 1 }
exit 0
