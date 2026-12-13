# OpenConnect interoperability lab (not an end-user feature)

YTÜ officially documents FortiClient SSL-VPN at vpn.yildiz.edu.tr:443. The guide does not explicitly authorize a replacement. Contact https://teknikdestek.yildiz.edu.tr/ for permission before attempting the lab.

OpenConnect documents Fortinet protocol support as experimental. Its Windows distribution and required routing scripts/drivers must be independently verified. The SHA-256 gate verifies the executable against an independently trusted digest; it does not verify all dependencies or replace package signature verification.

After permission and trusted installation on a dedicated Windows test machine (no other VPN active), run the lab project with the absolute path and trusted digest. Authentication occurs interactively in OpenConnect; no stored passwords, token extraction, certificate exceptions or automated retries. Stop on any certificate warning, endpoint restriction or failed authentication. Use normal client shutdown and verify route/DNS restoration. The lab is deliberately separate from the desktop.

Acceptance: official permitted account, valid certificate, MFA if required, license ports and real SOLIDWORKS checkout, normal disconnect, no stale routes. Record results without account details or credentials. Do not deploy to Irmak until this is passed.

References:
https://bidb.yildiz.edu.tr/vpn-baglanti-rehberi/
https://www.infradead.org/openconnect/fortinet.html
https://www.infradead.org/openconnect/manual.html

## Controlled reconnect experiment
The lab now explicitly supplies `--reconnect-timeout=120`, using OpenConnect's documented native recovery window for an existing authenticated connection. This is not guaranteed to work with Fortinet or YTU; server policy can prohibit reconnect and authentication may expire. No password retry, new process loop, auto-login or endpoint-policy override is implemented. See [OpenConnect manual](https://www.infradead.org/openconnect/manual.html) and [Windows platform notes](https://www.infradead.org/openconnect/platforms.html). Use the official client if this experiment fails.

Follow [live validation](live-validation.md) before integrating into the desktop.
