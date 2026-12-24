#Requires -Version 5.1
<#
.SYNOPSIS
  Procura segredos nos commits do PR com o gitleaks.
.DESCRIPTION
  Varre commit a commit, não só o diff final: segredo que entrou e saiu no mesmo
  PR continua no histórico. Inclui o que foi escrito ao resolver um merge
  (--remerge-diff, git 2.35+). Falha também quando a varredura não pôde rodar.

  O PR não pode se dar uma exceção: "gitleaks:allow" é ignorado, e
  .gitleaks.toml e .gitleaksignore valem na versão da base. Para valor fictício
  de teste, use texto que não pareça chave.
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

$policy = Join-Path ([IO.Path]::GetTempPath()) ("arah-gitleaks-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $policy | Out-Null
try {
    # Regras e exceções vêm da base; sem arquivo lá, valem as regras padrão e nenhuma exceção.
    foreach ($file in @(@{ name = '.gitleaks.toml'; default = "[extend]`nuseDefault = true" }, @{ name = '.gitleaksignore'; default = '' })) {
        $content = $file.default
        if (git -C $RepoPath ls-tree --name-only $BaseRef -- $file.name) {
            $content = (git -C $RepoPath show "${BaseRef}:$($file.name)") -join "`n"
            if ($LASTEXITCODE -ne 0) { throw "não foi possível ler $($file.name) da base: a varredura de segredos não rodou" }
        }
        [IO.File]::WriteAllText((Join-Path $policy $file.name), "$content`n", [Text.UTF8Encoding]::new($false))
    }

    # O alvo é o diretório .git: assim o gitleaks não acha o .gitleaksignore do PR.
    $gitDir = git -C $RepoPath rev-parse --absolute-git-dir
    Push-Location $policy
    try {
        gitleaks git "--log-opts=--remerge-diff $BaseRef..HEAD" --ignore-gitleaks-allow `
            --config (Join-Path $policy '.gitleaks.toml') --gitleaks-ignore-path (Join-Path $policy '.gitleaksignore') `
            --redact --no-banner -v $gitDir | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "gitleaks apontou possível segredo ou falhou (exit $LASTEXITCODE)" }
    } finally { Pop-Location }
} finally {
    Remove-Item -Recurse -Force $policy -ErrorAction SilentlyContinue
}
