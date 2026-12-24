#Requires -Version 5.1
<#
.SYNOPSIS
  Procura segredos nos commits do PR com o gitleaks.
.DESCRIPTION
  Varre commit a commit, não só o diff final: segredo que entrou e saiu no mesmo
  PR continua no histórico. Falha também quando a varredura não pôde rodar.
  Valor fictício de teste: use texto que não pareça chave ou marque a linha com
  "gitleaks:allow".
.EXAMPLE
  ./secrets-scan.ps1 -BaseRef origin/main
#>
param(
    [string]$BaseRef = 'origin/main',
    [string]$RepoPath = (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent)
)

$ErrorActionPreference = 'Stop'

if (-not (Get-Command gitleaks -ErrorAction SilentlyContinue)) {
    throw 'gitleaks não encontrado: a varredura de segredos não rodou (https://github.com/gitleaks/gitleaks#installing)'
}

git -C $RepoPath rev-parse --verify --quiet "$BaseRef^{commit}" | Out-Null
if ($LASTEXITCODE -ne 0) { throw "base '$BaseRef' não existe neste clone: a varredura de segredos não rodou" }

gitleaks git "--log-opts=$BaseRef..HEAD" --redact --no-banner -v $RepoPath | Out-Host
if ($LASTEXITCODE -ne 0) { throw "gitleaks apontou possível segredo ou falhou (exit $LASTEXITCODE)" }
