# v0.9 verification status and next action

GitHub Windows CI runs 1–7 failed. For run 7 (49114255294), job 151080806032 returned no steps and the log endpoint returned BlobNotFound. The exact reason is unknown. Check account Actions billing/budget and the run page; do not change visibility or authorize spending merely to make CI work.

## Local Windows verification (no GitHub Actions minutes required)
On a Windows development PC with the .NET 10 SDK, from the repository root:

    powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/verify-windows.ps1

The script runs all core tests, synthetic DPAPI tests, lab and verifier builds, desktop build, then a WPF smoke test. The smoke test constructs windows and exercises layout and theme resources without showing them or initiating VPN, TCP probes, tray, credential or CAD operations. This is not a rendered visual test, accessibility test or a substitute for real Windows interaction. It stops at first failure. It creates artifacts/verification/<id>/result.json and verification.log. The transcript may contain local paths; review before sharing. No automatic upload locally.

CI invokes the same script and attempts to retain evidence when the runner starts. Packaging requires it to pass. Actual university VPN and borrowing tests must be performed on an authorized device; no secrets needed in GitHub or chat. Keep official VPN until independent replacement is validated. No end-user release is authorized by this commit.

Repository owner made repository public on 2026-12-13. A retry of run 8 entered the runner and checkout stage. This is not yet evidence of a successful build. Fixed a PowerShell function naming collision with dotnet.exe. Hosted runner transcripts may be public; never add personal credentials or local reports to the repository.

## First passing Windows CI
Run 49114764733, commit fdf44b359ce7bd452ead5f2726eb4546fea04455: .NET 10.0.405; core and DPAPI checks passed, VPN lab and update verifier built with zero errors/warnings, desktop built with zero errors and WFO0003 DPI warning, offline WPF smoke test completed successfully. Evidence artifact 16676058159. This does not establish live VPN, actual checkout, borrowing, GUI appearance or installer functionality.
