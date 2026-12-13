[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$WorkerDirectory,
    [Parameter(Mandatory=$true)][string]$ReviewedManifest,
    [Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$ExpectedSignerSha256
)
# Offline release evidence only. This script does not enable the worker,
# install files, sign binaries, elevate processes or read credentials.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($env:OS -ne 'Windows_NT') { throw 'Windows required.' }
$root = [IO.Path]::GetFullPath((Resolve-Path -LiteralPath $WorkerDirectory).Path).TrimEnd('\')
$manifestPath = (Resolve-Path -LiteralPath $ReviewedManifest).Path
if ($manifestPath.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'The independently reviewed manifest must be outside the staged distribution.'
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.schema -ne 1) { throw 'Unsupported reviewed manifest schema.' }
$entries = @{}
foreach ($entry in $manifest.files) {
    $relative = [string]$entry.path
    if ([string]::IsNullOrWhiteSpace($relative) -or [IO.Path]::IsPathRooted($relative) -or
        $relative.Contains(':') -or ($relative -split '[\\/]' | Where-Object { $_ -in @('','.','..') })) {
        throw 'Invalid reviewed relative path.'
    }
    $relative = $relative.Replace('/','\')
    if ($entries.ContainsKey($relative) -or [string]$entry.sha256 -notmatch '^[0-9a-fA-F]{64}$') {
        throw 'Duplicate or invalid manifest entry.'
    }
    $entries[$relative] = [string]$entry.sha256
}
$required = @('Tunix.Connect.VpnWorker.exe','Tunix.Connect.VpnWorker.dll','Tunix.Connect.Core.dll','Tunix.Connect.Security.dll')
foreach ($name in $required) {
    if (!$entries.ContainsKey($name)) { throw "Reviewed distribution missing $name" }
}
$sha = [Security.Cryptography.SHA256]::Create()
try {
    $dirs = [Collections.Generic.Stack[string]]::new()
    $dirs.Push($root)
    $seen = @{}
    while ($dirs.Count -gt 0) {
        $dir = $dirs.Pop()
        if ((Get-Item -LiteralPath $dir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw 'Redirected directory rejected.'
        }
        foreach ($item in Get-ChildItem -LiteralPath $dir -Force) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected entry rejected.' }
            if ($item.PSIsContainer) { $dirs.Push($item.FullName); continue }
            $relative = $item.FullName.Substring($root.Length+1)
            if (!$entries.ContainsKey($relative)) { throw "Unreviewed file: $relative" }
            if ((Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash -ne $entries[$relative]) {
                throw "Reviewed digest mismatch: $relative"
            }
            $seen[$relative] = $true
        }
    }
    if ($seen.Count -ne $entries.Count) { throw 'Reviewed files are missing.' }
    foreach ($name in $required) {
        $sig = Get-AuthenticodeSignature -LiteralPath (Join-Path $root $name)
        if ($sig.Status -ne 'Valid' -or $null -eq $sig.SignerCertificate) {
            throw "Valid publisher signature required: $name"
        }
        $fingerprint = [BitConverter]::ToString($sha.ComputeHash($sig.SignerCertificate.RawData)).Replace('-','')
        if ($fingerprint -ne $ExpectedSignerSha256) { throw "Reviewed publisher mismatch: $name" }
    }
    Write-Output ([pscustomobject]@{ schema=1; stage='offline-release-preflight'; passed=$true; files=$seen.Count; publisherSha256=$ExpectedSignerSha256; liveWorkerEnabled=$false })
}
finally { $sha.Dispose() }
