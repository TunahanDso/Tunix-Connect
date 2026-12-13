# Release gates

- [x] Windows x64 build and automated tests pass for commit fdf44b3 (run 49114764733; one DPI warning). Revalidate subsequent commits.
- [ ] Verify YTÜ authorization for alternate VPN client and supported auth/MFA flow.
- [ ] Test successful VPN connection and actual Standard license checkout on authorized device.
- [ ] Verify wrong password, expired session, Wi-Fi change, sleep/resume, failed server port, network outage and recovery without credential loops.
- [ ] Verify borrowing permission, actual borrowing, offline launch and return in official client; do not borrow while license is in use. Admin policy controls duration.
- [ ] Validate no leaked secrets, no insecure TLS options, no routes left behind.
- [ ] Accessibility, scaling, Turkish layout and keyboard test.
- [ ] Signed installer, uninstall and upgrade/rollback tested.
- [ ] Keep FortiClient until independent client passes all applicable gates.

No end-user release until verified. The first automated Windows verification passed for the commit cited above; remaining manual/release gates remain open.

## v0.9 evidence
The previous seven push runs were reported failed by GitHub; latest job returned no steps and its log was unavailable. This is not a compiler diagnostic and does not prove a quota issue. Local Windows verification is an alternative. Only the dated automated build evidence above is marked passed; live and release gates remain open. See verification.md. Do not upload local transcripts without review (build logs can include local file paths).

See [live validation](live-validation.md) for the separate controlled Windows/YTU test matrix.

## Experimental desktop provider v0.9.1
- [ ] Independently verified complete OpenConnect Windows distribution, driver, and publisher/source provenance.
- [ ] Basic-password UI authentication, failed authentication, certificate rejection and extra-form/MFA refusal.
- [ ] Private console control, normal cancellation during authentication and tunnel operation, OS session shutdown and route restoration.
- [ ] No password persisted or exposed in arguments/logs; username is process metadata.
- [ ] Approved driver/privilege design and signed bundled distribution with license notices.

## Worker release gate
- [ ] Signed Worker and complete runtime protected from standard-user modification, including environment/loader attack review.
- [ ] Explicit UAC and authorized fixed-profile launch; cancellation, logout and route restoration.
- [ ] Separate credential-entry window only until authenticated IPC and safe one-window flow are implemented.
- [ ] Actual upstream installed layout and offline validation on disposable Windows runner.
Worker release is hard-disabled in source and not included in public installer. Offline smoke test does not prove administrator operation.

The v0.9.4 Worker offline test passed, but installed-inventory verification timed out. The v0.9.5 console probe is intended to resolve the dispatcher issue and report any actual layout mismatch; the real installation gate is not yet marked passed.

## First device test gate
After v0.9.6 native installation check and package tests pass, use the matching unsigned development package on a controlled Windows test PC, without elevating Tunix. Close CAD and existing VPNs normally, confirm YTU permits alternate clients, prepare the upstream motor from the UI, and run the credential-free engine check. Record only the resulting status, not credentials. An ordinary-user live attempt is a separate gate; stop if Windows requires elevated VPN operation, MFA is unsupported, or TLS validation fails. Do not bypass those restrictions. Worker remains disabled until a reviewed signed privileged distribution exists.

## 1.0.0 candidate live evidence and gates
User reported successful manual OpenConnect elevated HTTPS tunnel, Wintun adapter creation, split routes and SOLIDWORKS opening on Windows on 2026-12-13. No credentials or personal network identifiers recorded. Non-elevated attempt failed with Wintun access denied (0x5). Candidate desktop launches only Program Files/OpenConnect/openconnect.exe after inventory and conservative ACL checks, explicit UAC and fixed flags. No password is collected by desktop. The elevated upstream console remains visible for interactive authentication and normal Ctrl+C; desktop does not send cross-integrity control events. Test UAC cancel, ACL rejection, existing session, actual GUI launch, disconnect/route cleanup and official license checkout before stable release. No signed privileged Worker or automatic reauthentication.

First-use regression: verify the copy action produces only the fixed YTU endpoint, official configuration never removes any existing endpoint, mixed/unreadable source evidence routes to official client verification, and a running OpenConnect instance blocks motor reinstallation. Live acceptance still requires actual YTU checkout provenance, borrowing, offline CAD startup and return on the intended authorized device.

## 1.0.0 guided start acceptance
One primary home action (Çalışmaya başla); live workflow, engine, VPN, configured license sources and reported borrow date summary. Network port details collapsed; separate advanced VPN/license/settings controls retained for repair, return and shutdown. Start checks existing CAD, current reported borrow date and source evidence. With explicit confirmation, offline startup does not initiate VPN; vendor validates the real checkout. Online preparation checks both university ports, reuses existing reachability, asks for actual university authorization if needed, prepares the verified upstream engine, requests UAC/login, and waits up to two minutes for network readiness without automatically starting a second session. Missing/mixed source requires official client verification and a fresh preflight. Optional borrowing uses official client and user-confirmed displayed date; no automatic borrow, no fake licenses, no automatic VPN disconnect. Final online launch requires a fresh network/source check. Cancellation or failed checks do not start CAD; sleep cancels preparation. UAC, vendor console authentication and vendor borrow/return remain required. Test first-use installation, UAC cancellation, bad credentials, live checkout, official borrow refusal/success, offline startup, sleep, existing session and double click on authorized Windows device. UI smoke tests do not establish actual live success.

## 1.0.0 account convenience
First VPN launch offers an optional user identifier, retained only in the current Windows user's registry after explicit opt-in. Blank input delegates username entry to OpenConnect. The fixed VPN launch accepts only a validated short ASCII identifier via --user; process metadata may expose that identifier to local observers. The account is never pre-populated with another person's data, and can be forgotten in the advanced VPN tab. Passwords and session cookies are never collected or retained by Tunix in the released desktop. The interactive upstream console still requests the password for a new VPN session; no retry, credential injection or bypass of MFA. Password remembrance remains blocked pending a signed, protected privileged worker and reviewed credential-vault integration and explicit user consent. Confirmed valid university borrow enables offline use without entering VPN credentials. Live test: opt-in, application restart, skip, forget, invalid input, UAC cancellation, password prompt and authorized successful login.

## Credential vault development prototype
Windows Credential Manager generic credential, fixed YTU target, current Windows account with local-machine persistence (not a machine-wide credential), explicit opt-in, exact account binding, delete and bounded UTF-16 secret handling. Tests use isolated random target and synthetic secret, not an actual university account. The source-only Worker can use this vault only after the existing release/elevation/installation gates succeed; ReleaseEnabled remains false and the Worker is not packaged. The normal desktop continues to remember username only and the upstream console asks for the password. No automatic retry, credential arguments, or silent UAC. Before real use: code signing, protected install/runtime review, same-user elevation vs alternate administrator identity review, live password/MFA handling, revocation and forget tests. A saved password is not proof of authentication.

## Worker release preflight (development only)
The prior vault-prototype commit c7bcd26 passed Windows build/security tests, native dependency check and development packaging (runs 49131056680, 49131056570, 49131056647). The Worker now checks protected installation trees recursively, including owners, ACLs and reparse points, and uses a dedicated HTTPS-only profile matching the manually working tunnel. The new scripts/verify-worker-release.ps1 checks a staged distribution against an independently reviewed external hash manifest (schema 1, files array of path/sha256) and requires valid Authenticode signatures on the four Tunix Worker/core/security binaries from the expected SHA-256 certificate fingerprint. This is offline evidence, not a runtime trust guarantee or a signing tool. It is not yet exercised against a signed distribution. Do not infer authentication success from port reachability. Live Worker remains hard-disabled; signing certificate, trusted reviewed manifest, installer protection, native loader and same-user elevation review, actual YTU authentication/MFA and normal disconnect tests remain outstanding. Do not distribute or elevate a development Worker.

## Daily-use convenience
Previous protected-worker preflight baseline 4619f36 passed all three Windows workflows (49137016259, 49137016281, 49137016266). The public desktop now offers two default-off preferences: try normal vendor startup without opening a fresh VPN when a future user-reported borrow date and unambiguous university configuration exist; suppress repeated borrowing offers. On the due date ask again. Expired or mixed-source evidence cannot trigger the remembered offline path. A process-observation row distinguishes launch requested, process observed and no process observed; it never verifies license checkout. Duplicate launch requests within 30 seconds are suppressed while the process is not observed. User device validation remains required. Worker remains disabled and unsigned; password-free new VPN login has not been delivered.

## Offline retry and synchronized development builds
The daily-use baseline e56f1f4 passed Windows build and tests (49140045212). If an offline start fails to dispatch or no CAD process is observed after the 30-second startup window, the single home action offers an explicit online retry. It does not automatically create a VPN session, restart CAD or infer a license error. Observing a CAD process is not proof of a successful checkout; the user must still read SOLIDWORKS's result. Package workflow now also reacts to tests and verification-script changes, so new packages use the tested revision. Current public development installer still needs manual VPN password entry. The signed and reviewed privileged worker, explicit university permission, end-to-end login, checkout and disconnect on the intended device are outstanding release gates.
