# Builds the program, signs it, builds the setup and signs that too.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish | Out-Null
if ($LASTEXITCODE) { throw 'publish failed' }
.\sign.ps1 (Resolve-Path publish\PrimeExtractor.exe)
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" /Q installer.iss
if ($LASTEXITCODE) { throw 'setup failed' }
.\sign.ps1 (Resolve-Path release\PrimeExtractor-Setup-1.0.0.exe)
