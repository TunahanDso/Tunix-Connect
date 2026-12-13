# Windows distribution v0.8

Prerequisites on a development PC: Windows x64, .NET 10 SDK, trusted Inno Setup 6 compiler. Run from repo root:

    powershell -ExecutionPolicy RemoteSigned -File scripts/build-windows.ps1 -SkipInstaller
    powershell -ExecutionPolicy RemoteSigned -File scripts/build-windows.ps1 -InnoCompiler "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

Use a new output directory/version or move previous output aside. The script runs core and DPAPI test executables, builds both lab and verifier, then publishes the desktop self-contained. The installer is a single EXE containing the published folder; .NET need not be separately installed on the target. No VPN driver is included. Inno Setup is an intentional alternative to the earlier WiX MSI proposal: per-user install, simpler one-file packaging. It is not installed by the script.

Optional desktop and current-user sign-in shortcuts default off. Start-menu entry and Windows uninstall entry are installed. Exit the tray agent before install/upgrade/uninstall; do not close SOLIDWORKS or terminate other software. User preferences and borrowing reminder are retained at uninstall. Install and upgrade behavior, startup shortcut cleanup, rollback and mixed-session file locking need real Windows tests.

## Private release and integrity
Manual Actions workflow only uploads unsigned development publish output; it does not create a release. No embedded GitHub token. Release access uses an authorized browser session. Do not publish unsigned packages as stable.

Publisher must Authenticode-sign the final installer and timestamp it, then generate manifest fields Version, FileName, Length, Sha256 (exact final signed bytes). Detached manifest signature uses RSA PKCS#1 v1.5 SHA-256 with a key of at least 3072 bits. Keep private key offline or in an approved signing system. Distribute the public key independently through a trusted channel, not alongside the untrusted manifest as the only trust source. The standalone verifier does not pin a production key or download/install anything; an embedded trust root and verified installer handoff are required before automatic updates. The tool verifies the supplied package while open; it is not a guarantee about a subsequently changed file. Manually verify Authenticode and package identity at install time.

Required gates: clean Windows x64 VM without SDK/runtime; install, launch, tray, restart, uninstall, upgrade/rollback; verify no forced CAD shutdown and no change to license/VPN; startup off/on; test signing, bad signature, altered package, downgrade, missing key, private repository access and network loss. No actual release artifact or signing key currently exists.

## Development package workflow
The public repository now triggers a development package on changes to packaging files and supports manual dispatch. It uses the runner's preinstalled Inno Setup only if its Authenticode signature is valid; if absent, produces portable output. No automatic third-party installation or production release. Both unsigned outputs are Actions artifacts, intended for controlled testing, not trusted production deployment. The workflow runs verification before publishing and retains test evidence. Public source does not authorize public distribution of an unverified VPN replacement.
