# Live Windows acceptance — Irmak Edition

No student credentials, session cookies, raw VPN debug output or license secrets belong in this public repository. Do not change YTU security settings. Use a separate test device or a maintenance window with CAD saved and closed. The lab requires explicit university authorization and a trusted complete OpenConnect Windows distribution (including drivers and routing scripts). FortiClient remains installed.

## A. First desktop development package
- Verify the exact commit and artifact in GitHub Actions. Unsigned development packages are not production releases; use a controlled test PC only.
- Install or extract the portable package, launch Tunix, verify both themes, keyboard, tray hide/reopen/exit, and notifications.
- With official FortiClient connected, verify ports 25734 and 25735, diagnostics report, and actual SOLIDWORKS Standard checkout.
- Save work, close SOLIDWORKS, disconnect/reconnect FortiClient normally; verify fresh readings. Do not run disruption tests with unsaved work.

## B. Authorized independent client experiment
- Obtain permission from YTU IT for third-party OpenConnect Fortinet protocol use. Stop if disallowed or incompatible.
- Use the trusted upstream Windows distribution, validate full package signatures/checksums independently, install per upstream instructions. Do not bypass certificate or MFA warnings.
- Disconnect the official client normally before testing. Baseline the diagnostics route and ports. If already on campus with access, use a separate approved off-campus test network to distinguish VPN access.
- From the source root on a development PC, run the lab with independently verified executable hash:

      dotnet run --project src/Tunix.Connect.VpnLab -- "C:\path\to\openconnect.exe" "<trusted SHA256>"

- Authenticate interactively only after confirming authorization. No credentials are passed through Tunix. Check route and two license ports from the desktop, then actual Standard checkout.
- Close CAD after saving. Simulate a short Wi-Fi interruption on the test device. OpenConnect may attempt native recovery for up to 120 seconds if allowed by the server. Confirm actual access and normal exit. Stop if reauthentication is needed; do not retry repeatedly.
- Check normal disconnect and restored routing/DNS, then restore the official VPN. Test session expiry and MFA only as permitted, without repeated failed logins.

## C. Borrowing
- With official connection and CAD closed, use official License Borrowing screen. Verify product is listed as borrowed and record the exact displayed return date.
- Disconnect normally, try offline launch and open a disposable test document. Close CAD, reconnect, return license and verify return in official manager. Clear reminder.
- If borrowing unavailable, record administrator restriction, not software failure.

## Result record (no private details)
| Gate | Pass / fail / blocked | Short redacted observation |
|---|---|---|
| Desktop starts and exits | | |
| Official VPN + real checkout | | |
| Independent client permission | | |
| Independent authentication + route | | |
| Real checkout via alternative | | |
| Native recovery | | |
| Normal disconnect restores route | | |
| Borrow / offline / return | | |
| DPI and keyboard | | |
| Installer upgrade/uninstall | | |

All rows are untested at authoring time. Do not mark a gate passed based on TCP reachability alone. Do not publish screenshots containing credentials or identifying information. Production signing, installer verification and approved provider integration are still required.
