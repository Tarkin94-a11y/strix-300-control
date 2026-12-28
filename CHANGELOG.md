# Changelog

All notable changes to **Strix 300 Control** are documented in this file.

## v1.1.1 — 2026-12-28

### Fixed / Improved
- **Auto-enable DSP/EQ toggles on slider adjustment** — moving any EQ, *Bass Boost*, *Voice Clarity*, *Reverb*, or *Perfect Voice* slider (or selecting a non-*Flat* EQ preset / reverb room) now automatically switches that effect's `ON/OFF` toggle to `ON`, preventing silent edits while bypassed.
- **Equalizer APO default `example.txt` warning** — status bar now displays a hint if an uncommented `Include: example.txt` is still active in `Equalizer APO\config\config.txt` (ignores commented `#` lines).

## v1.1.0 — 2026-12-28

Major feature release bringing full Armoury Crate-style *Device Settings* and *Sound Optimization* controls in a clean two-column dark UI — with zero Armoury Crate bloat.

### Added
- **Two-column Audio layout** (*Device Settings* + *Sound Optimization*) with custom dark ComboBoxes and compact ON/OFF switches.
- **Per-app Channel Mixer window** (`ChannelMixerWindow`) powered by `IAudioSessionManager2` / `ISimpleAudioVolume` (also accessible from the tray menu).
- **Bit Depth & Sample Rate display dropdowns** reflecting the verified USB hardware format (`16 Bits` / `48000 Hz`).
- **Sound Optimization profiles** (*Flat, FPS, Gaming, Racing, RPG, Movie, Music, Communication, Custom*) + **Reset** button.
- **8-channel volume sliders** (`SL, RL, FL, FC, Sub, FR, RR, SR`, `-6` to `+9 dB`) with direct Core Audio stereo balance for `FL`/`FR` and full multi-channel gains via Equalizer APO.
- **Virtual Surround Sound + Test sound** (`SpatialDemoService`) — mid-side widening via Equalizer APO and synthesized Left → Center → Right spatial test tone.
- **Bass Boost & Voice Clarity** vertical sliders + ON/OFF toggles (low-shelf and speech-presence filters with automatic preamp headroom).
- **Algorithmic Convolution Reverb** (`ImpulseResponseGenerator`) — *Studio, Theater, Concert Hall, Stadium, Room, Cathedral* room presets generating normalized 48 kHz stereo IR WAV files for Equalizer APO.
- **Microphone DSP (`Stage: capture`)** — **Perfect Voice** (high-pass + mud cut + speech presence + air shelf).
- **Optional VST2 plugin detection** for **Compressor** (`reacomp-standalone.dll`, `LoudMax64.dll`, etc.) and **Noise Gate** (`reagate-standalone.dll`, `rnnoise_stereo.dll`) — honestly displays `VST2 needed` when absent.
- **Driver & Settings tab** now reports Equalizer APO and detected VST2 plugin status.
- Updated screenshot: `assets/screenshots/v1.1/audio.png`.

### Fixed
- Guarded XAML control event handlers with `_uiReady` to prevent initialization-order events from firing before controls are constructed.
- Removed redundant `IsSystemSoundsSession()` call during audio session enumeration.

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
