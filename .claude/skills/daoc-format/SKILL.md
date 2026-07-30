---
name: daoc-format
description: >
  The knowledge store for developing DAoC UI Forge (a desktop port to
  C#/.NET, Avalonia, SkiaSharp). Holds the goal, the source, the
  architectural decisions and the hard-won quirks of the DAoC UI format.
  ALWAYS consult it before working on ingest, rendering, decoders or
  geometry — these rules are not obvious and have already been
  rediscovered the expensive way once.
---

# DAoC UI Forge — developer skill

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
| `check.js` (smoke test on a package)| `tools/DaocUiWerkstatt.SmokeTest`, `RealPackageTests.cs` | done |
| `ensure`, `setSub`                  | `Core/Editing/XmlEdit.cs`                       | done, tested |
| inspector toolbar (DAoCEd actions)  | `Core/Editing/ElementEditor.cs`                 | done, tested |
| `buildWindowGroup` (rename, delete) | `Core/Editing/PackageEditor.cs`                 | done, tested |
| `tplItems`, `adItems`, `evItems`    | `Core/Editing/ChoiceList.cs`                    | done, tested |
| `renderInspector`, `field`, `colorRow` | `App/PropertyEditor.cs`                      | done |
| `drawElTree`                        | `App/ElementTreeView.cs`                        | done |
| `pickFrom`                          | `App/PickerDialog.cs`                           | done |
| saving, export, template and texture lists | `App/` — **open, next up**               | **open** |
| `ClientLoadAction` (game folder)    | newly possible on the desktop                   | **open** |
| `CreateFontAction` (create a TTF)   | newly possible on the desktop                   | **open** |

## 3. Technical decisions (and why)

- **C# / .NET, Avalonia, SkiaSharp.** A single rendering backend (Skia) draws
  identically on Windows and Linux. For a pixel-exact UI reproduction that is the
  decisive point. Tauri/WebView was rejected because Windows (WebView2) and Linux
  (WebKitGTK) differ in exactly that: presentation.
- **Core without a UI reference.** `DaocUiWerkstatt.Core` references only
  SkiaSharp, never Avalonia. That is what lets format tests run headless, and it
  is the regression check that uncovered a silent loss of function in the original
  (see `features.js`). Do not soften this separation.
- **The target framework centrally** in `Directory.Build.props`. Moving to a new
  .NET is one line.
- **Reference data as embedded JSON**, not as a block of code. The DAoCEd tables
  are large and pure data.
- **The standard library rather than third-party packages** where possible:
  `System.IO.Compression` (ZIP), `System.Xml.Linq` (XML).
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
- `GrowWidth`/`GrowHeight`: the element fills the window. In the content
  calculation only the **starting point** counts, otherwise the size ratchets up.
- Content extent only from **visible** elements (hidden tabs would stretch the
  window).
- A label's `<Height>` is a **clipping frame**, not a layout size. Overlaps are
  normal.

### Fonts
- `<TTFFont><Height>` is the **line height in pixels**, not the font size. Font
  size = `Height / lineHeightEm`, where
  `lineHeightEm = (ascender − descender + lineGap) / unitsPerEm` (from
  `TtfMetrics.LineHeightEm`). Without the conversion everything is ~25 % too
  large.

### Textures
- TGA/DDS are decoded by us (done). Nine-slice backgrounds (`FullResizeImage`) are
  **tiled, not stretched**.
- Textures referring into the Atlantis game folder
  (`atlantis/emoticons.tga`, `atlantis/smallarrows.dds`) are **correct**, merely
  unloadable without the game folder → mark the element with hatching and report
  the texture separately. (In the desktop version they become loadable later
  through `ClientLoadAction`.)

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
  therefore have no size and no colour there; nothing becomes visible. Anyone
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
- **The box of an element is not always as large as `<Width>`.** `renderEl` sets
  `el.style.width` only under `if(w)`. Without `<Width>` the box was content-wide
  (CSS shrink-to-fit) — `overflow:hidden` clips nothing there, and horizontal
  alignment has no effect. Clipping to 0 makes text fields vanish. For alignment
  `w = 0` nevertheless still applies (the original deliberately writes `w||0`).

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
- **Drive the real app before calling app work done.** Both faults above pass every
  unit test and every build: they only show up on screen. The two that were caught
  this way had been invisible for a full feature.

## 6. Building and testing

The first real build ran on 2026-07-29: **error-free, 19/19 tests green** on
.NET 10 under Linux. Current state: 149/149.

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

Still open:

4. **`XDocument.Parse` with `PreserveWhitespace`**: check whether the formatting
   survives a later save. For clean diffs, possibly replace only changed nodes
   textually instead of re-serialising the whole tree (see
   `docs/ARCHITEKTUR.md` §4).
5. ~~**The drawing layer has not a single test.**~~ — `ElementRenderer` and
   `WindowRenderer` have 46 cases between them, and the geometry rules from §4 are
   pinned down. What stays open are tests of their own for `NineSlice`
   (`drawHResize`/`drawVResize`) and `TextureCache`; so far those only run
   indirectly through the pixel tests.

### Local means of inspection (both **gitignored**, not in the repository)

- **`ui-files/`** — a real UI package. `ui-files/custom` is the package (107
  windows, 1086 templates, 10,439 files), `ui-files/atlantis` the game folder.
  **Always smoke-test against this** before a change to the drawing layer counts
  as done: synthetic test XML finds no wrong assumptions about real template
  structures. Load `ui-files/custom` as the package root, not `ui-files/` — the
  root-depth rule (§4) would otherwise bite wrongly and mix variants.
- **`daoced/`** — the original DAoCEd (Java), 856 MB. The usable parts are
  `daoced/data/` (adapter, event and buffer lists, `uimain.xml`) and
  `daoced/help/`.

The smoke test is a tool in the repository:

```bash
dotnet run --project tools/DaocUiWerkstatt.SmokeTest -- ui-files/custom /tmp/preview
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
editor since 2026-07-30. From here on the app gets built; `Core` stays free of
UI (§3) — the editing rules live in `Core/Editing/` for exactly that reason.

1. **Saving and export**: individual XML or a ZIP. `WindowDef.Dirty` is set by the
   editor and shown in the list.
2. **Inspection report**: `RenderedWindow.Failures`, `MissingTemplateCount`,
   `Clipped` as well as `Package.MissingTemplates`/`MissingTextures`. Filter out
   `none` and undeclared names — faithful to the original, but noise.
3. **Localisation**: English is the primary language, German a selectable second
   one. Collect user-visible strings while doing so instead of scattering them
   further. Note that this needs `InvariantGlobalization` off, which arms the
   decimal-separator trap — see §5.
4. **New functions**: `ClientLoadAction` (load from the game folder),
   `CreateFontAction` (create a TTF).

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
