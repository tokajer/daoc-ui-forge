---
name: daoc-format
description: >
  The knowledge store for developing TokaZerk DAoC UI Forge (a desktop port to
  C#/.NET, Avalonia, SkiaSharp). Holds the goal, the source, the
  architectural decisions and the hard-won quirks of the DAoC UI format.
  ALWAYS consult it before working on ingest, rendering, decoders or
  geometry — these rules are not obvious and have already been
  rediscovered the expensive way once.
---

# TokaZerk DAoC UI Forge — developer skill

## 1. Goal

A cross-platform desktop application (Windows + Linux) that loads DAoC
user-interface packages, draws their windows **pixel-exact as in the game**, and
allows editing windows, elements, templates, colours and textures. The result is
written out as changed XML files or as a ZIP.

The model is DAoCEd by Brad Townsend. The predecessor of this project is a
complete single-file HTML app (`daoc-ui-editor.html`, ~3500 lines) that ran
offline in a browser. This desktop version takes over all of its format logic and
lifts the two limits that only the browser had.

## 2. Source

The HTML version is the **authoritative reference** for every behaviour. When
something is unclear while porting, the rule is: look in the original first, then
transfer — do not reconstruct from memory.

- Original: `daoc-ui-editor.html` (in the original repository `daoc-ui-werkstatt.zip`)
- Architecture and format notes of the original: `docs/ARCHITEKTUR-original.md` there
- Inspection scripts of the original: `tools/features.js`, `check.js`, `audit.js`
- DAoC documentation: <https://www.darkageofcamelot.com/xml-user-interface/>

The ported counterparts in the current repository:

| Original (JS)                       | Ported (C#)                                     | Status |
|-------------------------------------|-------------------------------------------------|--------|
| `decodeTGA`                         | `Core/Formats/TgaDecoder.cs`                    | done, tested |
| `decodeDDS`                         | `Core/Formats/DdsDecoder.cs`                    | done, tested |
| `ttfLineHeight`                     | `Core/Formats/TtfMetrics.cs`                    | done, tested |
| `putImageData` + flipping           | `Core/Formats/BitmapBuilder.cs`                 | done |
| `ingest`, `findTpl`                 | `Core/Ingest/PackageLoader.cs`                  | done, tested |
| `normPath`, `findFile`              | `Core/Ingest/FileResolver.cs`                   | done |
| `tx`, `sub`, `nameOf`               | `Core/Model/Xml.cs`                             | done |
| `windows[]`, `templates{}`, `fonts{}` | `Core/Model/Package.cs`, `WindowDef.cs`       | done |
| `A`, `COLORS`, `EVENTS`, `BUFFERS`  | `Core/Reference/*.json` + `ReferenceData.cs`    | done |
| `slice`, `loadTex`                  | `Core/Render/TextureCache.cs`                   | done, tested indirectly |
| `drawHResize/VResize/FullResize/Area`| `Core/Render/NineSlice.cs`                     | done, tested indirectly |
| `num`, `pt`, `rgba`, `Math.round`   | `Core/Render/RenderMath.cs`                     | done, tested |
| `fontInfo`, `fontPx`, `fontLine`    | `Core/Render/FontProvider.cs`                   | done, tested |
| label drawing (CSS line box)        | `Core/Render/TextDrawer.cs`                     | done, tested indirectly |
| `adapterOf`, `dummyFor`             | `Core/Render/SampleData.cs`                     | done, tested |
| global switches, DOM nodes          | `Core/Render/RenderContext.cs`, `RenderOptions.cs` | done |
| CSS stand-ins (stripes, borders)    | `Core/Render/Placeholders.cs`                   | done |
| `renderEl` (core, type dispatch)    | `Core/Render/ElementRenderer{,.Images,.Text,.Controls}.cs` | done, tested |
| `renderWindow`                      | `Core/Render/WindowRenderer.cs`                 | done, tested |
| `#stage`, `#canvasHost`, picking    | `App/PreviewControl.cs`                         | done |
| `drawTabBar`, `#dims`, view switches| `App/MainWindow.axaml{,.cs}`                    | done |
| `check.js` (smoke test on a package)| `tools/DaocUiForge.SmokeTest`, `RealPackageTests.cs` | done |
| `ensure`, `setSub`                  | `Core/Editing/XmlEdit.cs`                       | done, tested |
| inspector toolbar (DAoCEd actions)  | `Core/Editing/ElementEditor.cs`                 | done, tested |
| `buildWindowGroup` (rename, delete) | `Core/Editing/PackageEditor.cs`                 | done, tested |
| `tplItems`, `adItems`, `evItems`    | `Core/Editing/ChoiceList.cs`                    | done, tested |
| `renderInspector`, `field`, `colorRow` | `App/PropertyEditor.cs`                      | done |
| `drawElTree`                        | `App/ElementTreeView.cs`                        | done |
| `pickFrom`                          | `App/PickerDialog.cs`                           | done |
| `serializeFile`, `#bSave`, `#bZip`  | `Core/Editing/PackageWriter.cs`                 | done, tested |
| save/export buttons, dirty guard    | `App/MainWindow.axaml{,.cs}`                    | done |
| `#bReport` (inspection report)      | `Core/Inspection/InspectionReport.cs`, `App/ReportDialog.cs` | done, tested |
| `drawTplList`, `renderTplInspector` | `Core/Editing/TemplateCatalog.cs`, `App/TemplateEditor.cs` | done, tested |
| `drawTexList`, `renderTexInspector` | `Core/Editing/TextureCatalog.cs`, `App/TextureView.cs` | done, tested |
| `switchPanel` (the three lists)     | `App/MainWindow.axaml{,.cs}`                    | done |
| `#bNewTpl` (create a template)      | `Core/Editing/TemplateCatalog.Create`           | done, tested |
| `#mAsset` (bind a texture)          | `Core/Editing/TextureCatalog.Create`            | done, tested |
| `prompt()` (ask for a name)         | `App/PromptDialog.cs`                           | done |
| `TabEditor` (DAoCEd, not the HTML)  | `Core/Editing/TabEditor.cs`                     | done, tested |
| `AddWindowWizard` (DAoCEd)          | `Core/Editing/PackageEditor.CreateWindow`, `App/NewWindowDialog.cs` | done, tested |
| `StaticFileImageDef` (no branch in the HTML) | `ElementRenderer.StaticFileImage`      | done, tested |
| `SettingsDialog` (DAoCEd)           | `Core/Settings/AppSettings.cs`, `App/SettingsDialog.cs` | done, tested |
| template preview (neither has one)  | `Core/Render/TemplatePreview.cs`, `App/TemplateEditor.cs` | done, tested |
| `fillPreviewPopup` (DAoCEd)         | `App/ElementMenu.cs`                            | done |
| `AdapterEditDialog` (DAoCEd)        | `Core/Reference/TestValues.cs`, `App/TestValueDialog.cs` | done, tested |
| Textureeditor (DAoCEd)              | `Core/Editing/TextureCoordinates.cs`, `App/TextureCoordinateDialog.cs` | done, tested |
| Ressourcen change/delete (DAoCEd)   | `TextureCatalog.Edit`/`Delete`, `App/TextureFileDialog.cs` | done, tested |
| include chain (DAoCEd's window list)| `Core/Inspection/IncludeChain.cs`               | done, tested |
| `ShowLogAction`, `Log`, `LogDialog` | `Core/Diagnostics/Log.cs`, `App/LogDialog.cs`   | done, tested |
| `GameDir` (`ClientLoadAction`)      | `Core/Ingest/GameFolder.cs`                     | done, tested |
| `ImportFileAction`, `Importer`      | `Core/Editing/ResourceImport.cs`, `App/FileView.cs` | done, tested |
| resource list (DAoCEd has none)     | `Core/Editing/FileCatalog.cs`                   | done, tested |
| `CreateFontAction` (see §5c)        | `Core/Editing/FontCatalog.cs`, `App/FontDialog.cs` | done, tested |
| `PreviewAction`, `WindowStack`, `CloseAllAction` | `App/PreviewWindow.cs` (game view, F11), `App/WindowStack.cs` | done |
| which event opens which window (neither has it) | `Core/Model/WindowEvents.cs`          | done, tested |
| where the client puts its windows    | `Core/Model/ScreenLayout.cs`, `Core/Reference/layout.ini` | done, tested |
| moving and resizing with the mouse  | `Core/Editing/ElementGeometry.cs`, `App/PreviewControl.cs` | done, tested |
| tab assignment moved in one step    | `Core/Editing/TabEditor.MoveMember`             | done, tested |
| the interface in a second language  | `Core/Localization/Strings.cs` + `de/*.json`    | done, tested |
| undo/redo (neither original has one)| `Core/Editing/UndoStack.cs` + `PackageLoader.Reindex` | done, tested |

## 3. Technical decisions (and why)

- **C# / .NET, Avalonia, SkiaSharp.** A single rendering backend (Skia) draws
  identically on Windows and Linux. For a pixel-exact UI reproduction that is the
  decisive point. Tauri/WebView was rejected because Windows (WebView2) and Linux
  (WebKitGTK) differ in exactly that: presentation.
- **Core without a UI reference.** `DaocUiForge.Core` references only
  SkiaSharp and SharpCompress (7z), never Avalonia. That is what lets format tests run headless, and it
  is the regression check that uncovered a silent loss of function in the original
  (see `features.js`). Do not soften this separation.
- **The target framework centrally** in `Directory.Build.props`. Moving to a new
  .NET is one line.
- **Reference data as embedded JSON**, not as a block of code. The DAoCEd tables
  are large and pure data.
- **The standard library rather than third-party packages** where possible:
  `System.IO.Compression` (ZIP), `System.Xml.Linq` (XML).
- **Package files stay on disk** (`Model/PackageFiles.cs`). Only XML and
  imported files are in memory. A folder is read in place, an archive is
  unpacked into `Ingest/PackageCache.cs` and that goes with `Package.Dispose`.
  Use `Files.Keys`/`SizeOf`; going through the pairs reads every file.
- **SharpCompress 0.50.12, not 1.0.0**: 1.0.0 is older and unpacks a solid 7z
  again for every file.
- **Updates through Velopack.** Windows = setup/exe, Linux = AppImage.
  `VelopackApp.Build().Run()` MUST run before any Avalonia initialisation in
  `Program.Main`. Feed source (GitHub releases) in `App/UpdateService.cs`,
  `RepoUrl`.
- **English is the language of the project** (2026-07-30). Code, comments,
  documentation and the interface are English; German is planned as a second,
  selectable language. Sample values are English too — the game is, and a UI
  editor has to show the string widths that will actually occur.

## 4. The DAoC format — the hard rules

These points were worked out the hard way. Preserve them while building further.
Details and provenance in `docs/ARCHITEKTUR.md` §3; here the short version as a
checklist.

### Loading
- **uimain.xml inside the package is not authoritative** — the patch overwrites
  it. Do not use it as an include root.
- **Load only the XML in the root folder** (smallest path depth). Subfolders
  (`NF`, `OF`, `Options`) are variants → skip them. An earlier include-chain
  approach hid 54 of 107 windows.
- Collect templates **generically**: everything ending in `Template` (except
  `WindowTemplate`). A fixed list of types misses some (~40 types).
- **A dot-prefixed path segment is not a package file**
  (`PackageLoader.IsPackageFile`), on both ways in, folder and ZIP. A package
  folder is very often a working copy: the reference package carries a 90 MB
  `.git`, and its files were read into `Package.Files`, which is what a ZIP
  export writes and what `FileResolver.Find` falls back to by bare file name.
  Nothing the client reads is dot-prefixed; the format names its assets as
  plain relative paths, and no `<File>` of the reference package is an
  exception. `..` is excluded with them, so a ZIP cannot reach outside itself.
- **A folder the user named is left out too, and that one is a setting, not a
  rule** (`PackageLoader.DefaultSkippedFolders`, `AppSettings.SkipFolders`). The
  dot rule can be a rule because it says something about the format;
  "node_modules" says something about one ecosystem, and a loader that knows
  such names has stopped describing the format and started keeping a list. The
  reference package's `picker/node_modules` is 7,135 of its 10,439 files, all of
  them formerly in `Package.Files` and in every ZIP export. Keep this list in
  the settings, visible and editable, and keep the log line for it separate from
  the dot rule's: the two answers come from different authorities.

### Names
- The window id is `<Name>` or the short form `<n>`, **not** `<WindowId>` (which
  is not unique — four windows share one in `context_window.xml`).
- With duplicate template names the **last one loaded** wins.
- Case is irrelevant → `ByNameLc`.

### Geometry
- `OffsetRight`/`OffsetBottom` are **anchors**, not mirrored positions.
  `OffsetBottom` always measures from the bottom edge. Apply `OffsetRight`
  **only** without `TopLeft`, otherwise button rows tip over.
- `TitleHeight` is a **drag zone**, not a visible bar. Do not paint it.
- `GrowWidth`/`GrowHeight`: the element grows **by what the window gained**, it
  does not stretch to the window edge. At the declared window size a growing
  control is exactly as large as it declares. DAoCEd's
  `ControlNode.getAlignedBounds` handles centring and the two offsets and does
  not look at the flags at all, and all 102 growing elements of the reference
  package declare a size on the axis they grow on — nothing relies on being
  stretched. Reading it the other way made the three text areas of
  `community_window` 593 x 347 instead of 583 x 95 and laid them on top of one
  another. In the content calculation only the **starting point** counts,
  otherwise the size ratchets up.
- Content extent only from **visible** elements (hidden tabs would stretch the
  window).
- **Windows do not grow to their content.** What does not fit reaches out of
  the frame. Only `<WindowId>MiniInfo` is sized by its content, and that one
  exception is not measured in the game yet.
- **`CenterHorizontally` on a label centres in one of two boxes.** With a fixed
  `<Width>` the text is centred inside its own box, which stays at `Position.X`.
  With `GrowWidth` the element is centred in the window.
- A label's `<Height>` is neither a layout size nor a clip: the client draws the
  text in full (measured 2026-12-27; it was read as a clipping frame before).
  Overlaps are normal. **Without one the box is as tall as the text**: `px + 3` for the first
  line and a line advance for every further one. Nothing wraps
  (`white-space:pre`), so the line count is the number of breaks plus one. Until
  2026-09-08 the fallback was one line whatever the text said, which left the
  lower half of a multi-line label unclickable and short in the overflow
  measurement.

### Fonts
- `<TTFFont><Height>` is the **font size in pixels** — the pixel size the client
  hands the rasteriser. The line ADVANCE follows: `Height × lineHeightEm`, where
  `lineHeightEm = (ascender − descender + lineGap) / unitsPerEm` (from
  `TtfMetrics.LineHeightEm`).
- **The first baseline sits one whole ascender below the top of the element**,
  and the ascender is rounded UP to whole pixels (FreeType's `FT_PIX_CEIL`,
  GDI's `tmAscent`). No CSS line box, no half-leading, no centring in `<Height>`.
- **This was the other way round until 2026-08-07** and drew every label ~25 %
  too small and 1–3 px too high. The HTML original divided because a browser can
  be given a font size and a `line-height` but never a baseline; that
  approximation was carried into the port as if it were the format. Settled by
  measuring `summary.xml` against the running game
  (`ui-files/screenshots-ingame/summary_ingame.png`): with `tokafontbold10`
  (`<Height>10`, `TokaFontBold.ttf`, upem 1000, hhea ascender 1025, capHeight
  698) the digits are **7 rows** tall, which is `698/1000 × 10`, and their top
  edge sits at `ceil(1025/1000 × 10) − 7` below the element. All four labels of
  that window now land on the exact rows the game puts them on
  (`RealPackageTests.TheLabelsOfSummaryLandWhereTheGamePutsThem`).
- **`<EndAligned>` in the Def does not align anything** — from the same
  measurement. Both of `summary.xml`'s end-aligned labels draw their text
  starting at `Position.X` (measured 14 and 14, against 18 and 17.4 if `<Width>`
  were a box to align in). `<Width>` is no more a layout box for a label than
  `<Height>` is. The HTML original read the tag as a right alignment, and the
  port did too until 2026-08-07. **The flag inside the `<Alignment>` block is a
  different thing and still aligns** — that block is DAoCEd's own alignment
  editor, and no element of the reference package carries `EndAligned` there.
  Pinned by `WindowRendererTests.EndAligned_DoesNotMoveTheTextInsideItsWidth`.

- **Every glyph advances by whole pixels: `floor(width) + 1`.** A digit of
  exactly 6.0 px takes 7. This is why text set with fractional advances came out
  too narrow, by up to 10 px on a long label.
- **Text has no shadow.** The 1 px shadow came from the HTML original's
  stylesheet.
- **The client's line height is `ceil(ascender) + ceil(descender)`**
  (`TextDrawer.ClientLineHeight`). Button captions sit at
  `floor((H - lineHeight) / 2)`. The row pitch of a list is
  `lineHeight + LinePadding`, the first row starts one `LinePadding` down, and
  the height of an icon in the row does not matter.
  Without a font (`<TextFont><Name>` empty) a line counts 12 px. An icon takes
  the list's own `<IconSize>` when there is no icon template, else 16 px.
- **Text areas wrap**, labels do not.
- **A check box keeps `<TextOffset>` and `<TextAlignment>` inside the template's
  `<Font>` block**, not beside it.

### Window chrome and controls
- The client draws `window_close`, `window_move` and the `resize_*` templates
  flush with the window corners.
- A scrollbar comes from the list's own template and is right-aligned. The arrow
  of a combo box stands beside the field, not in it.
- **A button, check box or tab has four looks**: `Normal`, `NormalHighlit`,
  `Pressed`, `PressedHighlit`, each with its own texture and font colour.

### The client's window arrangement (`[Panels]` of a character's .ini)
Measured 2026-12-27 by loading such a block into the client. `layout.ini` is one
of them (2560x1440) and the reference for the game view; no file of the client
is read at run time.
- Usually `x,y,open,window alpha,font alpha`, then width and height for windows
  that can be resized. "Open" is field 3 for `Compass` and field 4 for `CustomN`,
  `MapWindow`, `GroupBuffs`, `Quiver`, `BazaarQuery`, `GroupSettings`,
  `CasualGroupFinder` (counted from 0).
- `Stats=x,y,open,page`: page 0-5 is the `stats_*` window below `stats_index`,
  in the order attributes, inventory, spec, combat, spells, group.
- `ChatWindowN=name,x,y,w,h,...`: field 8 is 1 for a window of its own. The
  others at the same place are its tabs.
- `CharInfo` is `summary`, `LagMeter` is `performance`, `TimeDisplay` is `clock`.
- The quickbars are drawn by the client, no package window stands behind them.

### What the client adds at run time
In `Reference/client.json` and `ClientData`, measured or taken from the game.
- **War map** (`realmwar_*`): keeps, towers and gates all declare position 0,0.
  Their places are fixed per page and relative to the map tile; a click area has
  the symbol's id plus 2000. Symbols without a fixed place stay hidden.
- **Map window**: the picture is `maps/<rNNN|zNNN>.dds`, chosen by the list with
  id 1001. The XML names only the stand-in.
- **Combo boxes** hold no entries in the XML, and lists no column positions.
- **Tooltips** hang on `<ToolTipID>`: 1-8 attributes, 9-17 resistances.
- **The inventory page has no XML.** Pure green in `pperdoll.bmp` is transparent.
- **Eden's fourth quickbar** shifts everything below the switches in
  `options_window` by 52 px, only when the window is exactly 390x600 with the
  switches in their usual place. The three switches are replaced by four with a
  key list each, plus "Shift paging".
- **Some buttons carry no event**: the client knows them by window and control id
  (`stats_attributes` 1001 = options, table in `WindowEvents.Buttons`).
- **Icons** are 32 px cells, 100 to a sheet (`icons/spl_0.bmp`, ...); the sheet
  follows from the hundred of the id (`GameIcon.Sheets`). `brdr_0` holds the frames.
- **A tree** uses `IconTemplateName` + `LinePadding` as its row pitch and starts at
  `OffsetY`; names too long lose whole letters. Lists use the text line.
- **Sliders**: the knob runs from 15 px to 16 px before the end (vertical: 11 px
  each), in `<Numticks>` steps.
- **Context menus**: `<ContextTemplateName>` of the window, `default_context`
  without one, `main_chat_context` for the main chat tab. Entries are known by
  control id (`WindowEvents.SubMenu`). A click beside a menu closes it.
- **Transparency**: "window alpha" fades all pictures and "font alpha" all text of
  a window. In the chat only the log and the active tab fade, per tab.
- **Chat**: broken lines are indented by one space; only the main window has an
  input line, elsewhere the log runs down to 4 px above the edge.
- **`train` and `quest` are not read any more**: `training_window` and
  `new_quest_journal` replaced them.

### Textures
- TGA/DDS are decoded by us (done). Nine-slice backgrounds (`FullResizeImage`) are
  **tiled, not stretched**.
- **A template named by another template must be drawn by its own shape**
  (`NineSlice.ShapeOf`/`DrawTemplate`). A `<BackgroundTemplate>` name may lead
  to any of the four shapes, and the caller cannot know which. Guessing
  `DrawArea` asks for one slice as large as the whole control — and Skia clamps
  a source rectangle to the bitmap and shrinks the destination with it, so the
  result is a small stamp rather than nothing, which is far harder to spot.
- **The client starts from its own `ui/uimain.xml`, not from the package's.**
  76 files are read whether or not the package includes them
  (`IncludeChain.ClientIncludes`). Without them the editor marked windows as
  "not included" that the game opens.
- **Which files the client actually reads is the `<Include>` chain from
  `uimain.xml`** (`Core/Inspection/IncludeChain.cs`), and DAoCEd builds its
  window list from it. Loading here stays on the root-depth rule above, because
  the chain hides 58 of the reference package's 105 files; the difference is
  reported, not enforced.
- **`ListBoxHeaderTemplate` names its texture `<Texture><Name>`**, where every
  other template type names it `<Texture><TextureName>`. DAoCEd's
  `ListboxheadertemplateNode.loadTexture` reads `new StringProperty(e, "Name")`
  and it is the only one of its ten node classes that does; the reference
  package has 111 `<Texture><Name>` blocks, 103 of them the top-level texture
  registry and the remaining 8 exactly these header templates. Reading only the
  usual spelling left all seven column headers of `community_window`'s guild
  list as hatched "texture missing" cells. `NineSlice.TextureNameOf` resolves
  both, and takes `<Name>` only INSIDE a `<Texture>` block so it cannot collide
  with the template's own name one level up.
- **A list box with a column header draws its body BELOW the header band, not
  behind it.** The switch is `<HeaderHorizResizeTemplate>`: DAoCEd's
  `ListboxtemplateNode` reads `HeaderHeight`, `HeaderBackgroundTemplate`, the
  `HeaderControl`s and the two row templates only inside
  `if (getChild(e, "HeaderHorizResizeTemplate") != null)`, and `hasSpecialStuff()`
  asks nothing else — a `<HeaderHeight>` on its own changes nothing.
  `ControlListboxdef` then hands `drawFullAtHeight` the height
  `H − HeaderHeight` and the start `HeaderHeight`, and paints the header band
  over the top from `HeaderBackgroundTemplate` (falling back to the body's own
  background). **Where the columns sit horizontally is the one thing the format
  does not say**: it declares `HeaderLeftOffset`/`HeaderRightOffset` and DAoCEd
  reads neither, putting header *i* at the hard-coded `10 + 50 * i` — which is
  why seven columns end halfway across the list in its preview. The client
  sizes them from the run-time table (`HeaderHorizResizeTemplate` is the handle
  to drag them by), so any preview has to choose; here they are spread evenly
  between the two offsets the format does declare. The caption is a sample like
  any other — DAoCEd's own answer is the literal word "Test" for every column.
  Pinned by `ElementRendererTests.AListBoxWithAColumnHeader_…` plus its
  counter-check and `RealPackageTests.TheGuildListOfCommunity_…`.
- Textures referring into the Atlantis game folder
  (`atlantis/emoticons.tga`, `atlantis/smallarrows.dds`) are **correct**, merely
  unloadable without the game folder → mark the element with hatching and report
  the texture separately. (In the desktop version they become loadable later
  through `ClientLoadAction`.)

### Colours and the tab row
- **An undeclared colour is WHITE.** DAoCEd's `ColorProperty` starts at
  r=g=b=a=255 and only overwrites those channels it finds in the XML, so a
  missing `<Color>`, a missing `<ColorNormal>` and an unparsable one all come
  out white. The port carried three warm tones over from the HTML original's
  stylesheet (`#f0e6d0`, `#e8dcc0`, `#c8bfa8`) and gave every undeclared text a
  golden tint the game does not have — `ElementRenderer.TextDefault` is white,
  and `ElementRendererTests.TextWithoutAColour_IsWhite` keeps it there.
- **A tab's label colour belongs to its BUTTON TEMPLATE, not to the tab row.**
  `ControlTabsdef` reads `buttonTemplate.getColor(14)` — index 14 is
  `ColorNormal` — and draws every tab in it. Here the active tab already
  carries the `Pressed` texture, so it takes `ColorPressed` with it; both were
  hard-coded before, the inactive one in that same golden tan.
- **`<TabXOffset>` is the OVERLAP of two neighbouring tabs**, not a margin in
  front of the first: `ControlTabsdef` puts button *i* at
  `i * Size.X − i * TabXOffset` and starts at 0. The row was drawn with a
  leading offset and a 1 px gap, which spread eight tabs 48 px too wide.
  **`<TabYOffset>` exists in the template (default 2) and `ControlTabsdef`
  never reads it** — the buttons sit at the top of the `TabsDef` box, and the
  control area begins **one pixel above their lower edge**
  (`drawFullAtHeight`, start `Size.Y − 1`, height `H − Size.Y + 1`), so the
  buttons stand on its frame instead of on top of it.
- **A `TabsDef` lands at TWICE its `<Position>`.** The client lays the buttons
  and the control area out from the control's own position a second time,
  inside the box it has already put the control in; `<Width>`/`<Height>` stay
  as declared, only the origin moves. **DAoCEd does not do this** —
  `ControlNode.getAlignedBounds` knows only the two centring flags and the two
  offsets — so its preview and the HTML original both put the row too high,
  and the port did too until 2026-08-07. Settled by measuring
  `ui-files/screenshots-ingame/community_ingame.png`: the declared box is
  (4,15) 590 x 368 in a 605 x 410 window, and all four edges of the drawn
  control sit at (8,30)–(598,398). Corroborated by `training_window`, where
  the doubling explains the layout and the declared position does not: its
  vertical slider spans y 156–486 inside a doubled box of 140–490, while the
  declared box (70–420) would cut 66 px off it and drive the row through the
  header panel. This is what made `community_window`'s REFRESH button look
  wrong — the button was always in the right place, the tab frame was crossing
  it. Pinned by `ElementRendererTests.ATabsDef_LandsAtTwiceItsPosition` and
  `RealPackageTests.TheTabRowOfCommunityLandsWhereTheGamePutsIt`.

### States and adapters
- Effect templates (`*_mez`, `*_diz`, `*_psn`, `*_ns`): effect N on sprite level
  N, level 0 empty. Two families, with 16 px and 10 px rows.
- Multi-level `StatusIcon`: `level = round(value/max × (levels−1))`.
- `<ColorAdapter>group_colorN` overrides a fixed `<Color>`.
- Run-time fields (`StateAdapterName`, `OnHeaderClickEvent`, `BufferName`) do
  nothing without the game, but stay editable in the editor.

## 5. Traps from the original (do not repeat them)

- **Never replace blocks of text by character position**, always by a unique
  search pattern. In the original that is how `colorRow` and its call sites were
  overwritten without the syntax or id check noticing.
- In the original `renderWindow` was `async` and called without `await`; a
  `renderSeq` counter aborted superseded runs. **In the C# version load textures
  up front and draw synchronously** — then this concurrency trap goes away. Should
  rendering ever become async, rebuild the abort mechanism.
- **`Math.Round` is not `Math.round`.** C# rounds to even (0.5 → 0), JavaScript
  always up (0.5 → 1), and for negative values the two differ again (−1.5 → −2
  against −1). Wherever the original rounds, `RenderMath.JsRound` belongs —
  otherwise centred elements and sprite levels sit a pixel off. Introduced with
  the `ElementRenderer` on 2026-07-29 and covered by a test.
- **`childElementCount` in the original does not mean "something was drawn".**
  `drawHResize`/`drawVResize`/`drawFullResize`/`drawArea` always return a host
  `<div>`, which the caller mostly appends unconditionally. For plain image and
  button elements the count is therefore never 0, and the "texture not in the
  package" marker hanging off it fails precisely where it was meant to fire. Only
  the branches where the author additionally wrote `if(...childElementCount)` mark
  anything at all. Anyone porting from it: first work out what the condition
  actually means.
- **`tx` trims — and destroys alignment doing so.** DAoC packages align text with
  leading spaces: `<Data>         %</Data>` in `custom3_window.xml` pushes the
  per-cent sign behind the number in front of it. Because `tx` in the original
  trims without exception, the HTML version shows "% 87" instead of "87 %". In the
  C# version display text (`<Data>`/`<Label>`/`<Text>`) therefore goes through
  **`Xml.TxDisplay`**: single-line values are left alone, multi-line ones are
  trimmed (there the break is only XML indentation). `Xml.Tx` still trims —
  numbers, names and yes/no fields need it.
- **A CSS class in the original does not mean there is a rule for it.** The corner
  buttons of the window frame (`MoveButton`, `CloseButton`, the resize buttons)
  create `<div class="wbtn wclose">` and relatives — and the entire stylesheet
  holds **not one rule** for `.wbtn`, `.wmove`, `.wclose`, `.wsize`. Those buttons
  therefore have no size and no colour there (what the CLIENT draws is in §4); nothing becomes visible. Anyone
  "rebuilding" them invents pixels: the format names only
  `ResizeButtonOffsetX/Y`, no size. That is why the `WindowRenderer` passes the
  values on as `WindowChrome` and paints nothing. Before porting anything
  CSS-borne, check whether the rule exists at all.
- **`el.style.width` is often empty in the original — and empty counts as 0.** The
  overflow measurement in `renderWindow` reads the style values back; without
  `<Width>` there is nothing there, and `parseFloat('')||0` gives 0. In the
  browser the content then reached out of the frame unnoticed (nothing clips it),
  but it no longer fits into an image. When porting a measurement that reads style
  values back, always ask whether a value was ever there.
- **A write target the reader does not consult is a silent no-op.** The original
  picks where to put an adapter with
  `tx(def,'AdapterName')!=='' ? 'AdapterName' : tx(def,'Adaptername')!=='' ? … : 'Adapter'` —
  but its `tx` is case-insensitive, so those two branches can never come apart, and
  the fallback `<Adapter>` is not the tag its own reader looks at first. Same shape
  for events (`<ActionCode>`, which does not occur in real packages at all). The
  ported `XmlEdit.AdapterKey`/`EventKey`/`TextKey` write into the tag the file
  already uses and fall back to the name real packages use. **Whenever a value can
  live under more than one tag, check that writing and reading agree** — the symptom
  is a field that accepts input and changes nothing.
- **The original's window rename does not survive a reload.** Its inspector writes
  `<WindowId>` (line 2571); its loader takes the id from `<Name>`/`<n>` and falls
  back to `<WindowId>` only when there is no name (line 1094). For every window that
  has a name — nearly all of them — the file still carries the old one afterwards.
  And `<WindowId>` is not unique. `XmlEdit.WindowIdKey` writes the tag the id came
  from.
- **The original writes UTF-8 under an ISO-8859-1 header.** Its `serializeFile`
  hands a JavaScript string to a `Blob`, and the browser encodes that as UTF-8 —
  while the declaration it keeps (or prepends) says `ISO-8859-1`. Every umlaut in
  a saved file therefore contradicts its own header, and 97 of the 105 files of
  the reference package are already in that state. `PackageWriter` takes the
  encoding **from the bytes** (`PackageLoader.XmlEncodingOf`), not from the
  declaration: repairing it would rewrite files nobody touched, and mixing the
  two would give one file in two encodings. Before porting anything that writes
  text, ask what encoding the bytes actually have.
- **The original's inspection report only knows the windows you opened.** Its
  `missingTex` is a set that `slice` fills **while drawing** (line 924), and
  `#bReport` reads it. A package that was loaded and never clicked through
  therefore reports "no missing textures" no matter how many are missing.
  `InspectionReport.Build` draws every window first, which is what makes the
  numbers mean anything — and is why it takes a few seconds and returns a value
  instead of writing into the interface.
- **Deleting the only window of a file loses the deletion.** The original builds
  its save list from `windows.filter(w=>w.dirty)`. Remove the last window of a
  file and no dirty window names that file any more, so it is never written.
  `PackageEditor.DeleteWindow` therefore notes the file itself in
  `Package.DirtyFiles`, and `PackageWriter.ChangedFiles` reads both. The same
  hole swallows files that hold nothing but templates — which is why
  `Package.Docs` keeps every parsed document, not only those a window points at.
- **The template pane of the original loses templates in three ways.** Its
  "apply XML" writes the parsed node back under the *old* key
  (`templates[t.type][t.nm]=nn`), so renaming a template in that box leaves the
  package pointing at the new node under the old name and nothing finds it under
  the new one. Its delete does `delete byName[t.nm]` outright, which — with
  duplicate names, where the last one loaded wins (§4) — throws away the entry of
  a template that is still there. And its "used in" list asks four tags, two of
  which are the same question (`tx` is case-insensitive), while its own renderer
  honours six: `TemplateName`, `HRButtonTemplateName`, `ImageAreaTemplateName`,
  `BackgroundTemplateName`, `ForegroundTemplateName`, `IconTemplateName`.
  `TemplateCatalog` re-reads name and type from the new XML, hands the lookup to
  a surviving namesake, and asks all six tags.
- **Its two "create" actions ask an exact-keyed question about a
  case-insensitive table.** `#bNewTpl` refuses a name with `if(byName[nm])`,
  where `byName` is keyed exactly — and then writes `byNameLc[nm.toLowerCase()]`
  as well, which is the table every lookup falls back to (`findTpl`, line 1115).
  Creating "Button_Bag" beside an existing "button_bag" therefore passes the
  check and takes the old template's place: every element referring to it
  silently draws the new empty one. `#mAsset` has the identical shape with
  `textures`/`texturesLc`. `TemplateCatalog.NameTaken`/`TextureCatalog.NameTaken`
  ask the table the answer will come out of. **Whenever a check guards a
  write, check that both look the name up the same way.**
- **Its texture use count only sees what sits below a template.** `drawTexList`
  walks `templates` and counts the `<TextureName>` under each — so an element
  naming its texture directly counts as zero and the list says "unused". In the
  reference package that is 18 of 878 references. `TextureCatalog.UseCounts`
  counts across the whole document.
- **An assignment naming a tab that is not there hides its element, it does not
  free it.** `<TabControl>` maps a `ControlId` onto a `TabId`, and the drawing
  pass hides an element whose tab ids do not include the active tab
  (`WindowRenderer.HiddenByTab`). An element with **no** assignment is visible
  everywhere; an element assigned to an id no `<Tab>` carries is visible
  **nowhere**, because that id can never become the active one. The two look
  alike in the file and are opposites on screen. DAoCEd's `TabEditor` edits the
  tabs and the assignments as separate lists and so loses elements on every
  renumber and every delete; `Core/Editing/TabEditor.cs` carries the
  assignments along.
- **A new window has to be announced, and not in `uimain.xml`.** The client
  reads windows through an include chain, so a file nobody includes is a window
  the editor shows and the game never loads — with nothing on screen saying so.
  DAoCEd's `AddWindowWizard` writes the entry into `assets.xml`, and that is the
  right file for the reason §4 gives: the patch overwrites `uimain.xml`, so an
  include written there survives until the next patch and no longer.
  `PackageEditor.IncludeHost` prefers `assets.xml` and falls back to whichever
  root file carries the fullest include list, never `uimain.xml`. **Its own
  trap:** with `assets.xml` missing the wizard logs a warning and throws the
  whole window away — the file is never written, and the work is gone over a
  package layout it did not expect. Here the window is created either way and
  the missing announcement is said.
- **The client knows exactly twenty custom windows**, `custom0_window` through
  `custom19_window` (`SelectName.MAX_CUSTOM_WINDOWS`). The name is therefore
  something to pick from what is free, not something to type. The reference
  package uses all twenty.
- **The box of an element is not always as large as `<Width>`.** `renderEl` sets
  `el.style.width` only under `if(w)`. Without `<Width>` the box was content-wide
  (CSS shrink-to-fit) — `overflow:hidden` clips nothing there, and horizontal
  alignment has no effect. Clipping to 0 makes text fields vanish. For alignment
  `w = 0` nevertheless still applies (the original deliberately writes `w||0`).

## 5c. Two of DAoCEd's own tools that are not worth copying

- **`CreateFontAction` writes `test.jpg`.** Its `FontGeneratorDialog` picks a
  system font, a style and a size, and its `FontGenerator` then renders the
  characters into a bitmap and writes the result to a hard-coded `test.jpg` in
  the working directory — a format the client does not read, with no route into
  the package at all. It is an unfinished experiment, and porting it faithfully
  would port something that has never been useful. What the format actually
  wants is a `<TTFFont><Name><File><Height>` declaration, which is what
  `Core/Editing/FontCatalog.cs` does; `ResourceImport` puts the TTF itself in.
- **`ClientLoadAction` only starts `camelot.exe`.** It reads
  `Settings.getProperty("GameDir")` and executes the client. The useful thing
  about that setting is the folder itself: a package legitimately points at
  `atlantis/emoticons.tga`, which the game has and the package does not (§4).
  `Core/Ingest/GameFolder.cs` indexes it so those elements draw — **indexed,
  never loaded**, because a DAoC installation is gigabytes and anything in
  `Package.Files` becomes part of the package for `PackageWriter`. A ZIP export
  must never ship the game's artwork.

## 5b. Traps of the port itself (found the hard way)

- **`.ToString()` on a number is locale-dependent.** Where the decimal separator is
  a comma, `5.5.ToString()` gives "5,5" and `RenderMath.Num` reads it back as 5.
  Every number written into the XML goes through the invariant culture
  (`XmlEdit.SetSub(node, double, …)`). `InvariantGlobalization` currently hides
  this — and has to come off for the German interface.
- **An Avalonia `TextBox` raises `TextChanged` after the initial value.** It fires
  once more while the template is applied, carrying the value that was already
  there. Subscribing after setting `Text` is not enough. Acting on that event wrote
  every field of the property editor back on its first build: windows were marked
  dirty untouched, and `<Width>`/`<Name>` elements appeared in files that had none.
  **A handler that writes must compare first** (`PropertyEditor.Field`).
- **A control derived from a themed Avalonia control needs `StyleKeyOverride`.**
  The template is looked up by the exact type, so `ElementTreeView : ListBox` found
  no theme and drew nothing at all — an empty pane with the items present and
  invisible. `protected override Type StyleKeyOverride => typeof(ListBox);`
- **Preserved whitespace makes structural edits leave their indentation
  behind.** Because the loader parses with `LoadOptions.PreserveWhitespace` (the
  thing that makes byte-exact saving possible at all), the indent in front of an
  element is a text node of its own. `def.Remove()` followed by
  `other.AddBeforeSelf(def)` moves the element but not its indent — two elements
  end up on one line and the diff covers half the file. Nothing of it is visible
  in the editor. The rule: an element travels with the whitespace in front of it
  and lands in front of the whitespace of the element it displaces
  (`XmlEdit.MoveAfter`/`MoveBefore`/`InsertAfter`/`RemoveWithIndent`).
- **`XNode.ToString()` rewrites every line break to `Environment.NewLine`.**
  LINQ-to-XML builds its writer settings from the `SaveOptions` and never
  touches `NewLineHandling`, which therefore stays at `Replace` with
  `NewLineChars` defaulted to the local line ending. Because the loader
  preserves the file's whitespace as text nodes, **every one of those breaks was
  being rewritten** — so a package stored with LF, saved on Windows, came back
  with CRLF in all 105 files. The exact opposite of what `PackageWriter`
  promises, and it passed on Linux for the same reason it failed on Windows, so
  only CI ever saw it (ten red tests). `PackageWriter.Body` now serialises
  through an `XmlWriter` with `NewLineHandling.None`; the source bytes decide
  the line ending and nothing else gets a say. **Anywhere XML is written for
  keeping rather than for showing, set `NewLineHandling.None`** — that includes
  test helpers, which have the same trap and hide it the same way.
- **A blank line between entries is not a level of indentation.** Preserved
  whitespace means the text node in front of an element carries the empty lines
  a file keeps between its top-level entries — `assets.xml` of the reference
  package has two before every one, so the node reads `"\n\n\n    "`. Taking
  that whole string as "the indent" and adding a step to it for the children of
  a created element put two empty lines in front of every field. `XmlEdit.Lay`
  therefore lays children out from what stands **behind the last line break**,
  while the placement keeps the full text node — the new entry inherits the
  file's spacing, its fields do not. Found by the real-package test; every
  synthetic case used single line breaks and passed.
- **`WindowTemplate` ends in "Template" too.** The generic collection rule (§4)
  spells the exclusion out for a reason, and any filter phrased as "below
  something whose tag ends in Template" silently takes every window with it.
  Found while writing a counter-check that then passed when it should have
  failed — which is the counter-check earning its keep in the other direction.
- **A source rectangle outside the bitmap does not draw nothing — it draws
  something smaller.** `SKCanvas.DrawBitmap(bmp, src, dst)` clamps `src` to the
  bitmap and shrinks `dst` in proportion. Asking a 128 px texture for a
  593 x 347 slice therefore produced a neat little 112 x 20 panel in the right
  place, which reads as a deliberate small control rather than as a fault: the
  community window looked odd for a whole session before anyone measured it.
  Whenever a drawn box comes out smaller than the numbers say, suspect the
  source rectangle before the layout.
- **A bitmap drawn into an `SKPicture` must be immutable.** Skia puts a full
  copy of a mutable one into the recording on every draw call. Tiled
  backgrounds took one window to 2.6 GB. `TextureCache.Load` calls
  `SetImmutable()`.
- **Refilling a `ListBox` reports a pick.** Rows are records, so the list finds
  its old selection again among the new ones and raises `SelectionChanged`. In
  `ElementTreeView.Fill` that pulled the selection back from a fresh copy to the
  original while the property pane showed the copy. Mute the event while filling.
- **A dialog needs focus of its own.** With nothing focused in it, keys go on to
  the control behind it. Focus the harmless button in `Opened`.
- **Drive the real app before calling app work done.** Both faults above pass every
  unit test and every build: they only show up on screen. The two that were caught
  this way had been invisible for a full feature. Session (10) added two more of
  the same kind: a toolbar that grew past the window width and **clipped** four
  buttons away (a `StackPanel` does that silently — the stage bar is a
  `WrapPanel` for exactly this reason), and a list count still reading "107
  windows" in a German interface because the noun was a bare word with no space
  in it.
- **A translated interface needs `InvariantGlobalization` off, and that arms the
  decimal separator trap.** Under it `CurrentUICulture` is always the invariant
  culture, so "use the system's language" can never find anything. With it off,
  `5.5.ToString()` on a German machine gives "5,5" — so **every number written
  into the XML goes through the invariant culture explicitly**
  (`XmlEdit.SetSub(node, double, …)`), and `Core/Localization/Strings.T` formats
  with the invariant culture too. The words change, the numerals do not: a field
  that showed "10,5" and wrote 10 would be that trap with a translation layer
  over it.
- **Undo restores documents, so `Package.Docs` is the authority and everything
  else is a reading of it.** `PackageLoader.Reindex` derives the windows, the
  templates, the textures and the fonts from the documents, and it is the code a
  fresh load runs — an undone package and a reloaded one cannot come out
  differently. Two things fall out of that and must not be forgotten. The
  re-derivation has to run **in the insertion order of `Docs`**, because with
  duplicate template names the one read last wins (§4) and another order
  silently changes which template a name resolves to. And `WindowDef` objects
  are built afresh, so **anything holding one is stale after an undo** —
  including the dirty marks, which are therefore carried over by id.
- **A snapshot of a document that does not exist yet is not "what it looks like
  now".** `UndoStack` notices changes through `XObject.Changing`, which is what
  makes it impossible for an editing action to slip past unrecorded. A document
  that is **created** raises nothing to notice, so the step notes which
  documents there were when it began and folds the new ones in when it closes —
  with their "before" written as **absent outright**. Taking the state as it
  stands at that moment is the obvious thing to write and is wrong: by then the
  file is there, so undo would restore the new window instead of removing it.
  Found by the test for creating a window, which is the only action that adds a
  document at all.
- **A test that asks the rule it is checking passes whatever the rule says.**
  The real-package check for "no metadata was loaded" first called
  `PackageLoader.IsPackageFile` to find the strays — so with the rule disabled
  on purpose it went on passing while eight other tests fired. It asks the keys
  directly now. Whenever a counter-check leaves one test green, look at that
  test before believing the rule.
- **A catalogue scraped out of the sources keeps the source's escapes.** Fourteen
  entries of `de.json` were keyed on the text *between the quotes* rather than on
  the string the code builds: `"…\n"` as a backslash and an n, `\"` as a
  backslash and a quote. `T()` is handed a line break, so those keys could never
  be hit and their sentences came out in English while the file said they were
  translated. Nothing catches this by itself — the fallback for a missing key
  **is** the English text, which is the whole point of the design and also its
  one blind spot. Found only because splitting the catalogue per area
  (`Localization/de/*.json`) meant asking every key which `T()` call it belongs
  to, and fourteen answered nothing. A test now refuses the form. Whenever a
  table is keyed on strings lifted out of source code, unescape them first, and
  check that every key still corresponds to a call site.
- **A process-wide language makes the test run serial.** `Strings` is global by
  design — one program, one language, nothing has to be told which. That makes a
  test switching it a test that changes global state, and xunit runs collections
  in parallel, so a test asserting on an English message can read it mid-switch.
  `tests/…/AssemblyInfo.cs` disables parallelisation rather than putting a lock
  around the language that every future test would have to remember.

## 6. Building and testing

The first real build ran on 2026-07-29: **error-free, 19/19 tests green** on
.NET 10 under Linux. Current state: Core 540/540, forge 15/15.

On the development machine the system `dotnet` under `/usr/bin/dotnet` is orphaned
(`dotnet-host` without an SDK). Before every call:

```bash
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$HOME/.dotnet:$PATH
```

Checkpoints settled that way (do not reopen them):

1. ~~**SkiaSharp `GetPixel` with `SKAlphaType.Unpremul`**~~ — delivers straight
   alpha as expected. The decoder arithmetic stays as it is.
2. ~~**the `unsafe` block** in `BitmapBuilder`~~ — builds without error,
   `AllowUnsafeBlocks` stays set.
3. ~~**package versions**~~ — .NET 10, Avalonia 11.3.18, SkiaSharp 2.88.8.
   `System.Text.Encoding.CodePages` was removed (in the framework as of .NET 10).
   The tests need `SkiaSharp.NativeAssets.Linux`, otherwise `libSkiaSharp.so` is
   missing and the headless test run fails.

4. ~~**`XDocument.Parse` with `PreserveWhitespace`**~~ — **settled 2026-07-31:**
   the formatting survives in full. All 105 XML files of the reference package
   come back out of `PackageWriter` byte for byte, so no textual node
   replacement is needed (`docs/ARCHITEKTUR.md` §6).

Still open:

5. ~~**The drawing layer has not a single test.**~~ — settled 2026-08-04:
   `ElementRenderer` and `WindowRenderer` have 46 cases between them, and
   `NineSliceTests.cs` (9) and `TextureCacheTests.cs` (12) now cover the two
   that only ran indirectly through the pixel tests. The tiling rule of §4 is
   pinned down by a two-colour repeat tile: tiled it alternates, stretched it
   would be a gradient, so one pixel tells the two readings apart.

### Local means of inspection (both **gitignored**, not in the repository)

- **`ui-files/`** — a real UI package. `ui-files/custom` is the package (107
  windows, 1086 templates, 10,439 files on disk of which 3,012 are loaded, see
  §4), `ui-files/atlantis` the game folder.
  **Always smoke-test against this** before a change to the drawing layer counts
  as done: synthetic test XML finds no wrong assumptions about real template
  structures. Load `ui-files/custom` as the package root, not `ui-files/` — the
  root-depth rule (§4) would otherwise bite wrongly and mix variants.
- **`daoced/`** — the original DAoCEd (Java), 856 MB. The usable parts are
  `daoced/data/` (adapter, event and buffer lists, `uimain.xml`) and
  `daoced/help/`.

The smoke test is a tool in the repository:

```bash
dotnet run --project tools/DaocUiForge.SmokeTest -- ui-files/custom /tmp/preview
```

Without a target folder it only counts; with window names as further arguments it
writes only those as PNG. Exit code 1 as soon as anything threw. The same check
runs as `RealPackageTests.cs` in the ordinary test run (path from `DAOC_PKG`,
falling back to `ui-files/custom`, silently skipped without a package) — but there
with package-independent promises only, no fixed counts.

State on 2026-07-29 after the `WindowRenderer`: **107 windows, 3114 elements,
0 exceptions, 0 unknown element types**, 2 missing templates (both real package
faults). The number of elements is lower than the package's 3331 element nodes
because 217 of them belong to tabs that are not the active one — as it should be.

## 7. Next steps (recommended order)

The drawing layer has been complete since 2026-07-29, the preview and the property
editor since 2026-07-30, and saving, export, the inspection report, the two
catalogs and the two create actions since 2026-07-31 — at which point **every
function of the original has a counterpart here**. From here on the work is what
the original could not do; `Core` stays free of UI (§3) — the editing rules live
in `Core/Editing/` for exactly that reason.

1. ~~**Saving and export**~~ — done: `Core/Editing/PackageWriter.cs` plus the
   three buttons. An untouched file keeps its bytes (§6, checkpoint 4).
2. ~~**Inspection report**~~ — done: `Core/Inspection/InspectionReport.cs` plus
   `App/ReportDialog.cs`. Missing templates, undeclared textures, textures from
   the game folder, failed elements, clipped windows, and the files whose
   declared encoding contradicts their bytes. `none` is filtered; undeclared
   names are **not**, because "stays empty in the game" is the point of that
   section.
3. ~~**Template and texture lists**~~ — done: `Core/Editing/TemplateCatalog.cs`
   and `TextureCatalog.cs` plus `App/TemplateEditor.cs` and `App/TextureView.cs`,
   with the three-way list switch on the left.
4. ~~**Creating a template, binding a texture**~~ — done 2026-07-31:
   `TemplateCatalog.Create` and `TextureCatalog.Create` plus the two toolbar
   buttons and `App/PromptDialog.cs`. **With that every function of the original
   is ported.** A created element is laid out to match its file
   (`XmlEdit.Append`, see §5b).
5. ~~**Adding a window, `StaticFileImageDef`, the settings dialog**~~ — done
   2026-08-01: `PackageEditor.CreateWindow` plus `App/NewWindowDialog.cs`,
   `ElementRenderer.StaticFileImage`, and `Core/Settings/AppSettings.cs` plus
   `App/SettingsDialog.cs`. A created window is announced in the include list
   (§5) and laid out like the file beside it.
6. ~~**Test values, the texture editor, the resource dialog, the context menu**~~
   — done 2026-08-04: `Core/Reference/TestValues.cs`,
   `Core/Editing/TextureCoordinates.cs`, `TextureCatalog.Edit`/`Delete`,
   `App/ElementMenu.cs`, plus `Core/Inspection/IncludeChain.cs`. The same
   session fixed the two geometry rules in §4 that made `community_window` come
   out unlike the game's.
7. ~~**Localisation**~~ — done 2026-08-04, split per area 2026-08-06:
   `Core/Localization/Strings.cs` plus `de/*.json`, 609 strings in six files.
   **The English sentence is the key**, so there is no `en/` to keep in step and
   a missing translation degrades to English rather than to a symbolic key on a
   button. `InvariantGlobalization` came off for it — see §5b for what that arms
   and how it is held off.
8. ~~**New functions the desktop makes possible**~~ — done 2026-08-04:
   `Core/Ingest/GameFolder.cs` (the installation, indexed not loaded),
   `Core/Editing/ResourceImport.cs` (a file copied into the package),
   `Core/Editing/FontCatalog.cs` (a `<TTFFont>` declaration — see §5c for why
   DAoCEd's own font tool was not copied), plus the log window, the file and
   font panes, and the full-screen preview with several windows on one stage.

9. ~~**Undo, and what a package folder contains**~~ — done 2026-08-06:
   `Core/Editing/UndoStack.cs` with `PackageLoader.Reindex` (snapshots of the
   documents an action touched, not forty inverse operations — see §5b), and
   `PackageLoader.IsPackageFile`, which keeps a working copy's `.git` out of
   the package and out of a ZIP export (§4).

10. ~~**A third language, and the dependency tree**~~ — done 2026-08-06: the
    German catalogue is `Core/Localization/de/*.json`, one file per pane and all
    of them merged by `Strings.Read`, which also turned up 14 keys stored in
    their escaped source form that could never be hit. And
    `PackageLoader.DefaultSkippedFolders` plus `AppSettings.SkipFolders` keep a
    package folder's `node_modules` out (§4): 3,012 files loaded instead of
    10,439.

**Every item that stood under "Open" in `FORTSCHRITT.md` is done.**

After every rendering change, run the ported checks (see
`.claude/skills/daoc-format/pruefung.md`).

## 8. Session continuity (IMPORTANT)

So that work can continue seamlessly after a lost chat or an aborted coding
session, the state is recorded continuously in `FORTSCHRITT.md` (in the repository
root).

**At the start of every session:**
1. Read `FORTSCHRITT.md` — it shows the current state, the next to-do and the open
   questions.
2. Read this skill (format rules, decisions).
3. When something is unclear, consult the original HTML in `reference-original/`.

**During the session:**
- Note decisions taken in the "decisions" section of `FORTSCHRITT.md` right away,
  not at the end.

**Update `FORTSCHRITT.md` at the end of every session:**
- Set "last updated" and "current phase".
- Tick off items under "done", add new open ones.
- Add a new log entry at the top: what was done, what comes next.
- Keep the open questions current.
- Commit the changes (with a meaningful message) — unless the user says not to.

That way the repository alone suffices when picking the work back up; the
conversation is not needed. The matching resume prompt is in
`docs/WIEDEREINSTIEG.md`.
