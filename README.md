# Tunix Connect — Irmak Edition

Engineering without interruptions. Designed by Tunahan · Made for Irmak ♡

Windows x64 companion for authorized university VPN and SOLIDWORKS network licensing.

**1.0.0 development candidate — not stable.** The compact desktop provides one guided start action, status summary, optional per-user username remembrance, official SOLIDWORKS license-source checks and borrowing guidance. It uses the verified upstream OpenConnect 9.21 HTTPS-only profile and explicit Windows UAC. New VPN sessions still require interactive password entry. A valid official borrowed license can allow offline CAD use. Reachability and a user-reported date are not proof of actual checkout.

A separate, undistributed privileged Worker prototype contains current-user Windows Credential Manager integration, synthetic credential tests, a fixed HTTPS-only launch profile and recursive protected-directory checks. The Worker is deliberately disabled; an offline signed-release preflight script is available, but no reviewed publisher certificate or signed package has been provided. See [acceptance](docs/acceptance.md), [independent VPN](docs/independent-vpn.md) and [distribution](docs/distribution.md). No credentials are collected by the public desktop or uploaded.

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

The 1.0.0 candidate includes a first-use YTU license configuration guide, clipboard copy of the official endpoint and conservative read-only source preflight; no license configuration edits or automatic borrowing. Motor reinstallation is blocked while OpenConnect is running.
