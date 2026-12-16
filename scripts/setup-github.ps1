<#
.SYNOPSIS
  Configura no GitHub as aprovações da pipeline:
   - Environment "staging"     (deploy automático, apenas a partir de main)
   - Environment "production"  (revisores obrigatórios => aprovação manual)
   - Proteção do branch main   (PR com aprovação + checks obrigatórios)

.EXAMPLE
  ./scripts/setup-github.ps1 -Repo minha-org/loja -Reviewers alice,bob
#>
param(
    [Parameter(Mandatory)] [string] $Repo,          # owner/nome
    [Parameter(Mandatory)] [string[]] $Reviewers,   # utilizadores GitHub que aprovam produção
    [int] $RequiredPrApprovals = 1
)

$ErrorActionPreference = 'Stop'
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw "Instale o GitHub CLI (gh) e faça 'gh auth login'." }

function Invoke-GhJson([string] $Method, [string] $Path, $Body) {
    $json = $Body | ConvertTo-Json -Depth 10 -Compress
    $tmp = New-TemporaryFile
    try {
        [IO.File]::WriteAllText($tmp, $json, [Text.UTF8Encoding]::new($false))
        gh api --method $Method $Path --input $tmp | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "gh api $Method $Path falhou." }
    } finally { Remove-Item $tmp -ErrorAction SilentlyContinue }
}

$reviewerObjs = foreach ($r in $Reviewers) {
    $id = gh api "users/$r" --jq .id
    if ($LASTEXITCODE -ne 0) { throw "Utilizador '$r' não encontrado." }
    @{ type = 'User'; id = [int64]$id }
}

Write-Host "-> Environment staging"
Invoke-GhJson PUT "repos/$Repo/environments/staging" @{
    deployment_branch_policy = @{ protected_branches = $true; custom_branch_policies = $false }
}

Write-Host "-> Environment production (revisores: $($Reviewers -join ', '))"
Invoke-GhJson PUT "repos/$Repo/environments/production" @{
    reviewers                = @($reviewerObjs)
    prevent_self_review      = $false
    wait_timer               = 0
    deployment_branch_policy = @{ protected_branches = $true; custom_branch_policies = $false }
}

Write-Host "-> Proteção do branch main"
Invoke-GhJson PUT "repos/$Repo/branches/main/protection" @{
    required_status_checks = @{
        strict   = $true
        contexts = @(
            'Build, testes e Sonar',
            'Validar manifests K8s',
            'Docker (loja-catalog-api)',
            'Docker (loja-web)'
        )
    }
    enforce_admins                = $false
    required_pull_request_reviews = @{
        required_approving_review_count = $RequiredPrApprovals
        dismiss_stale_reviews           = $true
    }
    required_conversation_resolution = $true
    restrictions                  = $null
    allow_force_pushes            = $false
    allow_deletions               = $false
}

Write-Host "Concluído. Falta definir os secrets/variables (ver README)."
