# Architecture and trust boundaries

## Implemented foundation
Core: injectable TCP probe, parallel checks, bounded failure state. Desktop: dark WPF UI, adaptive monitoring while open (15 seconds healthy, bounded retry delays during outage), user-controlled official application launch, save warning and official borrowing entry. No credentials or network settings are changed by the desktop. v0.2 adds a TCP gateway probe on license failure, evidence-based recovery advice, and a separate authorized OpenConnect interoperability lab; no automatic reconnect or desktop VPN replacement yet. v0.3 adds a generation-based recovery policy, single in-flight probe, cancellation on network changes, and sleep/resume invalidation. It automatically remeasures but never disconnects or starts a VPN session without the verified provider. The UI disables stale online launch readiness. No passwords are retried.

## Target modules
- VPN: separately verified OpenConnect integration; Fortinet support experimental. Require university authorization, official host/profile, signed upstream binaries, OS certificate verification, MFA compliance, route lifecycle tests and dependency licensing review.
- Network: inspect effective route, interface, suspend/resume and internet health. No speculative route injection. Restore only own changes.
- Recovery: distinguish transport vs license failures, bounded exponential backoff, user cancellation, no authentication retry loops. Require actual evidence before declaring recovery.
- Licensing: TCP health is not checkout. Borrow/return through documented vendor tooling only. Track confirmed product, machine, user and expiration when a supported interface exists; do not invent a license API or emulate a server. Offline launch only with verified state or official application workflow.
- Service: least-privilege Windows background service; authenticated local IPC; explicit elevation for driver changes. No UI or credentials in service logs.
- Security: Windows Credential Manager / DPAPI user scope, opt-in storage, no secret command-line arguments, plaintext logs or certificate bypass.
- Desktop: accessible Turkish UI, system tray, clear state and save guidance; never kill CAD or simulate saves.
- Installer/updates: signed MSI, signed artifacts and manifests, rollback, pinned dependencies and SBOM.

References:
- https://bidb.yildiz.edu.tr/vpn-baglanti-rehberi/
- https://www.infradead.org/openconnect/fortinet.html
- https://help.solidworks.com/2024/english/SolidWorks/Install_Guide/t_borrowing_snl_licenses.htm
- https://help.solidworks.com/2024/english/SolidWorks/install_guide/t_returning_borrowed_snl_licenses.htm

## v0.4 borrowing
The official client performs borrowing and returning. Local date-only reminders are not license records and are never consulted as authorization. Offline launch is an explicit user action that invokes the normal SOLIDWORKS executable, which performs its own licensing. No license cache, registry licensing state or server protocol is changed. Expiry warnings are shown in the open application only.

## v0.5 interactive background agent and security
The existing WPF monitor remains alive when hidden in the tray. No elevation, service registration or automatic startup. A per-session mutex prevents duplicates. Explicit exit stops probes and removes the icon. In-process notice deduplication limits each outage and each reminder day; OS notification delivery is not guaranteed. A standalone Windows CurrentUser DPAPI primitive is tested with synthetic secrets only and is not linked to the desktop credential flow. No credential persistence or automatic authentication yet. A privileged service is deferred until an authorized VPN provider requires it.

## v0.6 diagnostics
The manual diagnostics dialog queries the OS-selected IPv4 interface, uses adapter metadata only for a heuristic label, checks DNS and gateway TCP, classifies SNL registry values without exposing raw data, and samples both license ports. The report is generated locally and copied only by explicit user action. No registry writes, routing changes, telemetry or automatic repair. The result is a short snapshot, not proof of tunnel identity or license checkout.

## v0.7 desktop
Four tabs keep online/offline launch prominent and move connection, borrowing and preferences into separate views. The existing monitor and actions are reused; theme brushes are dynamic resources. User preferences are stored separately from borrowing reminders and contain only theme and two notification switches. Turning off notifications does not stop checks or hide in-app warnings. The DPI manifest requests PerMonitorV2 and asInvoker; scaling and accessibility require actual Windows validation.

## v0.8 distribution
Self-contained Windows x64 publish feeds a per-user Inno Setup executable. No admin requirement, no bundled VPN drivers, no changes to SOLIDWORKS. The installer checks the session mutex and asks the user to exit Tunix before updating or uninstalling. Optional startup shortcut is off by default. The private repository is accessed via the browser with the user's GitHub session, not embedded tokens. A standalone update verifier requires an independently trusted RSA 3072+ public key and checks a detached signed manifest, increasing version, exact package name, length and SHA-256. It never executes a package. Authenticode signing, embedded publisher trust, unattended updating and rollback remain release gates.

## v0.9 verification
Local Windows verification builds all application projects, runs test programs and an offline WPF construction/layout smoke test; it writes local structured evidence and a transcript. CI reuses the same script. Unknown repeated measurements warn without claiming a confirmed outage. Diagnostic concurrent tasks are awaited together. Installer generation is gated on verification; no claim of passing tests or working VPN is made until evidence exists.

## v0.9.1 independent desktop provider
The FortiClient launcher is removed. A GUI-owned, separately verified OpenConnect process receives a one-shot basic password through stdin; non-interactive mode rejects extra prompts, and the native provider retains TLS/route/driver ownership. No raw output is logged or displayed. A private-console Ctrl+C request is attempted only when the console contains the provider and our GUI; no forced termination. Manual provider installation, permission, native privilege requirements and actual route cleanup remain test gates. The TCP monitor does not assert a successful VPN handshake. UI content is constrained to 760 DIP on large screens.

## v0.9.4 restricted Worker prototype
Separate WPF executable with a fixed YTU profile, native provider session code shared with desktop, independent credential entry and normal stop. No IPC commands or secrets cross the privilege boundary. A hard-disabled release gate blocks all live Worker authentication, including under an administrator token. Public installer does not contain the Worker. A future reviewed installer must protect the complete managed/native runtime, restrict its environment and validate publisher trust before UAC launch; merely putting files in Program Files is insufficient. The disposable runner tests real upstream installation against the exact approved inventory without establishing a tunnel.
