#Requires -Version 5.1
<#
.SYNOPSIS
  FR plan-mcp#305: pack Plan Agent release artifacts only (exe + MSI + sidecars).
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = '',
    [Parameter(Mandatory)]
    [string]$OutDir,
    [Parameter(Mandatory)]
    [string]$Version
)
$ErrorActionPreference = 'Stop'
if (-not $RepoRoot) {
    $RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
}
$proj = Join-Path $RepoRoot 'launcher\PlanAgent.csproj'
$agents = Join-Path $RepoRoot 'AGENTS.md'
$msiScript = Join-Path $RepoRoot 'tools\build_plan_agent_msi.py'
$verHelper = Join-Path $RepoRoot 'launcher\Get-LauncherReleaseVersion.ps1'
if (-not (Test-Path -LiteralPath $proj)) { throw "missing $proj" }
if (-not (Test-Path -LiteralPath $agents)) { throw "missing AGENTS.md" }
if (-not (Test-Path -LiteralPath $msiScript)) { throw "missing $msiScript" }

$trim = $Version.Trim()
$msiVersion = $trim
if ($msiVersion -match '^plan-v(\d+\.\d+\.\d+)$') {
    $msiVersion = $Matches[1]
} elseif ($msiVersion -match '^v(\d+\.\d+\.\d+)$') {
    $msiVersion = $Matches[1]
} else {
    $msiVersion = $msiVersion.TrimStart('v', 'V')
}
if ($msiVersion -notmatch '^\d+\.\d+\.\d+$') {
    throw "VERSION '$Version' is not plan-vMAJOR.MINOR.PATCH for Plan Agent pack"
}

. $verHelper
$fileVer = Get-LauncherFileVersion -Version $msiVersion
$sha = ''
try { $sha = (git -C $RepoRoot rev-parse HEAD 2>$null).Trim() } catch { $sha = '' }
$info = Get-LauncherInformationalVersion -Version $msiVersion -Sha $sha

$stage = Join-Path $RepoRoot 'release-pack-staging'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$dotnet = if (Test-Path -LiteralPath 'D:\dotnet\dotnet.exe') { 'D:\dotnet\dotnet.exe' } else { 'dotnet' }
& $dotnet publish $proj --configuration Release --runtime win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:Version=$msiVersion -p:FileVersion=$fileVer -p:InformationalVersion=$info `
    --output $stage
if ($LASTEXITCODE -ne 0) { throw "dotnet publish exit $LASTEXITCODE" }

$exe = Join-Path $stage 'PlanAgent.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'PlanAgent.exe missing after publish' }

$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
$exeSidecarName = 'PlanAgent.exe.sha256'
$exeSidecar = Join-Path $stage $exeSidecarName
"$hash  PlanAgent.exe" | Set-Content -Path $exeSidecar -Encoding ascii -NoNewline
Add-Content -Path $exeSidecar -Value ''

Copy-Item -LiteralPath $agents -Destination (Join-Path $stage 'plan-agent-AGENTS.md') -Force

$msiPath = Join-Path $stage 'PlanAgent.msi'
$python = if (Get-Command python -ErrorAction SilentlyContinue) { 'python' } else { 'python3' }
& $python $msiScript $msiPath $exe
if ($LASTEXITCODE -ne 0) { throw "build_plan_agent_msi.py exit $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $msiPath -PathType Leaf)) { throw 'PlanAgent.msi missing after MSI build' }

$msiHash = (Get-FileHash -LiteralPath $msiPath -Algorithm SHA256).Hash.ToLowerInvariant()
$msiSidecarName = 'PlanAgent.msi.sha256'
$msiSidecar = Join-Path $stage $msiSidecarName
"$msiHash  PlanAgent.msi" | Set-Content -Path $msiSidecar -Encoding ascii -NoNewline
Add-Content -Path $msiSidecar -Value ''

$forbidden = @('jeeves-', 'bob-', 'airc-', 'JeevesAgent.exe', 'PriorityAgent', 'Invoke-BobiverseReleasePack.ps1')
Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object {
    foreach ($needle in $forbidden) {
        if ($_.Name -like "*$needle*") {
            throw "plan-mcp pack must not emit $($_.Name) (FR #305)"
        }
    }
}

foreach ($name in @(
    'PlanAgent.exe',
    'PlanAgent.exe.sha256',
    'PlanAgent.msi',
    'PlanAgent.msi.sha256',
    'plan-agent-AGENTS.md'
)) {
    Copy-Item -LiteralPath (Join-Path $stage $name) -Destination (Join-Path $OutDir $name) -Force
}

$commit = ''
try {
    $commit = (git -C $RepoRoot rev-parse HEAD).Trim()
} catch {
    $commit = 'unknown'
}
$manifest = @{
    repo          = 'SimonBarnett/plan-mcp'
    tag           = "plan-v$msiVersion"
    source_commit = $commit
    exe_sha256    = $hash
    msi_sha256    = $msiHash
    pack_time_utc = [DateTime]::UtcNow.ToString('o')
}
$manifestPath = Join-Path $OutDir 'PlanAgent.MANIFEST.json'
$manifest | ConvertTo-Json -Compress | Set-Content -LiteralPath $manifestPath -Encoding utf8

Write-Host "INFO Plan Agent release pack at $OutDir (plan-v$msiVersion)"