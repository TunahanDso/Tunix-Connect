# Release gates

- [ ] Windows x64 build and automated tests pass.
- [ ] Verify YTÜ authorization for alternate VPN client and supported auth/MFA flow.
- [ ] Test successful VPN connection and actual Standard license checkout on authorized device.
- [ ] Verify wrong password, expired session, Wi-Fi change, sleep/resume, failed server port, network outage and recovery without credential loops.
- [ ] Verify borrowing permission, actual borrowing, offline launch and return in official client; do not borrow while license is in use. Admin policy controls duration.
- [ ] Validate no leaked secrets, no insecure TLS options, no routes left behind.
- [ ] Accessibility, scaling, Turkish layout and keyboard test.
- [ ] Signed installer, uninstall and upgrade/rollback tested.
- [ ] Keep FortiClient until independent client passes all applicable gates.

No end-user release until verified. The foundation's tests are authored but not yet run.
