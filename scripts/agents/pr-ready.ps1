#Requires -Version 5.1
<#
.SYNOPSIS
  Verifica se PR está pronto para merge (CI + threads de review bots).
#>
param(
    [Parameter(Mandatory)]
    [int]$PrNumber,
    [switch]$Json
)

$ErrorActionPreference = 'Stop'
$ScriptDir = $PSScriptRoot

$audit = & (Join-Path $ScriptDir 'address-bot-review.ps1') -PrNumber $PrNumber -Json | Out-String | ConvertFrom-Json

$gatesOk = $true
try {
    $global:LASTEXITCODE = 0
    & (Join-Path $ScriptDir 'run-gates.ps1') -Gate qa 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { $gatesOk = $false }
} catch {
    $gatesOk = $false
}

$ready = [bool]$audit.ready -and $gatesOk
$result = [ordered]@{
    pr              = $PrNumber
    ci_ready        = $audit.ci_ready
    bot_comments    = $audit.bot_comments
    ignored_signal  = $audit.ignored_signal
    bots_pending    = $audit.bots_pending
    gates_local     = $gatesOk
    ready_for_merge = $ready
    recommendation  = if ($ready) {
        'CI verde e sem thread de bot aberta; confira o corpo das revisões antes do merge.'
    } elseif ($audit.bots_pending) {
        'Resolver threads inline de bots de review (CodeRabbit/Bugbot/…) antes do merge.'
    } elseif (-not $audit.ci_ready) {
        $audit.message
    } else {
        'Corrigir os gates locais (run-gates.ps1 -Gate qa) antes do merge.'
    }
}

if ($Json) { $result | ConvertTo-Json -Depth 4 } else { $result | ConvertTo-Json -Depth 4 }
if (-not $ready) { exit 1 }
exit 0
