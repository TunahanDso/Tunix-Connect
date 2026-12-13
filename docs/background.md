# Interactive background agent

Close or minimize to tray using the explicit controls. The tray menu opens the window, refreshes network checks or exits. While the process is active in the signed-in session, monitoring and date reminders continue with the window hidden. Exit, sign-out and shutdown end monitoring. There is no boot service, startup registry entry or scheduled task. The Windows notification settings can suppress balloon messages. Notices are deduplicated in memory, not across restarts.

Security module: Windows DPAPI CurrentUser encrypts and decrypts byte arrays with a purpose label, input limits and zeroing of temporary plaintext. Same-user malicious processes are outside this protection boundary. No credentials are requested, stored or passed to a VPN executable in v0.5. An actual credential store and explicit consent UI must wait until approved authentication integration. Test fixtures are random bytes and must never be real student credentials.

Manual tests: close to tray, reopen, double click, refresh, start a second instance, explicit exit, sign out and sleep/resume; confirm no orphan process or icon. Simulate outage/recovery and date reminders, confirm deduplication and no CAD termination. Verify DPAPI tests on Windows; additionally validate user isolation and package integrity before deployment.
