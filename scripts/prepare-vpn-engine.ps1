[CmdletBinding()]
param([Parameter(Mandatory)][string]$OutputDir, [string]$SevenZip, [string]$VerifiedInstallerCopy)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($env:OS -ne 'Windows_NT') { throw 'Windows required.' }
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$lock = Get-Content (Join-Path $root 'vendor\openconnect-lock.json') -Raw | ConvertFrom-Json
if ($lock.architecture -ne 'win-x64' -or $lock.sha256 -notmatch '^[0-9a-f]{64}$' -or
    $lock.url -notlike 'https://gitlab.com/openconnect/openconnect/-/jobs/artifacts/*') { throw 'Invalid lock.' }
if (Test-Path $OutputDir) { throw 'Engine staging directory already exists.' }
if (-not $SevenZip) { $SevenZip = Join-Path $env:ProgramFiles '7-Zip\7z.exe' }
$SevenZip = (Resolve-Path $SevenZip).Path
$work = Join-Path ([IO.Path]::GetTempPath()) ('tunix-engine-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null
try {
    $download = Join-Path $work 'upstream.exe'
    Invoke-WebRequest -Uri $lock.url -OutFile $download -TimeoutSec 180
    if ((Get-FileHash $download -Algorithm SHA256).Hash -ne $lock.sha256) {
        throw 'Pinned upstream installer SHA-256 mismatch. No extraction or execution performed.'
    }
    if ($VerifiedInstallerCopy) {
        if (Test-Path $VerifiedInstallerCopy) { throw 'Installer copy destination exists.' }
        Copy-Item -LiteralPath $download -Destination $VerifiedInstallerCopy
    }
    $extract = Join-Path $work 'extract'
    & $SevenZip x '-y' "-o$extract" $download
    if ($LASTEXITCODE -ne 0) { throw 'Upstream extraction failed.' }
    $engines = @(Get-ChildItem $extract -File -Recurse -Filter 'openconnect.exe' |
        Where-Object { $_.FullName -notmatch '\\\$PLUGINSDIR\\' })
    if ($engines.Count -ne 1) { throw 'Expected exactly one OpenConnect executable.' }
    $source = $engines[0].Directory.FullName
    foreach ($name in @('openconnect.exe','wintun.dll','vpnc-script-win.js','list-system-keys.exe')) {
        if (-not (Test-Path (Join-Path $source $name) -PathType Leaf)) { throw "Required payload missing: $name" }
    }
    # Copy only the upstream CLI, native libraries, routing script and accompanying documentation.
    # Never execute the upstream installer, uninstaller or NSIS plugin payload.
    New-Item -ItemType Directory $OutputDir | Out-Null
    $payload = Join-Path $OutputDir 'engine'
    New-Item -ItemType Directory $payload | Out-Null
    $selected = @(Get-ChildItem $source -File | Where-Object {
        $_.Name -in @('openconnect.exe','list-system-keys.exe') -or $_.Extension -eq '.dll' -or
        $_.Name -eq 'vpnc-script-win.js' -or $_.Name -match '^(COPYING|LICENSE|NOTICE|README|AUTHORS|COPYRIGHT)(\..*)?$'
    })
    foreach ($file in $selected) {
        if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Reparse point in payload.' }
        Copy-Item -LiteralPath $file.FullName -Destination $payload
    }
    $inventory = [ordered]@{}
    foreach ($file in (Get-ChildItem $payload -File | Sort-Object Name)) {
        $inventory[$file.Name] = (Get-FileHash $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    $manifest = [ordered]@{Version=$lock.version; Files=$inventory}
    $manifest | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $OutputDir 'engine-manifest.json') -Encoding UTF8
    $info = [ordered]@{Version=$lock.version;UpstreamSha256=$lock.sha256;FileCount=$inventory.Count;Names=@($inventory.Keys);RedistributionReviewed=$lock.redistributionReviewed}
    $info | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $OutputDir 'engine-inventory.json') -Encoding UTF8
    # Offline local version probe only, no connection or credentials.
    & (Join-Path $payload 'openconnect.exe') '--version'
    if ($LASTEXITCODE -ne 0) { throw 'Native provider version probe failed.' }
    Write-Host "Pinned provider staged: $($lock.version), $($inventory.Count) files."
} finally { Remove-Item -LiteralPath $work -Recurse -Force }
