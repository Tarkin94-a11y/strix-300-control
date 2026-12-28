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
  <img alt="Version" src="https://img.shields.io/badge/version-1.1.1-e62846" />
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows_10%2F11_x64-0078d4" />
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8.0-512bd4" />
  <img alt="Offline" src="https://img.shields.io/badge/network-100%25_offline-10b981" />
  <img alt="License" src="https://img.shields.io/badge/license-GPL--3.0--only-blue" />
</p>

<p align="center">
  <a href="https://ko-fi.com/tarkin94"><img alt="Ko-fi" src="https://img.shields.io/badge/Ko--fi-Support_me-ff5e5b?logo=ko-fi&logoColor=white" /></a>
  <a href="https://paypal.me/Tarkin94"><img alt="PayPal" src="https://img.shields.io/badge/PayPal-Donate-00457C?logo=paypal&logoColor=white" /></a>
</p>

**[New in v1.1.1 · Auto-enable DSP/EQ switches on slider adjust &amp; Equalizer APO `example.txt` warning](CHANGELOG.md)**

Single-file native Windows executable (`335 KB`, zero external NuGet packages, zero background services). Controls your **ROG Strix Fusion 300** directly through Windows' built-in `usbaudio` and Core Audio APIs — replacing Armoury Crate for daily headset use without touching system drivers or services. [Release notes](CHANGELOG.md) · [Privacy](PRIVACY.md) · [Code signing policy](CODE_SIGNING.md) · [Removal](docs/UNINSTALL.md)

The portable EXE is unsigned. Keep Windows protections enabled and verify the SHA-256 checksum attached to the release.

**[Download v1.1.1 for Windows x64](https://github.com/Tarkin94-a11y/strix-300-control/releases/tag/v1.1.1)** · [Build from source](#build-from-source) · [Screenshot](#screenshot)

## Why No ASUS Driver Is Needed

On **ASUS ROG Strix Fusion 300** (`USB\VID_0B05&PID_1859`), the audio interface (`MI_00`) uses Microsoft's standard **`usbaudio`** driver (`wdma_usb.inf`) and supports exactly one native hardware format: **`16-bit / 48 kHz / Stereo`** on both playback and microphone (verified via `IAudioClient::IsFormatSupported`). Virtual `7.1` surround is handled by the headset's own hardware button/DSP, so you get **100% of the hardware's native audio quality** without Armoury Crate.

Armoury Crate only layers software DSP on top (`SAVITECH LHDC-X ASUS USB APO`, `ForteMedia FMUSBAPO`, and the `ROGAUDIOHID` wrapper with `ArmouryLiveUpdate.exe`), plus background services and helper processes.

## Features

- **Device Settings (two-column layout)** — live *Connected / Disconnected* badge, playback & recording default device switches, volume sliders with dB readout, mute toggles, stereo L/R and mic VU peak meters, **Bit Depth / Sample Rate** readout (`16 Bits` / `48000 Hz`), **Listen to this device** (low-latency WinMM sidetone + gain slider), and shortcuts to Windows Sonic & Sound properties.
- **Per-app Channel Mixer** — built-in popup window listing active audio sessions routed to `ROG Strix HS` with individual volume sliders and mute toggles.
- **Sound Optimization profiles** — *Flat, FPS, Gaming, Racing, RPG, Movie, Music, Communication, Custom* + one-click *Reset*.
- **Channel Volume (`SL, RL, FL, FC, Sub, FR, RR, SR`, `-6` to `+9 dB`)** — per-channel gain sliders (`FL`/`FR` also adjust real Core Audio stereo balance immediately; all 8 channels apply via Equalizer APO).
- **Virtual Surround Sound + Spatial Test** — mid-side soundstage widening via Equalizer APO plus a synthesized Left → Center → Right **Test sound** button (complements the headset's physical `7.1` earcup button).
- **Bass Boost & Voice Clarity** — real low-shelf bass boost and speech-presence filters via Equalizer APO with automatic headroom preamp.
- **Algorithmic Convolution Reverb** — room presets (*Studio, Theater, Concert Hall, Stadium, Room, Cathedral*) + mix slider generating tiny normalized 48 kHz IR WAV files for Equalizer APO's native convolution engine.
- **10-band graphic EQ** — *Flat, Default, Gaming, FPS (Footsteps), Music, Movie, Voice, Bass Boost, Custom* + preamp + `32–16K` sliders scoped strictly to `Stage: post-mix` / `Device: ROG Strix HS`.
- **Microphone DSP (`Stage: capture`)** — **Perfect Voice** (rumble high-pass + mud cut + vocal presence + air shelf) via Equalizer APO.
- **Optional VST2 plugins (honest dynamic effects)** — Equalizer APO has no built-in dynamic compressor or noise gate, so **Compressor** and **Noise Gate** automatically activate if you place a compatible VST2 DLL (`reacomp-standalone.dll`, `LoudMax64.dll`, `reagate-standalone.dll`, or `rnnoise_stereo.dll`) into `C:\Program Files\EqualizerAPO\VSTPlugins\` or `%APPDATA%\Strix300Control\vst\`. Otherwise they clearly show `VST2 needed`.
- **Read-only HID inspector (`MI_03`) & Armoury Crate diagnostics** — inspects hardware descriptors, drivers/APOs, Equalizer APO/VST2 status, and running ASUS services/processes without modifying the system or sending unverified bytes to firmware.
- **System tray & global hotkey** — dynamic tray icon, quick *Channel Mixer* menu item, minimize-to-tray, optional Windows startup (`HKCU\...\Run`), and passive `Ctrl+Alt+M` mic mute hotkey.

## Screenshot

<p align="center">
  <a href="assets/screenshots/v1.1/audio.png">
    <img src="assets/screenshots/v1.1/audio.png" alt="Strix 300 Control v1.1.0 main window" width="900" />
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

Released under the [GNU GPL v3.0 only](LICENSE) — Copyright (c) 2026 **Tarkin94-a11y**.
Provided *"as is"* without warranty of any kind.

This version uses GPL-3.0-only. Earlier MIT releases retain their original terms. Third-party components retain their own licenses.
