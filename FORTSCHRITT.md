# PROGRESS — the running session log

> **Purpose.** This file is the memory across sessions. Should a chat or a coding
> session get lost, it says exactly where to carry on. It is **updated at the end
> of every session** (see `.claude/skills/daoc-format/SKILL.md` §8).
>
> When picking the work back up, read this file first, then the skill.

---

## Where things stand

**Last updated:** 2026-07-31
**Current phase:** **Every pane of the original is ported.** A package can be
loaded, drawn, edited, inspected and written back out — and since today the three
lists of the original are all there: windows, **templates** and **textures**, with
a template editor and a texture viewer behind them. What is left of the original
is only what it could **create** (`#bNewTpl`, `#mAsset`). Next: localisation, or
the two functions the desktop makes newly possible.
**Language:** the project switched to **English** on 2026-07-30 — code, comments,
documentation and the interface. German is planned as a selectable second language.
**Branch:** main. Five commits, the last `fde384d update lic`; everything through
2026-07-30 is committed. The work of 2026-07-31 — saving, export, the report and
the two new panes — is **not committed**; the user commits themselves.
**Build and tests green?** **Yes.** `dotnet build` error-free (0 warnings),
`dotnet test` 207/207, .NET 10 on Linux. That includes three integration tests
against the real package. Smoke test through `tools/DaocUiWerkstatt.SmokeTest`:
**107 windows, 3114 elements, 0 exceptions, 0 unknown element types.**

> The 3114 are not a loss against the 3331 of the earlier session: the package has
> 3331 element nodes, 217 of which belong to tabs other than the active one. The
> earlier smoke test counted those because it called `renderEl` without a window
> level. `<Visible>false</Visible>` does not occur in the package even once.

> **Building on this machine:** the system `dotnet` under `/usr/bin/dotnet` is
> orphaned (`dotnet-host` without an SDK, `host/fxr` empty) and fails with "does
> not contain any version-numbered child folders". The SDK lives in the user's home
> directory. Before every call:
>
> ```bash
> export DOTNET_ROOT=$HOME/.dotnet
> export PATH=$HOME/.dotnet:$PATH
> ```

---

## Done (ported and tested)

- [x] Project structure, solution, `Directory.Build.props`, CI, .gitignore
- [x] TGA decoder (`Core/Formats/TgaDecoder.cs`) — type 2 + RLE, 24/32 bit
- [x] DDS decoder (`Core/Formats/DdsDecoder.cs`) — DXT1/3/5 + BGRA
- [x] `BitmapBuilder` (RGBA→SKBitmap, TGA flipping)
- [x] TTF metrics (`Core/Formats/TtfMetrics.cs`) — line height
- [x] Model (`Package`, `WindowDef`, `FontRef`, `Xml` helpers)
- [x] Ingest (`Core/Ingest/PackageLoader.cs`) — folder + ZIP, every rule
- [x] Path resolution (`Core/Ingest/FileResolver.cs`)
- [x] Reference data (`Core/Reference/*.json` + `ReferenceData.cs`)
- [x] Velopack wiring (`App/UpdateService.cs`, hook in `Program.cs`)
- [x] Tests: decoders, metrics, ingest, reference data
- [x] Move to **.NET 10** (`Directory.Build.props`, CI, Avalonia 11.3.18)
- [x] `Xml.Tx`/`Sub`/`NameOf` accept `null` (like `tx` in the original)
- [x] `SkiaSharp.NativeAssets.Linux` in the tests — no headless Skia without it

## Drawing layer (`Core/Render/`, ~3100 lines)

- [x] `RenderMath.cs` — `num`/`pt`/`rgba`; `Num` mirrors `parseFloat` (leading
      numeric part, "16px" → 16, an incomplete exponent does not count). Plus
      **`JsRound`** — see "decisions"
- [x] `TextureCache.cs` — `loadTex` + `slice`. Failures are cached too; nearest
      neighbour rather than smoothing
- [x] `NineSlice.cs` — `drawHResize`/`drawVResize`/`drawFullResize`/`drawArea`.
      Stretchable areas are **tiled**, the last tile clipped
- [x] `FontProvider.cs` — `fontInfo`/`fontPx`/`fontLine`; `<Height>` is the line
      height, font size = `Height / LineHeightEm`
- [x] `TextDrawer.cs` — labels with half-leading (the CSS line box recomputed),
      1 px shadow, a different line height for the chat, coloured runs
      (`DrawRuns`) for hotspots
- [x] `SampleData.cs` — `adapterOf`/`dummyFor`, reference data before rules
- [x] `RenderContext.cs` / `RenderOptions.cs` — they replace the global variables
      of the original; `RenderedElement` replaces the DOM nodes
- [x] `Placeholders.cs` — the stand-in shapes that were CSS in the original:
      stripes, dashed borders, gradients, the "texture lives in the game folder"
      marker, title zone, declared-size guide
- [x] `ElementRenderer.cs` + `.Images` / `.Text` / `.Controls` — `renderEl` in
      full, all 24 element types. Split by family, because one file of 1400 lines
      stops being readable
- [x] **`WindowRenderer.cs`** — `renderWindow` in full: tabs, content extent,
      title zone, overflow past the window edge. The result is `RenderedWindow`
      (image, origin, tabs, frame data, findings)
- [x] Tests: `ElementRendererTests.cs` (27 cases) and `WindowRendererTests.cs`
      (19 cases) — the geometry rules from SKILL §4, states, the report, and six
      pixel tests
- [x] `Xml.TxDisplay` — display text without trimming (see "decisions")

## App (`src/DaocUiWerkstatt.App/`)

- [x] Skeleton: load a package (folder/ZIP), window list with a filter
- [x] **`PreviewControl.cs`** — the stage: window image scaled nearest-neighbour,
      grid, game backdrop, selection marker, hit testing over
      `RenderedElement.Bounds`
- [x] **`MainWindow`** — stage bar (zoom, grid, backdrop, sample data, mark
      missing, drag zone, state), the tab row from `RenderedWindow.Tabs`, the
      status line of the original (`#dims`), and a read-only pane for the element
      that was clicked
- [x] Open a package (and optionally one window) straight from the command line
- [x] **`PropertyEditor.cs`** — `renderInspector` in full: the toolbar (clipboard,
      drawing order, duplicate, delete, visibility, position 0), position and size
      with nudge buttons, text/font/colour, template, ControlId, adapter, action
      plus the run-time fields, the raw-XML box and the window group
- [x] **`ElementTreeView.cs`** — `drawElTree`: the window's elements in drawing
      order, with tab membership and a "not drawn" mark. Reaches what the preview
      cannot (hidden elements, other tabs, elements without a size)
- [x] **`PickerDialog.cs`** — `pickFrom`: the filterable list behind the "…"
      buttons (a thousand templates do not fit in a drop-down)
- [x] Selection round-trips between preview, tree and editor; the dirty mark of a
      window shows in the list

## Tools and inspection

- [x] **`tools/DaocUiWerkstatt.SmokeTest`** — renders a real package, writes PNGs
      on request. Replaces the scratchpad script of the earlier session
- [x] `RealPackageTests.cs` — the `check.js` idea as a test. Path from `DAOC_PKG`,
      falling back to `ui-files/custom`; silently skipped without a package

## Editing (`Core/Editing/`, headless and tested)

- [x] `XmlEdit.cs` — `ensure`/`setSub`, plus which tag a value belongs in
      (`TextKey`, `AdapterKey`, `EventKey`, `WindowIdKey`). Numbers are written
      with the invariant culture
- [x] `ElementEditor.cs` — clipboard, drawing order, nudge, visibility, delete,
      replace from raw XML, and which elements get the text fields
- [x] `PackageEditor.cs` — renaming and removing whole windows
- [x] `ChoiceList.cs` — the pick lists (templates, fonts, adapters, events)
- [x] Tests: `XmlEditTests` (21), `ElementEditorTests` (24), `PackageEditorTests`
      (7), `ChoiceListTests` (11). Counter-checked by breaking three rules on
      purpose — each fired

## Saving and export (`Core/Editing/PackageWriter.cs`)

- [x] **`PackageWriter.cs`** — `serializeFile`, `#bSave` and `#bZip` in full:
      one file, every changed file into a folder, the whole package (or only what
      changed) as a ZIP. An untouched file keeps its **bytes**, its line ending
      and its trailing newline
- [x] The encoding comes from the **bytes**, not from the declaration
      (`PackageLoader.XmlEncodingOf`) — see "decisions"
- [x] `Package.Docs` (every parsed document), `Package.OriginalPaths` (the
      spelling a file arrived under) and `Package.DirtyFiles` (a file changed
      without a dirty window)
- [x] `XmlEdit.MoveAfter`/`MoveBefore`/`InsertAfter`/`RemoveWithIndent` — an
      element travels with its indentation; `ElementEditor` and `PackageEditor`
      go through them
- [x] App: "Save window…", "Save changes…", "Export ZIP…", plus the guard
      against losing changes when another package is opened
- [x] Tests: `PackageWriterTests` (18) and two real-package cases in
      `RealPackageTests` — all 105 XML files byte-exact, and the whole package
      through a ZIP and back. Counter-checked by breaking three rules on purpose

## Inspection report (`Core/Inspection/InspectionReport.cs`)

- [x] **`InspectionReport.cs`** — `#bReport` in full: missing templates grouped by
      template and sorted by how often they are missed, undeclared textures and
      textures from the game folder kept apart, plus three sections the original
      has no counterpart for — elements that **threw**, **clipped** windows, and
      the files whose declared encoding contradicts their bytes
- [x] It **draws the whole package first**. The original reads a set that drawing
      fills, so its report only knows the windows somebody opened
- [x] `none` is filtered out; undeclared names are not (see "decisions")
- [x] **`App/ReportDialog.cs`** — the text on screen, selectable, with "Save as
      text…". The report runs off the UI thread with a context of its own
- [x] Tests: `InspectionReportTests` (9). Against the real package: the two known
      package faults, 2 undeclared textures, 1 from the game folder, 97 encoding
      mismatches

## Template and texture panes (`Core/Editing/*Catalog.cs`, `App/`)

- [x] **`TemplateCatalog.cs`** — `drawTplList` plus the rules of
      `renderTplInspector`: the list sorted by type and name, the filter over
      name *and* type, which shape a field has (value, colour, coordinate pair,
      nested block), the flattening of a block into dotted rows, where a
      template is used, delete and replace-from-XML
- [x] **`TextureCatalog.cs`** — `drawTexList` plus `renderTexInspector`: the
      declared textures with their use counts, and the rectangle each template
      cuts out of one (`TextureStart`/`TopLeft`, `Width`/`Height`/`Size`)
- [x] **`App/TemplateEditor.cs`** — every field of a template editable, nested
      blocks folding open, the raw XML, "used in N windows" as buttons, delete
- [x] **`App/TextureView.cs`** — the file, the use count, the texture at its own
      size over a checkerboard, and a frame around every slice; clicking a frame
      goes to that template
- [x] `App/FieldControls.cs` — the building blocks both panels share (group,
      row, the field that reports only real changes, the colour row)
- [x] `App/SkiaImage.cs` — `SKBitmap` → `WriteableBitmap`, shared by the preview
      and the texture view
- [x] The three-way list switch on the left (`switchPanel`), one filter box for
      all three, and the "shown / all" count of the original (`#wcount`)
- [x] `PackageEditor.FileOf`/`MarkFileDirty` — a change that belongs to no
      window still has to reach the disk
- [x] Command line `--template=name` / `--texture=name`, so a pane can be reached
      without a click (see "open questions")
- [x] Tests: `TemplateCatalogTests` (18) and `TextureCatalogTests` (8).
      Counter-checked by breaking three rules on purpose

## Open (in the recommended order)

- [ ] **Creating a template or binding a texture** (`#bNewTpl`, `#mAsset`) — the
      last two things the original can do that this cannot. `TemplateCatalog`
      already has the lookup bookkeeping they need
- [ ] Localisation: English primary, German as a selectable second language.
      Collect the user-visible strings while doing it
- [ ] `ClientLoadAction` (load from the game folder)
- [ ] `CreateFontAction` (create a TTF)
- [ ] Tests of their own for `NineSlice` (`drawHResize`/`drawVResize`) and
      `TextureCache` — so far covered only indirectly through the pixel tests

---

## Open questions and checkpoints

- ~~SkiaSharp `GetPixel` with `SKAlphaType.Unpremul`~~ — **settled 2026-07-29:**
  it delivers straight alpha as expected and the decoder tests pass unchanged. The
  decoder arithmetic stays as it is.
- ~~the `unsafe` block in `BitmapBuilder`~~ — **settled:** builds without error,
  `AllowUnsafeBlocks` stays.
- ~~raise package versions~~ — **done:** .NET 10, Avalonia 11.3.18,
  SkiaSharp 2.88.8. `System.Text.Encoding.CodePages` fell away (in the framework
  as of .NET 10).
- ~~`XDocument` serialisation versus clean diffs on save (ARCHITEKTUR §6)~~ —
  **settled 2026-07-31:** neither route is needed. The whitespace is preserved on
  load, so all 105 XML files of the reference package come back out byte for
  byte and a change touches only its own lines.
- ~~the drawing layer is untested~~ — **done for `ElementRenderer` and
  `WindowRenderer`** (46 cases). `NineSlice` and `TextureCache` are covered only
  indirectly through the pixel tests; cases of their own are still missing (they
  are in "open").
- ~~no smoke test against a real package~~ — **done 2026-07-29.** A real package
  lives in `ui-files/` (gitignored): `ui-files/custom` is the UI package,
  `ui-files/atlantis` the game folder.
- ~~the smoke test lived in a scratchpad and is not in the repository~~ —
  **done:** `tools/DaocUiWerkstatt.SmokeTest` (in the solution) plus
  `RealPackageTests.cs` in the test run.
- **`ui-files/atlantis` is still not loaded along.** `emoticons` refers to
  `atlantis/emoticons.tga` and therefore counts as unloadable — correct per
  SKILL §4, but the folder is right there. This is exactly the case for
  `ClientLoadAction`.
- ~~**Cosmetics in the future report:** `none` and undeclared names end up in
  `MissingTextures`~~ — **settled 2026-07-31.** `none` is filtered; the undeclared
  names stay, because they are a real finding (see "decisions").
- In the `ElementRenderer` the hit area of elements **without** `<Width>` is the
  measured text width (`ContentW`). For multi-line or subsequently changed text it
  could be off — worth watching now that the preview control makes selection
  visible.
- **The property editor has no undo.** Every change goes straight onto the XML
  tree, as in the original. Delete and "apply XML" ask first; everything else is
  final until the package is loaded again. An undo stack over `XElement` snapshots
  is cheap to add. Saving now makes it *less* pressing (a change can be written
  out) and *more* (a wrong change can be written out too) — worth doing before the
  next feature.
- **Two paths through the new panes are unproven by click.** Everything else was
  driven and looked at (see the log of 2026-07-31 (3)), but a **frame on the
  texture preview** and a **window button in "used in N windows"** cannot be
  clicked on this machine. The first calls `GoToTemplate`, which the command line
  exercises; the second calls `GoToWindow`, which nothing else does. Also
  unproven: an edit in the template editor really lighting up "Save changes…"
  (the `Core` half of it is tested).
- **The template editor has no undo either**, and it now reaches further than the
  property editor does: deleting a template makes every element that used it draw
  nothing, across the whole package. It asks first, and the file is only changed
  on disk when something is saved — but the note under "no undo" applies twice
  over here.
- **The new buttons were not clicked.** The app was started against
  `ui-files/custom` and the toolbar checked by screenshot: all four buttons are
  there and in the right state ("Save changes…" disabled with nothing dirty,
  "Report…" enabled). **No dialog was opened**, because this machine offers no way
  to click: KDE on Wayland, no `xdotool`/`ydotool`/`wtype`, and XTEST through
  `python-xlib` is ignored — the pointer does not move, the compositor owns it.
  Everything behind the buttons is covered by tests, including an edit-and-save
  and a full report against the real package, but the **file pickers and the two
  dialogs are unproven**. To do by hand: save a window and diff the file; open the
  report and check that the text box scrolls.

  > **Taking a screenshot on this machine.** `spectacle` returns a blank white
  > image when called non-interactively. The X11 route through XWayland works:
  > `wmctrl -l` for the window id, `wmctrl -a` to raise it, then
  > `import -window <id> shot.png` — that gives the client area, so its (0,0) is
  > the app's (0,0).
- **The declared encoding of 97 files is a lie** (UTF-8 under `ISO-8859-1`). Saving
  preserves it deliberately, see "decisions". In the game those umlauts show up
  mangled — which is a fault of the package, not of the editor, and exactly the
  kind of thing the inspection report should list.
- **The panel is rebuilt on structural changes, not while typing.** Rebuilding on
  every keystroke would take the focus out of the field. The consequence is that
  after nudging, the X/Y fields refresh, but after typing in one field the others
  are not re-read — which is right, and worth remembering before "just refresh
  everything" looks tempting.
- **48 of the 107 windows reach beyond their declared size**, and the image is
  larger than `<Width>`/`<Height>` there. The preview control therefore works with
  `RenderedWindow.Origin` (where the window's point (0,0) sits in the image). With
  the compass the difference is large: 14 × 14 declared, 66 × 66 drawn.
- ~~**The report can evaluate `RenderedWindow` directly**~~ — **done
  2026-07-31.** With the real package it finds exactly the two known cases
  (`nonefloating_healthbar_13`, `group_member_graphic`), 2 undeclared textures,
  1 from the game folder and 97 encoding mismatches; no failures, nothing clipped.
- **Element picking has not been verified by an automated click.** The geometry it
  relies on (`Bounds`, `Origin`) is covered by tests, and the app was checked by
  screenshot, but no test drives a real click. Worth doing when the property editor
  arrives, because that is when a mis-hit becomes expensive.
- A small discrepancy in the reference data: `Reference/a.json` has 366 scalar and
  146 text adapters, while `daoced/data/adapters/` counts roughly 424 and 157
  lines. Probably blank and comment lines, possibly real gaps too. The HTML version
  is authoritative, so this is not critical — but it is the first place to look
  when a sample value is missing.
- **The namespace is still `DaocUiWerkstatt`** while the repository is called
  `daoc-ui-forge` and the window title reads "DAoC UI Forge". Renaming the
  namespace, the assemblies and the project files is mechanical but touches every
  file; worth doing in one deliberate pass rather than in passing.

---

## Decisions (so they are not discussed again)

- Language/stack: **C# / .NET, Avalonia, SkiaSharp.** Reason: one Skia backend
  draws identically on every platform. Tauri/WebView rejected.
- Updates: **Velopack** (Windows exe/setup, Linux AppImage).
- `Core` stays **free of UI** (SkiaSharp only), so tests run headless.
- The target framework lives **centrally** in `Directory.Build.props`
  (`net10.0` since 2026-07-29). That removed the package
  `System.Text.Encoding.CodePages` — ISO-8859-1 comes from the framework.
- Reference data as **embedded JSON**, not as code.
- The authoritative behaviour reference is
  **`reference-original/daoc-ui-editor.html`**.
- **English is the language of the project** (2026-07-30): code, comments,
  documentation, interface. German is planned as a selectable second language.
  Sample values are English too, because the game is — and a UI editor has to show
  the string widths that will actually occur.
- Texture access is called **`TextureCache`**, not `Slicer` as originally planned:
  `loadTex` and `slice` belong together, because the cache sits exactly between
  them.
- **Draw synchronously.** In the original `renderEl`/`renderWindow` were `async`
  and needed a `renderSeq` abort counter. The C# version loads textures through the
  cache and draws synchronously — the counter falls away.
- The state of the drawing layer lives in **`RenderContext`** (instead of global
  variables), the resulting elements in **`RenderedElement`** (instead of DOM
  nodes). Mouse picking, the element tree and the report all run off those.
- **Elements are recorded, not drawn directly.** The original builds a detached
  `<div>`, draws in local coordinates and only then sets `left`/`top` — because
  edge alignment needs the final size, and that mostly comes out of the template.
  An `SKCanvas` wants the offset beforehand. The answer: `SKPictureRecorder`, then
  replayed shifted and clipped. That is the direct counterpart of the DOM node and
  keeps the port comparable line by line. Do **not** rebuild it into "measure
  first, then draw" — the size determination would drift away from the drawing
  logic.
- **`RenderMath.JsRound` instead of `Math.Round`.** C# rounds to even (0.5 → 0),
  JavaScript always up, and for negative values the two differ again. That shifts
  centred elements and sprite levels by a pixel. Use it everywhere the original
  uses `Math.round`.
- **A deliberate deviation on the "texture not in the package" marker.** In the
  original it hangs off `el.childElementCount`, which is never 0 because
  `drawHResize` and friends always return a host `<div>` — so the marker fails
  precisely on plain image and button elements. What counts here instead: no
  texture pixels drawn **and** the branch showed no substitute of its own
  (`ElState.ShowedSubstitute`). A deliberate deviation, justified in the header
  comment of `ElementRenderer.cs`.
- **Display text is not trimmed** (`Xml.TxDisplay`). DAoC packages align text with
  leading spaces: `custom3_window.xml` contains `<Data>         %</Data>` so that
  the per-cent sign lands behind the number. The original trims without exception
  (`tx`, line 488) and shows "% 87" instead of "87 %". A deliberate deviation,
  because goal §1 is "pixel-exact as in the game". Multi-line values are still
  trimmed — there the break is only XML indentation. `Xml.Tx` is unchanged; numbers
  and names need the trimming.
- **`RenderContext.Tabs` and `.ActiveTab` are public**, because the app builds the
  tab row above the preview from them (`drawTabBar` in the original). `GrowW`/
  `GrowH` stay `internal` — only the `WindowRenderer` sets those.
- **The window is recorded and then shifted too.** The same move as one level down,
  for the same reason: elements may sit at negative positions (the compass in a
  14 × 14 window), the original fixes that up in the DOM afterwards, and an
  `SKBitmap` needs its size beforehand. `RenderedWindow.Origin` says where the
  window's point (0,0) sits in the image; the places of the elements are already
  converted.
- **Overflow is measured against the actual element boxes**, not against the
  declared sizes as in the original. There the measurement reads `el.style.width`,
  which is empty without `<Width>` and counts as 0 — in the browser the content
  then reached out of the frame unnoticed. An image cannot do that: what lies
  outside is gone. So `RenderedElement.Bounds` counts here (with the measured
  content width). A deliberate deviation, justified in the header comment of
  `WindowRenderer.cs`.
- **Corner buttons are reported, not painted** (`WindowChrome`). The original
  creates `<div class="wbtn wclose">` and relatives — and there is not one CSS rule
  for them, so they have no size and no colour. The format names only
  `ResizeButtonOffsetX/Y`, no size. Inventing one would mean painting pixels that
  do not exist; the values go to the app as data instead.
- **What belongs in the image and what does not.** In the image: window pixels, the
  title zone (only with `ShowZones`; transparent otherwise in the original) and the
  guide around the declared size when there is overflow. **Not** in the image: the
  dashed selection frame (`.dw.sel`) and the faint outline around the drawing
  surface (`.dw .surface::before`) — both are preview furniture and the business of
  the control, otherwise they end up inside an image export.
- **`WindowRenderer.MaxSurface` = 8192** as an emergency bound. A mistyped
  five-digit `<Position>` would otherwise allocate hundreds of megabytes. When it
  bites, `RenderedWindow.Clipped` says so — never with the real package.
- **Exceptions from single elements are collected, not swallowed.** The original has
  `catch(e){ el=null; }`; one broken element must not take the window down. The
  failure stays visible here regardless, through `RenderedWindow.Failures` —
  otherwise it can never be found in the report.
- **The preview copies the pixels once** (`SKBitmap` → `WriteableBitmap`,
  RGBA → BGRA through `SKImage.ReadPixels`). After that the display no longer
  depends on the renderer's bitmap and the caller may dispose it — which is what
  `MainWindow` does with the previous image on every redraw.
- **The preview scales nearest-neighbour**, like `image-rendering:pixelated` in the
  original: when judging a game interface the single pixel is what matters. The
  grid stays in screen units and does not scale with the zoom — in the original it
  belongs to the stage, and only the window inside it is scaled.
- **The initial package is opened in the `Opened` event, not in the constructor.**
  Setting `ListBox.SelectedIndex` before the control is attached to the visual tree
  does not survive the first layout pass; the window that got picked afterwards was
  whichever one the list happened to land on.
- **The app takes `<package> [window]` on the command line.** It is what a file
  manager's "open with" hands over, and it is how a preview gets checked without
  clicking through the list.
- **The original DAoCEd (Java) lives locally in `daoced/`** as a comparison
  reference, but is **gitignored** (856 MB, someone else's copyright). The
  interesting parts are `daoced/data/` (adapter, event and buffer lists,
  `uimain.xml`) and `daoced/help/`.
- **The editing rules live in `Core/Editing/`, not in the app.** Clipboard, drawing
  order, visibility and the pick lists are XML and data, not interface — and the
  question "does moving forward really draw the element later" deserves a test
  rather than a click. The app holds only the controls.
- **A value is written into the tag the file already uses.** The original picks the
  write target with `tx(def,'AdapterName')!=='' ? … : 'Adapter'` — but its `tx` is
  case-insensitive, so the branches distinguishing `AdapterName` from `Adaptername`
  can never come apart. `XmlEdit.AdapterKey`/`EventKey`/`TextKey` do what that was
  reaching for. **And a deliberate deviation on the fallback:** the original
  defaults adapters to `<Adapter>` and events to `<ActionCode>`, while its reading
  side consults `<Adapter>` first — writing to a tag the reader does not look at
  first means the edit silently does nothing. The defaults here are the names real
  packages use (`AdapterName` 1653 against 644; `OnClickEvent` 1041, `ActionCode`
  and `Command` not once).
- **The window id is written back into the tag it came from** (`XmlEdit.WindowIdKey`).
  The original always writes `<WindowId>` (line 2571) while its loader takes the id
  from `<Name>`/`<n>` and falls back to `<WindowId>` only without one (line 1094).
  For every window that has a name — nearly all of them — the rename therefore does
  not survive a reload. And `<WindowId>` is not unique (SKILL §4).
- **Numbers are written with the invariant culture.** `5.5.ToString()` gives "5,5"
  wherever the decimal separator is a comma, and `RenderMath.Num` reads that back as
  5 — a value altered by the machine's locale alone. The solution currently sets
  `InvariantGlobalization`, which hides the trap; that switch has to come off for
  the planned German interface, so the formatting must not depend on it.
- **A field reports only real changes.** Attaching the handler after the initial
  value is not enough: an Avalonia `TextBox` raises `TextChanged` once more while
  its template is applied, with the value that was already there. Acting on it wrote
  every field back on the first build — which marked windows dirty untouched and
  created `<Width>` and `<Name>` elements in files that had none. `PropertyEditor.Field`
  compares before it reports.
- **`RenderedWindow.TabMembers`** carries the `ControlId → tab ids` table out of the
  renderer, because the element tree labels its rows from it. The original keeps the
  same table in the global `tabMap` and its tree reads it from there — recomputing it
  in the view would let the tree and the picture disagree.
- **A `ListBox` subclass needs `StyleKeyOverride`.** Avalonia looks the control
  template up by the exact type, so `ElementTreeView : ListBox` found no theme and
  drew nothing — an empty pane with the items present and invisible.
- **The "Text & font" group is shown a little more widely than in the original.**
  Its fixed type list misses elements that carry a `<Label>` or `<FontName>` anyway
  (`EditBoxDef`, `ComboBoxDef`, and `InvisibleButtonDef` in the real package), which
  made an existing value un-editable and therefore invisible. The extra clause can
  only add fields, never remove them.
- **No colour dialog.** `Avalonia.Controls.ColorPicker` is not among the referenced
  packages and is not in the local cache at the version in use. A swatch, a hex field
  and an alpha field do the same work with what is already there — and the original's
  `colorRow` is that plus a native `<input type=color>`.
- **Saving preserves the file, it does not reformat it.** The loader already parsed
  with `LoadOptions.PreserveWhitespace`, so every indent is a text node; writing
  them back reproduces the file exactly. Measured: all 105 XML files of
  `ui-files/custom` come out byte for byte. Do **not** switch the serialisation to
  an indenting writer "to tidy it up" — that would rewrite a hundred files nobody
  touched and bury the real change in the diff.
- **The encoding is taken from the bytes, not from the declaration.** 97 of the 105
  files of the reference package hold UTF-8 under `encoding="ISO-8859-1"`: a
  browser `Blob` writes UTF-8 whatever the header says, and that is what the
  original leaves behind. Writing them "as declared" would rewrite every umlaut in
  files this session never opened, and after one edit the file would be in two
  encodings at once. `PackageLoader.XmlEncodingOf` decides for both reading and
  writing, so they cannot come apart. The contradiction is preserved, not repaired
  — it belongs in the report instead. Only a character the encoding genuinely
  cannot hold forces UTF-8, and then the declaration is corrected with it.
- **An element travels with the whitespace in front of it.** The consequence of
  preserving it: `def.Remove()` plus `other.AddBeforeSelf(def)` moves the element
  but leaves its indent behind — two elements on one line, and a diff across half
  the file. Invisible in the editor, visible in every file from then on. The
  structural operations go through `XmlEdit.MoveAfter`/`MoveBefore`/`InsertAfter`/
  `RemoveWithIndent`; `Ensure` puts a new element behind the last child rather than
  behind the closing tag's indent.
- **`Package.Docs` keeps every parsed document.** A window was not the only way to
  reach a tree: a file may hold nothing but templates, and the last window of a
  file can be deleted. Both were unreachable for saving before — the second is a
  fault of the original (see `PackageWriter.ChangedFiles`).
- **`Package.OriginalPaths` keeps the spelling a file arrived under.** `Files` is
  keyed lower-case so that references resolve case-insensitively; exporting from
  those keys alone would rename all 10,439 files (`Assets/` → `assets/`), which
  bites on a case-sensitive file system and is a change nobody asked for.
- **"Export ZIP" writes the whole package, "Save changes" only what changed.** The
  original has one button and it downloads the changed files one at a time, because
  a browser without a ZIP library cannot do better. On the desktop the two cases
  are worth separating: a player installs the complete archive, an author writes
  the edits back into the package folder. `PackageWriter` can do changed-only ZIPs
  too; there is simply no button for it yet.
- **Opening another package asks first when something is unsaved.** The guard the
  original puts in front of reloading and of a new project (lines 3264, 3283).
  There is still no undo, so a discarded change is gone.
- **The report draws the whole package before it says anything.** The missing
  textures are only known once something has tried to load them — which is why the
  original's report is worth so little: its `missingTex` is filled by drawing, so
  it only ever knows the windows somebody happened to open. Costs a few seconds on
  a real package, runs off the UI thread, and uses a `RenderContext` of its own so
  it cannot disturb the preview's caches.
- **`none` is filtered out of the report, undeclared texture names are not.** The
  earlier note called both noise, but they are different things: `none` is the
  format's way of saying "no texture here", while an undeclared name means the
  element stays empty **in the game** — which is the whole point of that section,
  and the original reports it deliberately (`g_bghighlight`, `no_map`).
- **What a template field looks like is decided in Core, drawn in the app.**
  There are around 40 template types and no list of their fields anywhere, so the
  panel has to be generic: three or four children called R, G, B and A are a
  colour, one or two called X and Y are a point, anything deeper is a block that
  folds open. That is a rule about the format, not about controls —
  `TemplateCatalog.Fields`/`Flatten` decide it and are tested; `TemplateEditor`
  only turns the answer into boxes.
- **The channel test is case-insensitive**, unlike the original's `/^[RGBA]$/`.
  Everything else on the reading side of this port is (`Xml.Sub`,
  `RenderMath.ColorOf`), so a file spelling its channels in lower case would be
  read as a colour and then shown as a nested block. The looser test can only
  classify more fields correctly, never fewer.
- **The template list carries its type on the row, not in a heading.** The
  original puts a sticky heading in front of each type. A type on the row
  survives a filter that mixes types — which is exactly when knowing the type
  matters — and keeps a row a single item, so a `ListBox` can virtualise a
  thousand of them.
- **A template edit marks the file, not the windows in it.** `Package.DirtyFiles`
  plus `PackageWriter.ChangedFiles` already carry a change that belongs to no
  window (`PackageEditor.MarkFileDirty`). The original has to mark some window
  dirty instead, because its save list knows only windows — and then a dot
  appears beside a window nothing happened to. The signal here is the "Save
  changes…" button going live.
- **The count on the left counts rows, the count in the header counts names.**
  The list says 1089 templates where the header says 1086: three names exist
  under two types each. Both numbers are right for what they count —
  `ByNameLc` is keyed by name, the list by name *and* type.
- **The app takes `--template=` and `--texture=` too.** The same reasoning as the
  window argument, and on this machine the only way to see those panes at all:
  there is no input automation, so a pane behind a tab cannot be reached (see
  "open questions"). It is also the honest answer to "open the editor on the
  template the report complained about".
- **The report shows the text instead of downloading it.** The original writes
  `pruefbericht.txt` and puts a summary in a toast, because a browser had nowhere
  else to put a long text. Having to open a download to learn what is wrong with
  the package in front of you is a detour; the text is on screen, selectable, and
  can still be saved.

---

## Session log (newest first)

### 2026-07-31 (3) — the template and texture panes

The two lists of the original ported, and with them the last two panes it had
that this did not. The rules went into **`Core/Editing/TemplateCatalog.cs`** and
**`TextureCatalog.cs`**, the controls into **`App/TemplateEditor.cs`** and
**`App/TextureView.cs`**, and the left-hand column grew the three-way switch of
the original (`switchPanel`) with one filter box and the "shown / all" count.

The template editor has to be **generic**: around 40 template types, no list of
their fields anywhere. What a field looks like therefore comes from its shape —
three or four children called R, G, B and A are a colour, one or two called X and
Y are a point, anything deeper folds open — and that decision lives in Core where
it can be tested (`TemplateCatalog.Fields`/`Flatten`). The texture view shows the
atlas at its own size over a checkerboard with a frame around every slice a
template cuts out of it; clicking a frame goes to that template.

**Four faults of the original found and not repeated**, all recorded under
"decisions" and in SKILL §5:

1. Its "apply XML" writes the parsed node back under the **old key**, so renaming
   a template in that box loses it under both names.
2. Its delete does `delete byName[t.nm]` outright — with duplicate names, where
   the last one loaded wins, that throws away the entry of a template still in
   the package.
3. Its "used in" list asks four tags, two of which are the same question (`tx` is
   case-insensitive), while its own renderer honours **six**.
4. Its texture use count only walks the templates, so an element naming a texture
   directly reads as unused — 18 of 878 references in the reference package.

**A refactor came with it, deliberately:** `App/FieldControls.cs` now holds the
building blocks both panels are made of (group, row, the field that reports only
real changes, the colour row) and `App/SkiaImage.cs` the `SKBitmap` →
`WriteableBitmap` step. Otherwise the template editor would have carried a second
copy of the `TextChanged` guard — the very thing that cost a session once.

**26 new tests** (`TemplateCatalogTests` 18, `TextureCatalogTests` 8),
**207/207 green**, smoke test unchanged at 107 windows / 3114 elements /
0 exceptions. Counter-checked by breaking three rules on purpose — the surviving
namesake on delete, the case-insensitive channel test, and the whole-document
use count — each fired. The third was **instructive by first not firing**:
`WindowTemplate` ends in "Template" too, so a counter-check phrased as "below
something whose tag ends in Template" quietly included the windows it was meant
to exclude. That is now a trap in SKILL §5b.

**Driven and looked at** against `ui-files/custom`, all three panes: the template
list (1089 rows, type beside each name) with `button_bag` open — Size as a pair,
Font and Texture as blocks that fold open, the XML box below; the texture list
(101 rows with their use counts) with `g_uielements` open — 256 × 256, "23
templates cut pieces out of it", and the frames sitting **exactly** on the sprite
cells. One thing worth having checked: the red rectangles on that atlas are in
the TGA itself (1747 pure-red pixels in the file), not the overlay — the overlay
is the gold. The windows pane is unchanged, `community` still 605 × 410 with its
five tabs.

Reaching those panes at all needed the command line to grow
**`--template=name`** and **`--texture=name`**, because there is still no way to
click on this machine. Same reasoning as the window argument, and useful beyond
the screenshot: it is how you open the editor on the template the report just
complained about.

**Next step:** creating a template and binding a texture (`#bNewTpl`, `#mAsset`)
are the last two things the original does that this does not — small, and
`TemplateCatalog` already holds the lookup bookkeeping. After that the choice is
localisation or `ClientLoadAction`.

### 2026-07-31 (2) — the inspection report

`#bReport` ported into **`Core/Inspection/InspectionReport.cs`** with
**`App/ReportDialog.cs`** in front of it. The four sections of the original —
missing templates grouped by template and sorted by how often they are missed,
undeclared textures, textures from the game folder — plus three the original has no
counterpart for: elements that **threw** while drawing (it has
`catch(e){el=null}`), **clipped** windows, and the files whose declared encoding
contradicts their bytes.

**A fault of the original found on the way:** its `missingTex` is filled by
`slice` **while drawing**, and `#bReport` reads that set. A package that was loaded
and never clicked through therefore reports "no missing textures" no matter how
many are missing. `InspectionReport.Build` draws every window first — which is what
makes the numbers mean anything, costs a few seconds, and is why it runs off the UI
thread with a `RenderContext` of its own.

The earlier note about filtering "noise" turned out to be half wrong and is
corrected under "decisions": `none` is filtered, undeclared names are **not** —
"the element stays empty in the game" is the whole point of that section.

Against the real package: the two known package faults
(`group_member_graphic`, `nonefloating_healthbar_13`, both in `stats_group`),
2 undeclared textures (`g_bghighlight`, `no_map`), 1 from the game folder
(`emoticons -> atlantis/emoticons.tga`), **97 encoding mismatches**, no failures,
nothing clipped. 9 new tests, **181/181 green**.

**Verified by eye, not by click:** the toolbar now has four buttons in the right
state. No dialog was opened — there is no way to click on this machine (see "open
questions"), and I stopped trying rather than send blind clicks at screen
coordinates. One layout risk was removed by construction instead: the report's
`TextBox` brings its own `ScrollViewer`, so nesting it in another one would have
given the inner one infinite height and no scrolling; the scrollbars are set
through the attached properties.

**Next step:** the template and texture lists — the two panes of the original that
are still missing. `ChoiceList` already builds the template list for the picker,
and the report knows which textures are unloadable.

### 2026-07-31 (1) — saving and export, and §6 settled

`serializeFile`, `#bSave` and `#bZip` ported into **`Core/Editing/PackageWriter.cs`**:
one file, every changed file into a folder, the whole package as a ZIP. Plus the
three buttons in the toolbar and the guard that asks before another package is
opened over unsaved changes.

**The open question from ARCHITEKTUR §6 is settled — and neither of its two routes
was needed.** The loader has parsed with `LoadOptions.PreserveWhitespace` since the
beginning, so every indent of the file is a text node; writing them back reproduces
the file exactly. Measured against the real package: **all 105 XML files come back
out byte for byte** (`RealPackageTests.UntouchedFilesAreWrittenBackUnchanged`). Re-
indenting would have rewritten every file, textual node replacement would have been
much more work — preserved whitespace gives the better result for less.

Getting there turned up **three things the port had to decide differently**, each
recorded under "decisions":

1. **The encoding comes from the bytes, not from the declaration.** 97 of the 105
   files hold UTF-8 under `encoding="ISO-8859-1"` — a browser `Blob` writes UTF-8
   whatever the header says, which is what the original leaves behind. Writing
   them "as declared" would have rewritten every umlaut in files nobody opened, and
   after one edit the file would have been in two encodings at once.
   `PackageLoader.XmlEncodingOf` now answers that question for reading and writing
   alike.
2. **An element has to travel with the whitespace in front of it.** The flip side
   of preserving it: `def.Remove()` + `other.AddBeforeSelf(def)` moves the element
   and leaves its indent behind — two elements on one line, a diff across half the
   file, and nothing to see in the editor. `XmlEdit` gained `MoveAfter`,
   `MoveBefore`, `InsertAfter` and `RemoveWithIndent`; the five reorder operations,
   paste, duplicate and both deletes go through them, and `Ensure` puts a new
   element behind the last child instead of behind the closing tag's indent.
3. **Deleting the only window of a file lost the deletion.** The original's save
   list is `windows.filter(w=>w.dirty)`, and after removing a file's last window
   nothing dirty names that file any more. `Package.DirtyFiles` and `Package.Docs`
   close it — the latter also makes files reachable that hold nothing but
   templates, which were simply thrown away after ingest before.

`Package` also gained **`OriginalPaths`**: the file keys are lower-cased so
references resolve case-insensitively, and exporting from those alone would have
renamed all 10,439 files (`Assets/` → `assets/`).

**18 new tests** (`PackageWriterTests`) plus two real-package cases: the byte-exact
round trip, and the whole package through a ZIP export and back with every file
unchanged. **172/172 green**, smoke test unchanged at 107 windows / 3114 elements /
0 exceptions. Counter-checked by breaking three rules on purpose — the loader's
`PreserveWhitespace` (12 tests fired), the encoding rule (3) and the indentation
carrying (1). A fourth counter-check was **instructive by failing**: swapping
`SaveOptions.DisableFormatting` for `SaveOptions.None` changes nothing, because
XLinq does not re-indent an element that already has text children. The flag that
carries the whole promise is the **loader's**, not the writer's.

Verified against the real package end to end: `chat_window.xml` nudged, given a
`<Data>`, and one element moved forward, then saved — the diff is exactly the moved
block, the two changed positions and one added line, in a 500-line file.

**Not verified:** the buttons themselves. The app was started and the toolbar
checked by screenshot (three buttons, "Save changes…" correctly disabled), but there
is no input automation on this machine, so the dialogs could not be clicked through.
See "open questions" — including how to get a screenshot here at all, which took a
couple of attempts.

**Next step:** the inspection report (`#bReport`). Every source is in place —
`RenderedWindow.Failures`, `MissingTemplateCount`, `Clipped`,
`Package.MissingTemplates`/`MissingTextures` — and it now has one more thing worth
reporting: the files whose declared encoding does not match their bytes.

### 2026-07-30 (2) — the property editor

`renderInspector`, `buildWindowGroup`, `drawElTree` and `pickFrom` ported. The rules
went into **`Core/Editing/`** and the controls into the app, because clipboard,
drawing order and the pick lists are XML and data rather than interface:
`XmlEdit` (the writing counterpart of `Xml`), `ElementEditor` (clipboard, order,
nudge, visibility, delete, replace from raw XML), `PackageEditor` (rename and remove
whole windows) and `ChoiceList` (templates, fonts, adapters, events). **63 new
tests**, 149/149 green. Counter-checked by breaking three rules on purpose — the
locale-independent number, the adapter fallback and the direction of "forward" —
and each one fired.

In the app: `PropertyEditor` (toolbar, position and size with nudge buttons,
text/font/colour, template with a warning when it is not in the package, ControlId,
adapter with its sample value, action with its description, the run-time fields, the
raw-XML box and the window group), `ElementTreeView` (the elements in drawing order,
with tab membership and a "not drawn" mark) and `PickerDialog` (the filterable list
behind the "…" buttons — a thousand templates do not fit in a drop-down). The right
column switches between the two panes as in the original, and the selection
round-trips between preview, tree and editor.

**Three faults in the original found and not repeated**, each recorded under
"decisions": its adapter and event write keys can never distinguish the spellings
they branch on (`tx` is case-insensitive) *and* default to a tag its own reader does
not consult first; its window rename writes `<WindowId>` while its loader reads
`<Name>` and therefore does not survive a reload; and its fixed "has text" type list
misses elements that carry a `<Label>` anyway.

**Two faults of my own, found by driving the real app** (screenshots against
`ui-files/custom`). An Avalonia `TextBox` raises `TextChanged` once more while its
template is applied, with the value that was already there — the first build of the
panel therefore wrote every field back, marked windows dirty untouched and created
`<Width>` and `<Name>` elements in files that had none; `Field` now compares before
it reports. And `ElementTreeView : ListBox` drew nothing at all, because Avalonia
looks the control template up by the exact type — `StyleKeyOverride` fixes it.

Verified in the running app: the tree of `community` shows all 69 elements with
their tab (News/Guild/…) and marks the 56 that are not drawn; picking a row selects
the element in the preview and fills the editor; "Hide" removes the element from the
picture (13 → 12 drawn), flips the button to "Show" and puts the dirty dot on the
window in the list; the nudge buttons move the element and refresh X/Y.

`RenderedWindow` gained **`TabMembers`** (`ControlId` → tab ids) so the tree labels
its rows from the very table the drawing decides visibility with. Smoke test
unchanged: 107 windows, 3114 elements, 0 exceptions.

**Next step:** saving and export. `WindowDef.Dirty` is set and shown,
`PackageEditor.DeleteWindow` already marks the siblings of a shared file. The open
question from ARCHITEKTUR §6 — re-serialise the whole `XDocument`, or replace only
the changed nodes textually for clean diffs — falls due with it.

### 2026-07-30 (1) — preview control, and the project switched to English

**Preview.** `PreviewControl` plus a rebuilt `MainWindow`: the window image from
`RenderedWindow` on a stage with a grid and an optional game backdrop, zoom from
50 to 300 % nearest-neighbour, the tab row from `Tabs`/`ActiveTab`, the view
switches of the original (sample data, mark missing templates, drag zone, state)
and the status line from `#dims`. A click picks the topmost element under the
pointer — searched from the back, because that is the drawing order — and the pane
on the right shows its fields read-only. That pane is the outline of the property
editor that comes next.

Verified in the real app (three screenshots, package `ui-files/custom`):
`ChatRename` 300 × 80 with its two buttons, `bazaar_query` with the grown content
size and the guide around the declared size, and `community` at exactly 605 × 410
with the five tabs and only the News content — the tab filter holds on real data.
Two layout faults found and fixed doing it: the stage bar overflowed into the next
column (now a `WrapPanel`), and the grid only covered the window instead of the
whole stage (the control now stretches to the viewport).

Two robustness fixes around the initial selection came out of a screenshot in
which the wrong window appeared. The cause turned out to be the user clicking in
the running app, not a bug — but both changes are right on their own terms and
stayed: the initial package is opened in the `Opened` event (setting
`ListBox.SelectedIndex` before the control is attached to the visual tree is
fragile), and `FillWindowList` remembers the selected window and restores it by
name instead of dropping it whenever the filter text changes.

**Language.** At the user's request the whole project moved to English: every
comment and doc comment in `Core`, `App`, the tests and the tool, every
user-visible string, the sample values (`Healer`, `The Wardens`, `Page 1 / 4`), the
test method names, README, CONTRIBUTING, both architecture documents, RELEASE, the
resume prompt, the skill and this file. `RealPackageTests.cs` (was
`EchtesPaketTests.cs`) and `tools/DaocUiWerkstatt.SmokeTest` (was `…Rauchtest`)
were renamed with it. Tests stayed at 66/66 green throughout, and the smoke test
still reports 107 windows / 3114 elements / 0 exceptions.

The comments were replaced block by block through exact search patterns rather than
by rewriting whole files — SKILL §5 says never to replace text by position, and an
exact pattern that does not match fails loudly instead of quietly mangling code.

Still German: the namespace `DaocUiWerkstatt` and the file names `FORTSCHRITT.md`,
`WIEDEREINSTIEG.md`, `ARCHITEKTUR.md`, `pruefung.md`. Both are noted under "open
questions" — renaming them is mechanical, but it breaks stored prompts and links,
so it deserves its own deliberate pass.

**Next step:** the property editor. A tree of the window's elements, the fields
from the pane on the right made editable, and changes going onto the XML tree
(`RenderedElement.Def`). After every change the window is redrawn — that path
already exists in `RenderCurrent()`.

### 2026-07-29 (3) — `WindowRenderer`: the drawing layer is complete

`renderWindow` (original 1991–2186) ported. The order of the original is
mandatory: collect tabs → measure content → draw elements → make room for
overflow. The measurement has to come before the drawing, because `GrowWidth`
reads it through `RenderContext.GrowW`.

The result is `RenderedWindow`: image, `Origin`, content extent, tabs,
`WindowChrome`, `Failures`, `MissingTemplateCount`. That gives the app everything
the original showed in status lines and the tab row — and the later inspection
report its source.

Five things recorded under "decisions": the **recording at window level too**
(negative positions), measuring overflow against the **actual** element boxes
rather than the declared ones (an image clips where the DOM merely overflowed), the
**corner buttons as data** (CSS-less in the original and therefore invisible), the
line between image and preview furniture, and the emergency bound `MaxSurface`.

19 new tests (`WindowRendererTests.cs`): the title height is not painted, the tab
filter in both directions, the **community case** (hidden tabs must not stretch the
window — 605 instead of 690), growing elements count with their starting point
only, overflow to the left/top and to the right/bottom. Counter-checked: the tab
filter, the shift of the element places and the handover of the content
measurement each broken individually → each time exactly one test fired.

**The smoke test is now a tool in the repository**
(`tools/DaocUiWerkstatt.SmokeTest`), because the earlier session's script was lost
in a scratchpad. Against `ui-files/custom`: **107 windows, 3114 elements,
0 exceptions, 0 unknown element types**, 5.7 s. Looked at: `community` draws
exactly 605 × 410 and only the active tab, `clock` (200 × 15) is no longer covered
by a title bar, `compass` grows from 14 × 14 to 66 × 66, and `custom3_window` shows
the realm rank table with "87 %". The same check runs as `RealPackageTests.cs` in
the test run — with package-independent promises, so that it still means something
with a different package.

### 2026-07-29 (2) — `ElementRenderer` ported and tested

`renderEl` (original 1272–1986) transferred in full: `ElementRenderer.cs` plus the
partials `.Images`, `.Text`, `.Controls` — all 24 element types. Along with
`Placeholders.cs` for the stand-in shapes that were CSS in the original, and two
additions to `TextDrawer` (a different line height for the chat, coloured runs for
hotspots).

Three things that came up while porting and are recorded under "decisions": the
**recording** through `SKPictureRecorder` (because edge alignment is only possible
after drawing), **`JsRound`** (C# rounds differently from JavaScript) and a
**deliberate deviation** on the "texture not in the package" marker, which never
fires on plain image elements in the original because of `childElementCount`.

27 new tests (`ElementRendererTests.cs`), focused on the geometry rules from
SKILL §4 — `OffsetRight` only without `TopLeft`, `OffsetBottom` always from the
bottom edge, `GrowWidth` from the starting point, `<Height>` as a clipping frame.
Plus three **pixel tests** checking that images really land at the element's
position and get clipped. Counter-checked: both core rules (the shift, JS rounding)
broken deliberately → the tests fire. State: **46/46 green.**

**Smoke test against a real package** (`ui-files/custom`, supplied by the user):
107 windows, 3331 elements, **0 exceptions, 0 unknown element types**. Eight
windows looked at as PNG — `custom3_window` draws the complete realm rank table,
`merchant` and `chat` look like they do in the game. Two things found doing it:

1. A real fault in the package, not in the code: `stats_group_window.xml:602` has
   `<TemplateName>nonefloating_healthbar_13</TemplateName>` — a typo ("none" fused
   with a template name). The renderer correctly reports it as a missing template.
   `group_member_graphic` is missing as well.
2. Leading spaces in `<Data>` were being lost because `Xml.Tx` trims. That made it
   read "% 87" instead of "87 %". Fixed through `Xml.TxDisplay` (see "decisions")
   and verified on an enlarged crop.

### 2026-07-29 (1) — the first real build, foundations of the drawing layer

Built on a machine with a .NET SDK for the first time. **`dotnet build` runs
without error and `dotnet test` passes 19 of 19** — which settles the three
technical checkpoints from SKILL §6 (straight alpha, `unsafe`, package versions).
Moved to .NET 10, Avalonia to 11.3.18.

The lower half of the drawing layer ported: `RenderMath`, `TextureCache`,
`NineSlice`, `FontProvider`, `TextDrawer`, `SampleData` as well as
`RenderContext`/`RenderOptions` in place of the original's global variables.
**All still untested.**

The original DAoCEd placed in `daoced/` and gitignored (856 MB — without the entry
a `git add -A` would have taken it along).

### 2026-07-22 — the skeleton

Repository set up from the HTML version. Core ported and tested with the decoders,
ingest, model and reference data. Avalonia app with package selection and a window
list. Velopack wired up. Documentation (README, ARCHITEKTUR, RELEASE,
CONTRIBUTING) and the skill written. The original included as a reference. First
git commit on `main`. **Not** compiled (no SDK in that environment) — the build
check was still outstanding.
