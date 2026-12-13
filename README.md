# Tunix Connect — Irmak Edition

Engineering without interruptions. Designed by Tunahan · Made for Irmak ♡

Windows x64 companion for authorized university VPN and SOLIDWORKS network licensing.

**0.1.0 development foundation — not an end-user release.** Implements live TCP reachability checks, a desktop monitor, a guarded launcher and official license borrowing/return workflow entry point. Independent VPN, automatic reconnect, service, vault, verified borrowing state, installer and signed updates are not implemented yet.

## Build on Windows
Install the .NET 10 SDK, then:
```powershell
dotnet build src/Tunix.Connect.Desktop/Tunix.Connect.Desktop.csproj
dotnet run --project tests/Tunix.Connect.Tests
dotnet run --project src/Tunix.Connect.Desktop
```
YTÜ profile: 25734@10.250.255.10; secondary TCP port 25735 observed on the existing authorized VPN. Reachable ports do not prove license availability. Keep the official VPN until alternate client permission and interoperability are verified.

See [architecture](docs/architecture.md) and [acceptance gates](docs/acceptance.md).
