#Requires -Version 5.1
<#
.SYNOPSIS
  FR skills-visionary#305: pack Plan Agent release artifacts only (exe + sidecars).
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
$verHelper = Join-Path $RepoRoot 'launcher\Get-LauncherReleaseVersion.ps1'
if (-not (Test-Path -LiteralPath $proj)) { throw "missing $proj" }
if (-not (Test-Path -LiteralPath $agents)) { throw "missing AGENTS.md" }

$trimmed = $Version.Trim()
$msiVersion = ''
if ($trimmed -match '^plan-v(\d+\.\d+\.\d+)$') {
    $msiVersion = $Matches[1]
} elseif ($trimmed -match '^v?(\d+\.\d+\.\d+)$') {
    $msiVersion = $Matches[1]
}
if (-not $msiVersion) {
    throw "VERSION '$Version' is not plan-vX.Y.Z or X.Y.Z for Plan Agent pack"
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
$sidecarName = 'PlanAgent.exe.sha256'
$sidecar = Join-Path $stage $sidecarName
"$hash  PlanAgent.exe" | Set-Content -Path $sidecar -Encoding ascii -NoNewline
Add-Content -Path $sidecar -Value ''
$sidecarHash = ((Get-Content -LiteralPath $sidecar -Raw) -split '\s+')[0]
if ($sidecarHash -ne (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()) {
    throw 'PlanAgent.exe SHA-256 sidecar verification failed'
}

Copy-Item -LiteralPath $agents -Destination (Join-Path $stage 'plan-agent-AGENTS.md') -Force

$forbidden = @('jeeves-', 'bob-', 'airc-', 'JeevesAgent', '.msi', 'PriorityAgent')
Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object {
    foreach ($needle in $forbidden) {
        if ($_.Name -like "*$needle*") {
            throw "skills-visionary pack must not emit $($_.Name) (FR #305)"
        }
    }
}

foreach ($name in @('PlanAgent.exe', 'PlanAgent.exe.sha256', 'plan-agent-AGENTS.md')) {
    Copy-Item -LiteralPath (Join-Path $stage $name) -Destination (Join-Path $OutDir $name) -Force
}

$commit = ''
try {
    $commit = (git -C $RepoRoot rev-parse HEAD).Trim()
} catch {
    $commit = 'unknown'
}
$manifest = @{
    repo          = 'SimonBarnett/skills-visionary'
    tag           = "plan-v$msiVersion"
    source_commit = $commit
    exe_sha256    = $hash
    pack_time_utc = [DateTime]::UtcNow.ToString('o')
}
$manifestPath = Join-Path $OutDir 'PlanAgent.MANIFEST.json'
$manifest | ConvertTo-Json -Compress | Set-Content -LiteralPath $manifestPath -Encoding utf8

Write-Host "INFO Plan Agent release pack at $OutDir (plan-v$msiVersion)"