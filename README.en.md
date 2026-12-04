# T-RAR

[简体中文](README.md) · **English**

A Windows desktop archiver by JackyLau. The layout follows 360 Compressor, RAR5
compression is native by default, and ZIP / 7Z / TAR / GZ / BZ2 / XZ are supported.

- Copyright: © 2026 JackyLau. All rights reserved.
- Version: 1.0.0
- Stack: C# / .NET Framework 4.8 / WinForms (no third-party runtime dependencies)
- Engines: 7-Zip 26.06 (bundled, GNU LGPL); librar5.dll (rars RAR5 encoder, Apache-2.0)

## Screenshots

![Empty state and recent files](docs/screenshots/01-empty.png)

![Browsing an archive](docs/screenshots/02-open-archive.png)

![Create archive dialog](docs/screenshots/03-compress-dialog.png)

![Installer](docs/screenshots/07-setup-welcome.png)

## Deliverables

| File | Description |
| --- | --- |
| dist/T-RAR-Setup-1.0.0.exe | Installer (GUI / silent install / uninstall) |
| dist/T-RAR-Portable-1.0.0.zip | Portable build (unzip and run; config goes to the data folder) |
| dist/T-RAR-Portable-1.0.0/ | Extracted portable folder (for testing) |

## Features

- Open and browse RAR, ZIP, 7Z, TAR, GZ, TGZ, BZ2, XZ, CAB, ISO, ARJ, LZH, Z, ZST
- Extract all, extract selection, one-click "extract to folder named after the archive", drag and drop
- Create RAR (default, native compression), ZIP, 7Z, TAR, GZ, BZ2, XZ
- Compression level, volumes, password, encrypted file names, solid archive and comments for RAR / ZIP / 7Z
- Append to and delete entries from existing ZIP / 7Z archives (RAR editing is not supported yet)
- Integrity testing (RAR repair is not supported yet)
- Archive conversion (RAR / ZIP / 7Z)
- Batch compress, batch extract, info panel, recent files, search
- Batch image compression (JPG / PNG / BMP, adjustable quality and longest edge)
- File MD5 calculation, copy and comparison against an expected value
- RAR-style file icons for RAR / ZIP / 7Z / TAR; cascading Explorer context menu
- Installer: desktop and Start menu shortcuts, context menu, default archive association with T-RAR icons, standard uninstaller
- Portable: portable.flag detection, settings in data\settings.ini, per-user (HKCU) context menu and icon registration

The UI contains no cloud scanning, online lookups, ads or telemetry.

## Source layout

    src/App/
      Program.cs                 Entry point, command line, exception handling
      MainForm.cs                Main window, open/extract/compress/delete/test/convert flows
      Theme.cs / VectorIcons.cs  Theme, vector icons, file type icons
      Controls/                  Owner-drawn list, sidebar, empty state, path bar, info panel
      Dialogs/                   Compress, extract, convert, settings, about
      Engine/                    7z invocation, librar5 P/Invoke, list parsing, settings
    src/Native/librar5/
      Cargo.toml                 librar5.dll (Rust cdylib)
      src/lib.rs                 CreateArchive() / RAR5 encoder calls
    src/Setup/
      Setup.cs                   Install/uninstall UI, registry, shortcuts, payload extraction
      setup.manifest             requireAdministrator
    build.ps1                    One-command build
    tests/EngineTests.cs         Engine integration tests (15 cases)

## System compatibility

| System | Support | Requirements |
|---|---|---|
| Windows 11 x64 | Supported | .NET Framework 4.8 |
| Windows 10 x64 | Supported | .NET Framework 4.8 |
| Windows 7 SP1 x64 | Compatible build | .NET 4.8, UCRT KB2999226, SHA-2 KB4474419 / KB4490628 |
| Windows 7 32-bit | Not supported | x64 builds only |

- Windows 7 uses the classic context menu; the T-RAR submenu works there
- 7-Zip 26.06 officially supports Windows 7
- librar5.dll is built for the Rust x86_64-win7-windows-gnu target, with Win8+ only API dependencies removed
- Windows 7 is out of official support; prefer controlled intranet or test environments

## Build

Requirements: Windows 10/11 x64, .NET Framework 4.8,
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe.
Building librar5.dll needs Rust 1.89+ / cargo (skipped when the DLL already exists).

    cd D:\harness\T-RAR
    powershell -ExecutionPolicy Bypass -File .\build.ps1

Build steps:

1. Compile the app with csc into build/payload/
2. Copy assets/engine (7z.exe, 7z.dll, 7-Zip license)
3. Generate src/Setup/payload.zip and embed it as an installer resource
4. Build librar5.dll (or reuse an existing DLL)
5. Compile dist/T-RAR-Setup-1.0.0.exe
6. Produce the portable folder and ZIP

## Tests

    csc /nologo /target:exe /codepage:65001 /out:build\EngineTests.exe ^
      /reference:System.dll /reference:System.Core.dll /reference:System.Security.dll ^
      tests\EngineTests.cs src\App\Engine\ArchiveModels.cs ^
      src\App\Engine\ProcessRunner.cs src\App\Engine\ArchiveEngine.cs ^
      src\App\Engine\Rar5Writer.cs src\App\Engine\Rar5Native.cs
    build\EngineTests.exe

Install / uninstall test:

    dist\T-RAR-Setup-1.0.0.exe /S /DIR=D:\Tools\JackyLau
    "D:\Tools\JackyLau\Uninstall.exe" /S

See docs/TEST-REPORT.md for details.

## RAR engine and licensing (important)

T-RAR writes and compresses RAR5 through **librar5.dll**:

- Exports `CreateArchive()`, called from T-RAR via P/Invoke
- Built on the [rars](https://github.com/bitplane/rars) 0.13.2 (Apache-2.0) RAR5 encoder
- Supports compression levels 0-5, passwords, encrypted file names, volumes, recovery records, solid archives and comments
- Does not depend on WinRAR and never calls or ships rar.exe
- Appending to, deleting from or repairing RAR archives is not supported yet; extract and rebuild instead

RAR is a trademark and proprietary format of RARLAB. RARLAB has publicly stated
that reverse-engineered implementations of RAR compression may violate its license.
rars is an independent Apache-2.0 implementation, but please confirm RARLAB's
licensing requirements before distributing RAR compression functionality.

7-Zip is distributed under GNU LGPL, copyright Igor Pavlov; see the LICENSES
folder in the package. The full rars license is in `LICENSES/rars-Apache-2.0.txt`.

## FAQ: RAR compression ratio shows 0.0%

1. Make sure `librar5.dll` (~10.8 MB) exists in the install directory. The old 1.46 MB package was store-only and never compressed.
2. Do not pick "Store (no compression)"; choose "Standard" or higher.
3. Already compressed files (JPG / PNG / MP4 / DOCX / XLSX / ZIP / 7Z) normally stay at 0.0% — that is expected.
4. Check the actual method with 7-Zip:

      7z l -slt your-file.rar

   - `Method = v6:...:m0`: stored, not compressed
   - `Method = v6:...:m3`: RAR5 compressed; if the ratio is still 0.0% the source is incompressible

5. Older versions may have written `Level=0` into `%APPDATA%\JackyLau\T-RAR\settings.ini`; current builds migrate it to 3 automatically. If it is still 0, delete that file and restart.

## File icons

.rar / .zip / .7z / .tar / .gz / .bz2 / .xz / .iso use the per-format icons from
[New7z](https://github.com/outsideoftime/new-7z) (MIT, Copyright © 2026 Wang Guoliang).
They are registered on install and reused in the archive list, info panel and recent files.

The New7z icon license is in `LICENSES/New7z-MIT.txt` and the attribution notice in
`LICENSES/New7z-Icon-Notice.txt`. New7z is not affiliated with this software.

#### No T-RAR submenu in the Windows 11 context menu

The new Windows 11 context menu does not load registry cascading menus
(SubCommands / ExtendedSubCommandsKey). This is a system limitation, not a T-RAR bug:

1. Temporary: right-click → **Show more options** to get the classic menu with the T-RAR submenu;
2. Permanent: T-RAR settings → enable **Use classic context menu**, then restart Explorer.
   The portable build asks on first run. It changes the context menu of all files and can be turned off at any time.

## Icons do not appear after install / in portable mode

The default app for .zip on Windows 11 is usually "CompressedFolder" (the yellow
zipped-folder icon), and the per-user UserChoice overrides any icon T-RAR registers.
The portable build writes no registry entries and does not touch UserChoice. To see
the New7z T-RAR icons:

1. Right-click .zip / .rar → Open with → choose T-RAR → Always use;
2. Or set .zip / .rar to T-RAR in Windows Settings → Default apps;
3. Settings → "Register / repair icons and menu" registers the HKCU menu and classes, but cannot bypass Windows UserChoice.

If .rar is associated with WinRAR, do the same to switch it to T-RAR.

## Portable build

When portable.flag exists:

- Config folder: `data` next to the executable
- No HKLM writes, no shortcuts
- Register the per-user context menu manually with `T-RAR.exe --register-shell` (HKCU)
- Remove it with `--unregister-shell`

## Known limitations

- No code signing, so Windows SmartScreen may warn about an "unknown publisher"
- The installer needs administrator rights (Program Files and HKLM)
- x64 builds only; Windows 7 needs SP1 plus the updates listed above
- Multi-volume archives must be opened from the first volume (.part1.rar / .001)
- Appending to, deleting from and repairing RAR archives is not supported; RAR format licensing follows RARLAB

## Copyright

© 2026 JackyLau. All rights reserved.

This software is independently developed and maintained by JackyLau. It may not be
sold or used commercially without written permission. Third-party components keep
their own licenses:

- 7-Zip (7z.exe / 7z.dll): GNU LGPL, Copyright © Igor Pavlov
- rars 0.13.2 (RAR5 encoder): Apache-2.0
- New7z archive icons: MIT, Copyright © 2026 Wang Guoliang

"RAR" and "WinRAR" are trademarks of RARLAB. This software is not affiliated with RARLAB.
