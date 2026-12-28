<img src="src/DaocUiForge.App/Assets/logo.svg" width="96" alt="">

# TokaZerk DAoC UI Forge

Preview and editor for user-interface packages of *Dark Age of Camelot* — a
cross-platform desktop application for Windows and Linux.

The tool reads a UI package (XML, textures, fonts) and draws its windows the way
they look in the game, using the package's real textures and fonts. Windows and
templates can be edited and written back out.

![The game view: a Full HD screen with the windows of a package](docs/images/game-view.jpg)

- **Editor** for windows, controls, templates, textures, fonts and files, with undo
- **Preview** compared pixel by pixel with a running game client
- **Game view** that opens, moves and fills the windows as if you were playing
- **Folder, ZIP or 7z** in, changed files or a ZIP out; untouched files stay byte for byte
- **Reload** the package last opened with one click
- **English and German** interface
- **Reports new versions**; the AppImage updates itself

The model is [DAoCEd](http://www.bradtownsend.com/daoced) by Brad Townsend. This
is the rewrite of the original single-file HTML app as a native application
(C# / .NET, Avalonia, SkiaSharp).


## Download and updates

Setup for Windows and AppImage for Linux are on the
[releases page](https://github.com/tokajer/daoc-ui-forge/releases). Versions with
`-beta` in their name are pre-releases.

On start the program looks for a newer version and reports it in a bar. The AppImage
can install it itself when it closes or with "Restart now", Windows opens the download page. "Report beta
versions too" in the settings decides whether pre-releases count. Until you change it,
a beta reports betas and a release only releases.

An opened ZIP or 7z is unpacked into a cache on the disk (`~/.cache/daoc-ui-forge`,
on Windows the temp folder), which keeps the memory use low. The cache is deleted
when another package is opened or the program ends. A folder is read in place.

## Layout of the repository

```
external/
  daoc-ui-forge-core/ submodule: DaocUiForge.Core, platform-free logic,
                      SkiaSharp and SharpCompress (7z) only, with its own xUnit tests (decoders,
                      ingest, editing, rendering)
src/
  DaocUiForge.App/    Avalonia interface, Velopack updates
tests/
  DaocUiForge.Tests/  xUnit tests against a real package, skipped without one
tools/
  DaocUiForge.SmokeTest/  renders a real package, writes PNGs
docs/
  images/                 the pictures in this file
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
git submodule update --init       # once after cloning, and after pulls that move the core
dotnet restore
dotnet build
dotnet test                       # against the package in ui-files/custom or $DAOC_PKG
dotnet test external/daoc-ui-forge-core/tests/DaocUiForge.Core.Tests   # format, ingest, rendering
dotnet run --project src/DaocUiForge.App

# open a package right away, optionally jumping to one window
dotnet run --project src/DaocUiForge.App -- path/to/package community
```

## Working in the editor

![The editor with a button selected and its properties open](docs/images/editor.jpg)

The windows are listed on the left and the controls of the selected window below
them, with the divider between the two movable. A window the client no longer
uses is marked "not used".

**Mouse in the preview**

| Action | Effect |
|---|---|
| Click, click again | select an element, then the one underneath |
| Drag | move the whole window on the stage |
| Ctrl + drag, or drag with "Move elements" on | move the element; edges snap to neighbours |
| Drag a handle | resize |
| Double click | open the window a button leads to |
| Click on a tab | switch the tab |
| Right click | element menu |
| Ctrl + wheel | zoom |

**Keys in the preview:** arrows move by 1 px, with Shift by 10 px. Ctrl+C, X, V
and D copy, cut, paste and duplicate. Delete, Esc and Ctrl+S do the usual.

**Pickers ("...")** show what is chosen: a template as its picture, an event as the
window it opens. Events are grouped and found by the game command too (`/bonuses`).
A field only offers the type of template it can hold.

![Picking the event of a button, with the window it opens](docs/images/event-picker.jpg)

**Properties** stand on the right as a grid like DAoCEd's. The groups start folded,
a click on the title opens one. The arrow at the top folds the whole pane away.

## The game view (F11)

It shows a Full HD screen with the windows a player has open
in the game, each at its place. "Default layout" (R) restores that arrangement,
Esc toggles the main menu. Buttons open their windows, X closes them, dragging any
spot moves them, tabs and check boxes react. Tooltips of values and spell effects,
drop-down lists, the zone map, the war map and the inventory work as in the game.

| Tooltip of a value | Tooltip of a spell effect | Options with four quickbars |
|---|---|---|
| ![Dexterity with its bonuses](docs/images/tooltip-value.jpg) | ![A buff with its spell](docs/images/tooltip-effect.jpg) | ![Choosing the key of a quickbar](docs/images/options.jpg) |

**Keys**

| Key | Effect |
|---|---|
| Esc | main menu |
| R | default layout |
| C | close all windows |
| P | stop and start the play |
| V | set the value of an adapter |
| 4 | fourth quickbar |
| F4 | show or hide the properties |
| H | hide the bar at the bottom |
| Enter | type in the chat |
| Ctrl+Z, Ctrl+Y | undo, redo |
| F11 | back to the editor |

**It plays by itself.** Health, power, endurance, the group, the target, buffs and
clocks move as if someone were running and fighting, and the combat window logs it.
Shift + right click sets the value of the element under the mouse; a value set by
hand stays.

**It can be edited.** With "Properties" on, a click shows the element in the property
grid, and a change is drawn at once. Ctrl + right click goes back to the editor with
the element selected.

**Windows** have their own context menu on a right click: transparency of window and
text, font size, default channel, new, renamed and deleted chat windows, messages and
channels with their colours. The chat takes text, its two buttons offer channels and
emoticons, and it can be resized at its corners. `/realm`, `/relic` and `/bonuses`
answer in the info window. The wheel scrolls lists and chats.

**Quickbars** and the row of spell effects are drawn as the client draws them, which
has no XML for them. The fourth quickbar of the Eden server is optional: "4th quickbar"
in the bar, the key 4 or the "4" in the options window shows it, and the choice is
kept. The switches 1 to 3 there show and hide the other bars. Each bar has its key, and
choosing one that is taken swaps the two. The arrows turn the ten pages of a bar.

The icons, zone maps and some textures come from an installed game. Its folder is set
in the settings; without it placeholders stand in.

## Shipping with Velopack

Setup, AppImage and updates are made with [Velopack](https://velopack.io). Publishing
a release on GitHub with a tag like `v1.2.3` or `v1.2.3-beta1` builds both and attaches
them. To pack by hand:

```bash
# once
dotnet tool install -g vpk --version 0.0.1053   # same version as the Velopack package

# Windows
dotnet publish src/DaocUiForge.App -c Release -r win-x64 --self-contained -o publish
vpk pack --packId DaocUiForge --packTitle "TokaZerk DAoC UI Forge" --packVersion 0.1.0 --packDir publish --mainExe DaocUiForge.exe --icon src/DaocUiForge.App/Assets/logo.ico

# Linux
dotnet publish src/DaocUiForge.App -c Release -r linux-x64 --self-contained -o publish
vpk pack --packId DaocUiForge --packTitle "TokaZerk DAoC UI Forge" --packVersion 0.1.0 --packDir publish --mainExe DaocUiForge --icon src/DaocUiForge.App/Assets/logo.png
```

Details in [`docs/RELEASE.md`](docs/RELEASE.md).

## State of the port

The current state is always in [`FORTSCHRITT.md`](FORTSCHRITT.md) — that file
grows with every working session and is the entry point should a session get
lost.

Done and tested: TGA/DDS decoders, TTF line height, package ingest (folder,
ZIP and 7z) with every format rule, reference data, the complete drawing layer
(`ElementRenderer`, `WindowRenderer`), editing in the preview and in the
property editor, undo, saving and export, and the game view.

The knowledge behind all of it is in `docs/ARCHITEKTUR.md` and in the skill under
`.claude/skills/daoc-format/`.

## Carrying on after an interrupted session

Should a chat get lost: open a new one, upload this repository and send the
ready-made prompt from
[`docs/WIEDEREINSTIEG.md`](docs/WIEDEREINSTIEG.md) as the first message. It
picks the work up exactly where it stopped — the state comes from
`FORTSCHRITT.md`, the format knowledge from the skill.

## Licence

Copyright (C) 2026 TokaZerk DAoC UI Forge contributors.

This program is free software: you can redistribute it and/or modify it under
the terms of the GNU General Public License version 3 as published by the Free
Software Foundation. It is distributed in the hope that it will be useful, but
WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or
FITNESS FOR A PARTICULAR PURPOSE. See [`LICENSE`](LICENSE) (GPL-3.0) for the
full text.

The symbols of the toolbar are from
[Material Design Icons](https://pictogrammers.com/library/mdi/) (Apache License 2.0).

*Dark Age of Camelot* is a trademark of its respective owners; this tool has no
connection to them.


## If you like my work you can

[![Buy me a coffee](https://img.buymeacoffee.com/button-api/?text=Buy%20me%20a%20coffee&emoji=☕&slug=tokajer&button_colour=1e4c7a&font_colour=ffffff&font_family=Inter&outline_colour=ffffff&coffee_colour=FFDD00)](https://www.buymeacoffee.com/tokajer)
