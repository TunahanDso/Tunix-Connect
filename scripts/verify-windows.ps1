[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($env:OS -ne 'Windows_NT') { throw 'Windows required.' }
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$reportDir = Join-Path $root ('artifacts\verification\' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
$transcript = Join-Path $reportDir 'verification.log'
$results = [System.Collections.Generic.List[object]]::new()
function Check-Step {
    param([string]$Name, [scriptblock]$Action)
    Write-Host "=== $Name ==="
    $clock = [Diagnostics.Stopwatch]::StartNew()
    try {
        & $Action
        $results.Add([pscustomobject]@{name=$Name;status='passed';seconds=[Math]::Round($clock.Elapsed.TotalSeconds,2)})
    }
    catch {
        $results.Add([pscustomobject]@{name=$Name;status='failed';seconds=[Math]::Round($clock.Elapsed.TotalSeconds,2)})
        throw
    }
}
function Invoke-DotnetChecked {
    param([string[]]$Arguments)
    & dotnet.exe @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed ($LASTEXITCODE)" }
}
Push-Location $root
Start-Transcript -Path $transcript | Out-Null
$passed = $false
try {
    Check-Step 'SDK' { Invoke-DotnetChecked @('--version') }
    Check-Step 'Core tests' { Invoke-DotnetChecked @('run','--project','tests/Tunix.Connect.Tests','-c','Release') }
    Check-Step 'DPAPI tests' { Invoke-DotnetChecked @('run','--project','tests/Tunix.Connect.Security.Tests','-c','Release') }
    Check-Step 'VPN lab build' { Invoke-DotnetChecked @('build','src/Tunix.Connect.VpnLab','-c','Release') }
    Check-Step 'Update verifier build' { Invoke-DotnetChecked @('build','src/Tunix.Connect.UpdateTool','-c','Release') }
    Check-Step 'Desktop build' { Invoke-DotnetChecked @('build','src/Tunix.Connect.Desktop','-c','Release') }
    Check-Step 'WPF offline smoke test' {
        $exe = Join-Path $root 'src\Tunix.Connect.Desktop\bin\Release\net10.0-windows\Tunix.Connect.Desktop.exe'
        if (-not (Test-Path $exe)) { throw 'Desktop executable missing.' }
        $p = Start-Process -FilePath $exe -ArgumentList '--ui-smoke-test' -PassThru
        try {
            if (-not $p.WaitForExit(60000)) { $p.Kill(); throw 'Smoke test timeout.' }
            if ($p.ExitCode -ne 0) { throw "Smoke test failed ($($p.ExitCode))." }
        } finally { $p.Dispose() }
    }
    Check-Step 'Offline installation probe build' { Invoke-DotnetChecked @('build','src/Tunix.Connect.EngineProbe','-c','Release') }
    Check-Step 'Restricted VPN worker build' { Invoke-DotnetChecked @('build','src/Tunix.Connect.VpnWorker','-c','Release') }
    Check-Step 'Worker offline fail-closed test' {
        $exe = Join-Path $root 'src\Tunix.Connect.VpnWorker\bin\Release\net10.0-windows\Tunix.Connect.VpnWorker.exe'
        $p = Start-Process -FilePath $exe -ArgumentList '--self-test' -PassThru
        try {
            if (-not $p.WaitForExit(60000)) { $p.Kill(); throw 'Worker self-test timeout.' }
            if ($p.ExitCode -ne 0) { throw "Worker self-test failed ($($p.ExitCode))." }
        } finally { $p.Dispose() }
    }
    $passed = $true
}
finally {
    [pscustomobject]@{schema=1;utc=[DateTime]::UtcNow.ToString('o');passed=$passed;steps=@($results.ToArray())} |
        ConvertTo-Json -Depth 5 | Set-Content (Join-Path $reportDir 'result.json') -Encoding UTF8
    Stop-Transcript | Out-Null
    Pop-Location
    Write-Host "Local evidence: $reportDir"
}
