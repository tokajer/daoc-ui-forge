# DAoC UI Forge (desktop)

Preview and editor for user-interface packages of *Dark Age of Camelot* — a
cross-platform desktop application for Windows and Linux.

The tool reads a UI package (XML, textures, fonts) and draws its windows the way
they look in the game, using the package's real textures and fonts. Windows and
templates can be edited and written back out.

The model is [DAoCEd](http://www.bradtownsend.com/daoced) by Brad Townsend. This
is the rewrite of the original single-file HTML app as a native application
(C# / .NET, Avalonia, SkiaSharp).

## Why a desktop app

The HTML version was complete and ran offline in a browser, but it had two
fundamental limits: it could not load straight from the game folder
(`ClientLoadAction`) and could not create TTF fonts (`CreateFontAction`). Both
become possible in the desktop version. On top of that SkiaSharp renders
identically on every platform — unlike two different system WebViews.

## Layout of the repository

```
src/
  DaocUiWerkstatt.Core/   platform-free logic, SkiaSharp only, testable
    Formats/    TGA/DDS decoders, TTF metrics
    Model/      Package, WindowDef, FontRef, XML helpers
    Ingest/     PackageLoader (folder + ZIP), path resolution
    Render/     element and window rendering (complete)
    Reference/  sample data from DAoCEd (embedded JSON)
  DaocUiWerkstatt.App/    Avalonia interface, Velopack updates
tests/
  DaocUiWerkstatt.Tests/  xUnit tests (decoders, ingest, metrics, rendering)
tools/
  DaocUiWerkstatt.SmokeTest/  renders a real package, writes PNGs
docs/
  ARCHITEKTUR.md          structure, format quirks, state of the port
.claude/skills/           the knowledge store for further work
```

`Core` deliberately references **no** UI library. That is what lets the format
tests run headless — the regression check that already uncovered losses of
function in the HTML version.

## Building and running

Requirement: the .NET SDK (target framework centrally in
`Directory.Build.props`).

```bash
dotnet restore
dotnet build
dotnet test                       # every format, ingest and rendering test
dotnet run --project src/DaocUiWerkstatt.App

# open a package right away, optionally jumping to one window
dotnet run --project src/DaocUiWerkstatt.App -- path/to/package community
```

## Shipping with Velopack

Updates run through [Velopack](https://velopack.io): a setup/exe on Windows, an
AppImage on Linux. Before the first release, point the feed source in
`src/DaocUiWerkstatt.App/UpdateService.cs` (`RepoUrl`) at the real GitHub
repository.

```bash
# once
dotnet tool install -g vpk

# Windows
dotnet publish src/DaocUiWerkstatt.App -c Release -r win-x64 -o publish
vpk pack --packId DaocUiWerkstatt --packVersion 0.1.0 --packDir publish --mainExe DaocUiWerkstatt.exe

# Linux
dotnet publish src/DaocUiWerkstatt.App -c Release -r linux-x64 -o publish
vpk pack --packId DaocUiWerkstatt --packVersion 0.1.0 --packDir publish --mainExe DaocUiWerkstatt
```

Details in [`docs/RELEASE.md`](docs/RELEASE.md).

## State of the port

The current state is always in [`FORTSCHRITT.md`](FORTSCHRITT.md) — that file
grows with every working session and is the entry point should a session get
lost.

Done and tested: TGA/DDS decoders, TTF line height, package ingest (folder +
ZIP) with every format rule, reference data, the complete drawing layer
(`ElementRenderer`, `WindowRenderer`), and the preview in the app with tab row
and element picking.

Next: the property editor, then saving and export. The knowledge behind all of
it is in `docs/ARCHITEKTUR.md` and in the skill under
`.claude/skills/daoc-format/`.

## Carrying on after an interrupted session

Should a chat get lost: open a new one, upload this repository and send the
ready-made prompt from
[`docs/WIEDEREINSTIEG.md`](docs/WIEDEREINSTIEG.md) as the first message. It
picks the work up exactly where it stopped — the state comes from
`FORTSCHRITT.md`, the format knowledge from the skill.

## Licence

Copyright (C) 2026 DAoC UI Forge contributors.

This program is free software: you can redistribute it and/or modify it under
the terms of the GNU General Public License version 3 as published by the Free
Software Foundation. It is distributed in the hope that it will be useful, but
WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or
FITNESS FOR A PARTICULAR PURPOSE. See [`LICENSE`](LICENSE) (GPL-3.0) for the
full text.

*Dark Age of Camelot* is a trademark of its respective owners; this tool has no
connection to them.
