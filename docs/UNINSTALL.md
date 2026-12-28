# Uninstall / Odinstalace

**Strix 300 Control** is portable and does not install drivers, Windows services, or Program Files entries.

## Steps to remove completely
1. Right-click the tray icon and select **Exit**.
2. If you enabled autostart, turn off *Launch automatically on Windows startup (minimized)* before exiting, or delete the value:
   ```powershell
   Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Strix300Control' -ErrorAction SilentlyContinue
   ```
3. Delete `Strix300Control.exe`.
4. Optionally delete saved settings:
   ```powershell
   Remove-Item -Recurse -Force "$env:APPDATA\Strix300Control" -ErrorAction SilentlyContinue
   ```
5. If you used Equalizer APO integration, remove `Include: strix300_eq.txt` from `C:\Program Files\EqualizerAPO\config\config.txt` (or restore `config.txt.strix300.bak`) and delete `strix300_eq.txt`.
