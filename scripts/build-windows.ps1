[CmdletBinding()]
param([string]$InnoCompiler, [switch]$SkipInstaller, [switch]$LocalEngine, [switch]$ApprovedInventory)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if ($env:OS -ne 'Windows_NT') { throw 'Windows required.' }
function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed: $LASTEXITCODE" }
}
Push-Location $root
try {
    & (Join-Path $root 'scripts\verify-windows.ps1')
    [xml]$props = Get-Content 'Directory.Build.props' -Raw
    $version = [string]$props.Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version.' }
    $out = Join-Path $root "artifacts\win-x64\$version"
    if (Test-Path $out) { throw "Output already exists. Move it aside before rebuilding: $out" }
    $publish = Join-Path $out 'publish'
    $setup = Join-Path $out 'setup'
    New-Item -ItemType Directory -Path $publish,$setup -Force | Out-Null
    $engineArgs = @()
    if ($LocalEngine -or $ApprovedInventory) {
        $stage = Join-Path $out 'vpn-stage'
        & (Join-Path $root 'scripts\prepare-vpn-engine.ps1') -OutputDir $stage
        $engineArgs = @("-p:EngineStageDir=$stage")
        if (-not $LocalEngine) { $engineArgs += "-p:EmbedInventoryOnly=true" }
    }
    Invoke-Checked 'dotnet' (@('publish','src/Tunix.Connect.Desktop/Tunix.Connect.Desktop.csproj','-c','Release','-r','win-x64','--self-contained','true','-p:PublishTrimmed=false','-p:PublishSingleFile=false','-o',$publish) + $engineArgs)
    if (-not (Test-Path (Join-Path $publish 'Tunix.Connect.Desktop.exe'))) { throw 'Missing executable.' }
    if ($SkipInstaller) { Write-Host "Development publish: $publish"; return }
    if (-not $InnoCompiler) { throw 'Specify the path to a trusted Inno Setup 6 ISCC.exe.' }
    $compiler = (Resolve-Path $InnoCompiler).Path
    Invoke-Checked $compiler @("/DAppVersion=$version","/DPublishDir=$publish","/DOutputDir=$setup",(Join-Path $root 'installer\TunixConnect.iss'))
    $package = Join-Path $setup "Tunix-Connect-$version-win-x64-setup.exe"
    $hash = (Get-FileHash $package -Algorithm SHA256).Hash
    "$hash  $(Split-Path $package -Leaf)" | Set-Content (Join-Path $setup 'SHA256-UNSIGNED-BUILD.txt') -Encoding ASCII
    Write-Host "Unsigned development installer: $package"
    Write-Host 'Do not distribute as stable. Sign and perform release acceptance first.'
}
finally { Pop-Location }
