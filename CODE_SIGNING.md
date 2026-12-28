# Code Signing Policy

Release builds of **Strix 300 Control** (`Strix300Control.exe`, currently `v1.0.1`) are **not Authenticode-signed**.

Because every unsigned release generates a new file hash without prior Microsoft SmartScreen reputation, Windows may display *"Windows protected your PC"*.

## How to verify before running
1. Verify the SHA-256 hash against `Strix300Control.exe.sha256` attached to the GitHub Release:
   ```powershell
   Get-FileHash -Algorithm SHA256 .\Strix300Control.exe
   ```
2. Inspect the reproducible build workflow in `.github/workflows/build-windows.yml`.
3. Optionally build from source locally with `build.bat` (requires .NET 8.0 SDK).

If code signing is introduced in a future release, the certificate fingerprint and verification steps will be documented here.
