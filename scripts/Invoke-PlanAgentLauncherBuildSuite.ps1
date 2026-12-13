#Requires -Version 5.1
<#
.SYNOPSIS
  BUILD suite: publish PlanAgent.exe and run launcher acceptance tests.
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = ''
)
$ErrorActionPreference = 'Stop'
if (-not $RepoRoot) {
    $RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
}
$dotnet = if (Test-Path -LiteralPath 'D:\dotnet\dotnet.exe') { 'D:\dotnet\dotnet.exe' } else { 'dotnet' }
Push-Location $RepoRoot
try {
    . (Join-Path $RepoRoot 'launcher\Get-LauncherReleaseVersion.ps1')
    $v = Get-LauncherReleaseVersion -Tag '' -Fallback '1.0.0'
    $file = Get-LauncherFileVersion -Version $v
    $sha = ''
    try { $sha = (git -C $RepoRoot rev-parse HEAD 2>$null).Trim() } catch { $sha = '' }
    $info = Get-LauncherInformationalVersion -Version $v -Sha $sha

    & $dotnet publish launcher/PlanAgent.csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:Version=$v -p:FileVersion=$file -p:InformationalVersion=$info `
        -o launcher/out
    if ($LASTEXITCODE -ne 0) { throw "PlanAgent publish failed: $LASTEXITCODE" }

    & $dotnet restore launcher.Tests/PlanAgent.Tests.csproj
    if ($LASTEXITCODE -ne 0) { throw "PlanAgent.Tests restore failed: $LASTEXITCODE" }
    & $dotnet test launcher.Tests/PlanAgent.Tests.csproj -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw "PlanAgent.Tests failed: $LASTEXITCODE" }

    $exe = Join-Path $RepoRoot 'launcher/out/PlanAgent.exe'
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "missing $exe" }

    $ver = (& $exe --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw "--version exit $LASTEXITCODE" }
    if ($ver -notlike "$v*") { throw "version '$ver' does not start with '$v'" }

    $planRoot = Join-Path $RepoRoot 'plan-agent'
    & $exe --root $planRoot --smoke
    if ($LASTEXITCODE -ne 0) { throw "--smoke exit $LASTEXITCODE" }

    $help = & $exe --help | Out-String
    foreach ($opt in @('--version', '--smoke', '--dry-run', '--root', '--help')) {
        if ($help -notmatch [regex]::Escape($opt)) { throw "Help does not list $opt" }
    }
    foreach ($option in @('--airc', '--no-airc', '--priority')) {
        if ($help -match [regex]::Escape($option)) { throw "Help must not list $option" }
    }
} finally {
    Pop-Location
}