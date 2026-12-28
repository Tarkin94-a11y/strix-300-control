<p align="center">
  <img src="assets/logo.png" alt="Strix 300 Control logo" width="128" />
</p>

<h1 align="center">Strix 300 Control</h1>

<p align="center">
  <strong>Lehká nativní aplikace do systémové lišty Windows pro sluchátka ASUS ROG Strix Fusion 300 — bez balastu Armoury Crate</strong><br />
  Ovládání hlasitosti a mikrofonu přímo přes Windows Core Audio (WASAPI), přepnutí výchozího zařízení jedním klikem, globální zkratka ztlumení mikrofonu, volitelný 10pásmový EQ přes Equalizer APO a diagnostika ovladačů ASUS.
</p>

<p align="center">
  <a href="README.md">English README</a> ·
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="SECURITY.md">Bezpečnost</a> ·
  <a href="PRIVACY.md">Soukromí</a>
</p>

<p align="center">
  <img alt="Verze" src="https://img.shields.io/badge/version-1.1.1-e62846" />
  <img alt="Platforma" src="https://img.shields.io/badge/platform-Windows_10%2F11_x64-0078d4" />
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8.0-512bd4" />
  <img alt="Offline" src="https://img.shields.io/badge/network-100%25_offline-10b981" />
  <img alt="Licence" src="https://img.shields.io/badge/license-GPL--3.0--only-blue" />
</p>

<p align="center">
  <a href="https://ko-fi.com/tarkin94"><img alt="Ko-fi" src="https://img.shields.io/badge/Ko--fi-Support_me-ff5e5b?logo=ko-fi&logoColor=white" /></a>
  <a href="https://paypal.me/Tarkin94"><img alt="PayPal" src="https://img.shields.io/badge/PayPal-Donate-00457C?logo=paypal&logoColor=white" /></a>
</p>

**[Stáhnout v1.1.1 pro Windows x64](https://github.com/Tarkin94-a11y/strix-300-control/releases/tag/v1.1.1)** · [Sestavení ze zdrojového kódu](#sestavení-ze-zdrojového-kódu)

## Proč není potřeba ovladač z Armoury Crate

Sluchátka **ASUS ROG Strix Fusion 300** (`USB\VID_0B05&PID_1859`) používají na audio rozhraní `MI_00` standardní Microsoft **`usbaudio`** ovladač (`wdma_usb.inf`). Ověřeno přes `IAudioClient::IsFormatSupported`: jak přehrávání, tak mikrofon podporují jediný nativní formát **`16-bit / 48 kHz / Stereo`**, takže bez Armoury Crate využíváš **100 % hardwarové kvality zvuku**. Virtuální `7.1` se přepíná přímo fyzickým tlačítkem na levém náušníku.

Armoury Crate nad standardní ovladač přidává jen softwarové APO efekty (`SAVITECH LHDC-X ASUS USB APO`, `ForteMedia FMUSBAPO`), `ROGAUDIOHID` obálku s `ArmouryLiveUpdate.exe` a běžící služby/procesy na pozadí.

## Hlavní funkce

- **Automatická detekce sluchátek (`VID_0B05&PID_1859`)** — živý stav *Připojeno / Odpojeno*, aktuální formát a hot-plug detekce.
- **Přehrávání (`ROG Strix HS`)** — posuvník hlasitosti s dB, ztlumení, L/R peak VU metry, přepnutí na výchozí zařízení jedním klikem a zkratky do Windows Sonic / vlastností zvuku.
- **Mikrofon** — úroveň s dB, ztlumení, živý vstupní VU metr, přepnutí výchozího vstupu a volitelný **odposlech (test mikrofonu)** přes WinMM (ve výchozím stavu vypnutý).
- **Kompletní optimalizace zvuku** — dvousloupcové rozložení s profily (*Flat, FPS, Gaming, Racing, RPG, Movie, Music, Communication, Custom*), tlačítkem *Reset*, 8kanálovou hlasitostí (`SL–SR`), *Virtual Surround Sound* s testovacím zvukem, *Bass Boost*, *Voice Clarity*, konvolučním *Reverbem* (*Studio, Theater, Concert Hall, Stadium, Room, Cathedral*), 10pásmovým EQ (`32–16K`), *Channel Mixerem* pro jednotlivé aplikace a mikrofonním *Perfect Voice* (plus volitelná podpora VST2 pluginů pro *Compressor* a *Noise Gate*).
- **LED & HID (`MI_03`)** — pouze pro čtení zobrazuje parametry řadiče (`UsagePage 0x000C`, `16 B In / 16 B Out`). Do firmwaru se záměrně neposílají neověřené bajty pro LED (Statická / Dýchání / Vypnuto lze bezpečně doplnit po zachycení USB paketu).
- **Diagnostika ovladačů (pouze pro čtení)** — vypisuje připojené ovladače, APO a běžící služby/procesy Armoury Crate s možností zkopírovat report a odkazem na oficiální *Armoury Crate Uninstall Tool*. Sama nic nemaže ani nemění.
- **Systémová lišta & zkratka** — ikona měnící se podle stavu (připojeno / ztlumený mikrofon / odpojeno), globální zkratka `Ctrl + Alt + M` pro ztlumení mikrofonu a volitelné spouštění po startu Windows.

## Ukázka

<p align="center">
  <a href="assets/screenshots/v1.1/audio.png">
    <img src="assets/screenshots/v1.1/audio.png" alt="Strix 300 Control okno" width="900" />
  </a>
</p>

## Sestavení ze zdrojového kódu

Vyžaduje Windows 10/11 x64 a [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
.\build.bat
```

Výsledné single-file EXE a kontrolní součet najdeš v `dist\Strix300Control.exe` a `dist\Strix300Control.exe.sha256`.

## Poznámka k podpisu

Přenosný soubor `Strix300Control.exe` není digitálně podepsaný. *(Od verze `v1.0.1` je uživatelské rozhraní aplikace kompletně v angličtině.)*

Před spuštěním ověř SHA-256 hash z přílohy vydání na GitHubu — podrobnosti v [CODE_SIGNING.md](CODE_SIGNING.md). Odstranění aplikace a dat najdeš v [docs/UNINSTALL.md](docs/UNINSTALL.md).

## Licence

Vydáno pod licencí [GNU GPL verze 3 (GPL-3.0-only)](LICENSE) — Copyright (c) 2026 **Tarkin94-a11y**.
Poskytováno *„tak jak je“*, bez jakékoli záruky.

Pro tuto verzi platí GPL-3.0-only. Dřívější vydání pod MIT i komponenty třetích stran si ponechávají původní licence.
