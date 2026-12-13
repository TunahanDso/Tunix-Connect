# Recovery policy v0.3

While desktop is open, successful network probes use a 15 s cadence. Consecutive failed probes schedule 3, 6, 12, 24, 48, then 60 s (cap). These are delays after measurement completion, not fixed wall-clock intervals. A warning begins at the second failed measurement. A fresh successful measurement clears it; stale success cannot.

Windows network address/availability changes and power suspend/resume invalidate the measurement generation, cancel in-flight probes and disable online launch. Network events coalesce through a 1 s delay. While suspended, no new measurement is scheduled. Resume requires a new measurement. Closing unsubscribes handlers and cancels probes.

A TCP measurement does not establish license checkout or VPN session identity. This version intentionally does not reconnect, change routes, start FortiClient automatically, kill CAD, or retry credentials. A future verified VPN provider must expose owned-session state and permitted reconnect semantics before transport recovery is wired in.

## Manual Windows validation
- Start with VPN connected; verify two ports and the 15 s cadence.
- Disconnect/reconnect an authorized VPN; verify stale readiness is cleared and the warning disappears only after a fresh success.
- Change Wi-Fi during an in-flight check and sleep/resume; verify no overlapping checks or stale success.
- Disconnect the network for several minutes; verify bounded retry intervals, no password prompts and no CAD termination.
- Close the window during an in-flight check; verify no later UI updates or unhandled exception.
- Launch SOLIDWORKS only after fresh network reachability; actual checkout remains vendor responsibility.
