# Privacy and local data

**Strix 300 Control** is **100% offline**. It makes zero background network requests, opens zero listening TCP/UDP ports, requires no account, and collects no telemetry or analytics.

Local data stored by the app:
- `%APPDATA%\Strix300Control\settings.json` — UI preferences (minimize-to-tray, hotkey toggle) and EQ preset/band values.
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Strix300Control` — created only if you enable *Start with Windows*.
- `C:\Program Files\EqualizerAPO\config\strix300_eq.txt`, `strix300_ir.wav` (generated when Reverb is enabled), and a one-time `config.txt.strix300.bak` backup — created only if **Equalizer APO** is already installed and you modify DSP/EQ settings.
- `%APPDATA%\Strix300Control\vst\` — optionally scanned locally for user-provided VST2 plugin DLLs (`Compressor` / `Noise Gate`).

Audio level meters (`IAudioMeterInformation`) and the optional microphone monitor (off by default) operate purely in memory and never record or write audio to disk.

Clicking *Download Equalizer APO* or *Armoury Crate Uninstall Tool* opens the corresponding official web page in your default browser.

To delete all local data, see [UNINSTALL.md](docs/UNINSTALL.md).
