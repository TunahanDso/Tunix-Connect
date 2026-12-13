# Irmak Edition desktop v0.7

- Home: network evidence, online launch, explicit offline launch, save warning and recheck.
- Connection: known YTU profile, official VPN launch, gateway evidence and detailed diagnostics.
- License: official client workflow, reported return-date reminder, clear reminder and offline launch.
- Settings: dark/light colors and independent network/borrowing notifications; explicit tray and exit actions.

Theme and notification preferences are stored locally for the current user. A failed write keeps the selected settings for the current session and displays an error. No network credentials in preferences. Disabling balloon notices does not disable monitoring, save warnings or date reminders.

Vector shield is embedded in XAML. Tray icon and executable still use the existing system/default icon pending packaging. Standard title bar and native date/choice controls intentionally retained. DPI manifest requests PerMonitorV2 and normal user privilege, not proof of tested scaling. High contrast/assistive technology support requires manual validation; live-region attributes do not guarantee announcements.

Acceptance on Windows: keyboard traversal, focus visibility, 100/125/150/200% DPI and mixed monitors, narrow screen, scrolling without clipped controls, both themes, settings persistence/corruption handling, notification toggles, every existing action, sleep/resume, tray hide/exit and diagnostic dialog. No claimed visual or runtime pass until tested.
