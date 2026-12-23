# Prime Extractor

A free archive manager for Windows with a classic layout: menu, big toolbar buttons, your folders and the inside of the archive in one list.

**Download:** get `PrimeExtractor-Setup-1.0.0.exe` from [Releases](../../releases/latest). It installs for the current user; no administrator needed.

## What it does

- Opens ZIP, RAR, 7z, ISO, TAR, GZ, BZ2, XZ, CAB and many more
- Makes ZIP and 7z, with password (AES-256), split volumes and self-extracting `.exe`
- Extract all or only the chosen files; add, rename and delete inside ZIP and 7z
- Mounts ISO, IMG and VHD images as a drive
- Right-click menu in Explorer: extract here, extract to a new folder, add to archive, mount
- Test, convert, find all archives on the PC, scan with Windows Defender, favorites, file report

It cannot create or repair RAR files.

## Windows warning

The program is signed with the author's own certificate, not one bought from a certificate authority, so Windows SmartScreen may say "unknown publisher". Choose *More info > Run anyway* if you downloaded it from this page. Compare the SHA-256 shown in the release notes.

## Building

Needs the .NET 10 SDK and Inno Setup 6. `dotnet test tests` runs the tests; `build.ps1` builds and signs the setup.

## Third-party

Archive work is done by [7-Zip](https://www.7-zip.org) 26.06 by Igor Pavlov, included unchanged in `src/engine` under the GNU LGPL with the unRAR restriction; see `src/engine/License.txt`. Source code of 7-Zip is available from www.7-zip.org.

Made by Dilshad.
