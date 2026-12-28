<p align="center">
  <img src="assets/logo.png" alt="Strix 300 Control logo" width="128" />
</p>

<h1 align="center">Strix 300 Control</h1>

<p align="center">
  <strong>Lightweight native Windows tray utility for ASUS ROG Strix Fusion 300 — zero Armoury Crate bloat</strong><br />
  Manage playback &amp; microphone directly over Windows Core Audio (WASAPI), switch default devices in one click, mute with a global hotkey, apply a 10-band EQ via Equalizer APO, and inspect attached ASUS drivers/APOs safely.
</p>

<p align="center">
  <strong>Audio</strong> — Live playback &amp; mic sliders · Mute toggles · L/R &amp; mic VU peak meters · One-click default device switching<br />
  <strong>Hardware</strong> — Full `16-bit / 48 kHz / Stereo` native `usbaudio` support · Earcup hardware `7.1` &amp; volume sync · Read-only `MI_03` HID inspector<br />
  <strong>EQ</strong> — Optional 10-band graphic EQ + presets via open-source Equalizer APO (scoped strictly to `ROG Strix HS`)<br />
  <strong>Safety</strong> — Zero ASUS dependencies · Read-only driver diagnostics · Passive `RegisterHotKey` · Zero open network ports
</p>

<p align="center">
  <a href="README_CS.md">Czech documentation</a> ·
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="SECURITY.md">Security</a> ·
  <a href="PRIVACY.md">Privacy</a>
</p>

<p align="center">
  <img alt="Version" src="https://img.shields.io/badge/version-1.0.0-e62846" />
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows_10%2F11_x64-0078d4" />
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8.0-512bd4" />
  <img alt="Offline" src="https://img.shields.io/badge/network-100%25_offline-10b981" />
  <img alt="License" src="https://img.shields.io/badge/license-MIT-green" />
</p>

<p align="center">
  <a href="https://ko-fi.com/tarkin94"><img alt="Ko-fi" src="https://img.shields.io/badge/Ko--fi-Support_me-ff5e5b?logo=ko-fi&logoColor=white" /></a>
  <a href="https://paypal.me/Tarkin94"><img alt="PayPal" src="https://img.shields.io/badge/PayPal-Donate-00457C?logo=paypal&logoColor=white" /></a>
</p>

**[New in v1.0.0 · Initial release for ROG Strix Fusion 300 (`VID_0B05&PID_1859`)](CHANGELOG.md)**

Single-file native Windows executable (`289 KB`, zero external NuGet packages, zero background services). Controls your **ROG Strix Fusion 300** directly through Windows' built-in `usbaudio` and Core Audio APIs — replacing Armoury Crate for daily headset use without touching system drivers or services. [Release notes](CHANGELOG.md) · [Privacy](PRIVACY.md) · [Code signing policy](CODE_SIGNING.md) · [Removal](docs/UNINSTALL.md)

The portable EXE is unsigned. Keep Windows protections enabled and verify the SHA-256 checksum attached to the release.

**[Download v1.0.0 for Windows x64](https://github.com/Tarkin94-a11y/strix-300-control/releases/tag/v1.0.0)** · [Build from source](#build-from-source) · [Screenshot](#screenshot)

## Why No ASUS Driver Is Needed

On **ASUS ROG Strix Fusion 300** (`USB\VID_0B05&PID_1859`), the audio interface (`MI_00`) uses Microsoft's standard **`usbaudio`** driver (`wdma_usb.inf`) and supports exactly one native hardware format: **`16-bit / 48 kHz / Stereo`** on both playback and microphone (verified via `IAudioClient::IsFormatSupported`). Virtual `7.1` surround is handled by the headset's own hardware button/DSP, so you get **100% of the hardware's native audio quality** without Armoury Crate.

Armoury Crate only layers software DSP on top (`SAVITECH LHDC-X ASUS USB APO`, `ForteMedia FMUSBAPO`, and the `ROGAUDIOHID` wrapper with `ArmouryLiveUpdate.exe`), plus background services and helper processes.

## Features

- **Automatic headset detection (`VID_0B05&PID_1859`)** — live *Connected / Disconnected* badge, active audio format readout (`16-bit / 48 kHz / Stereo`), and hot-plug detection.
- **Playback control (`ROG Strix HS`)** — smooth volume slider with dB readout, mute toggle, stereo L/R peak VU meters, one-click *Set as Default Device* (Console, Multimedia, Communications), and shortcuts to Windows Sonic / Sound settings.
- **Microphone control** — volume slider with dB readout, mute toggle, live input VU meter, one-click default recording device switch, and an optional low-latency WinMM **sidetone / mic test** monitor (off by default).
- **10-band graphic EQ (optional Equalizer APO integration)** — built-in presets (*Flat, Gaming, FPS, Music, Movie, Communication, Bass Boost, Custom*), preamp slider, and automatic isolated config (`strix300_eq.txt` scoped via `Stage: post-mix` + `Device: ROG Strix HS`).
- **Read-only HID inspector (`MI_03`)** — shows manufacturer, product string, usage page/usage, and report lengths without transmitting unverified raw bytes to firmware. *(Direct red earcup LED toggling — Static / Breathing / Off — is intentionally omitted until verified via USB capture.)*
- **Read-only Armoury Crate diagnostics** — inspects attached drivers/APOs and running ASUS services/processes with a one-click clipboard report and link to the official ASUS Uninstall Tool. Never deletes files or modifies system services.
- **System tray & global hotkey** — dynamic tray icon (connected / mic muted / disconnected), right-click quick actions, minimize-to-tray, optional Windows startup (`HKCU\...\Run`), and passive `Ctrl+Alt+M` mic mute hotkey.

## Screenshot

<p align="center">
  <a href="assets/screenshots/v1.0/audio.png">
    <img src="assets/screenshots/v1.0/audio.png" alt="Strix 300 Control main window" width="760" />
  </a>
</p>

## Default Hotkey

| Hotkey | Action |
|---|---|
| `Ctrl+Alt+M` | Toggle microphone mute (can be disabled in Settings) |

## Build from source

Requires Windows 10/11 x64 and the [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
.\build.bat
```

The single-file executable and checksum are written to `dist\Strix300Control.exe` and `dist\Strix300Control.exe.sha256`.

## Documentation

- [Czech README](README_CS.md)
- [Changelog](CHANGELOG.md)
- [Security](SECURITY.md) · [Privacy](PRIVACY.md) · [Code signing](CODE_SIGNING.md) · [Uninstall](docs/UNINSTALL.md)

## Support the Project

If **Strix 300 Control** helps you drop Armoury Crate bloat, you can support future development:
- **Buy me a coffee on [Ko-fi](https://ko-fi.com/tarkin94)** or **support via [PayPal.me](https://paypal.me/Tarkin94)**:
  <br />
  <a href="https://ko-fi.com/tarkin94"><img src="https://img.shields.io/badge/Support_on-Ko--fi-ff5e5b?style=for-the-badge&logo=ko-fi&logoColor=white" alt="Support on Ko-fi" /></a>
  <a href="https://paypal.me/Tarkin94"><img src="https://img.shields.io/badge/Donate_via-PayPal-00457C?style=for-the-badge&logo=paypal&logoColor=white" alt="Donate via PayPal" /></a>
- Star this repository and share feedback in [Issues](https://github.com/Tarkin94-a11y/strix-300-control/issues).

---

## License

Released under the [MIT License](LICENSE) — Copyright (c) 2026 **Tarkin94-a11y**.
Provided *"as is"* without warranty of any kind.
