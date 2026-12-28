# Changelog

All notable changes to **Strix 300 Control** are documented in this file.

## v1.0.1 — 2026-12-28

### Changed
- **Full English localization** — translated the entire UI, navigation tabs, playback/microphone cards, tray context menu, EQ presets (*Flat, Gaming, FPS (Footsteps), Music, Movie, Voice, Bass Boost, Custom*), Equalizer APO output comments, error/status messages, clipboard diagnostics report, and package description into English.
- Updated `assets/screenshots/v1.0/audio.png` with the English main window capture.
- Added automatic preset name migration from legacy Czech preset names saved in `settings.json`.

## v1.0.0 — 2026-12-28

Initial public release — lightweight native Windows 10/11 x64 tray replacement for ASUS Armoury Crate on **ROG Strix Fusion 300** (`USB\VID_0B05&PID_1859`).

### Added
- **Core Audio (WASAPI) playback & mic control** — volume sliders with dB readout, mute toggles, real-time L/R and mic VU peak meters, hot-plug detection, and one-click default device switching (`IPolicyConfig`).
- **Optional low-latency mic monitor (sidetone)** — WinMM loopback test toggle with gain slider (disabled by default).
- **10-band graphic EQ integration** — built-in presets (*Flat, Hry, FPS (kroky), Hudba, Film, Komunikace, Bass Boost, Vlastní*) + preamp slider writing an isolated `strix300_eq.txt` scoped to `Stage: post-mix` / `Device: ROG Strix HS` when **Equalizer APO** is installed.
- **Read-only HID inspector (`MI_03`)** — reports manufacturer, product, usage page/usage, and report lengths without sending unverified bytes to firmware.
- **Read-only Armoury Crate diagnostics** — inspects attached audio/HID drivers, Savitech LHDC-X APO, ForteMedia FMUSBAPO, and running ASUS services/processes with clipboard export.
- **Tray icon & global hotkey** — dynamic multi-state icon (connected / mic muted / disconnected), `Ctrl+Alt+M` mic mute hotkey (`RegisterHotKey`), minimize-to-tray, and optional per-user autostart (`HKCU\...\Run`).
- **Custom dark theme & multi-resolution EXE icon** (`assets/strix_300.ico`).
- **Zero external NuGet dependencies** — single-file `.NET 8` framework-dependent executable (`289 KB`).
