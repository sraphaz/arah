#Requires -Version 5.1
<#
.SYNOPSIS
  Gera docs/INDEX.generated.md. Com -Check, só confere e falha se estiver desatualizado.
.DESCRIPTION
  A saída depende só dos documentos (sem data, ordem fixa em qualquer sistema): o
  mesmo conteúdo gera sempre o mesmo arquivo, e o CI pode comparar.
#>
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$Root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$Out = Join-Path $Root 'docs/INDEX.generated.md'

$lines = @(
    '# Índice gerado — docs',
    '',
    "> Gerado por ``scripts/agents/generate-docs-index.ps1``. Não editar manualmente.",
    "> Exclui stubs ``status: deprecated`` na raiz (ver ``_archive/``).",
    '',
    '| Documento | Owner | Updated |',
    '|-----------|-------|---------|'
)

$byPath = @{}
Get-ChildItem -Path (Join-Path $Root 'docs') -Recurse -Filter '*.md' |
    Where-Object { $_.FullName -notmatch 'INDEX\.generated' } |
    ForEach-Object { $byPath[$_.FullName.Substring($Root.Length + 1).Replace('\', '/')] = $_ }
[string[]]$paths = @($byPath.Keys)
[Array]::Sort($paths, [StringComparer]::Ordinal)

$count = 0
$paths | ForEach-Object {
        $rel = $_
        $file = $byPath[$rel]
        $rawHead = (Get-Content -LiteralPath $file.FullName -TotalCount 20 -Encoding UTF8) -join "`n"
        if ($rawHead -match '(?m)^status:\s*deprecated\s*$') { return }

        $title = $file.BaseName
        $owner = '-'
        $updated = '-'
        if ($rawHead -match '(?m)^title:\s*(.+)$') { $title = $Matches[1].Trim().Trim('"') }
        if ($rawHead -match '(?m)^owner:\s*(.+)$') { $owner = $Matches[1].Trim() }
        if ($rawHead -match '(?m)^updated:\s*(.+)$') { $updated = $Matches[1].Trim() }
        $lines += "| [$title]($rel) | $owner | $updated |"
        $count++
    }

$text = ($lines -join "`n") + "`n"
if ($Check) {
    $current = if (Test-Path $Out) { [IO.File]::ReadAllText($Out).Replace("`r`n", "`n") } else { '' }
    if ($current -cne $text) {
        Write-Host '::error file=docs/INDEX.generated.md::Índice de docs desatualizado. Rode ./scripts/agents/arah-agents.ps1 doc-index e faça commit do resultado.'
        exit 1
    }
    Write-Host "Índice em dia ($count documentos)"
    exit 0
}
[IO.File]::WriteAllText($Out, $text, [Text.UTF8Encoding]::new($false))
Write-Host "Wrote $Out ($count entries)"
