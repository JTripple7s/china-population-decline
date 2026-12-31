[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$TerraInvictaDir = '',

    [switch]$Deploy,

    [switch]$Package
)

$ErrorActionPreference = 'Stop'
$projectDir = $PSScriptRoot
$projectFile = Join-Path $projectDir 'ChinaPopulationDecline.csproj'
$modInfoFile = Join-Path $projectDir 'ModInfo.json'

function Find-TerraInvicta {
    param([string]$Requested)

    if ($Requested) {
        return $Requested
    }

    if ($env:TerraInvictaDir) {
        return $env:TerraInvictaDir
    }

    $candidates = @(
        'E:\SteamLibrary\steamapps\common\Terra Invicta',
        'C:\Program Files (x86)\Steam\steamapps\common\Terra Invicta',
        'C:\Program Files\Steam\steamapps\common\Terra Invicta'
    )

    foreach ($candidate in $candidates) {
        if (Test-Path (Join-Path $candidate 'TerraInvicta_Data\Managed\Assembly-CSharp.dll')) {
            return $candidate
        }
    }

    return ''
}

$TerraInvictaDir = Find-TerraInvicta -Requested $TerraInvictaDir
$managedCheck = Join-Path $TerraInvictaDir 'TerraInvicta_Data\Managed\Assembly-CSharp.dll'
if (-not $TerraInvictaDir -or -not (Test-Path $managedCheck)) {
    throw "Terra Invicta was not found. Pass -TerraInvictaDir 'path\to\Terra Invicta' or set the TerraInvictaDir environment variable."
}

Write-Host "Building China Population Decline ($Configuration)..."
& dotnet build $projectFile -c $Configuration "-p:TerraInvictaDir=$TerraInvictaDir" --nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

$dll = Join-Path $projectDir "bin\$Configuration\net48\ChinaPopulationDecline.dll"
if (-not (Test-Path $dll)) {
    throw "Build succeeded but the expected DLL was not found: $dll"
}

$modInfo = Get-Content $modInfoFile -Raw | ConvertFrom-Json
$version = [string]$modInfo.Version
$readme = Join-Path $projectDir 'README.md'

if ($Deploy) {
    if (Get-Process -Name TerraInvicta -ErrorAction SilentlyContinue) {
        throw 'Close Terra Invicta before deploying the mod.'
    }

    $deployDir = Join-Path $TerraInvictaDir 'Mods\Enabled\ChinaPopulationDecline'
    New-Item -ItemType Directory -Force -Path $deployDir | Out-Null
    Copy-Item -LiteralPath $dll -Destination (Join-Path $deployDir 'ChinaPopulationDecline.dll') -Force
    Copy-Item -LiteralPath $modInfoFile -Destination (Join-Path $deployDir 'ModInfo.json') -Force
    if (Test-Path $readme) {
        Copy-Item -LiteralPath $readme -Destination (Join-Path $deployDir 'README.md') -Force
    }
    Write-Host "Deployed to $deployDir"
}

if ($Package) {
    $artifactsDir = Join-Path $projectDir 'artifacts'
    $stageRoot = Join-Path $artifactsDir 'stage'
    $stageDir = Join-Path $stageRoot 'ChinaPopulationDecline'
    $zip = Join-Path $artifactsDir "ChinaPopulationDecline-$version.zip"

    if (Test-Path $stageRoot) {
        Remove-Item -LiteralPath $stageRoot -Recurse -Force
    }
    if (Test-Path $zip) {
        Remove-Item -LiteralPath $zip -Force
    }

    New-Item -ItemType Directory -Force -Path $stageDir | Out-Null
    Copy-Item -LiteralPath $dll -Destination (Join-Path $stageDir 'ChinaPopulationDecline.dll')
    Copy-Item -LiteralPath $modInfoFile -Destination (Join-Path $stageDir 'ModInfo.json')
    if (Test-Path $readme) {
        Copy-Item -LiteralPath $readme -Destination (Join-Path $stageDir 'README.md')
    }

    Compress-Archive -Path $stageDir -DestinationPath $zip -CompressionLevel Optimal
    Write-Host "Packaged: $zip"
    Write-Host ("SHA256: " + (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant())
}
