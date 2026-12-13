# Independent desktop VPN — v0.9.1 experimental

No FortiClient executable is launched by the desktop. The required server protocol is still Fortinet SSL VPN, and university authorization is mandatory. OpenConnect supports this protocol experimentally on Windows; version 9.21 is the upstream release documented on 2026-12-13. Obtain the trusted complete Windows x64 distribution from upstream (including routing script and Wintun/TAP dependencies); the desktop does not yet bundle, download or install the provider. Verify source/package provenance and independently obtained executable SHA-256. The executable hash alone does not validate DLLs, driver or scripts; use a protected installation directory and review upstream licensing. No arbitrary server, certificate override, SNI override or client impersonation.

Connection tab: select the verified openconnect.exe, provide its independently trusted digest, confirm university permission, enter username and password, and start. Password is written only to redirected stdin for a single non-interactive attempt; username is passed as an argument and may appear in local process metadata. No automatic credential retries, saved secrets, raw output logs or token collection. Temporary copied character buffers are cleared; this does not guarantee erasure of all runtime/native memory. If extra interactive authentication, certificate confirmation or MFA is required, the attempt must fail rather than bypass it. Do not share credentials or screenshots of raw provider output.

The provider owns routing, adapter and TLS. A hidden console is requested (Windows may show a console depending on host); GUI stop tries Ctrl+C only after attaching to the owned console and ensuring no other processes are attached. If that fails, the diagnostic console may be shown for normal Ctrl+C. Never kill a live tunnel. Exit attempts normal stop and keeps UI open until provider exits. Windows privilege or driver requirements may prevent connection; no automatic elevation or driver installation is implemented. User logout/crash recovery still needs testing.

The GUI reports provider process lifecycle, not authenticated VPN status. Port reachability is separate and cannot prove license checkout. The desktop smoke and argument tests do not contact YTU. Live validation requires permission and a dedicated test device; see live-validation.md. A production release requires tested disconnect and routing, driver packaging, MFA support where applicable, signing, and independently verified upstream dependency inventory.

Upstream:
https://www.infradead.org/openconnect/download.html
https://www.infradead.org/openconnect/building.html
https://www.infradead.org/openconnect/fortinet.html
https://www.infradead.org/openconnect/manual.html
https://www.infradead.org/openconnect/vpnc-script.html
