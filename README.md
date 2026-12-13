# Tunix Connect — Irmak Edition

Engineering without interruptions. Designed by Tunahan · Made for Irmak ♡

Windows x64 companion for authorized university VPN and SOLIDWORKS network licensing.

**0.9.1 experimental desktop VPN — not an end-user release.** Removes the FortiClient launcher and introduces GUI-controlled OpenConnect basic-password authentication using a separately trusted Windows distribution. No automatic elevation or saved credentials. See [independent VPN](docs/independent-vpn.md). Adds local Windows verification, offline WPF smoke test, CI evidence collection and fixes for repeated uncertain measurements, diagnostics task observation and update package validation. First Windows build and automated tests passed on fdf44b3 (one DPI warning); see [verification](docs/verification.md). Adds self-contained Windows publishing script, per-user Inno Setup recipe, optional shortcuts/sign-in startup, manual development artifact workflow and standalone signed manifest/package verifier. Development package workflow now targets portable and, if available, installer artifacts. No signed installer yet; no automatic update or public release. See [distribution](docs/distribution.md). Redesigned four-tab desktop dashboard, vector shield identity, dark/light theme resources, local appearance and notification preferences, keyboard focus indicators and a per-monitor DPI manifest. Actual Windows rendering and accessibility are unverified. See [desktop UI](docs/desktop-ui.md). Adds read-only Windows route/interface evidence, gateway DNS, SNL registry/environment classification, three TCP samples and a privacy-minimized local diagnostic report. See [diagnostics](docs/diagnostics.md). Adds per-session system tray monitoring, explicit exit, outage/recovery and borrowing notifications with in-process deduplication, and a separate Windows DPAPI protection library (random-data tests, not connected to actual credentials). No Windows service yet; optional sign-in shortcut is in the installer recipe. See [background](docs/background.md). Adds a dedicated borrowing/return panel, per-user local return-date reminder, in-app warnings, and explicit offline SOLIDWORKS launch attempt using the unmodified vendor executable. Reminder is user-reported, not proof of a license. See [borrowing](docs/borrowing.md). Adds adaptive automatic remeasurement, cancellation of stale observations, Windows network change and sleep/resume handling, and recovery policy tests. This is monitoring recovery, not VPN session recreation. Adds VPN gateway diagnostics, recovery advice, an isolated experimental OpenConnect lab with an authorization and executable digest gate, and Windows CI. The desktop now includes an explicitly authorized experimental OpenConnect provider; the native distribution is not bundled. Actual independent VPN connectivity, automatic reconnect, service, persistent credential vault/provider integration, vendor-verified borrowing state, installer and signed updates remain unverified or unimplemented. See [VPN lab](docs/vpn-lab.md).

## Build on Windows
Install the .NET 10 SDK, then:
```powershell
dotnet build src/Tunix.Connect.Desktop/Tunix.Connect.Desktop.csproj
dotnet run --project tests/Tunix.Connect.Tests
dotnet run --project src/Tunix.Connect.Desktop
```
YTÜ profile: 25734@10.250.255.10; secondary TCP port 25735 observed on the existing authorized VPN. Reachable ports do not prove license availability. Keep the official VPN until alternate client permission and interoperability are verified.

See [architecture](docs/architecture.md) and [acceptance gates](docs/acceptance.md).

## Authorized VPN interoperability
The separate lab requests a bounded 120-second native OpenConnect reconnect window, subject to server policy. It does not create fresh sessions automatically and the desktop now has a separate experimental basic-password flow; neither is a validated production replacement. See [live validation](docs/live-validation.md).
