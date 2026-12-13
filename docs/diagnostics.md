# Windows diagnostics

Manual, read-only report. GetBestInterface selects the best IPv4 route interface at collection time; adapter descriptions identify Fortinet/tunnel candidates heuristically, not authenticated VPN sessions. Direct campus access may be valid without a VPN. Registry 32/64 views of HKLM SOFTWARE/FLEXlm License Manager and process SW_D_LICENSE_FILE are classified separately; neither proves actual runtime precedence. DNS checks the known gateway and TCP samples measure connection setup latency only, not ping or throughput. Three samples are not long-term reliability evidence.

The report contains a UTC timestamp, enum classifications and aggregated TCP timings. No arbitrary addresses, DNS answers, host names, device identifiers, raw registry values, credentials or file paths. There is no telemetry or persistent log. User may copy the visible report. Cancellation closes the dialog; monitoring continues independently.

Manual tests: compare selected interface with route print in campus and VPN environments; test DNS failure, one-port failure, mixed/old/missing configuration, cancellation, clipboard failure. Check redaction. No real Windows tests completed yet.

References:
https://learn.microsoft.com/en-us/windows/win32/api/iphlpapi/nf-iphlpapi-getbestinterface
https://blogs.solidworks.com/products/solidworks/solidnetwork-license-snl-manager-troubleshooting-tips/
