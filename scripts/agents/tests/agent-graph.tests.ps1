#Requires -Version 5.1
<#
.SYNOPSIS
  Testes do tooling do Agent Graph (yaml-lite, choreography-parser, craft-review).
.DESCRIPTION
  Sem dependência de Pester: asserts simples, exit 1 no primeiro grupo com falha.
  Fecha a lacuna de "tooling sem teste" apontada pela própria skill craft-review.
.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File scripts/agents/tests/agent-graph.tests.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$agentsDir = Split-Path -Parent $here
. (Join-Path $agentsDir 'yaml-lite.ps1')
. (Join-Path $agentsDir 'choreography-parser.ps1')

$script:pass = 0
$script:fail = 0

function Assert-Equal {
    param($Expected, $Actual, [string]$Name)
    $e = ($Expected | Out-String).Trim()
    $a = ($Actual | Out-String).Trim()
    if ($e -eq $a) { $script:pass++; Write-Host "  [ok] $Name" }
    else { $script:fail++; Write-Host "  [FAIL] $Name`n     esperado: $e`n     obtido:   $a" }
}

function Assert-True {
    param([bool]$Condition, [string]$Name)
    if ($Condition) { $script:pass++; Write-Host "  [ok] $Name" }
    else { $script:fail++; Write-Host "  [FAIL] $Name" }
}

Write-Host 'yaml-lite'
$yaml = @"
id: sample-agent
skills:
  - run-tests
  - open-pr
scope:
  paths:
    - backend/**
    - docs/**
"@
Assert-Equal 'sample-agent' (Get-ScalarField -Raw $yaml -Field 'id') 'Get-ScalarField lê escalar top-level'
Assert-Equal $null (Get-ScalarField -Raw $yaml -Field 'missing') 'Get-ScalarField retorna null se ausente'
Assert-Equal @('run-tests', 'open-pr') (Get-ListUnderKey -Raw $yaml -Key 'skills' -Indent 0) 'Get-ListUnderKey nível 0'
Assert-Equal @('backend/**', 'docs/**') (Get-ListUnderKey -Raw $yaml -Key 'paths' -Indent 2) 'Get-ListUnderKey aninhado (indent 2)'
Assert-Equal @() (Get-ListUnderKey -Raw $yaml -Key 'nope' -Indent 0) 'Get-ListUnderKey vazio se chave ausente'

Write-Host 'choreography-parser'
$choreo = @"
rules:
  - id: sample-rule
    when: on_change
    paths:
      - backend/**
    agents:
      - id: backend
        type: operational
        autonomy: [invoke_skill]
        skills: [run-tests, craft-review]
  - id: no-paths-rule
    agents:
      - id: qa
"@
$rules = @(Parse-ChoreographyRules -Raw $choreo)
Assert-Equal 2 $rules.Count 'regra sem paths é mantida (validador flagra depois)'
Assert-Equal 'sample-rule' $rules[0].id 'id da regra'
Assert-Equal @('backend/**') $rules[0].paths 'paths da regra'
Assert-Equal 'backend' @($rules[0].agents)[0].id 'agente da regra'
Assert-Equal @('run-tests', 'craft-review') @($rules[0].agents)[0].skills 'skills inline da regra'
Assert-Equal 'no-paths-rule' $rules[1].id 'regra sem paths presente'
Assert-Equal 0 @($rules[1].paths).Count 'regra sem paths tem paths vazio'

Write-Host 'craft-review-check (detecção de arquivo)'
. (Join-Path $agentsDir 'craft-review-check.ps1')
if (Get-Command Test-IsCodeFile -ErrorAction SilentlyContinue) {
    Assert-True (Test-IsCodeFile 'scripts/agents/export-agent-graph.ps1') '.ps1 conta como código'
    Assert-True (Test-IsCodeFile 'scripts/agents/agent-graph-mcp.mjs') '.mjs conta como código'
    Assert-True (-not (Test-IsCodeFile 'docs/ops/AGENT_GRAPH.md')) '.md não conta como código'
    Assert-True (Test-IsTestFile 'scripts/agents/tests/agent-graph.tests.ps1') '*.tests.ps1 conta como teste'
} else {
    Write-Host '  [skip] Test-IsCodeFile não exposto (craft-review-check executa direto)'
}

Write-Host 'next-phase eligibility (TI track)'
. (Join-Path $agentsDir 'Get-PhaseQueue.ps1')
Assert-True (Test-PhaseQueueItemEligibleForNextPhase -Item @{ id = 'FASE55'; kind = $null }) 'FASE55 elegível'
Assert-True (-not (Test-PhaseQueueItemEligibleForNextPhase -Item @{ id = 'TI-0'; kind = 'track' })) 'TI-0 track não elegível'
Assert-True (-not (Test-PhaseQueueItemEligibleForNextPhase -Item @{ id = 'TI-1' })) 'TI-1 por id não elegível'
Assert-True (-not (Test-PhaseQueueItemEligibleForNextPhase -Item @{ id = 'dod-retrofit'; kind = 'maintenance' })) 'maintenance não elegível'
Assert-True (-not (Test-PhaseQueueItemEligibleForNextPhase -Item @{ id = 'doc-deflation-wave2' })) 'doc-* não elegível'

Write-Host 'coreografia sem regra (#706)'
$tmpRoute = Join-Path ([IO.Path]::GetTempPath()) ("arah-route-" + [guid]::NewGuid().ToString('N') + '.json')
try {
    '{"agent":"flutter","co_agents":["spec-steward"]}' | Set-Content $tmpRoute
    $choreoOut = & (Join-Path $agentsDir 'choreograph-agents.ps1') -RouteFile $tmpRoute -Trigger 'issues:opened' -Json | Out-String | ConvertFrom-Json
    Assert-Equal @('flutter', 'spec-steward') @($choreoOut.operational) 'agente principal e co-agente não são colados'
} finally { Remove-Item $tmpRoute -ErrorAction SilentlyContinue }

Write-Host 'address-bot-review: sem dados não existe pronto'
$global:fakeGh = @{ fail = $false; checks = '[]'; threads = '[]' }
function global:gh {
    $line = $args -join ' '
    $global:LASTEXITCODE = 0
    if ($global:fakeGh.fail) { $global:LASTEXITCODE = 4; return }
    if ($line -like 'repo view*') { return 'dono/repo' }
    if ($line -like 'pr view*') { return '{"title":"t","state":"OPEN","statusCheckRollup":' + $global:fakeGh.checks + '}' }
    if ($line -like 'api graphql*') { return '{"data":{"repository":{"pullRequest":{"reviewThreads":{"nodes":' + $global:fakeGh.threads + '}}}}}' }
    return '[]'
}
function Get-AuditReady {
    param([string]$Checks = '[]', [string]$Threads = '[]', [switch]$Fail)
    $global:fakeGh = @{ fail = [bool]$Fail; checks = $Checks; threads = $Threads }
    try { return (& (Join-Path $agentsDir 'address-bot-review.ps1') -PrNumber 1 -Json | Out-String | ConvertFrom-Json).ready }
    catch { return 'erro' }
}
$done = (@('build-test', 'Flutter app', 'Flutter Playwright smoke', 'gates') |
    ForEach-Object { '{"name":"' + $_ + '","status":"COMPLETED","conclusion":"SUCCESS"}' }) -join ','
try {
    Assert-Equal 'True' (Get-AuditReady -Checks "[$done]") 'CI verde e sem threads: pronto'
    Assert-Equal 'erro' (Get-AuditReady -Fail) 'gh sem credencial: erro, não pronto'
    Assert-Equal 'False' (Get-AuditReady) 'nenhum check: não pronto'
    Assert-Equal 'False' (Get-AuditReady -Checks '[{"name":"gates","status":"COMPLETED","conclusion":"SUCCESS"}]') 'CI que ainda não apareceu na lista: não pronto'
    Assert-Equal 'False' (Get-AuditReady -Checks "[$done,{`"name`":`"flutter`",`"status`":`"IN_PROGRESS`",`"conclusion`":`"`"}]") 'check rodando: não pronto'
    Assert-Equal 'False' (Get-AuditReady -Checks "[$done,{`"name`":`"harness`",`"status`":`"COMPLETED`",`"conclusion`":`"FAILURE`"}]") 'check vermelho: não pronto'
    Assert-Equal 'False' (Get-AuditReady -Checks "[$done]" -Threads '[{"isResolved":false,"comments":{"nodes":[{"author":{"login":"coderabbitai"},"body":"Bug aqui","path":"a.cs","url":"u"}]}}]') 'thread aberta: não pronto'
} finally { Remove-Item function:global:gh -ErrorAction SilentlyContinue }

Write-Host ''
Write-Host "Resultado: $pass ok, $fail falha(s)"
if ($fail -gt 0) { exit 1 }
exit 0
