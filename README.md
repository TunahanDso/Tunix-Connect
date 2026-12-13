# Tunix Connect — Irmak Edition

Engineering without interruptions. Designed by Tunahan · Made for Irmak ♡

Windows x64 companion for authorized university VPN and SOLIDWORKS network licensing.

**0.4.0 development — not an end-user release.** Adds a dedicated borrowing/return panel, per-user local return-date reminder, in-app warnings, and explicit offline SOLIDWORKS launch attempt using the unmodified vendor executable. Reminder is user-reported, not proof of a license. See [borrowing](docs/borrowing.md). Adds adaptive automatic remeasurement, cancellation of stale observations, Windows network change and sleep/resume handling, and recovery policy tests. This is monitoring recovery, not VPN session recreation. Adds VPN gateway diagnostics, recovery advice, an isolated experimental OpenConnect lab with an authorization and executable digest gate, and Windows CI. The desktop still uses the existing authorized VPN. Actual independent VPN connectivity, automatic reconnect, service, vault, vendor-verified borrowing state, installer and signed updates remain unverified or unimplemented. See [VPN lab](docs/vpn-lab.md).

## Build on Windows
Install the .NET 10 SDK, then:
```powershell
dotnet build src/Tunix.Connect.Desktop/Tunix.Connect.Desktop.csproj
dotnet run --project tests/Tunix.Connect.Tests
dotnet run --project src/Tunix.Connect.Desktop
```
YTÜ profile: 25734@10.250.255.10; secondary TCP port 25735 observed on the existing authorized VPN. Reachable ports do not prove license availability. Keep the official VPN until alternate client permission and interoperability are verified.

See [architecture](docs/architecture.md) and [acceptance gates](docs/acceptance.md).
