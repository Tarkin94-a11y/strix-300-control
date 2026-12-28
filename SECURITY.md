# Security Policy

## Design guarantees
- **100% offline** — no HTTP clients, no telemetry, no update downloads, no open network ports. External URLs open in your default browser only when you explicitly click a button (*Download Equalizer APO*, *Armoury Crate Uninstall Tool*).
- **Standard user privileges** — runs `asInvoker` with no administrator requirement. Auto-start writes only to per-user `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- **Safe hardware interaction** — HID inspection on `MI_03` is strictly read-only; no unverified raw bytes are transmitted to headset firmware.
- **Read-only diagnostics** — driver, APO, service, and process inspection never modifies, disables, or removes system drivers or Armoury Crate components.
- **Passive hotkey** — uses `RegisterHotKey` (`Ctrl+Alt+M`) with no DLL injection or low-level keyboard hooks.

## Unsigned executable & SmartScreen
`Strix300Control.exe` is currently unsigned. See [CODE_SIGNING.md](CODE_SIGNING.md) for SHA-256 verification and building from source.

## Reporting a Vulnerability
Please report security issues privately via GitHub Security Advisories or contact **Tarkin94-a11y** on GitHub. Do not post private paths or personal data in public issues.
