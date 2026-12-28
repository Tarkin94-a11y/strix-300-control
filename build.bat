@echo off
setlocal
cd /d "%~dp0"
dotnet publish Strix300Control.csproj -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist || exit /b 1
powershell -NoProfile -Command "$h=(Get-FileHash -Algorithm SHA256 -LiteralPath 'dist\Strix300Control.exe').Hash.ToLower(); \"$h  Strix300Control.exe\" | Set-Content -Encoding ascii 'dist\Strix300Control.exe.sha256'" || exit /b 1
echo Build ready in dist\Strix300Control.exe
endlocal
