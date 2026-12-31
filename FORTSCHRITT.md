# PROGRESS — the running session log

> **Purpose.** This file is the memory across sessions. Should a chat or a coding
> session get lost, it says exactly where to carry on. It is **updated at the end
> of every session** (see `.claude/skills/daoc-format/SKILL.md` §8).
>
> When picking the work back up, read this file first, then the skill.

---

## Where things stand

**Last updated:** 2026-12-28 (session 23)
**Current phase:** **Text, lists and window chrome were measured against the
running client, and the editor can be used like the game.**
A local OpenDAoC server and client were available for the first time, so the
drawing layer was compared with the game window by window instead of with single
screenshots. What that changed is in the log entry below and in SKILL §4. New in
the app: the game view (F11) and editing with the mouse in the preview.
**Core 604/604, forge 16/16 green**, smoke test on the current
`ui-files/custom`: 105 windows, 3837 elements, 0 exceptions, 0 missing templates.

**Earlier phase:** **A settings file is now repaired rather than only read, and
a two-line label had a box one line tall.**
Session (19) had no new format question in it: the feature lists have been
empty since session 10, so this went through what was left under "open
questions". Two of those entries were stale and are ticked with their reasoning
(`ui-files/atlantis` has been indexed since 2026-08-04; three documents still
carried rules that later measurement replaced — `<TTFFont><Height>` as a line
height in `docs/ARCHITEKTUR-original.md` §3.4 and `Render/README.md`,
`GrowWidth` as "fills the window" in §3.3, and "no undo" in
`docs/ARCHITEKTUR.md` §7). Two were real. **Settings**: `AppSettings.Validate`
repairs ranges, colours, the language and the skip list when the file is read
and logs every repair, so a hand-written `Zoom` of 9000 no longer sits in the
file being clamped on every start. Paths stay unchecked on purpose — a drive
that is not mounted is not a value that cannot be read. **Labels**: the hit area
of a label without `<Height>` was `px + 3` whatever the text said, so half of a
two-line label could not be clicked and it counted short when the overflow was
measured; the fallback now adds a line advance per further line. `ContentH`
looked like the place for it and is not: it is read for the box, but no drawing
branch ever leaves the height at zero, so it never applied. Single-line labels
are unchanged to the pixel, which is why the 469 earlier tests stayed green.
**480/480 green** (11 new), and the smoke test against `ui-files/custom` still
reads 107 windows, 3114 elements, 0 exceptions, 0 unknown element types.

**Earlier phase:** **The guild list had no column header, and one template
spells its texture differently from all the others.**
Session (18) came from the user saying the community window did not show the
merit points. It does — they sit on the **Guild** tab (ControlId 1216/1217) and
the app was standing on **Alliance**, which the file gives only a name and a
member count. (The Alliance tab assigns four ControlIds no element carries —
1302, 1303, 1306, 1307 — identically in the stock `atlantis` and `isles` files,
so that is an original quirk and not damage.) The real fault was the one the
user named next, with `ui-files/screenshots-ingame/community_daocd.png` beside
it: the **list box**. Two findings, both from disassembling `ControlListboxdef`
and `ListboxtemplateNode` (CFR, in scratch):
`ListBoxHeaderTemplate` names its texture **`<Texture><Name>`** where all nine
other node classes read `<TextureName>`, so every column header drew as a
hatched "texture missing" cell; and a list box with a header draws its body
**below** the header band (`drawFullAtHeight`, height `H − HeaderHeight`, start
`HeaderHeight`), with `<HeaderHorizResizeTemplate>` as the switch that turns
the whole header block on. The alternate and selected row backgrounds are drawn
with it. Where the columns sit horizontally the format does not say — DAoCEd
hard-codes `10 + 50 * i` and ignores its own `HeaderLeftOffset`; here they are
spread evenly between the declared offsets. 469/469 green (4 new tests).

**Earlier phase:** **A `TabsDef` lands at twice its `<Position>`.**
Session (17) came from the user saying the REFRESH button of `community_window`
was wrong on the News tab while the game had it right. Measured against
`ui-files/screenshots-ingame/community_ingame.png`: the button was never wrong —
it sits at its declared (517,25) 70 x 18 to the pixel. The **tab control** was,
by 15 rows, so its frame ran straight through the button. The client lays the
tab buttons and the control area out from the control's own `<Position>` a
second time, inside the box it has already put the control in: the declared
(4,15) 590 x 368 is drawn at (8,30)–(598,398), size unchanged. DAoCEd does not
do this — its `ControlNode.getAlignedBounds` knows only the two centring flags
and the two offsets (disassembled from `daoced.jar`, in scratch) — so its
preview, the HTML original and this port were all putting the row too high.
Corroborated by `training_window`, where the doubling explains the layout and
the declared position does not: its vertical slider spans y 156–486 inside a
doubled box of 140–490, while the declared box (70–420) would cut 66 px off it
and drive the row through the header panel. 465/465 green (2 new tests).
**This closes session (16)'s open question**: the `Crafting` headline of
`custom14_window` did not belong further up — the tab row belonged further
down, and the two no longer overlap.

**Earlier phase:** **Undeclared text was golden, and the tab row was too wide.**
Session (16) came from the user looking at `custom14_window` (the Crafting
window) and saying the type looked golden rather than white. It did: the port
carried three warm tones over from the HTML original's stylesheet
(`#f0e6d0`, `#e8dcc0`, `#c8bfa8`) as the default for text with no `<Color>`,
and hard-coded a fourth (`#c3b79f`) for the labels of an inactive tab.
DAoCEd's `ColorProperty` starts at r=g=b=a=255 — **an undeclared colour is
white**, full stop — and a tab's label colour comes from its button template's
`<Font>` (`ControlTabsdef` reads `getColor(14)` = `ColorNormal`). Decompiling
`ControlTabsdef` (CFR, in scratch) settled the row's geometry with it:
`<TabXOffset>` is the **overlap** of two neighbouring tabs, not a margin in
front of the first, `<TabYOffset>` is never read at all, and the control area
begins one pixel above the buttons' lower edge instead of behind them. Eight
tabs of `custom14` were 48 px too wide before. 463/463 green (3 new tests).
**Open from this session:** the user says the `Crafting` headline of that
window belongs further up. Measured, it sits where the game puts it (the label
is at `<Y>11</Y>`, the tab row at `<Y>14</Y>` — they overlap in the package
data), so an in-game screenshot is needed before anything is moved.

**Earlier phase:** **The font rule was inverted, and the game settled it.**
Session (15) began with a screenshot of `summary` running in the game beside the
same window in the editor. The bars matched to the pixel; the numbers did not.
Measured: `<TTFFont><Height>` is the **font size**, not the line height, and the
first baseline sits **one whole ascender (rounded up) below the top of the
element** — no CSS line box, no half-leading. The port had it the other way
round since the HTML original, which drew every label about a quarter too small
and one to three pixels too high. All four labels of `summary` now land on the
exact rows the game puts them on. The same screenshot settled `<EndAligned>`
with it: in the Def it does **not** right-align, so a label starts at its
`<Position>` now. 460/460 green.

**Earlier phase:** **A real package fault fixed, and one piece of client chrome
the format has no spec for.** Session (14) started from the user comparing their
own custom package (`ui-files/custom`) against the running game. Two windows,
two different causes. `stats_group_window.xml` had `<TemplateName>nonefloating_healthbar_13</TemplateName>` —
"none" fused onto `floating_healthbar_13` by copy-paste — on **seven** of eight
member rows, not the one instance found on 2026-07-29; all seven are `floating_healthbar_13`
now. `chat_window.xml`'s tab row (`<TabName>Main</TabName>` … , distinct from
`<TabsDef>`) turned out to be chrome the client paints from a template no
package carries at all — confirmed by decompiling `daoced.jar` itself (CFR, into
scratch, deleted after): `WindowtemplateNode` keeps the names only for its
property editor and XML round-trip, never for painting, and the original HTML
port has no code touching the tag either. Since neither DAoCEd nor its own port
ever drew this, it is now a labelled placeholder
(`Placeholders.NativeTabBar`, `RenderOptions.ShowNativeTabs`, on by default) —
a dashed, semi-transparent row with the tab names, not a claim of pixel
accuracy. 458/458 green (3 new tests).

**Earlier phase:** **The namespace matches the repository now.** Session (13)
closed the open question that had stood since the project moved to English
(2026-07-30): the code was `DaocUiWerkstatt` while the repository has been
`daoc-ui-forge` and the window title "DAoC UI Forge" since before session (11).
Every project, namespace, assembly and file name is `DaocUiForge` now, see
below.

**Earlier phase:** **A third language is practical, and the dependency tree
stays out.** Session (12) closed the last two items under "Still open", both of
them a list that had outgrown its shape. The German catalogue is six files by
pane instead of one 43 KB JSON, merged on load, and splitting it turned up 14
translations that could never be shown because their keys had been stored in
escaped source form. And a package folder's `node_modules` is no longer read in:
**3,012 files instead of 10,439** on the reference package, kept as a setting
(`AppSettings.SkipFolders`) rather than as a rule in the loader.

**Earlier phase:** Session (11) closed the two items before those. A package
folder is very often a working copy, and all of `.git` was being read into the
package and written into a ZIP export — `PackageLoader.IsPackageFile` is the
loader's rule for that now. And there is **undo and redo** over the whole
package (Ctrl+Z / Ctrl+Y), built out of snapshots of the documents an action
touched rather than out of forty inverse operations.

**Earlier phase:** Session (10) closed the last eight items of the open list:
a **log window**, the **game folder** (so the package's Atlantis textures
finally draw), **importing a file into the package** with a **file pane** over
all of them, a **font pane** with `<TTFFont>` create / change / delete, a
**full-screen preview** with several windows on one stage, **moving a tab
assignment** in one step, **tests of their own** for `NineSlice` and
`TextureCache`, and the **interface in German** as a selectable second
language.

**Earlier phase:** **The HTML port is complete; the measure is DAoCEd now.** A
package can be loaded, drawn, edited, inspected and written back out; templates
and textures can be created; a **control can be added, edited with the
properties its type actually has, commented and deleted**; the **tabs of a
window are editable**; a **window can be created in a file of its own and
announced in the include list**, the **drawing layer knows every control type
there is**, and the editor **remembers its settings between runs**; the **two
side panes are draggable** and a **template shows what it looks like**; and
since session (9) the **right mouse button carries DAoCEd's control actions**,
**adapter test values can be set**, **a texture's coordinates are dragged on the
texture**, **a texture is bound through a real file picker**, and the picker
shows **what a template looks like**. Session (9) also fixed **two rules of the
drawing layer** that made the community window come out unlike the game's — see
below. What remains open is what DAoCEd does and this does not — the list
under "Open" says which, in order.
**Language:** the project switched to **English** on 2026-07-30 — code, comments,
documentation and the interface. German is planned as a selectable second language.
**Style:** `CLAUDE.MD` in the repository root sets the house rules (code first,
comments only where the logic is not obvious, no em dashes or decorative
characters in new code). It arrived on 2026-08-01 and applies to what is written
from then on; the files before it were not reformatted.
**Branch:** main. The last commit is
`bd26c8d added german log window gamefolder and ressources + import`, which
carries sessions (9) and (10). **Not committed:** the work of sessions (11),
(12), (13), (14) and (15); the user commits themselves.
**Build and tests green?** **Yes.** `dotnet build` error-free (0 warnings),
`dotnet test` 463/463, .NET 10 on Linux. That includes twelve integration tests
against the real package. Smoke test through `tools/DaocUiForge.SmokeTest`:
**107 windows, 3114 elements, 0 exceptions, 0 unknown element types** —
unchanged, on **3,012 files** of the 10,439 on disk. The other 7,427 are a
working copy's metadata (292) and its dependency tree (7,135), neither of which
is package content. Missing templates on `ui-files/custom` dropped from 2 to 1
this session (session (14)): only `group_member_graphic` is left.

> **`InvariantGlobalization` is off since session (10).** The interface can be
> switched to German, and under invariant globalization `CurrentUICulture` is
> always the invariant culture, so "use the system's language" could never find
> it. That arms the decimal separator trap (SKILL §5b) — which is why every
> number written into the XML goes through the invariant culture explicitly and
> why the interface formats its numbers that way too, German or not.

> **The test run is serial now** (`tests/…/AssemblyInfo.cs`). The interface
> language is process-wide by design, so a test that switches it races with any
> test asserting on an English message. 24 s to 49 s, and no lock every future
> test has to remember to take.

> **CI on Windows was red on commit `40849f9` and is fixed here.** Ten tests
> failed there while all of them passed on Linux: `XNode.ToString()` rewrites
> every preserved line break to `Environment.NewLine`, so a package stored with
> LF came back out with CRLF in all 105 files when saved on Windows — the exact
> opposite of what `PackageWriter` promises. `PackageWriter.Body` now writes
> through an `XmlWriter` with `NewLineHandling.None`. See "decisions".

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
- [x] `FontProvider.cs` — `fontInfo`/`fontPx`/`fontLine`; `<Height>` is the font
      size, line advance = `Height * LineHeightEm`
- [x] `TextDrawer.cs` — whole-pixel glyph advances, no shadow, wrapping for text
      areas, a different line height for the chat, coloured runs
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

## App (`src/DaocUiForge.App/`)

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

- [x] **`tools/DaocUiForge.SmokeTest`** — renders a real package, writes PNGs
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

## Creating (`#bNewTpl`, `#mAsset`) — the last two of the original

- [x] **`TemplateCatalog.Create`** — pick a type, name it, `<Type><Name><Size>`
      into the current file, both lookup tables updated, the file marked. The
      name check is **case-insensitive** and the type is checked against the
      loader's rule (§4) — see "decisions"
- [x] **`TextureCatalog.Create`** — `<Texture><Name><File>` into the current
      file, `Package.Textures` updated, the file marked. Same case fix
- [x] `TextureCatalog.FileInPackage` — whether the path leads anywhere, said
      but not enforced (a game-folder texture is legitimate)
- [x] `ChoiceList.TemplateTypes` — the type picker, built from the package
      rather than from a list of the forty-odd types
- [x] **`XmlEdit.Append`** + `IndentUnitOf` — a created element arrives laid out
      like the file it goes into, tabs or spaces, read off the document. This is
      the first place the port builds a **nested** element from scratch
- [x] **`App/PromptDialog.cs`** — the browser's `prompt()`, which Avalonia has
      no equivalent of. With a live check, so a taken name is said while it is
      typed instead of after the dialog closes
- [x] App: "+ Template" and "+ Texture…" in the toolbar, both going to the new
      entry on its pane afterwards
- [x] Tests: 32 new (`XmlEditTests` +9, `TemplateCatalogTests` +10,
      `TextureCatalogTests` +7, `ChoiceListTests` +3, `RealPackageTests` +1,
      `PackageWriterTests` +1, minus one folded in). Counter-checked by breaking
      three rules on purpose

## Controls are editable (2026-08-01) — measured against DAoCEd, not the HTML

The HTML original never had per-type control properties; DAoCEd does, in its
`daoc.editor.model.nodes.*defNode` classes. That was the largest remaining gap.

- [x] **`Core/Editing/ControlSchema.cs`** — which tags each of the 30 control
      types has and of what kind, read out of DAoCEd 1.80 (`loadChildren` names
      the tags, `getEditors` the field kind). Order is DAoCEd's. Cross-checked
      against all 105 XML files of the reference package: the only real tags it
      does not cover are `TabsDef`'s nested `<TabControl>`/`<Tab>` blocks
- [x] The seven **alignment flags** as checkboxes (`AlignEditor`), plus
      `LabelAlignment` where a type has one. Clearing removes the flag and drops
      the empty block instead of writing `false`
- [x] **`ToolTipID`** and `ControlId` as their own group (DAoCEd's `ControlNode`)
- [x] **`ElementEditor.Create`** — a control of a chosen type with its tags
      written out empty, sizes at 0. `XmlEdit.InsertFreshAfter` lays it out like
      the file it joins; without that it arrives as one long line (§5b)
- [x] **Comments** — `NodesOf` lists them between the elements, `CreateComment`
      / `SetComment` / `CommentText`. `--` is dropped, since XML forbids it
      inside a comment and `XComment` throws over it
- [x] App: the **Controls toolbar** of DAoCEd on the element pane
      (`+ Control` / `Edit` / `Comment` / `Delete`). Picking a row no longer
      switches away from the list — `Edit` does that, as in the original
- [x] `ChoiceList.Textures` for the elements that name a texture directly
      (`DynamicImageDef`)
- [x] A **"further tags"** group: leaf tags a type is not supposed to have are
      shown rather than left to the raw-XML box
- [x] Tests: `ControlSchemaTests.cs`, 17 cases. 257/257 green

## Tabs are editable (2026-08-01) — the last gap in the control schema

`<Tab>` and `<TabControl>` are nested blocks, and `ControlSchema` covers leaf
tags. Until now they were reachable only through the raw-XML box.

- [x] **`Core/Editing/TabEditor.cs`** — the tabs of a `TabsDef` and the
      assignments that put an element on one of them: read, add, rename,
      renumber, remove. The tag names and the exact matching are the
      renderer's, so the list and the picture cannot disagree
- [x] **An assignment follows its tab.** Renumbering a tab rewrites the
      `<TabId>` of its `<TabControl>` blocks, and removing a tab removes them.
      DAoCEd leaves them, which loses the elements: an assignment naming an id
      no tab has is not "always visible", it is never visible (see "decisions")
- [x] A new tab gets an id **no other tab has**, not `count + 1`
- [x] `ChoiceList.Controls` — the window's elements by their control id, with
      the type and the text as the hint, sorted numerically
- [x] App: a **"Tabs"** group (id, name, remove, "+ Tab") and a **"Tab
      contents"** group in the property editor. The assignments are grouped
      under the tab they name, one expander each, built when opened: the
      reference package has 193 of them in `training_window`
- [x] An assignment whose control id names nothing says so on the row. The
      reference package has three (`1109`–`1111` in `community_window`)
- [x] Tests: `TabEditorTests.cs`, 15 cases. 272/272 green

## A window can be created (2026-08-01) — DAoCEd's `AddWindowWizard`

Deleting a window was there; creating one was not, and the HTML original cannot
do it at all — a browser has no file to create.

- [x] **`PackageEditor.CreateWindow`** — a `<WindowTemplate>` with DAoCEd's
      fields (`WindowtemplateNode(name, w, h)`, read out of the class file and
      checked against the DAoCEd-written files of the reference package) in a
      file of its own, put into `Docs`/`OriginalPaths`/`DirtyFiles` and into the
      window list as the loader would leave it. An optional background arrives
      as a `<FullResizeImageDef>` filling the window
- [x] **The file is announced in the include list** (`IncludeHost` /
      `RegisterInclude`). Without it the window is in the editor and never in
      the game. `uimain.xml` is excluded on purpose: the patch overwrites it
      (SKILL §4), which is why DAoCEd names `assets.xml`
- [x] `FreeCustomNames` — the client knows `custom0_window` through
      `custom19_window` and no more, so the name is picked rather than typed. A
      name counts as taken when a window carries it **or** the file exists
- [x] **`XmlEdit.LayDocument`** — a document built in code has no whitespace at
      all and no indentation to hang its children off. The step comes from a
      file the package already has, so a tab-indented package stays on tabs
- [x] `PackageWriter.CurrentFiles` also walks `Docs` — a created file has no
      bytes behind it, and an export off `Files` alone would leave the new
      window out of the package it just went into
- [x] `ChoiceList.Backgrounds` — the package's `FullResizeImageTemplate`s,
      which is the list DAoCEd's second wizard page offers
- [x] App: **`NewWindowDialog.cs`** and a "+ Window…" button that says on its
      tooltip when all twenty names are gone, instead of a message box after
      the click
- [x] Tests: `PackageEditorTests` +20, `RealPackageTests` +2

## Every control type draws now (2026-08-01) — `StaticFileImageDef`

- [x] **`ElementRenderer.StaticFileImage`** — the one type the drawing layer did
      not know. It fell through to `default: return null`: no box, no hit area,
      counted as an unknown type. Nothing in the package says what a canvas
      holds (DAoCEd's node carries `<CanvasName>` and nothing else), so it draws
      the run-time stand-in over the size the element declares — and **invents
      no size**, because a guessed one would be a size the game does not use
- [x] Tests: `ElementRendererTests` +4, and the list in `ControlSchemaTests`
      that pins "every type the renderer draws has a schema" gained it

## The editor remembers (2026-08-01) — DAoCEd's `SettingsDialog`

- [x] **`Core/Settings/AppSettings.cs`** — package folder, reopen the last
      package, stage colour, selection colour, backdrop image, the five stage-bar
      switches and the zoom, the tag line, and whether to ask before deleting.
      JSON under the user's application data (`~/.config/daoc-ui-forge` on
      Linux). A file that is missing, damaged or from a later version gives the
      defaults rather than an error
- [x] **`App/SettingsDialog.cs`** — three groups on one page. The stage colour
      is a checkbox plus a colour row, so "the preview's own gradient" is a
      choice rather than an empty field; the colour rows carry no opacity box,
      because neither colour has an opacity to give (`FieldControls.ColorRow`
      gained an `alpha` switch)
- [x] **A real backdrop picture** (`PreviewControl.Backdrop`), cropped to cover
      the stage. Without one the backdrop stays the painted stand-in of the
      original
- [x] `ConfirmDeleteAsync` — the deletion questions can be turned off; the guard
      against losing unsaved changes deliberately cannot
- [x] The tag line reaches `PackageEditor.CreateWindow`, which is the only place
      this port writes a file from scratch
- [x] Tests: `AppSettingsTests` (8), `PackageEditorTests` +3 for the tag line

## The panes are draggable and a template has a picture (2026-08-03)

- [x] **The two side panes are draggable.** `MainWindow.axaml` had
      `ColumnDefinitions="270,*,280"`, and 280 px is not a width that suits
      every package: a `StatusBarTemplate` puts "ForegroundHResizeTemplate" in
      the label column and leaves the box a strip. Two `GridSplitter`s and a
      `MinWidth` per pane
- [x] The widths are **remembered** (`AppSettings.ListPaneWidth` /
      `InspectorPaneWidth`). Not in the settings dialog: they are set by
      dragging, not by typing. Read back in `Closed` and clamped on the way in,
      because the file can be edited by hand
- [x] **`Core/Render/TemplatePreview.cs`** — what a template looks like, outside
      any window. The HTML original has nothing of the kind: its template pane
      is fields and nothing else, so the only way to see what a name means there
      is to find a window that uses it
- [x] **The shape is read off the XML, not off the type name** (see
      "decisions"): which point names the `<Texture>` block carries decides
      between `DrawArea`, `DrawHResize`, `DrawVResize`, `DrawFullResize` and the
      sprite sheet of a `StatusIconTemplate`
- [x] **One level of indirection.** 261 of the reference package's 1089 rows
      carry no texture at all and only name other templates — 146 of them status
      bars. Following the first named template that draws leaves 40 without a
      picture, and the row says which tag it came through
- [x] `App/TemplateEditor.cs` — a "Preview" group with the picture over the
      shared checkerboard, the natural size, how it is drawn, and the whole-number
      zoom for the small ones. `Show` takes the `RenderContext` now, so the
      preview goes through the texture cache the window already filled
- [x] `FieldControls.Checkerboard` — moved out of `TextureView`, which is where
      it was; both panels draw a sprite over it now
- [x] Tests: `TemplatePreviewTests.cs` (12), `RealPackageTests` +1 (every
      template of the real package planned and drawn: 947 of 1089 come out with
      a picture), `AppSettingsTests` extended. Counter-checked by breaking four
      rules on purpose — each fired

## The community window, and two rules of the drawing layer (2026-08-04)

The window that started it: `community` came out with three text areas 112 px
wide and stray boxes beside them, where DAoCEd and the game show three
full-width panels. Two independent faults, both in the port's own
reconstruction rather than in the format.

- [x] **`GrowWidth`/`GrowHeight` add what the WINDOW gained; they do not stretch
      to the window edge.** The port had `w = max(w, growW - pos.X)` — the
      original's reading — which turned a 583 x 95 text area into 593 x 347 and
      laid the three panels on top of one another. DAoCEd settles it:
      `ControlNode.getAlignedBounds` handles centring and the two offsets and
      **does not look at the grow flags at all**, so at the declared size a
      growing control keeps its declared size. Counter-checked against the
      package: all 102 grow elements declare a size on the axis they grow on,
      none relies on being stretched
- [x] **A named sub-template is drawn by its own shape**
      (`NineSlice.ShapeOf` / `DrawTemplate`). A `TextAreaTemplate` names its
      background by name, and that name may lead to any of the four shapes;
      drawing it with `DrawArea` regardless asks for one slice as large as the
      whole control. Skia clamps a source rectangle to the bitmap and shrinks
      the destination with it — which is exactly where the 112 px came from.
      The shape rule is the one `TemplatePreview` already used, moved into
      `NineSlice` so a preview and a window cannot disagree
- [x] The same fault sat on `ListBoxDef` and on the vertical slider. 29 of the
      107 windows changed, `train` and `merchant` most visibly: their list
      boxes have a background now instead of a washed-out stretch
- [x] Tests: `ElementRendererTests` +4 (two rewritten to pin the new grow rule,
      two new for the shape dispatch)

## Which files the game actually reads (2026-08-04)

- [x] **`Core/Inspection/IncludeChain.cs`** — the client starts at `uimain.xml`
      and follows the `<Include>` list, and DAoCEd builds its whole window list
      the same way (`RootNode` + `IncludeNode.loadChildren`). A file nobody
      names is a window this editor shows and the game never loads
- [x] **Loading still takes every root-level XML file** (SKILL §4). The chain
      reaches 47 of the reference package's 105 files; taking it as the loader's
      rule would hide 58 of them, `community_window.xml` and `training_window.xml`
      among them. The difference is **reported, not enforced**
- [x] The window list marks an unreachable row "not included", with the reason
      on the tooltip; the inspection report gained a section for it
- [x] Tests: `InspectionReportTests` +4 (the chain is followed through, survives
      a cycle, and a package without a `uimain.xml` reports nothing)

## The right mouse button (2026-08-04) — DAoCEd's `fillPreviewPopup`

- [x] **`App/ElementMenu.cs`** — drawing order as a submenu, position 0,
      show/hide, cut/copy/duplicate/paste, delete, add control, add comment and
      the settings. On the preview and on the element list; the HTML original
      has no context menu at all
- [x] `ElementTreeView` moves its selection on a **right** press too. Avalonia's
      `ListBox` selects on the left button only, so the menu would have acted on
      whatever was picked last — and delete is on that menu
- [x] The clipboard moved to `PropertyEditor.Clipboard`, so the menu and the
      property toolbar share one (copy in one place, paste in the other)

## Test values (2026-08-04) — DAoCEd's `AdapterEditDialog`

- [x] **`Core/Reference/TestValues.cs`** plus `ReferenceData.With` — what an
      adapter reports while the preview draws. A **copy** of the tables, never a
      mutation: `ReferenceData.Default` is shared by every render context there
      is, and a value typed for one preview must not reach the report running
      beside it
- [x] `RenderContext.Reference` is settable, so a new table takes effect on the
      next redraw and nothing has to be told about it
- [x] **`App/TestValueDialog.cs`** — the 511 adapters with what each reports,
      the filter box the rest of the app uses (DAoCEd's five categories are the
      file the value came out of in its own `data/adapters/` and are not in the
      reference data), value and maximum, "back to normal" and "clear all". It
      stays open and redraws on every change: a bar is judged by watching it
- [x] Tests: `TestValuesTests.cs` (7), one of them a pixel test that a bar fills
      to 25 % and to 100 % on command

## The texture editor (2026-08-04) — DAoCEd's Textureeditor

- [x] **`Core/Editing/TextureCoordinates.cs`** — which pieces of a texture a
      template names and how large each is. The points are **read off the XML**
      (anything with an `<X>` and a `<Y>` under the `<Texture>` block), so a
      type nobody has seen yet is editable too, and each rectangle's size comes
      from the shape — a nine-field template cuts its corners at
      LeftWidth x TopHeight and its middle at MiddleWidth x MiddleHeight
- [x] **`App/TextureCoordinateDialog.cs`** — the texture at 1x to 8x, every
      frame drawn on it, the picked one dragged with the mouse or nudged with
      the arrow keys, X and Y as numbers beside it. **Cancel puts the values
      back itself**. It predates the undo stack, and it stays: a dialog that
      offers Cancel should answer for its own values rather than leave the user
      to press Ctrl+Z afterwards
- [x] Hit testing is done against the model, not against the frames: the nine
      fields of a small template sit on top of one another, and whichever one
      Avalonia would hand the click to is not the one the list is showing
- [x] A "Texture editor…" button on the template pane, disabled when the
      template points into no texture of its own
- [x] Tests: `TextureCoordinatesTests.cs` (7)

## Textures are editable (2026-08-04) — DAoCEd's Ressourcen pane

- [x] **`TextureCatalog.Edit`** — rename a texture and repoint its file. **A
      rename carries its references**: every `<TextureName>` in the package
      follows, and the count is said. DAoCEd renames the declaration alone, and
      every template that named it then draws nothing
- [x] **`TextureCatalog.Delete`** — the declaration goes, the references stay on
      purpose (an undeclared name is a finding the report already makes, and
      rewriting a hundred elements is a change nobody asked for), and how many
      now dangle is the answer
- [x] `TextureCatalog.NodeOf` tells a `<Texture>` **declaration** from the
      `<Texture>` **block** inside a template: same tag, different thing — the
      block carries a `<TextureName>`, not a `<Name>`
- [x] **`App/TextureFileDialog.cs`** — name and file on one page with a real
      file picker behind the "…", the path turned back into a package-relative
      one. It replaces the two `PromptDialog`s the "+ Texture…" button used, and
      a "Change… / Delete" toolbar on the texture pane opens the same dialog
- [x] Tests: `TextureCatalogTests` +5

## The last eight items of the list (2026-08-04, session 10)

Everything that stood under "Open" is done. Eight features, and the two that
mattered most turned out to be one:

- [x] **`Core/Diagnostics/Log.cs` + `App/LogDialog.cs`** — DAoCEd's
      `ShowLogAction`. Every place that logs was a silent `catch` before: a
      broken XML file, a texture whose bytes will not decode, a TTF Skia
      refuses. The status line only ever carried the last of them. Bounded at
      2000 entries with the number dropped kept, thread-safe because the
      inspection report writes it from its own thread, and the window follows
      the sink live
- [x] **`Core/Ingest/GameFolder.cs`** — the game installation, DAoCEd's
      `GameDir`. **Indexed, not loaded**: a DAoC installation is gigabytes, and
      reading it into `Package.Files` would both cost that much memory and make
      every one of those files part of the package for `PackageWriter`. Only
      the paths are kept, the bytes are read on demand, and the package's own
      file always wins — the order the client uses. That was the condition for
      having the setting at all, and it is now in the settings dialog
- [x] **`Core/Editing/ResourceImport.cs`** — the other half. `TextureCatalog.Create`
      binds a name to a path; this puts the file there. DAoCEd's two warnings
      are kept (the client reads BMP/DDS/TGA; edges that are not powers of two)
      and stay warnings. A path with `../` in it is refused outright
- [x] **`Core/Editing/FileCatalog.cs` + `App/FileView.cs`** — a "Files" pane
      over every file in the package, not only the declared textures. The two
      lists differ in both directions and each difference is a finding
- [x] **`Core/Editing/FontCatalog.cs` + `App/FontView.cs`/`FontDialog.cs`** —
      `CreateFontAction`, done as the format needs it rather than as DAoCEd
      does it (see below). `<Height>` is the line height and the panel shows
      the font size beside it, because that is the field of this format most
      often read wrong (SKILL §4)
- [x] **`App/PreviewWindow.cs` + `App/WindowStack.cs`** — `PreviewAction` with
      its `WindowStack` and `CloseAllAction`. The screen at 1:1, several windows
      at once, dragged where the player would drag them. The arrangement is the
      session's and never touches the XML: a `<WindowTemplate>` declares no
      screen position, the client remembers where the player put it
- [x] **`TabEditor.MoveMember`** — the one item that was blocked on layout.
      A "→" button opening the picker costs one glyph of width where the
      drop-down needed a hundred
- [x] **`Core/Localization/`** — English primary, German second. 582 strings

**Why DAoCEd's font tool was not copied.** Its `FontGeneratorDialog` picks a
system font, a style and a size; its `FontGenerator` then renders the
characters into a bitmap and writes the result to a file called `test.jpg` in
the working directory. A hard-coded name, a format the client does not read, no
route into the package: an unfinished experiment. What the format wants is a
`<TTFFont>` declaration, and `ResourceImport` is what puts the TTF itself in.

**The localisation, and why the English string is the key.** `T("Open folder…")`
looks that sentence up and hands back the German when the catalogue has it, the
sentence itself when it does not. So there is no `en.json` to keep in step,
a missing translation degrades to English rather than to
`MainWindow.OpenFolder.Label` on a button, and the code still reads as the
sentence it shows. `InvariantGlobalization` had to come off — under it
`CurrentUICulture` is always invariant and "use the system's language" could
never find German — which arms the decimal separator trap (SKILL §5b).
**Numbers therefore stay invariant in both languages**: every number in this
editor is a number in the XML, and a field that showed "10,5" and wrote 10
would be that trap with a translation layer over it.

**Two faults the screenshots caught, and unit tests could not have.**
The toolbar was a `StackPanel`: with five more buttons it no longer fit 1180 px
and simply clipped — Settings, Test values, Preview and the log were gone at the
default width. It is a `WrapPanel` now, like the stage bar below it. And the
list count under the filter box still said "107 windows" in a German interface,
because the noun was passed as a bare word with no space in it and the
extraction pass keys on prose.

**A finding in the reference package, straight out of the new file pane.**
`ui-files/custom` carries a `.git` directory, and all of it is in
`Package.Files` — so a ZIP export ships the repository. Reported under "Still
open" rather than fixed: which files belong to a package is the loader's rule.

**Verified.** 417/417 tests (72 new), build clean with 0 warnings, smoke test
unchanged at **107 windows / 3114 elements / 0 exceptions / 0 unknown types**.
Driven against `ui-files/custom` in German with `ui-files/atlantis` as the game
folder, and screenshotted: the font pane shows `TokaFontRegular11` at 11 px line
height / 8.5 px font size with its 26 uses; the **texture pane draws
`atlantis/emoticons.tga` with all 66 slices framed**, which before this session
said "could not be loaded"; the file pane shows a 256 × 256 TGA with the warning
that no `<Texture>` declaration points at it. Clicking is still impossible on
this machine (XTEST is ignored under XWayland), so the panes were reached
through the command line — `--font=` and `--file=` were added for exactly the
reason `--template=` exists.

## A third language, and the dependency tree (2026-08-06, session 12)

The two items that stood under "Still open". Both were about a list that had
grown past the shape it was kept in.

- [x] **The catalogue is split per area.** `Localization/de.json` was one file
      of 43 KB and 607 strings, which is workable for one translation and would
      not have been for the fifth: a translator cannot see where they are, a
      review cannot be split, and two people cannot work at once. It is
      `Localization/de/*.json` now, one file per pane of the interface, all of
      them read and merged by `Strings.Read`. Nothing in the code knows the
      names: adding an area is adding a file, adding a language is adding a
      folder, and the build takes them with `Localization\de\*.json`
      | file | strings | size |
      |------|---------|------|
      | `main.json` | 204 | 13.8 KB |
      | `properties.json` | 197 | 10.1 KB |
      | `catalogs.json` | 124 | 10.8 KB |
      | `report.json` | 36 | 5.4 KB |
      | `settings.json` | 27 | 3.9 KB |
      | `common.json` | 21 | 0.6 KB |
- [x] **Fourteen translations that were never shown.** The split had to assign
      every key to a file, which meant asking the sources which `T()` call each
      one belongs to, and fourteen keys answered nothing. They had been scraped
      into the catalogue in their *escaped source* form: `"…\n"` stored as a
      backslash and an n, where the code hands `T()` a line break. Those keys
      can never be hit, so the sentences were shown in English while the file
      said they were translated. Key and value are both unescaped now, and a
      test refuses the form outright. This is the one failure English-as-the-key
      cannot make visible: the fallback *is* the English text
- [x] **`PackageLoader.DefaultSkippedFolders`** plus
      `AppSettings.SkipFolders` and a row in the settings dialog. The reference
      package's `picker/node_modules` was read in whole: **7,135 files** of it,
      against 3,012 that are the package. They were in the file pane, in
      `FileResolver`'s last resort and in every ZIP export
- [x] **Why it is a setting and not a rule.** `IsPackageFile` can be a rule
      because it asks a question about the format: nothing the client reads is
      dot-prefixed. "node_modules" is not that: it is the name one ecosystem
      gives its dependency store, and a loader that knows such names has stopped
      describing the format and started keeping a list. So the list is kept
      where a list belongs: visible in the settings, editable, defaulted to the
      one folder that actually cost 929 MB, and reported in the log with the
      names it really struck. The alternative weighed against it (loading only
      the file types the client reads) would have solved this one case by making
      the file pane blind to everything else a package legitimately carries
- [x] Localisation: 2 new strings, German included (609 across the six files)
- [x] Tests: `PackageLoaderTests` +3 (the folder rule on both ways in, empty
      means load everything, a *file* called `node_modules` is still a file),
      `RealPackageTests` +1, `StringsTests` +2 (every string in exactly one
      area; no key carries an escape the code never asks for)

**Measured on the reference package.** 10,439 files on disk, 3,012 loaded, and
the log says why for the other two batches separately, because the reasons are
different in kind: "292 files below dot-prefixed folders were skipped; they are
not part of the package." and "7,135 files below node_modules were left out; the
list is in the settings under "Folders to leave out"." The smoke test draws the
same 107 windows and 3,114 elements as before, 0 exceptions.

**Driven and looked at** (SKILL §5b). The German interface comes up whole out of
the six files, and the settings dialog shows the new row with `node_modules` in
it, below "Ask before deleting", nothing clipped. The dialog cannot be reached
by clicking on this machine (XTEST is ignored under XWayland), so it was opened
by a scratch harness outside the repository that references the App project and
shows `SettingsDialog` over the real main window; nothing in the repository was
changed for it.

## Undo, and what a package folder contains (2026-08-06, session 11)

The two items that stood under "Still open". The second turned out to be the
larger one, and the smaller one had a bigger effect than its description.

- [x] **`PackageLoader.IsPackageFile`** — a dot-prefixed path segment is not
      part of the package, on both ways in (folder and ZIP). `ui-files/custom`
      carries a 90 MB `.git`, and every one of its files was in
      `Package.Files`: a ZIP export shipped the repository, and the last resort
      of `FileResolver.Find` (match on the bare file name) could answer an
      unresolvable texture with a blob out of `.git/objects`. **258 of 10,405
      keys** go, and no `<File>` of the reference package names a dot-prefixed
      path. `..` falls under the same rule, so a ZIP cannot reach outside itself
- [x] **`Core/Editing/UndoStack.cs`** — undo and redo over the whole package,
      Ctrl+Z / Ctrl+Y plus two toolbar buttons. **Snapshots of the documents an
      action touched, not inverse operations**: forty inverses over
      `ElementEditor`, `PackageEditor`, the catalogs and `TabEditor` is forty
      chances to restore something that looks right and is not, and the next
      save writes it to disk. The text of a document either parses back to the
      same tree or the round trip is broken for saving too — which is already
      tested byte-exact against all 105 files
- [x] **What an action touched is observed, not declared.** A document raises
      `XObject.Changing` for its whole subtree, so no editing action can slip
      past the recorder — the failure mode of the alternative is one missed call
      site and undo silently skipping that action. Only raw bytes have to be
      named (`Capture`), because a `byte[]` in a dictionary raises nothing
- [x] **`PackageLoader.Reindex`** — the windows, templates, textures and fonts
      derived from `Package.Docs` again, the same code a fresh load runs. It has
      to keep the insertion order of `Docs`: with duplicate template names the
      one read last wins (SKILL §4)
- [x] **`MainWindow.Step`** — the price of the design, paid in one place. A
      restored document is a new tree, so every `WindowDef` and every `XElement`
      the interface holds is stale; the repair is the one a fresh load does,
      and the entries are found again by name. The render context stays: its
      caches are keyed by file path and font name, and rebuilding them would
      decode every texture again for nothing
- [x] `ResourceImport.KeyFor` — a caller has to know which key an import will
      write before it writes it
- [x] Localisation: 25 new strings, German included (607 in `de.json`)
- [x] Tests: `UndoStackTests` (19), `PackageLoaderTests` +11, `RealPackageTests`
      +2 — one of them the promise undo rests on: every one of the reference
      package's 105 documents survives the snapshot round trip byte for byte,
      and the re-derived package matches a fresh load

**Counter-checked by breaking two rules on purpose.** With `IsPackageFile`
always true, 9 of 9 tests fired. With the documents unwatched, 14 of 17 fired —
the three that did not are the ones that name their file by hand, as they
should. The first counter-check also caught a **fault in a test**: the
real-package check asked `IsPackageFile` to find the strays, so disabling the
rule made it blind. It asks the keys directly now (SKILL §5b).

**One fault the tests caught that the design had wrong.** A step folds in the
documents that were not there when it began — and it first recorded their
"before" as *the state they are in now*, which by then is the created file. Undo
then restored the new window instead of removing it. Written as absent outright
now.

**Driven and looked at**, because two faults of this kind have passed every unit
test before (SKILL §5b). A temporary startup hook nudged an element by 60 × 60,
clicked Undo and then Redo, and the four screenshots read: loaded (both buttons
dark, "Save changes" dark), edited (Undo alive, "Save changes" alive), undone
(Undo dark, Redo alive, "Save changes" dark again), redone (Undo alive, Redo
dark, "Save changes" alive). The preview shows the element moved out of the
window frame and then exactly back. The hook was **removed again afterwards**.
Clicking is still impossible on this machine (XTEST is ignored under XWayland).

**A finding, reported and not fixed.** `ui-files/custom` also carries a
`picker/` folder: **7,405 files, 929 MB, 7,310 of them `node_modules`**, against
274 MB of actual package. The dot rule takes only its dot-files. Skipping
`node_modules` by name would mean the loader guessing at one ecosystem's
conventions, which is a different decision from "hidden means somebody else's
metadata" — see "Still open".

## A template shows itself in the picker (2026-08-04)

- [x] **`PickerDialog.ForTemplates`** — the row under the cursor drawn through
      `TemplatePreview`, which is what the template pane draws through, so a
      template cannot look like one thing there and another here. `none` gets a
      sentence of its own, because it is a real answer in this format

## Fixed along the way

- [x] **`PackageWriter` rewrote every line ending on Windows.** `XNode.ToString`
      leaves `NewLineHandling` at `Replace`, whose `NewLineChars` default to
      `Environment.NewLine` — so the preserved breaks were rewritten to the
      local ending and an LF package saved on Windows came back CRLF throughout.
      Ten CI tests red on `40849f9`, all green on Linux. `PackageWriter.Body`
      writes through an `XmlWriter` with `NewLineHandling.None` now
- [x] The **test helper** `XmlEditTests.Flat` had the same fault, so the new
      `Append` cases would have failed on Windows as well
- [x] `XmlEdit.Lay` takes the line break from the document (`LastBreak`) instead
      of writing `"\n"`. Defensive rather than a live fault — the parser folds
      CRLF to LF (XML §2.11), so a parsed tree only ever holds LF






## Open (in the recommended order)

- [x] ~~Properties and element window should be scaleabl atm it has a fixes width.
      Also the templates has no preview~~ — **done 2026-08-03**, see the section
      above.
- [x] ~~Choose a template has no Preview~~ — **done 2026-08-04**
      (`PickerDialog.ForTemplates`).
- [x] ~~Richtklick for Settings or add controls would be good~~ — **done
      2026-08-04** (`App/ElementMenu.cs`), on the preview and on the element list.
- [x] ~~Test Value Editor that values can be changed to have different values
      for testing health and other bars~~ — **done 2026-08-04**
      (`Core/Reference/TestValues.cs`, `App/TestValueDialog.cs`).
- [x] ~~Texture Editor like daoced~~ — **done 2026-08-04**
      (`Core/Editing/TextureCoordinates.cs`, `App/TextureCoordinateDialog.cs`).
- [x] ~~Ressources Choose File like daoced~~ — **done 2026-08-04**
      (`App/TextureFileDialog.cs`), plus rename and delete on the texture pane.
- [x] ~~Community Window looks not the same as in daoced~~ — **done 2026-08-04.**
      Two faults, both in this port: `GrowWidth`/`GrowHeight` stretched to the
      window edge instead of adding what the window gained, and a named
      background template was always drawn as one slice. See the section above.
- [x] ~~Base.xml is not in daoced but in our tool, do we need it?~~ —
      **answered 2026-08-04: no.** Nothing includes it, in this package or in
      the game's default UI, so the client never loads it and DAoCEd never lists
      it. The game default's own copy reads `<Name>NAME GOES HERE</Name>`: it is
      the skeleton file for writing a window by hand, and this package's copy is
      that skeleton with a name filled in. It stays in the list because loading
      is by root depth and not by the include chain (SKILL §4), and the row now
      says "not included".
- [x] ~~Train.xml is not in daoced but in our tool, do we need it?~~ —
      **answered 2026-08-04: yes, and DAoCEd does have it.** `uimain.xml` names
      it (line 16), in this package and in the game default alike, so the client
      loads it — and the file itself carries DAoCEd's own edit tag
      (`<!-- @@ Editiert mit dem DAoC User Interface Editor v1.80 -->`), which
      means DAoCEd wrote it. The window list marks it as included.


Everything below is DAoCEd, not the HTML original — the HTML port is complete.

- [x] ~~Localisation: English primary, German as a selectable second language.
      Collect the user-visible strings while doing it~~ — **done 2026-08-04
      (10).** 582 strings, `Core/Localization/`.
- [x] ~~Moving an assignment from one tab to another takes a remove and an add.
      A drop-down on the row was built and taken out again: three controls plus
      a picker do not fit the width of the pane (see the log of 2026-08-01 (6))~~
      — **done 2026-08-04 (10)**: a "→" button opening the picker, which costs
      one glyph of width instead of a drop-down's hundred.
- [x] ~~**Copy a texture file into the package** and **load from the game
      folder** (`ClientLoadAction`)~~ — **done 2026-08-04 (10).**
      `Core/Ingest/GameFolder.cs` indexes the installation without it becoming
      part of the package; `Core/Editing/ResourceImport.cs` copies a file in.
      The settings dialog has the game directory now, because it finally does
      something.
- [x] ~~**Log window** (`ShowLogAction`)~~ — **done 2026-08-04 (10)**,
      `Core/Diagnostics/Log.cs` plus `App/LogDialog.cs`.
- [x] ~~**Resource browser / import** (`ImportFileAction`)~~ — **done
      2026-08-04 (10)**: a "Files" pane over every file in the package, plus
      import, replace and export.
- [x] ~~Full-screen preview (`PreviewAction`), several windows at once
      (`WindowStack`, `CloseAllAction`)~~ — **done 2026-08-04 (10)**,
      `App/PreviewWindow.cs` and `App/WindowStack.cs`.
- [x] ~~Adapter test values (`AdapterEditDialog`)~~ — **done 2026-08-04.**
- [x] ~~Visual texture-coordinate editors (`*TextureDialog`)~~ — **done
      2026-08-04.**
- [x] ~~`CreateFontAction` (create a TTF)~~ — **done 2026-08-04 (10)** as the
      format needs it: `Core/Editing/FontCatalog.cs` plus a "Fonts" pane. See
      the log for why DAoCEd's own version was not copied.
- [x] ~~Tests of their own for `NineSlice` (`drawHResize`/`drawVResize`) and
      `TextureCache`~~ — **done 2026-08-04 (10)**, `NineSliceTests.cs` (9) and
      `TextureCacheTests.cs` (12).

**With that every item on this list is done.** What is left is in "Open
questions" below.

## Still open

From session 20:

- [ ] Combo boxes show no sample value.
- [ ] The second column of the `key_config` list is not drawn.
- [x] The quickbars in the game view (`Render/ClientBars.cs`).
- [ ] The transparency the client gives its windows is not simulated.
- [ ] `<WindowId>MiniInfo` growing with its content is not confirmed in the game.
- [ ] `WindowEvents` sends Bonuses, Realm and Relic to the info window. That is
      read from the event descriptions, not confirmed in the game.
- [ ] Not driven in the app: Ctrl+S up to the written file (the test screen has
      no folder dialog) and real full screen under a window manager.

- [x] ~~**Does `<EndAligned>` right-align anything?**~~ — **answered 2026-08-07
      (15): no**, not in the Def. Both end-aligned labels of `summary.xml` draw
      their text starting at `Position.X`, where aligning inside `<Width>` would
      put them 4 px and 3.4 px further right. The flag in the `<Alignment>`
      block is untouched. Worth a second look if a screenshot of
      `stats_attributes`, `custom6_window` or `custom15_window` (9–11 uses each)
      ever contradicts it.

The two items below were closed on 2026-08-06 (session 12); they are kept here
ticked so the reasoning stays findable.

- [x] ~~The long explanatory notes in the property and template editors are
      translated, but a **third language** would need the catalogue split per
      area~~ — **done 2026-08-06 (12)**: `Localization/de/*.json`, six files by
      pane, merged on load. The split also turned up 14 keys that were stored
      in their escaped source form and could never be hit.
- [x] ~~**A `node_modules` tree inside a package folder is loaded and
      exported**~~ — **done 2026-08-06 (12)** as the first of the two
      alternatives: `AppSettings.SkipFolders`, defaulted to `node_modules`,
      edited in the settings and reported in the log. Kept a preference rather
      than a rule in the loader, because a list of ecosystems' folder names is
      not a statement about the DAoC format the way the dot rule is.
- [x] ~~**No undo**~~ — **done 2026-08-06 (11)**, `Core/Editing/UndoStack.cs`.
- [x] ~~**`.git` in a package folder is loaded and exported**~~ — **done
      2026-08-06 (11)**, `PackageLoader.IsPackageFile`.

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
  **done:** `tools/DaocUiForge.SmokeTest` (in the solution) plus
  `RealPackageTests.cs` in the test run.
- ~~**`ui-files/atlantis` is still not loaded along.** `emoticons` refers to
  `atlantis/emoticons.tga` and therefore counts as unloadable — correct per
  SKILL §4, but the folder is right there. This is exactly the case for
  `ClientLoadAction`, and it is why the settings dialog has no game directory
  yet (see "decisions").~~ — **done 2026-08-04 (10).**
  `Core/Ingest/GameFolder.cs` indexes the installation so those elements draw,
  and the settings dialog has the game directory. Indexed, never loaded: a DAoC
  installation is gigabytes, and anything in `Package.Files` would be shipped by
  a ZIP export (SKILL §5c). `RealPackageTests.TheGameFolderMakesTheAtlantisTexturesDraw`
  holds it.
- ~~**Settings written by hand are not validated beyond "can it be read".** A
  colour that does not parse falls back, a backdrop path that leads nowhere is
  said in the status line and ignored, an unknown key is dropped. A `Zoom` of
  9000 is clamped to the slider when it is applied but kept in the file. Good
  enough while the dialog is the only writer; worth a thought if the file ever
  becomes something people edit.~~ — **done 2026-09-08**,
  `AppSettings.Validate`: ranges, colours, the language and the skip list are
  repaired on load and every repair is logged. Paths deliberately stay
  unchecked — a drive that is not mounted is not a value that cannot be read,
  and clearing the setting would lose what the user typed over a condition that
  mends itself.
- ~~**Cosmetics in the future report:** `none` and undeclared names end up in
  `MissingTextures`~~ — **settled 2026-07-31.** `none` is filtered; the undeclared
  names stay, because they are a real finding (see "decisions").
- ~~In the `ElementRenderer` the hit area of elements **without** `<Width>` is the
  measured text width (`ContentW`). For multi-line or subsequently changed text it
  could be off — worth watching now that the preview control makes selection
  visible.~~ — **looked at 2026-09-08.** The width is right: `TextDrawer` returns
  the widest of the lines, so a multi-line label is as wide as its longest one.
  The **height** was wrong, and not in the place the note pointed at: a label
  without `<Height>` got `px + 3` whatever its text said, so a two-line label
  had a box one line tall. `ContentH` is not the fix — it is read for the box
  but no drawing branch ever leaves the height at zero, so it never applied.
  The fallback in `ElementRenderer.Text.Label` now adds a line advance per
  further line. Single-line labels are unchanged to the pixel, which is why all
  469 earlier tests stayed green and the smoke test still reads 107 windows,
  3114 elements, 0 exceptions.
- ~~**The property editor has no undo.**~~ — **settled 2026-08-06 (11):**
  `Core/Editing/UndoStack.cs` covers every editor at once, because it records
  the documents an action touched rather than the action. Every change still
  goes straight onto the XML tree, as in the original; what is new is that the
  tree can be put back. Delete and "apply XML" still ask first, which is worth
  keeping: an undo is a second chance, not a licence to skip the question.
- **Two paths through the new panes are unproven by click.** Everything else was
  driven and looked at (see the log of 2026-07-31 (3)), but a **frame on the
  texture preview** and a **window button in "used in N windows"** cannot be
  clicked on this machine. The first calls `GoToTemplate`, which the command line
  exercises; the second calls `GoToWindow`, which nothing else does. Also
  unproven: an edit in the template editor really lighting up "Save changes…"
  (the `Core` half of it is tested).
- **The two create dialogs have not been clicked either.** `PromptDialog` is new
  UI and nothing has ever opened it: there is still no way to click on this
  machine, and this session confirmed that **keyboard** XTEST is ignored as well
  (three `Tab` presses through `python-xlib` moved no focus ring). What is
  proven: both buttons are in the toolbar and enabled with a package loaded
  (screenshot), and everything behind them is tested down to the bytes of the
  file — including against the real package. What is not: that the picker opens
  the prompt, that the prompt's live check greys OK out, and that the pane
  switch after a create lands on the new entry. To do by hand: create a
  template, check that "Save changes…" comes alive, save, and diff the file.
- ~~**The template editor has no undo either**~~ — **settled 2026-08-06 (11)**
  by the same stack, and this is the case that most wanted it: deleting a
  template makes every element that used it draw nothing, across the whole
  package. Ctrl+Z takes the declaration back and the whole package with it,
  because the step holds the file's text rather than a list of what to put
  back.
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
- ~~**The namespace is still `DaocUiWerkstatt`** while the repository is called
  `daoc-ui-forge` and the window title reads "DAoC UI Forge". Renaming the
  namespace, the assemblies and the project files is mechanical but touches every
  file~~ — **done 2026-08-06 (13)**, see the session log.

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
  The undo stack does not soften this: it is forgotten with the package
  (`UndoStack.Watch`), so a discarded change really is gone.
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
- **The writer must not touch the file's line breaks** (`PackageWriter.Body`).
  `XNode.ToString(SaveOptions.DisableFormatting)` looked like the right call and
  was not: LINQ-to-XML builds its writer settings from the save options and
  never touches `NewLineHandling`, which stays at `Replace` with `NewLineChars`
  defaulted to `Environment.NewLine`. Since the loader keeps every line break of
  the file as a text node, all of them were being rewritten to the local ending
  — an LF package saved on Windows came back with CRLF in all 105 files, which
  is precisely what this class exists to prevent. Serialisation goes through an
  `XmlWriter` with `NewLineHandling.None` now, so the source bytes remain the
  only thing that decides a line ending. **The same trap sits in test helpers**,
  and it hides the same way: it passes on Linux for the reason it fails on
  Windows, so ten red CI tests were the first anyone heard of it.
- **A created element is laid out to match its file** (`XmlEdit.Append`). Until
  now the port only ever created **leaves** (`Ensure` writes a value into one),
  and a leaf has nothing to indent. A template brings `<Name>` and a `<Size>`
  with an `<X>` and a `<Y>` inside it, and a freshly built `XElement` tree has
  no whitespace at all — so without this it lands as one long line in a file
  where everything else is indented. The step is **read off the document**
  (`IndentUnitOf`), because the reference package has files on four spaces and
  files on tabs, and a created element that indents differently puts a style
  change into the diff on top of the real one. A node that already carries
  whitespace — one copied out of the document — is left exactly as it is.
- **Blank lines between entries are spacing, not a level.** The flip side of the
  above, and it only showed against the real package: the text node in front of
  a top-level element carries the empty lines a file keeps between its entries
  (`"\n\n\n    "` in `assets.xml`). Laying children out from that whole string
  put two empty lines in front of every field of the new template. The children
  are laid out from what stands **behind the last line break**, while the
  placement keeps the full text node — so the new entry inherits the file's
  spacing and its fields do not.
- **The name check for a create asks the table the answer comes out of.** The
  original refuses a duplicate with `if(byName[nm])`, keyed exactly, and then
  writes `byNameLc[nm.toLowerCase()]` as well — the table every lookup falls
  back to. Creating "Button_Bag" beside an existing "button_bag" therefore
  passes its check and takes the old template's place, and every element
  referring to the name silently draws the new empty one. `#mAsset` has the
  identical shape with `textures`/`texturesLc`. Both `NameTaken` here are
  case-insensitive, which is what the lookups are.
- **The type of a new template is checked, although the picker cannot produce a
  bad one.** The loader collects everything ending in "Template" except
  `<WindowTemplate>` (SKILL §4): a type outside that rule is written into the
  file happily and is simply not there after the next load, and
  `<WindowTemplate>` would come back as a phantom window. The original cannot
  reach either case, because it only offers types the package already has —
  `TemplateCatalog.Create` is callable, so it refuses them.
- **A new texture is bound, not imported.** `Create` writes the
  `<Texture><Name><File>` declaration, exactly as the original does; the file
  itself still has to be in the package. Whether it is gets **said**
  (`FileInPackage`) but not enforced — a texture may legitimately point into the
  Atlantis game folder (SKILL §4), and a binding may be written before the file
  is copied in. Importing the file is a desktop function of its own and is under
  "open".
- **The path suggested for a new texture comes from the package.** The original
  offers a fixed `custom/Assets/Textures/`, which is right for the package it
  was written against and wrong for the next one. The suggestion here is the
  folder the package's other textures are in.
- **`PromptDialog` checks while you type.** A browser `prompt()` can only take
  the answer and complain afterwards, which is how the original finds out that a
  name is taken — after the dialog has closed and the answer is gone. Saying it
  under the field and holding OK back costs the same code and asks once.
- **Both create buttons are in the toolbar, not behind a "More" menu.** The
  original puts `#mAsset` in one because its toolbar was full. Two entries do
  not earn a menu; it would be more clicks than it saves.
- **An assignment follows its tab.** DAoCEd's `TabEditor` writes the two fields
  of a list entry back and leaves `<TabControl>` alone, so renumbering or
  deleting a tab leaves assignments naming an id no tab has. That does not mean
  "always visible": `WindowRenderer.HiddenByTab` hides an element whose tab ids
  exclude the active tab, and the missing tab can never be active, so the
  element is gone from every tab of the window with nothing on screen saying
  why. `TabEditor.SetId` carries the assignments along and `RemoveTab` removes
  them; the elements themselves are untouched and simply become visible again.
  A test pins both directions, the second by leaving the assignment in place
  and watching the element disappear.
- **A new tab gets an id no other tab has.** DAoCEd numbers it `getSize() + 1`,
  which hands out an id that is already taken as soon as a tab in the middle has
  been deleted: tabs 1, 2, 3, delete 2, and the next one is a second 3. Every
  assignment on either of them is then ambiguous. `TabEditor.NextId` takes one
  past the highest id in use.
- **The order of the tabs in the file is left alone.** DAoCEd sorts its list by
  tab id whenever the editor is applied. The tab row is drawn in document order
  here (`ElementRenderer.Tabs`), so sorting would silently rearrange the row of
  a package that deliberately puts tab 3 first, and would rewrite lines nobody
  asked about. A new tab goes behind the last one, which is where it belongs in
  the row.
- **The assignments are grouped under their tab, and a group is built when it is
  opened.** A window can carry a lot of them: 193 in `training_window` of the
  reference package. A flat list would be the longest thing in the panel and
  would be rebuilt on every structural change; grouped, a closed tab costs one
  header. The tab the preview is showing (`RenderContext.ActiveTab`) starts
  open, so the panel is about what is on screen.
- **A created window is announced, and never in `uimain.xml`.** The client
  reads its windows through an include chain, so a file nobody includes is a
  window the editor shows and the game never loads — and nothing on screen says
  why. `PackageEditor.IncludeHost` prefers `assets.xml`, which is what DAoCEd
  names, and falls back to whichever root file carries the fullest include list.
  `uimain.xml` is excluded although the chain starts there: the patch overwrites
  it (SKILL §4), so an entry written there lasts until the next patch and no
  longer. **A deviation on the failure case:** with no include list at all
  DAoCEd logs a warning and throws the whole window away, which loses work over
  a package layout it did not expect. Here the window is created and the missing
  announcement is said in the status line.
- **A window file goes beside the package's other XML.** The loader takes only
  the smallest path depth (SKILL §4), so a file one level down would be created,
  written, and simply not there after the next load. The folder therefore comes
  from the documents the package already has, and the path keeps the spelling a
  sibling uses — `Files` is keyed lower-case, and writing `ui/` where the disk
  says `UI/` bites on a case-sensitive file system.
- **A new window's fields are DAoCEd's, read out of the class file.**
  `WindowtemplateNode(name, w, h)` sets the buttons off, the offsets and the
  resize limits to 0, `TitleWidth` to the width and `TitleHeight` to 16 — and
  the order they are written in is the one its own files show
  (`custom0_window.xml` of the reference package puts `BottomRight` before
  `BottomLeft`, while `loadChildren` names them the other way round; reading
  order says nothing about writing order). The defaults 184 × 100 are its
  `SetupPage`'s.
- **`StaticFileImageDef` draws the run-time stand-in and invents no size.**
  Nothing in the package says what it holds: DAoCEd's node carries
  `<CanvasName>` and nothing else, there is no template and no texture name. So
  it gets the same answer the item and spell icons get — hatching over the size
  the element declares. A default size would be a size the game does not use,
  and the element is reachable in the list either way. Its schema is left as
  DAoCEd has it, without `<Width>`/`<Height>`: the client most likely sizes it
  from the image file, and offering tags the client ignores is worse than not
  offering them.
- **The settings hold only what does something.** DAoCEd's dialog has four tabs,
  and half of "Saving" describes how it rewrites a file — indentation, tabs
  against spaces, blank lines between elements, the encoding. This port does not
  rewrite files: an untouched one comes back byte for byte, the indentation step
  is read off the document (`XmlEdit.IndentUnitOf`) and the encoding off the
  bytes (`PackageLoader.XmlEncodingOf`). Offering those four as knobs would
  promise a reformatting that deliberately does not happen. Its `PreviewSize`
  goes the same way — DAoCEd draws into a fixed game screen, while here a window
  is drawn at its own size and the stage is the viewport. The **tag line** stays,
  because a file this editor *creates* is a real case now.
- **No game directory in the settings yet.** It is the one DAoCEd setting that
  would be useful and is not honourable today: making it mean something is
  `ClientLoadAction` — the game folder's files have to reach `FileResolver`
  without becoming part of the package on export. A setting that does nothing is
  worse than no setting, so it arrives with the feature.
- **The settings live under the user's application data**, not beside the
  executable the way DAoCEd's `settings.ini` does. An installed program has no
  business writing into its own folder, and an AppImage cannot. A file that is
  missing, damaged or written by a later version gives the defaults rather than
  an error: settings are a convenience, and refusing to start over one is out of
  proportion. The damaged file is left where it is so it can be looked at.
- **The dialog saves at once, the stage bar saves on close.** What was typed in
  a dialog is an answer and belongs on disk immediately; the five view switches
  and the zoom are the state of a session and are written when the window
  closes. The consequence is that a crash loses the view state and keeps
  everything else, which is the right way round.
- **Turning the delete warning off does not turn the unsaved-changes guard off.**
  DAoCEd's setting is "Warn before deleting nodes", and every `Confirm` in this
  port is a deletion — so they all go through `ConfirmDeleteAsync`.
  `ConfirmDiscardAsync` stays on `AskAsync`: that one is about work already
  done, and the undo stack does not survive the package being closed.
- **The stage colour is a checkbox plus a colour, not an empty field.** "No
  colour" means the preview's own gradient, and a field showing the fallback
  would claim a colour was set. The colour rows carry no opacity box either
  (`FieldControls.ColorRow` gained an `alpha` switch): the stage is opaque and
  the selection marker's opacity is fixed, so a box there could not change
  anything.
- **The report shows the text instead of downloading it.** The original writes
  `pruefbericht.txt` and puts a summary in a toast, because a browser had nowhere
  else to put a long text. Having to open a download to learn what is wrong with
  the package in front of you is a detour; the text is on screen, selectable, and
  can still be saved.
- **A template preview reads its shape off the XML, not off the type name.**
  There are around forty template types and no list of them anywhere (SKILL §4),
  which is why the loader collects them generically in the first place — a table
  keyed by type would be right for this package and wrong for the next. Which
  point names the `<Texture>` block carries says the same thing and says it for
  types nobody has seen yet: `MiddleMiddle` means nine fields, `Left`+`Right`
  means the horizontal three, `Top`+`Bottom` the vertical three, a bare
  `TextureStart` with `MaxLevels` a sprite sheet, anything else one slice. Those
  are exactly the tags `NineSlice` reads, so the preview and the window cannot
  come apart. Measured against the reference package the split is clean: no type
  lands in two shapes.
- **The preview follows one level of indirection and says so.** 261 of the
  1089 rows carry no texture at all and only name other templates — 146 of them
  `StatusBarTemplate`s naming a pair of horizontal bars, the rest list boxes,
  tabs, combo boxes and scrollbars naming a background or a button. Drawing the
  first named template that does draw leaves 40 rows without a picture instead
  of 261. It stops at one level on purpose: a chain would need the composition
  rules of the drawing layer, and those belong to the element that assembles the
  parts, not to a thumbnail. The row names the tag it came through, because a
  status bar showing its foreground bar would otherwise be mistaken for the
  template itself.
- **A sprite sheet previews its full level, not level 0.** Level 0 is the empty
  one on most of these, and `ChooseLevel` shows the full one without sample data
  — so this is what the window shows too.
- **The preview magnifies in whole-number steps, inside a 240 x 120 box.** Most
  templates are small (a status bar is 100 x 3), and a picture at its own size
  says nothing. The bound is the shape of the pane rather than a square, or a
  bar three pixels high would never grow. Nearest neighbour, so the enlargement
  adds no pixel the texture does not have, and the row says the natural size and
  the factor.
- **The pane widths are remembered but are not in the settings dialog.** They
  are set by dragging, which is where they belong; a number field for them would
  be a second way to do the same thing. They are read back when the window
  closes rather than watched — a `GridSplitter` writes straight into the column
  and only the width it is left at matters — and clamped on the way in, because
  the file can be edited by hand.
- **`GrowWidth`/`GrowHeight` add what the window gained; they do not stretch to
  its edge.** The port had the original's reading, `w = max(w, growW - pos.X)`,
  and it is wrong in a way that only shows on a window with several growing
  controls: it made the three text areas of `community` 593 x 347 instead of
  583 x 95 and laid them on top of one another. **DAoCEd settles it** —
  `ControlNode.getAlignedBounds(cwidth, cheight, parent)` handles
  `CenterHorizontally`, `CenterVertically`, `OffsetRight` and `OffsetBottom` and
  never looks at the grow flags, so a growing control at the declared window
  size is exactly as large as it says. The package agrees: **all 102 grow
  elements declare a size on the axis they grow on**, so nothing relies on being
  stretched. Without a declared size on that axis nothing is added — the
  template decides, as it does without the flag.
- **A template named by another template is drawn by its own shape**
  (`NineSlice.ShapeOf` / `DrawTemplate`). A `TextAreaTemplate` names its
  background by name, a `ListBoxTemplate` too, a slider names a vertical one —
  and the caller cannot know which of the four shapes that name leads to.
  Guessing `DrawArea` asks for one slice as large as the whole control, and
  **Skia clamps a source rectangle to the bitmap and shrinks the destination
  with it**: a 593 x 347 background came out 112 x 20. The shape rule was
  already written for the template preview; it moved into `NineSlice` so the two
  cannot come apart.
- **The include chain is reported, not enforced.** The client reads its files
  through `<Include>` from `uimain.xml`, and DAoCEd builds its whole window list
  that way — which is why it lists 47 of this package's 105 files and this
  editor lists all of them. Loading stays on the root-depth rule (SKILL §4): the
  patch overwrites `uimain.xml`, so a package's copy is a snapshot of whichever
  patch it was made under, and the 58 files it leaves out are still edited and
  still shipped. `Core/Inspection/IncludeChain.cs` says which they are, the list
  marks them "not included", and the report has a section for it. A package with
  no `uimain.xml` reports nothing rather than everything: shipping only the
  changed files is normal.
- **A test value is a copy of the reference tables, never a mutation.**
  `ReferenceData.Default` is shared by every render context there is, so writing
  into it would put a value typed for one preview into the inspection report
  running beside it. `TestValues.Apply` returns a derived `ReferenceData` and
  `RenderContext.Reference` is settable; every reader asks the context at draw
  time, so a new table takes effect on the next redraw.
- **The test value dialog has a filter box, not DAoCEd's five categories.** Its
  "All / Player / Group / Pet / Misc" is the file the value came out of in
  `daoced/data/adapters/` and is not in the reference data at all; a filter box
  does the same job for any question rather than for the five that were thought
  of, and it is what the rest of this app uses.
- **The points of a texture editor are read off the XML.** Anything with an
  `<X>` and a `<Y>` under the `<Texture>` block is a point into the texture,
  whatever it is called — the same rule as `ShapeOf` and for the same reason
  (around forty template types, no list of them anywhere). The **size** of each
  rectangle comes from the shape, field by field, because that is where the
  drawing layer gets it: a frame at one size over all nine fields would be a
  picture of something the game never draws.
- **The texture editor's Cancel puts the values back itself.** Every edit in
  this port goes straight onto the XML tree and there is no undo stack, so a
  dialog that offers Cancel has to note what it found and restore it.
- **Hit testing in the texture editor runs against the model, not the frames.**
  The nine fields of a small template sit on top of one another, and whichever
  frame Avalonia would hand the click to is not necessarily the one the list is
  showing. The picked one is asked first, so a frame already chosen stays
  draggable under another.
- **Renaming a texture carries its references.** Every `<TextureName>` in the
  package follows and the count is said. DAoCEd renames the declaration alone,
  which leaves every template that named it drawing nothing — the same shape as
  its template rename (SKILL §5). **Deleting one deliberately does not**: an
  element naming an undeclared texture is a finding the report already makes,
  while rewriting a hundred elements to name nothing is a change nobody asked
  for and one no undo can take back. How many now dangle is said instead.
- **A `<Texture>` declaration and a template's `<Texture>` block share a tag and
  are different things.** The declaration carries a `<Name>`, the block a
  `<TextureName>`. `TextureCatalog.NodeOf` tells them apart by that; confusing
  them would delete a template's insides.
- **The clipboard lives on `PropertyEditor` and there is one of it.** The
  context menu offers the same three actions as the property toolbar, and a
  second clipboard beside it would be a trap: copy in one place, paste in the
  other, and the wrong element arrives.
- **The context menu is built fresh on every right click.** Half its entries
  depend on what is under the pointer — Show against Hide, Paste against nothing
  in the clipboard — and a stale menu is worse than no menu. `ElementTreeView`
  moves its selection on a right press as well, because Avalonia's `ListBox`
  does not and delete is on that menu.
- **A texture is bound through a file picker now, not a typed path.** The
  original asks with `prompt()` because a browser cannot look at the disk; on
  the desktop it can, and a path typed from memory is the one way to bind a name
  to a file that is not there. The chosen path is made relative to the package
  folder, because that is what the XML holds. Whether the file is really in the
  package stays **said and not enforced** — a texture may point into the game
  folder (SKILL §4).
- **A dot-prefixed path segment is not a package file** (2026-08-06,
  `PackageLoader.IsPackageFile`, SKILL §4). The rule is the loader's, so it
  holds on both ways in — a folder and a ZIP — and everything downstream
  inherits it: an export writes what the package holds, and `FileResolver.Find`
  falls back to the bare file name across every key there is. The alternative,
  a named list of `.git`/`.svn`/`.hg`, is a list to keep up; "hidden means
  somebody else's metadata" is a convention the format never contradicts. No
  `<File>` of the reference package names a dot-prefixed path. `..` falls under
  the same rule, which is how a ZIP is kept from reaching outside itself
  (`ResourceImport` already refuses it), while a bare `.` passes, being only a
  redundant spelling of the same folder.
- **Undo keeps the text of the documents an action touched, not an inverse of
  the action** (2026-08-06, `Core/Editing/UndoStack.cs`). The command pattern
  would be some forty inverses spread over `ElementEditor`, `PackageEditor`,
  the three catalogs and `TabEditor`, and each of them a chance to restore
  something that looks right and is not — which the next save then writes to
  disk. A snapshot cannot be subtly wrong: the text either parses back into the
  same tree or the round trip is broken for saving as well, and that is tested
  byte-exact against all 105 files of the reference package. **What an action
  touched is observed rather than declared**, through `XObject.Changing`, so no
  editing action can slip past unrecorded; only raw bytes have to be named,
  because a `byte[]` in a dictionary raises no event. **The price is accepted
  deliberately**: a restored document is a new tree, so the interface rebuilds
  its selection the way it does after a load (`MainWindow.Step`). A coarser
  refresh is worth an undo that cannot leave a half-restored package behind.
- **The undo stack is forgotten with the package** (`UndoStack.Watch`). It is a
  session's worth of steps over one package, not a history of the editor, and
  the guard against losing unsaved changes therefore still means what it says.

---

## Session log (newest first)

### 2026-12-28 (23) - reload, a new logo, the display name

**Reload** in the toolbar reads the package last opened from the disk again and
comes back to the same window. Unsaved changes are asked about first.

**Logo** redrawn in the style of the TokaZerk emblem, same file names.

**The program shows itself as "TokaZerk DAoC UI Forge"**: window titles, assembly
title, `vpk --packTitle`. Repository, namespaces, file names, package id and the
settings folder stay `DaocUiForge` / `daoc-ui-forge`, or installed versions would
no longer find their updates and settings.

**Releases**: `release.yml` puts the version into the names of setup, portable ZIP
and AppImage. The feed only names the `.nupkg` files. The self-update of the
AppImage was tried from 1.0.0 to 1.0.1; it keeps the file name it had.

### 2026-12-28 (22) - 7z, far less memory, updates and releases

**7z packages** open like a ZIP (`PackageLoader.LoadFromArchive`, SharpCompress
0.50.12). The content decides which of the two it is.

**Memory.** Files stay on disk (`PackageFiles`): a folder is read in place, an
archive is unpacked into `~/.cache/daoc-ui-forge` (Windows: the temp folder).
The cache goes when another package is opened or the program ends, and leftovers
of a crash go at the next start. mxn-ui in the smoke test: 447 MB after loading
before, about 70 MB now. Unpacking its 7z needs about 600 MB for a moment, half
of it the archive's 256 MB dictionary being doubled.

**Drawing every window** took 3.2 GB (BT-DAoC) and over 7.8 GB (mxn-ui), because
Skia copied each mutable texture on every draw call. One `SetImmutable()`: below
130 MB now, the images are identical.

**Updates**: a bar reports a new version. The AppImage replaces itself when the
program closes, Windows opens the release page. **Releases** are started by hand
(`.github/workflows/release.yml`), `v1.2.3-beta1` becomes a pre-release.
The setting "Report beta versions too" decides whether betas count; as long as
nobody touched it, a beta reports betas and a release only releases.

**Found, not fixed:**
- The order of the files decides when a name fits several of them
  (`FileResolver.Find`, duplicate templates). mxn-ui draws 12 windows differently
  from a folder than from an archive; it did before this session too.
- `Adding_a_window_writes_a_file_and_one_include_line` fails on a package with
  CRLF line endings (BT-DAoC). The test splits at LF only.

### 2026-12-27 (21) - a logo, a property grid, clicking and dragging in F11

**Tooltips and combat text come from the client.** A stat shows total, base and
the buff in green or the debuff in red (the client writes "--8"), an effect icon
its spell with the time left. The combat window shows its own buffer, and the
simulation writes the client's lines into it.

**Dragging moves the window**, in the editor and in F11. Ctrl + drag or "Move
elements" moves the element. A click selects; in F11 the properties open beside
the window (`PreviewWindow.Edit.cs`). The pane is a grid with lines like DAoCEd's.

**Logo**: `Assets/logo.svg/.png/.ico`. The `Window` style sets it for every
window, `ApplicationIcon` for the exe, `vpk --icon` for setup and AppImage. A
bare Xvfb shows no `_NET_WM_ICON`: Avalonia only uses atoms that exist, and
without a window manager they do not.

**custom18 (pulsing spells) was measured in the client.** A list without a font
counts 12 px per line, so `<LinePadding>-12` puts all rows on one place and the
newest entry of `conc_list` covers the rest. Its icons take the list's own
`<IconSize>` (32 px). A chant is the last entry ("Pulse: Clear..", from the
OpenDAoC source); it was not sung in the client.

**The picker crashed on a value its list does not know** (`FirstOrDefault` on the
`Choice` struct leaves `Value` null). `ToggleMount` was such a value: DAoCEd's
event table lacks 202 events of the client, which `events.json` now has, without a
description. An unknown value is offered as the first row. The property groups
start folded.

**Undo in a text field** takes back a whole visit to the field (`UndoStack.Close` with a run,
`FieldControls.Typing`). The undo of the text box itself is off, it recorded undone letters as new
edits. In the game view Ctrl+Z works inside the pane too, and the selection stays.

**The page arrows of the quickbars** turn 10 pages, right forward, left back, and go round at both
ends, as measured in the test client. A page belongs to the session; "Default layout" goes back to 1.

**`/bonuses`, `/realm` and `/relic`** print into the one info window, each over the last, and never
close it; texts taken from the test client (`infos` in `demo.json`). Buttons and chat both do it.

**Crafting Journal of the package.** The client shows all pages of a custom window until a tab is
clicked. Two opaque images assigned to a tab that does not exist cover them until then and are gone
after the first click. Checked in the client; the change is in `ui-files/custom` only.

**Undo after saving** left the file unmarked although the disk had the other state, so it could not
be saved. `UndoStack.Saved` now corrects the marks every step holds.

**Pickers.** Events stand under folding headings, the game commands first, each with a
description; the filter finds `/bonuses`. Beside the list stands the window the event opens.
A button can only trigger the fixed events of the client, no free slash command. The template
picker offers only the type a field can hold (`ChoiceList.TemplateTypesFor`), checked against
every template the real package uses. `ToggleBonuses` -> `realm_bonuses` is inferred.

**Character window in F11.** Opens on the attributes instead of the spells. The tooltip of an
attribute is the one of the Eden launcher, measured from a screenshot: item bonus with cap,
realm ability bonus, buffs. Resistances use the same frame, their lines on Eden were not seen.

**Game folder gone.** A stored game folder that no longer exists left `atlantis/emoticons.tga`
unloadable. The folder beside the package now stands in, the setting stays as it is.

**Windows, tooltips and menus compared pixel by pixel with the test client.** Fixed: tooltip
font, padding, 75 % frame and position; centred labels only in resized windows; labels cut at
`<Width>` by whole letters; pale sample colours only in the editor; combo menus and the window
buttons fade with the window; transparencies of every panel; no close button on the menu bar;
the map picture is 512 px and not the 516 of `<Dimensions>`; choosing a map region turns
"Follow" off. The quickbar keys can be changed ("swap N" exchanges two bars).
Left alone: whether a small icon falls on an odd or even pixel depends on the window position
in the client. Custom windows with tabs open without an active tab in the test client, so all
pages overlap until the first click (`custom14`); not seen on Eden. The value tooltips and the
fourth bar belong to the Eden launcher and could not be compared.

**The fourth quickbar in F11.** Off at the start as on Eden. The check box in the bar, the key 4 and
the "4" of the options window show it, and `AppSettings.ShowFourthQuickbar` keeps the choice. The
switches 1 to 3 work the same way. It starts 50 px below the third, which
matches a screenshot of Eden, and stays where the player drags it.

### 2026-12-27 (20) - measured against the running client, and the game view

**The drawing layer.** Measured in the client on the local OpenDAoC server:
glyphs advance by whole pixels (`floor + 1`), text has no shadow, a label's
`<Height>` does not clip, text areas wrap, list rows and button captions follow
the client's own line height, a check box keeps its text offset inside `<Font>`,
scrollbars and close/move/resize buttons come from their templates, and windows
do not grow to their content. After that, check boxes, labels, titles, buttons,
lists and chrome of the compared windows match the game.

**The include chain** starts from the client's own `ui/uimain.xml` too, which
removed false "not included" marks.

**The game view** replaces the former full-screen preview. `WindowEvents` knows
which event opens which window, so the buttons of the package work.

**It starts with the windows a player has open.** `ScreenLayout` holds one
arrangement as the reference (`Reference/layout.ini`, a character's `[Panels]`
block) and moves it from 2560x1440 to the Full HD screen of the view: windows at
a side keep their distance to it, the group in the middle stays together, chats
are scaled. The user decided against reading the client's files at run time.

**Editing in the preview**: move, resize, snap, nudge, clipboard, duplicate,
delete, double click to follow a button, zoom with the wheel. Selection and tab
survive an undo.

**Found by driving the app**: after duplicate and paste the frame stayed on the
original while the property pane showed the copy (`ElementTreeView.Fill`
reported a pick), and Esc in the delete question went to the preview behind it.

**The golden outline around the preview is gone.** It came with the grid from the
HTML original and lay on the border of the window, which looked brown instead of
the grey the package has.

**The game backdrop is a scene from the game.** The sky and grass gradient of
the HTML original shone through the translucent windows and turned them brown.
`src/DaocUiForge.App/Assets/` holds three screenshots without the interface
(Midgard snow, Albion hills, Hibernia meadows; 1920x1080, taken on the local
test server). The list beside "Game backdrop" and the one in the bar of the
game view choose among them, the player's own picture from the settings and no
picture, which is a grey gradient. `AppSettings.Backdrop` keeps the choice; a
newly set own picture is taken at once.

**The "+" buttons moved to the lists they add to.** Window, template, texture,
font and file each sit beside the count of their own tab instead of all five in
the toolbar. Going back to the windows tab now also restores its count, which
kept the number of the list shown before.

**Two windows of the package look wrong in the game too**: `custom14_window`
(crafting) and `custom12_window` (target resists) open with no active tab, so the
contents of all tabs overlap until one is clicked. The editor shows the first tab.

Three tests in `RealPackageTests` depended on the former package and now state
their rule without fixed window contents.

**What the client adds at run time.** `Reference/client.json` (read by
`ClientData`) holds what no XML of the package says: the fixed places of keeps,
towers and gates on the four war map pages, the choices of the drop-down lists,
the maps of the three realms, ticked check boxes and tooltip texts. The game view
uses it for tooltips, open menus, the zone picture of the map and the realm
buttons of the war map. The inventory page is built from `oldstyle/pperdoll.bmp`
(`Render/Inventory.cs`), because no XML describes it.

**Sample data is one character.** `Reference/demo.json` replaces the values that
contradicted each other. Texts that repeat a value name its adapter
(`{stats_name}`), so a test value changes every place it is shown.

**Eden's fourth quickbar** (`Render/FourthQuickbar.cs`): the options window grows
by 52 px. The three switches give way to four, each with a list for its key, and
"Shift paging". Places measured in a screenshot of the running client, checked by
pixel comparison. The list entries beyond the four shown are not known.

**Buttons without an event** (`WindowEvents.Buttons`): Commands, Options and Title
on the attributes page and Mini on the group page are known by control id only.

**Shift + mouse moves a window from anywhere**, also where a click would open
another one (`floatrealmexp`).

**The editor has a Material look in the TokaZerk colours**: neutral greys, teal
accent, gold for what stands out. All colours are in `App/Palette.cs`, control
styles in `App/Theme.axaml`, symbols in `App/Icons.axaml` (Material Design Icons,
Apache 2.0). The status text has a bar of its own at the bottom.

**Windows and controls are one column**, as in DAoCEd: the window list on top, the
controls of the selected window below. The right column holds only the inspector.

**Icons come from the game's sheets** (`Render/GameIcon.cs`): `icons/spl_*`,
`cbt_*`, `wpn_*`, `itm_*`, `skl_*`, looked up in the package and then in the game
folder, with a placeholder when neither has them. `Reference/demo.json` names them
per list row (`#code|text`) and per adapter (`icons`). Spells, styles, abilities,
concentration and group effects were compared with the running client.

**`train` and `quest` are leftovers.** The client opens `training_window` and
`new_quest_journal` (`WindowEvents.ReplacedBy`); the window list marks both.

**The chat in the game view works** (`App/PreviewWindow.Chat.cs`): typing,
channels, emoticons, context menus, chat windows, colours, transparency.
The log has the alpha of the open tab, the rest of the window keeps that of its first
tab (`RenderOptions.ChatWindowAlpha`, measured in game on 2026-12-31).

**The stand-in colours are grey** (`Placeholders.Neutral`), the brown ones came
from the HTML original.

**Quickbars and spell effects** (`Render/ClientBars.cs`): the client draws them
without XML, the bars on `oldstyle/hbar_horz.bmp`. Slot 1 is at 33,9 of the bar's
place in the ini, the next ones 34 px apart; effects are 32 px apart. A raised stat
is `9CFF85`, a lowered one red. Eden's fourth bar is not drawn: its place is not in
the ini. For the symbols left of the bar no source file was found, so they are
drawn from the measured pixels. Which icon a spell has is in `spells.csv` (column
Icon), whose number then leads into `icons.csv`; the spell's own id does not.

**The game view plays** (`Reference/Simulation.cs`, `App/PreviewWindow.Values.cs`):
45 seconds of running, fighting and resting, over and over. It goes over the sample
values and below the test values, and redraws only windows that name a changed
adapter. `SpellEffect=15,5` stands at 373,0 on 1920 px; other values and widths were
not measured.

**The properties pane folds away** (F4, `AppSettings.ShowInspector`), its groups by
a click on the title.

**Open:** not compared with the game are the contents of the quest journal, the
quiver, siege ammunition, the hookpoint store, group buffs, the mount window and
the icons of the pet window. At chat font size 18 the rows are one pixel further
apart than in the game (25 instead of 24). The core tests are not part of
`DaocUiForge.slnx`: build `external/daoc-ui-forge-core/tests/DaocUiForge.Core.Tests`
itself before `dotnet test --no-build`, or old tests run.


### 2026-09-08 (19) — the leftovers under "open questions"

No new format question. The feature lists have been empty since session 10, so
this session went through what was still standing under "open questions" and
"known limits".

**Three documents carried rules that later measurement had replaced.** Found by
building the knowledge graph over the repository, which put the superseded
statement and the one that replaced it in the same neighbourhood.
`docs/ARCHITEKTUR-original.md` §3.4 and `src/DaocUiForge.Core/Render/README.md`
still read `<TTFFont><Height>` as the line height (replaced 2026-08-07 by "the
font size in pixels"), §3.3 still had `GrowWidth`/`GrowHeight` as "the element
fills the window" (replaced 2026-08-04), and `docs/ARCHITEKTUR.md` §7 still
listed "no undo" as a limit (`UndoStack` since 2026-08-06). The two in
`ARCHITEKTUR-original.md` are marked as superseded rather than rewritten: that
file says of itself that it is kept unchanged as the record of how the format
was worked out, and the correction belongs beside the original reading, not in
place of it. The `Render/README.md` line describes this port and is simply
corrected. `ui-files/atlantis` was still listed as not loaded, with the settings
dialog having no game directory "yet"; both have existed since 2026-08-04.

**Settings are repaired on load, not only read.** `AppSettings.Validate` puts
every value back into the range it is read in — zoom and the two pane widths,
the two colours (back to the default and to the gradient respectively), a
language this build does not carry, and the skip list, which loses its blank and
duplicate entries. Every repair goes into the log. Before this a `Zoom` of 9000
was clamped where it reached the slider and written back as 9000, so the file
kept a value nothing would ever use, and a colour the dialog could not parse sat
there looking valid. The ranges are constants on `AppSettings` now, because the
clamp existed twice already: `MainWindow` reads them, and the zoom slider's XAML
mirrors them with a comment saying so.

**Paths are deliberately not validated**, and that is recorded rather than left
to be rediscovered: a folder that is not there is not the same as a value that
cannot be read. An installation moves, a drive is not mounted yet, and clearing
the setting would lose what the user typed over a condition that mends itself.
They are checked where they are used, which is also the only place that can say
anything useful about them.

**A two-line label had a box one line tall.** The note under "open questions"
suspected the *width* of elements without `<Width>`, and the width is right:
`TextDrawer` returns the widest of the lines. The height was wrong, and not
through `ContentH` either — `ElementRenderer` reads `ContentH` for the box, but
every drawing branch gives the height a fallback of its own, so that path is
never taken. The fallback in `ElementRenderer.Text.Label` was `px + 3`
regardless of the text. It now adds a line advance for every line after the
first, which is what a content-sized box was in the original (nothing wraps,
`white-space:pre`, so the line count is the number of breaks plus one). The
first line keeps `px + 3` exactly: it was measured against the game, and only
the lines after it were ever missing.

That last point is why the change is safe to make at this stage. Single-line
labels come out to the pixel as before, so the 469 existing tests stayed green
untouched, and the smoke test against `ui-files/custom` still reads **107
windows, 3114 elements, 0 exceptions, 0 unknown element types**, with the same
44 growing and 48 overflowing windows as the session before.

11 new tests, **480/480 green**: the three settings cases that repair, the three
that must not (a value in range, a null stage colour, a path that leads
nowhere), the language and the skip list, that `Load` repairs the file it read,
and for the renderer that a label without `<Height>` is as tall as its lines,
that a single-line one keeps `px + 3`, and that a declared `<Height>` still
wins over the line count.

Code signing was left out on request; it stays in `docs/RELEASE.md` as "later".

### 2026-08-07 (18) — the guild list had no column header

**What was asked.** "The community window does not show the merit points. Only
name and member are there." And then, with
`ui-files/screenshots-ingame/community_daocd.png` put beside it: "the entry
window is not correct".

**The first half was not a fault.** The app was standing on the **Alliance**
tab, which the file gives a name, a member count, the list, the buttons and the
motd — 17 elements, which is exactly what the app's own status line said. Merit
Points live on the **Guild** tab (ControlId 1216/1217) and come out there
correctly, together with Bounty and Realm Points. Noted along the way: the
Alliance tab assigns four ControlIds that no element carries (1302, 1303, 1306,
1307), identically in the stock `atlantis` and `isles` files — an original
quirk, not damage to this package, and the app already labels them "kein
Element".

**The second half was two faults, both in the list box.** Found by
disassembling `ControlListboxdef`, `ListboxtemplateNode` and `Listboxheader`
(CFR, in scratch) against the DAoCEd screenshot.

- [x] **`ListBoxHeaderTemplate` names its texture `<Texture><Name>`**, where
      every other template type names it `<Texture><TextureName>`. DAoCEd's
      `ListboxheadertemplateNode.loadTexture` reads
      `new StringProperty(e, "Name")` and is the only one of its ten node
      classes that does. Counted across the reference package: 111
      `<Texture><Name>` blocks, 103 of them the top-level texture registry and
      the remaining 8 exactly these header templates. All seven column headers
      of the guild list therefore drew as hatched "texture missing" cells.
      `NineSlice.TextureNameOf` resolves both spellings in one place, and takes
      `<Name>` only inside a `<Texture>` block so it cannot collide with the
      `<Name>` that carries the template's own name one level up.
- [x] **A list box with a header draws its body below the band, not behind
      it.** `<HeaderHorizResizeTemplate>` is the switch — `ListboxtemplateNode`
      reads `HeaderHeight`, `HeaderBackgroundTemplate`, the `HeaderControl`s
      and the two row templates only inside that branch, and
      `hasSpecialStuff()` asks nothing else, so a `<HeaderHeight>` on its own
      changes nothing. `ControlListboxdef` then hands `drawFullAtHeight` the
      height `H − HeaderHeight` and the start `HeaderHeight`, and paints the
      band over the top from `HeaderBackgroundTemplate` (falling back to the
      body's own background). `AlternateRowName`/`SelectedRowName` are drawn
      with it.
- [x] **Where the columns sit horizontally, the format does not say.** It
      declares `HeaderLeftOffset` and `HeaderRightOffset` and DAoCEd reads
      neither: its `paint` puts header *i* at the hard-coded `10 + 50 * i`,
      which is why seven columns end halfway across the list in its preview.
      The client sizes them from the run-time table (the
      `HeaderHorizResizeTemplate` is the handle to drag them by), so a preview
      has to choose — here they are spread evenly between the two offsets the
      format does declare. The caption is a sample like any other; DAoCEd's own
      answer is the literal word "Test" for every column, and the template
      name's tail says more for nothing.
- [x] Tests: `ElementRendererTests` +3 (the header band, its counter-check with
      the switch removed, and the two texture spellings),
      `RealPackageTests` +1 (every column header of the real `listbox_guild`
      resolves to a declared texture). 469/469 green, smoke test unchanged at
      107 windows / 3114 elements / 0 exceptions / 4 missing textures.

**Seen in the running app**, not only in a PNG: the header row with its seven
icons, the body below the band and the row stripes are on screen in a freshly
packed AppImage on the Guild tab of `community`.

**And that took the packaging trap of `docs/RELEASE.md` with it.** The AppImage
in `Releases/` had been packed at 12:40 from a `publish/` folder last filled at
11:35 — before either `Core` edit — so it looked rebuilt and contained none of
the change. `vpk pack` packs `publish/`, and `dotnet build` never writes there:
**always `dotnet publish -o publish` first.** `vpk pack -o <DIR>` packs
somewhere else entirely, which is the way to build a test AppImage without
emptying `Releases/` or raising `<Version>` to get past "there is a release in
channel linux which is equal or greater".

### 2026-08-07 (17) — a `TabsDef` lands at twice its `<Position>`

**What was asked.** "In the community window, News tab, the REFRESH button is
wrong in UI Forge. In the game it is right", pointing at
`ui-files/screenshots-ingame/community_ingame.png`.

**What the measurement said.** The button was never wrong. The screenshot is a
uniform 0.915 downscale of the 605 x 410 window (frame at 28..582 x 8..382), and
with that taken out the button sits at (517,25)–(586,42) in both — its declared
`<Position>` and `<Width>70</Width>` exactly. What differed was the **tab
control**, which the port drew 15 rows too high, so its top-right corner and its
frame line ran straight through the button. That is what "the button is wrong"
looked like on screen.

**The rule.** The client lays the tab buttons and the control area out from the
control's own `<Position>` a second time, inside the box it has already put the
control in. `<Width>`/`<Height>` stay as declared; only the origin moves:

| | declared | drawn (game) |
|---|---|---|
| `community` tabs box | (4,15) 590 x 368 | (8,30)–(598,398) |

All four edges agree, and the tab content of that window then fits its frame the
way the author clearly meant it to — the first inset at `<Y>50</Y>` sits just
under the area's top edge (48.6), and the last text area ends at 395 against an
area bottom of 398. Under the declared position the content overflowed the frame
by 12 px at the bottom and left a 17 px gap at the top.

**Why it is not "centred in the client area".** That reading fits
`community` just as well by coincidence — (605−590)/2 = 7.5 and
18 + (410−18−368)/2 = 30 — and `training_window` breaks it. There the tabs box
is (3,70) 377 x 350 in a 390 x 536 window: centred it would be 102..452,
doubled 140..490. The tab content runs y 156..486 (the vertical slider `1299`,
`<Y>156</Y>` `<Height>330</Height>`), which fits the doubled box and hangs 34 px
out of the centred one. Doubled also puts the row clear of the header panel
(24..134); centred would drive it through the "Available / Needed / Remaining"
rows.

**DAoCEd does not do this.** `ControlNode.getAlignedBounds`, disassembled out of
`daoced.jar` (a throwaway class-file reader in scratch — the machine has a JRE
but no `javap`), reads `getX()`/`getY()` and then only
`isCenterHorizontally` / `isCenterVertically` / `isOffsetRight` /
`isOffsetBottom`. Nothing doubles. So DAoCEd's preview, the HTML original and
this port were all wrong together, and only the game could settle it — the same
shape as sessions (14) and (15).

**What changed.** `ElementRenderer.Render` moves a `TabsDef` by its position a
second time before alignment. Two tests:
`ElementRendererTests.ATabsDef_LandsAtTwiceItsPosition` (synthetic, checks the
bounds and the drawn origin) and
`RealPackageTests.TheTabRowOfCommunityLandsWhereTheGamePutsIt` (the measured
rectangle). 465/465 green.

**It closes session (16)'s open question.** The `Crafting` headline of
`custom14_window` did not belong further up: the label is at `<Y>11</Y>` and the
tabs box at `<Y>14</Y>`, so with the row at 28 they no longer overlap and
nothing needs moving. (What still sits on the first tab there is that window's
own `LabelDef` "Info" at `<Y>28</Y>` — a package matter, not a drawing one.)

### 2026-08-07 (15) — the font rule was inverted, and the game settled it

**What was asked.** "The summary window looks like this in the game but not in
the editor", with a screenshot. The user then saved it into the repository at
`ui-files/screenshots-ingame/summary_ingame.png` (gitignored with the rest of
`ui-files/`), which turned a description into a measurement.

**What matched already.** Everything geometric. The four status bars of
`summary` come out on the same rows the game draws them on, edge for edge:
black 21 / border 22 / fill 23–39 / border 40 for the blue target bar, and the
same agreement for the red, green and yellow ones. The element positions
(`Y = -21 / 0 / 24 / 36`) map straight onto the screenshot's 22 / 43 / 67 / 79.
So the geometry, the nine-slice shapes and the grow rules were not the problem —
which is what made the remaining difference worth chasing rather than shrugging
at.

**What did not.** The numbers. Every label was drawn about a quarter too small
and one to three pixels too high. The measurement, on `tokafontbold10`
(`<Height>10`, `TokaFontBold.ttf`, upem 1000, hhea ascender 1025, capHeight 698):

| | game | port (before) |
|---|---|---|
| digit rows, `<Height>10` | 7 | 5 |
| digit rows, `<Height>12` | 8 | 6 |
| `"100"` ink width at 10 | 18 px | — |
| label bands (image rows) | 27–34 / 50–56 / 68–74 / 80–86 | 25–30 / 49–53 / 67–71 / 79–83 |

7 rows is `698/1000 × 10` — the cap height at a **10 px** font. The port was
asking for `10 / 1.3 = 7.7 px`. And the top edge of those 7 rows sits at
`ceil(1025/1000 × 10) − 7 = 4` below the element's Y, which is a baseline one
whole ascender down, with the ascender **rounded up to whole pixels** the way
FreeType (`FT_PIX_CEIL`) and GDI (`tmAscent`) hand it back for an integer pixel
size. Both halves check out on all four labels and on both font sizes.

**Where the wrong rule came from, and why it survived so long.** The HTML
original set `font-size: Height / lineHeightEm` with `line-height: Height`,
because a browser can be given a font size and a line height but **never a
baseline** — that arrangement puts the line box where the game puts it and pays
for it with a font a quarter too small. It is an approximation forced by the
medium, and it was carried into this port as if it were a fact about the format
— written into SKILL §4, into `TtfMetrics`, into `FontProvider`, and into a
whole panel of the editor built to explain it. Nothing short of the running
game could have caught it: every internal reference agreed with itself.

**What changed.**
- [x] `FontProvider.SizePx` is `<Height>`; `FontProvider.LinePx` is
      `Height × lineHeightEm`. The two swapped places.
- [x] `TextDrawer` drops the half-leading. The baseline is
      `blockTop + i × line + ceil(-metrics.Ascent)`, in both `Draw` and
      `DrawRuns`.
- [x] `FontCatalog.FontEntry` gained `LinePx` beside `SizePx`, so the font pane
      still shows both numbers and still cannot disagree with what is drawn.
- [x] The editor's own wording, which was teaching the inverted rule in eleven
      places (the font pane's explanatory note, the font dialog's live check and
      its "= N px" line, the status-line messages, the row labels). German
      followed: 11 strings replaced across `catalogs.json` and `main.json`.
- [x] SKILL §4 "Fonts" rewritten with the measurement, and `TtfMetrics`'s
      class comment with it.

**Verified.** 459/459 (one new test). The new one is the strongest kind
available here: `RealPackageTests.TheLabelsOfSummaryLandWhereTheGamePutsThem`
renders `summary` from the real package and asserts the four white-text bands
are rows 15–22 / 38–44 / 56–62 / 68–74 — the screenshot's own numbers, shifted
by this window's origin. It is the one test in that file allowed to pin a
package's pixels, because the pixels come from the game and not from this port.
Two tests that pinned the old rule were rewritten
(`ElementRendererTests.TtfHeight_IsFontSize_NotLineHeight`,
`FontCatalogTests.SizePx_IsTheHeight_AndTheLineAdvanceFollowsFromTheTtf`).
Smoke test unchanged at **107 windows / 3114 elements / 0 exceptions / 0 unknown
types**, and `chat`, `merchant`, `stats_attributes` and `summary` were looked at
directly: text is larger everywhere and nothing overlaps or clips, which was the
risk of moving the line advance from 10 px to 13 px.

**And the second half: `<EndAligned>` does not align.** The same screenshot
answers it. Both of `summary.xml`'s end-aligned labels start their text at
`Position.X` — 14 in both cases, against 18 and 17.4 if `<Width>` were a box to
align inside — a margin far outside antialiasing noise, and confirmed on the
name label beside them, which has no flag and lands on 43 in both. So `<Width>`
is no more a layout box for a label than `<Height>` is (SKILL §4), and the
right-alignment came from the HTML original the same way the font division did.

- [x] `ElementRenderer.Label` no longer turns a Def-level `<EndAligned>` into a
      right alignment. **The flag inside the `<Alignment>` block stays** — that
      block is DAoCEd's own alignment editor and a different thing; no element
      of the reference package carries `EndAligned` there anyway (all 30 uses
      are Def-level: 21 `LabelDef`, 9 `ScalarLabelDef`).
- [x] `WindowRendererTests.EndAligned_DoesNotMoveTheTextInsideItsWidth` — the
      same label with and without the flag has to start on the same column.
      **Counter-checked** by putting the old branch back: the test fired.

With that the editor and the screenshot agree on both axes; the remaining
difference in `ui-files/screenshots-ingame/summary_vergleich.png` is the sample
values (69/80/81/75 against the game's four 100s).

### 2026-08-07 (14) — a real typo, and chrome no format spec covers

**What was asked.** The user compared their own custom package
(`ui-files/custom`, not tracked here — see SKILL §6) against two windows
running live in the game and sent screenshots: the group/stats panel's colour
bars, and the chat window's tab row and input line, both looking different in
the editor.

**The group panel: a real fault, and a bigger one than first found.** The
smoke test (`--` `ui-files/custom` `/tmp/preview` `stats_group`) reported
`nonefloating_healthbar_13` as a missing template — the same one 2026-07-29's
session had already logged as "'none' fused with a template name" on member
row 1. Grepping the file this time found it on **all seven** of the eight
member rows (0 alone was correct) — the typo had been copy-pasted down the
file, not written once. All seven are `<TemplateName>floating_healthbar_13</TemplateName>`
now, matching row 0 and the template that actually exists in `styles.xml`.
`group_member_graphic` (the portrait-frame template, used 8×, one per member
slot) is still missing from the package outright — nothing to fix on this end,
it does not exist anywhere to point at; the user would need to create it.

**The chat window: not a rendering bug, confirmed by decompiling the reference
tool itself.** `chat_window.xml`'s `<TabName>Main</TabName>` … list (five of
them; distinct from `<TabsDef>`, which *is* drawn — see `community_window`) had
no code touching it anywhere in this repository or in `daoc-ui-editor.html`.
Before assuming that meant "unimplemented gap", `daoced.jar` was decompiled
with the `cfr.jar` already bundled under
`daoced/packaging/downloads/` (into a scratch directory, deleted after
reading): `WindowtemplateNode.loadChildren` parses `<TabName>` into a
`StringProperty[]`, and every one of the three places that array is touched —
the property-editor rows, `writeXML` — is round-tripping, never painting.
`WindowPanel`, the actual preview canvas, never references it. The stock
client package (`ui-files/atlantis/chat_window.xml`) uses the identical
`<TabName>`-only shape, no `<TabsDef>` fallback either — so this is not a
custom-package oversight, and no XML anywhere, stock or custom, carries a pixel
spec for that row. **Neither DAoCEd nor its own HTML port has ever drawn this
tab row.** It is real, visible, client-native chrome with nothing in the format
to copy from.

**What was built anyway.** The user asked for it fixed rather than left as a
documented gap, so `Placeholders.NativeTabBar` draws a labelled approximation —
one dashed, semi-transparent box per `<TabName>`, sized to its text, in a 16 px
row at the window's top edge (16 because it matches this window's own other
single-line rows; not a format value, there is not one) — gated by
`RenderOptions.ShowNativeTabs`, on by default because unlike the title drag
zone (`ShowZones`, off by default) this chrome **is** visible in the game, so
hiding it by default would be the wrong side of the "don't invent pixels" rule
to land on. `WindowRenderer.Render` reads the `<TabName>` siblings directly
(they do not end in "Def", so they were never in `kids` to begin with) and
draws the row last, above the elements, the same order `DeclaredFrame` uses.

**Verified.** Three new `WindowRendererTests` cases (the row appears by
default, disappears with `ShowNativeTabs = false`, and stays untouched without
any `<TabName>` at all) plus the full suite: **458/458 green**. The smoke test
against `ui-files/custom`: missing templates dropped from 2 to 1 (only
`group_member_graphic` left), 0 exceptions, same 107 windows / 3114 elements as
every session since 2026-07-29. `stats_group.png` and `chat.png` looked at
directly — row 1's health bar now fills solid instead of showing the dashed
missing-template marker, and the tab row reads "Main | Broad | Guild | Group |
Chat" across the top of the chat window.

**Left open.** `group_member_graphic` needs the user to create it — a missing
template is not something to paint over. Whether the native tab row's actual
in-game position, height and the client's own resize behaviour match this
placeholder is unconfirmed beyond the user's screenshots; `NativeTabBarHeight`
is a guess in the same sense `TitleZone`'s styling always was.

### 2026-08-06 (13) — the namespace matches the repository

**What was asked.** Rename `DaocUiWerkstatt` to `DaocUiForge` throughout. The
repository has been `daoc-ui-forge` and the window title "DAoC UI Forge" since
before session (11); the code was the one place still carrying the project's
old German name, and it had been on the "open questions" list since the move to
English on 2026-07-30 for exactly the reason given there: mechanical, but it
touches every file, so it wanted its own pass rather than riding along with
something else.

**What moved.** Four project folders and their `.csproj` files
(`src/DaocUiForge.App`, `src/DaocUiForge.Core`, `tests/DaocUiForge.Tests`,
`tools/DaocUiForge.SmokeTest`), the `.sln`, every `namespace`/`using` in every
`.cs` and `.axaml` file, `RootNamespace`/`AssemblyName` in the four project
files, `app.manifest`'s `assemblyIdentity`, and the `Product`/`Authors` of
`Directory.Build.props` (which still said "DAoC UI Werkstatt", the one branding
string the sed pass for the identifier `DaocUiWerkstatt` could not catch on its
own). Done with `git mv` for the paths, so history follows the files, and a
plain substitution for the identifier itself: it never occurs as a false
positive anywhere in the tree, so there was nothing to hand-check in the
substitution's targets, only in what it might have missed.

**Three hardcoded resource-name strings would have silently broken
localisation and reference data.** `Strings.Read` and `StringsTests.Areas` build
the embedded-resource prefix as a string literal
(`"DaocUiWerkstatt.Core.Localization.{code}."`), and `ReferenceData.Load` does
the same for `Reference/*.json`. A manifest resource name is derived from the
project's `RootNamespace` at compile time, so renaming the namespace without
also touching these three literals would have built cleanly, run cleanly, and
silently found zero strings and zero reference tables, the failure the German
interface's own design (English text as the fallback) is built to hide. The sed
pass caught the identifier inside the string literals along with everything
else, but this is the one class of rename bug worth naming: **grep for the
literal spelling of a namespace being renamed, not just for `namespace`/`using`
occurrences of it**: reflection-based lookups do not show up in either.

**`FORTSCHRITT.md` itself was handled by hand, not by the sed pass**, and
deliberately: the file is a dated log, and most of its `DaocUiWerkstatt`
mentions are inside session entries from 2026-07-29/30 narrating what the
project was called *at that time*; rewriting those would misdate the rename by
a week. Only the current-state sections (the module table, "Where things
stand", the "Still open" bullet this session closes) were updated; the
session-log entries before this one were left exactly as they read.

**Verified, not assumed.** `dotnet build`: 0 warnings. `dotnet test`: 455/455,
unchanged. The smoke test against `ui-files/custom` through
`tools/DaocUiForge.SmokeTest`: 107 windows, 3114 elements, 0 exceptions, the
same numbers as before the rename, which is the point. A scratch harness
outside the repository (referencing the renamed `DaocUiForge.App.csproj`) ran
`PackageLoader` and `Strings.Use("de")` together and printed
`Language: de: 609 strings from 6 files.` and a correctly-translated string,
confirming the embedded resources resolve under the new assembly name and are
not the silent-failure case described above.

**Left alone on purpose.** `reference-original/` and
`docs/ARCHITEKTUR-original.md` describe the HTML predecessor, whose actual name
really was "DAoC UI Werkstatt"; renaming those would misdescribe history
rather than record it, the same reasoning that kept the old session-log entries
untouched. The Velopack `packId`/`mainExe` in `README.md` and `docs/RELEASE.md`
were renamed along with everything else: `UpdateService.RepoUrl` is still empty
(no feed configured, see its own comment), so there is no live update channel
whose continuity this could break.

**Green:** `dotnet build` 0 warnings, `dotnet test` 455/455 (unchanged; a pure
rename adds no tests). Nothing is open.

### 2026-08-06 (12) — a third language, and the dependency tree

**What was asked.** The two items under "Still open", both of them a list that
had outgrown the shape it was kept in.

**The catalogue is six files now.** `Localization/de.json` held 607 strings in
43 KB. That is workable for one translation and would not be for the fifth: a
translator cannot see where in the interface they are, a review cannot be split,
and two people cannot work on it at once. It is `Localization/de/*.json` now,
one file per pane (`main`, `properties`, `catalogs`, `report`, `settings`, plus
`common` for what more than one of them says), and `Strings.Read` merges every
`*.json` it finds beside the language code. **Nothing in the code knows those
names**: adding an area is adding a file, adding a language is adding a folder,
and the csproj takes them with a wildcard. The split was made by asking the
sources which `T()` call each key belongs to, not by hand, so it is a partition
rather than an opinion, and a test holds it to that: a key in two files is two
translations of one sentence, of which only the later one is ever shown.

**Fourteen translations that were never shown.** Assigning every key to a file
means every key has to answer which `T()` call it came from, and fourteen
answered nothing. They had been scraped into the catalogue in their **escaped
source** form: `"…\n"` stored as a backslash and an n, where the code hands
`T()` a line break. Such a key can never be hit, so those sentences came out in
English while the file said they were translated. That is the one failure mode
English-as-the-key cannot make visible, because the fallback *is* the English
text. Both key and value are unescaped now, and a test refuses the form.

**The dependency tree.** `ui-files/custom/picker` carries a checkout whose
`node_modules` outweighs the package several times over, and all of it was read
into `Package.Files`: the file pane listed it, `FileResolver`'s last resort
could answer from it, and every ZIP export shipped it. **7,135 files of 10,439
were that**; 3,012 are the package. `PackageLoader` now takes a list of folder
names to leave out, defaulted to `AppSettings.SkipFolders`, editable in the
settings dialog and reported in the log.

**Why a setting and not a rule.** `IsPackageFile` earns the word "rule" because
it asks a question about the format: nothing the client reads is dot-prefixed,
whatever the folder happens to be called. "node_modules" is not that. It is the
name one ecosystem gives its dependency store, and a loader that knows such
names has stopped describing the format and started keeping a list, which then
has to be kept up. So the list is kept where a list belongs: visible in the
settings, editable, defaulted to the one folder that actually cost 929 MB here,
and reported with the names it really struck rather than the ones it watched
for. The other alternative on the list (load only the file types the client
reads) was rejected: it would solve this one case by making the file pane and
the import blind to everything else a package legitimately carries.

**Driven and looked at**, because the settings row is the kind of thing that
passes every test and fails on screen (SKILL §5b). The German interface comes up
whole out of the six files, and the dialog shows the new row with `node_modules`
in it, nothing clipped, the buttons still reachable. Clicking is impossible on
this machine (XTEST is ignored under XWayland), so the dialog was opened by a
scratch harness **outside the repository** that references the App project and
shows `SettingsDialog` over the real main window. Nothing in the repository was
changed to make it reachable, and the log lines were read the same way.

**Counter-checked by breaking all three rules on purpose.** With the folder skip
disabled, 3 of 3 tests fired and the fourth stayed green as it should (it says a
*file* called `node_modules` is still loaded, which the disabled rule does not
touch). With `Open folder…` copied into a second area file and an escaped key
added, the two catalogue tests fired, one each.

**Green:** `dotnet build` 0 warnings, `dotnet test` 455/455 (+6). The smoke test
is unchanged at 107 windows / 3114 elements / 0 exceptions / 0 unknown types.

**Next.** Nothing is on the open list and nothing is under "Still open". A third
language is now a folder of six files to fill; whether one is added is a
decision, not a piece of missing work.

### 2026-08-06 (11) — undo, and what a package folder contains

**What was asked.** The two items under "Still open", the `.git` one first.

**The loader's rule.** A package folder is very often a working copy.
`ui-files/custom` carries a 90 MB `.git`, and every one of its files was read
into `Package.Files` — so a ZIP export shipped the repository, and the last
resort of `FileResolver.Find` (match on the bare file name) could answer an
unresolvable texture with a blob out of `.git/objects`.
`PackageLoader.IsPackageFile` settles it for both ways in: **a dot-prefixed path
segment is somebody else's metadata**. That is a rule rather than a list of
`.git`/`.svn`/`.hg` to keep up, and the format never contradicts it — no
`<File>` of the reference package names a dot-prefixed path. 258 of 10,405 keys
go. `..` falls under the same rule, which is how a ZIP is kept from reaching
outside itself.

**Undo, and why not the obvious design.** The command pattern wants an inverse
per action: forty of them across `ElementEditor`, `PackageEditor`, the catalogs
and `TabEditor`, each one a chance to restore something that looks right and is
not — and the next save writes that to disk. `UndoStack` keeps **the text of the
documents an action touched** instead. That cannot be subtly wrong: the text
either parses back into the same tree or the round trip is broken for saving
too, which is already tested byte-exact against all 105 files. A new test says
it for the snapshot path as well.

**And what an action touched is observed, not declared.** A document raises
`XObject.Changing` for its whole subtree, so no editing action can slip past the
recorder — the failure mode of the alternative is one missed call site and undo
silently skipping that action for good. Only raw bytes have to be named
(`UndoStack.Capture`, `ResourceImport.KeyFor`), because a `byte[]` in a
dictionary raises nothing.

**The price, paid in one place.** A restored document is a new tree, so
`PackageLoader.Reindex` re-derives the windows, templates, textures and fonts —
the same code a fresh load runs, in the same document order, because with
duplicate template names the one read last wins. Everything the interface holds
is stale afterwards, and `MainWindow.Step` rebuilds it the way a load does,
finding the entries again by name. The render context stays: its caches are
keyed by path and by font name, and rebuilding them would decode every texture
again for nothing.

**Two faults found by the tests, and one in a test.** The step first recorded a
created document's "before" as the state it is in now — by then the file exists,
so undo restored the new window instead of removing it. And the counter-check on
the loader rule left exactly one test green: the real-package one, which asked
`IsPackageFile` to find its strays and so agreed with whatever the rule said. It
asks the keys directly now.

**Verified.** 449/449 tests (32 new), build clean with 0 warnings, smoke test
unchanged at 107 windows / 3114 elements / 0 exceptions / 0 unknown types — on
10,147 files instead of 10,405. Counter-checked by breaking two rules on
purpose: 9 of 9 and 14 of 17 fired, the three survivors being the tests that
name their file by hand.

**Driven and looked at.** A temporary startup hook nudged an element by 60 × 60,
clicked Undo and then Redo. The four screenshots read loaded / edited / undone /
redone exactly as they should, down to "Save changes…" going dark on the undo
and alive again on the redo, and the preview shows the element leave the window
frame and come exactly back. The hook was removed again afterwards. Clicking is
still impossible on this machine.

**Next.** Nothing is on the open list. What is left is under "Still open": the
`picker/node_modules` tree inside the reference package (7,405 files, 929 MB
against the package's own 274 MB), which the dot rule deliberately does not
cover, and a third language.

### 2026-08-04 (9) — the eight open items, and two rules of the drawing layer

**What was asked.** Do the eight items under "Open": the picker preview, a
right-click menu, the test value editor, the texture editor, "Ressources choose
file", the community window looking unlike DAoCEd's, and the two questions about
`base.xml` and `train.xml`.

**The two that were not features.** `community` came out with three 112 px text
areas where the game shows three full-width panels, and the cause was two
independent faults **in this port's own reconstruction**:

1. `GrowWidth`/`GrowHeight` were read as "fill to the window edge from your own
   position". They mean "grow by what the window gained". DAoCEd settles it
   without ambiguity: `ControlNode.getAlignedBounds` handles centring and the
   two offsets and does not look at the flags at all. The reference package
   agrees — all 102 growing elements declare a size on the axis they grow on.
2. A background named by another template was always drawn with `DrawArea`. That
   asks for one slice as large as the whole control, and Skia clamps a source
   rectangle to the bitmap and shrinks the destination with it — which is
   literally where 593 x 347 became 112 x 20. `NineSlice.ShapeOf`/`DrawTemplate`
   now dispatch on the shape the template's own `<Texture>` block declares, the
   rule the template preview already used.

29 of the 107 windows changed. `train` and `merchant` are the clearest: their
list boxes have a background now instead of a washed-out stretch.

**The two questions, answered from the files rather than from memory.**
`base.xml` is named by no `<Include>`, in this package or in the game's default
UI, so the client never opens it and DAoCEd never lists it; the game default's
copy reads `<Name>NAME GOES HERE</Name>`, which is what it is — a skeleton for
writing a window by hand. **We do not need it.** `train.xml` is named by
`uimain.xml` in both, and the copy in this package carries DAoCEd's own edit tag,
so DAoCEd not only lists it but wrote it. **We need it.** Rather than answer only
those two, `Core/Inspection/IncludeChain.cs` answers the question for every file:
47 of 105 are reachable here, the list marks the rest "not included", and the
report has a section for it. Loading is unchanged — the chain would hide 58
files including `community_window.xml`.

**The five features.** Right-click menus on the preview and the element list
(DAoCEd's `fillPreviewPopup`); test values (`AdapterEditDialog`) with the tables
copied rather than mutated, because `ReferenceData.Default` is shared; the
texture coordinate editor with the frames dragged on the texture; a texture's
name and file behind one dialog with a real file picker, plus rename and delete
on the texture pane; and the template picker showing what the row under the
cursor looks like.

**Verified.** 345/345 tests (26 new), build clean (0 warnings), smoke test
unchanged at 107 windows / 3114 elements / 0 exceptions / 0 unknown types.
Counter-checked by breaking five rules on purpose — the grow reading, the shape
dispatch, the rename carrying its references, the nine field sizes and the
transitive include walk — each fired exactly the tests it should.

**Driven and looked at** against `ui-files/custom`. The window list shows "not
included" on exactly the rows the chain misses (`base`, `community`, `context`,
…) and nothing on `chat`, `clock`, `compass`. The template picker was opened on
`button_bag` and shows its 15 x 14 sprite. The texture editor was opened on
`g_window_background_tokajer` and shows `ui_tokajer_parts` at 2x with its nine
frames and the picked one in the selection colour. The test value dialog shows
its 511 adapters; setting `group_health0` to 10/100 and then to 100/100 and
looking at `custom7_window` gives a nearly empty and a full green bar. The
texture pane shows the Change/Delete toolbar and the change dialog with its
picker. Clicking is still impossible on this machine, so the dialogs were opened
through a temporary startup hook, which was **removed again afterwards**.

**Still unclicked**, as ever: the buttons themselves, the drag inside the texture
editor, and the right-click menu (XTEST is ignored under XWayland — see "open
questions"). Everything behind them is tested.

**Next.** Localisation, or `ClientLoadAction` together with the game directory
setting and importing a texture file. See "Open".

### 2026-08-03 (8) — draggable panes and a picture of a template

**What was asked.** Do one item from the list under "Open" — the first, in the
order this file recommends.

**What was built.** The first item, both halves of it.

**1. The two side panes are draggable and remember their width.** The layout
was `ColumnDefinitions="270,*,280"`, and 280 px is not a width that suits every
package: a `StatusBarTemplate` puts "ForegroundHResizeTemplate" in the label
column and leaves the value box a strip. Two `GridSplitter`s, a `MinWidth` per
pane, and two numbers in `AppSettings`. They are read back when the window
closes rather than watched, and clamped on the way in.

**2. A template shows what it looks like** (`Core/Render/TemplatePreview.cs`
plus a "Preview" group in `App/TemplateEditor.cs`). The HTML original has
nothing of the kind, and DAoCEd's template pane is fields too — so this is the
first place a template can be judged without finding a window that uses it.

The shape is **read off the XML rather than off the type name**: there are
around forty types and no list of them anywhere (SKILL §4), so a table keyed by
type would be right for this package and wrong for the next. Which point names
the `<Texture>` block carries decides, and those are exactly the tags
`NineSlice` reads. Measured against the reference package the split is clean:
no type lands in two shapes.

**One level of indirection**, because 261 of the 1089 rows carry no texture at
all and only name other templates — 146 of them status bars. Following the
first named template that draws leaves 40 rows without a picture, and the panel
names the tag it came through, so a status bar showing its foreground bar
cannot be mistaken for the template itself.

**Verified.** 319/319 tests (13 new), build clean (0 warnings), smoke test
unchanged at 107 windows / 3114 elements / 0 exceptions / 0 unknown types.
Counter-checked by breaking four rules on purpose — the repeat tile in the
natural width, the sprite level, the `none` texture name and the indirection —
each fired. **Driven by hand** against `ui-files/custom` and looked at
(`--template=` is the way in, there is still no way to click on this machine):
a status bar at 100 × 3 shown at 2× with its `<ForegroundHResizeTemplate>` row,
a nine-field background at 60 × 60 shown at 2×, and an `IconTemplate` correctly
saying there is nothing to show. The remembered widths were proved by writing
them into the settings file by hand and starting the app: 400 and 430 arrived,
and the whole panel reflowed with them.

**What is not proven:** the drag itself. XTEST is ignored on this machine, so
the splitter cannot be pulled — what was checked is that the splitters are
there, that the columns keep their `MinWidth`, and that a width put into the
settings file arrives on screen.

**What comes next.** "Choose a template has no Preview" is the next line of the
list and is now mostly done: `TemplatePreview.Plan`/`Render` is in Core, and
`App/PickerDialog.cs` has to call it for the row under the cursor.

### 2026-08-01 (7) — adding a window, the last control type, and settings

**What was asked.** Carry on with the next step from this file, and do the two
features after it as well.

**What was built.** Three, in the order this file recommended.

**1. Adding a window** (DAoCEd's `AddWindowWizard`). `PackageEditor.CreateWindow`
writes a `<WindowTemplate>` into a file of its own and announces it in the
package's include list; `App/NewWindowDialog.cs` asks the four questions on one
page instead of DAoCEd's two. The window's fields were read out of
`WindowtemplateNode` in the class file — there is no JDK on this machine, so the
constant pool and the bytecode were parsed directly — and checked against the
DAoCEd-written `custom0_window.xml`/`custom19_window.xml` of the reference
package. Three faults of the original are avoided and are written down under
"decisions": with `assets.xml` missing DAoCEd throws the whole window away; an
include written into `uimain.xml` is gone with the next patch; and a file that
does not land at the package's root depth is created, written, and not there
after the next load.

**2. `StaticFileImageDef`** — the one control type the drawing layer did not
know. It fell through to `default: return null`, so it had no box and no hit
area and counted as an unknown type. Nothing in the package says what a canvas
holds, so it draws the run-time stand-in over the size the element declares and
invents no size of its own.

**3. The settings dialog** (`SettingsAction`). `Core/Settings/AppSettings.cs`
plus `App/SettingsDialog.cs`. **Half of DAoCEd's dialog was deliberately not
ported** — indentation, tabs against spaces, blank lines, encoding, preview size
— because this port does not rewrite files and does not draw into a fixed
screen; four knobs promising a reformatting that never happens are worse than
none. The game directory was left out for the same reason and is now filed with
`ClientLoadAction`, which is what would make it mean something. What is there
does something: the pickers start in the package folder, the last package
reopens, the stage and selection colours and a real backdrop picture reach the
preview, the tag line reaches the one place this port writes a file from
scratch, and the delete warning can be turned off without touching the
unsaved-changes guard.

**Verified.** 306/306 tests (34 new), build clean (0 warnings), smoke test
unchanged at 107 windows / 3114 elements / 0 exceptions / 0 unknown types.
Counter-checked by breaking four rules on purpose — the `uimain.xml` exclusion,
the root-folder placement, the export reaching a file with no bytes, and the
`StaticFileImageDef` dispatch — nine tests fired, exactly those nine.

**Driven and looked at.** Clicking is still impossible on this machine, so a
temporary startup hook opened the dialogs; it was removed again afterwards.
Against `ui-files/custom`: "+ Window…" is **disabled**, because the package uses
all twenty custom names — which is the case DAoCEd answers with a message box
and this one puts on the tooltip. Against a small scratch package: the Add
window dialog offers `custom1_window` at 184 × 100, the create writes a file
that is byte-for-byte DAoCEd's shape and adds exactly one `<Include>` line to
`assets.xml` with nothing else moved, and the new window is in the list, drawn
and selected. The settings dialog was opened, a first version corrected on
what the screenshot showed (see below), and a hand-written `settings.json` was
proved to be applied: the package reopened with no command-line argument, the
stage was the colour asked for, the zoom 200 %, the grid off and the drag zone
on.

**Two things the screenshot caught, as usual.** The colour rows showed an
opacity box for a stage that is opaque and a marker whose opacity is fixed —
a box that cannot change anything. And the stage colour showed its fallback
`#0a0d10` while no colour was set, which claims one was. Both are fixed: an
`alpha` switch on `FieldControls.ColorRow`, and a checkbox that owns the
"no colour" case with the row greyed out behind it. **Neither was visible in a
test or a build**, which is the third time that has happened (SKILL §5b).

**Still unclicked.** The buttons themselves, as ever on this machine: the "…"
pickers in the settings dialog, Save and Cancel, and the Create button of the
new-window dialog. Everything behind them is tested down to the bytes, and the
paths were driven through the hook.

**Next.** Localisation, or `ClientLoadAction` together with the game directory
setting and importing a texture file. See "Open".

### 2026-08-01 (6) — tabs, the last gap in the control schema

**What was asked.** Carry on with the next step from this file: `TabsDef`'s
nested `<Tab>` and `<TabControl>` blocks, DAoCEd's `TabEditor`.

**What was built.** `Core/Editing/TabEditor.cs` holds the rules, the property
editor grew two groups ("Tabs" and "Tab contents"), and `ChoiceList.Controls`
offers the window's elements by their control id. With that every tag of every
control type the reference package uses is editable through a field.

**The fault of the original, and it is the same shape as the earlier ones.**
DAoCEd's editor treats the tabs and the assignments as two independent lists.
Renumber a tab and its `<TabControl>` blocks keep pointing at the old id;
delete a tab and they point at nothing. Neither means "the element is visible
everywhere" — `HiddenByTab` hides an element whose tab ids exclude the active
tab, and an id no tab carries can never be the active one. The elements are
simply gone from the window, in the editor and in the game, with nothing saying
so. Here the assignments follow the tab, and the counter-check is a test that
leaves one behind on purpose and watches the element vanish. Its numbering has
the second fault: a new tab is `getSize() + 1`, which is a duplicate as soon as
a tab in the middle has been deleted.

**One thing deliberately not ported.** DAoCEd sorts its tab list by id on every
apply. The tab row is drawn in document order, so that would rearrange the row
of a package that meant it differently, and rewrite lines nobody asked about.

**A layout lesson from driving it.** The first version put a tab drop-down, an
id field, a picker and a "Remove" button on one row, and in a pane 270 px wide
they overlapped into an unreadable stripe. The row now carries the id field,
its picker, the element type as trimmed text and a compact "x"; the type is
what gives way when the pane is narrow. The move-to-another-tab drop-down went
with it, and is under "Open".

**Verified.** 272/272 tests (15 new), build clean, smoke test unchanged at 107
windows / 3114 elements / 0 exceptions. Counter-checked by breaking three rules
on purpose — the numbering, the assignments following the tab, and the layout
of a created block — five tests fired, exactly the ones that should. Driven and
looked at against `ui-files/custom`: `community` shows five tabs with 13/35/18/
4/5 assignments and the active one open, `training_window` its 193 assignments
across three tabs without a stumble. Clicking is still impossible on this
machine, so the `TabsDef` was selected through a temporary startup hook that was
removed again afterwards; **the buttons themselves are unclicked**, as with the
create dialogs.

**A finding in the reference package, straight out of the new panel.**
`community_window` assigns the control ids 1109, 1110 and 1111 to tab 1, and no
element of that window carries any of them. The rows say so in the warning
colour. Worth a section in the inspection report at some point.

**Next.** Adding a window (`AddWindowWizard`), then the settings dialog. See
"Open".

### 2026-08-01 (5) — compared against DAoCEd, and controls made editable

**What was asked.** Compare the program with the original tool in `daoced/` and
check that nothing is missing; and make the controls editable, as in the
screenshot of DAoCEd's Controls panel (Add / Edit / Delete / Comment).

**How the comparison was made.** `daoced.jar` unpacked, the constant pools of
the 629 class files read (no JDK on this machine, so the pools were parsed
directly), plus `daoc/editor/daoced.properties`, which holds every label of the
interface. That gives DAoCEd's complete action, dialog and property inventory.

**The finding.** The port has everything the HTML original had — that was
settled on 2026-07-31 — but the HTML original was itself missing DAoCEd's
per-type control properties. An element was editable through the tags every type
shares (position, size, template, adapter, event, text) and through the raw-XML
box; a list box's sorting, a tree's column widths, a label's `TextCentered`, the
`<Alignment>` flags and `ToolTipID` had nowhere to go. Everything else that is
missing is a tool around the editor rather than the editing itself, and is now
listed under "Open" in order.

**What was built.** See the section "Controls are editable" above. The property
table was taken from DAoCEd's node classes rather than invented, and checked
against every `*Def` block of the reference package — 30 types, and the only
real tags it does not cover are `TabsDef`'s nested `<TabControl>`/`<Tab>`.

**Verified.** 257/257 tests, smoke test unchanged (107 windows, 3114 elements,
0 exceptions). The app was driven: the element list shows the comments between
the controls with the toolbar above it, and a `ListBoxDef` in `community` shows
its alignment flags and its own eleven properties. Clicking cannot be automated
on this machine (XTEST is ignored under XWayland), so the selection was forced
through a temporary startup hook, which was removed again afterwards.

**Next.** Tabs (`TabControl`/`Tab`), then adding a window
(`AddWindowWizard`), then the settings dialog. See "Open".

### 2026-07-31 (4) — creating a template and binding a texture: the port is complete

`#bNewTpl` and `#mAsset` ported — the last two things the original did that this
did not. The rules went into **`TemplateCatalog.Create`** and
**`TextureCatalog.Create`**, the type picker into `ChoiceList.TemplateTypes`, and
the app grew two toolbar buttons plus **`App/PromptDialog.cs`**, because Avalonia
has no equivalent of the browser's `prompt()` the original asks every name with.
**With that every function of the original has a counterpart here.**

**The same fault in both actions, and it is a nasty one.** Each refuses a
duplicate name by asking an **exactly keyed** table (`byName`, `textures`) and
then writes the **case-insensitive** one as well (`byNameLc`, `texturesLc`) —
which is the table every lookup falls back to. Creating "Button_Bag" beside an
existing "button_bag" therefore passes the check and quietly takes the old
template's place: every element referring to the name draws the new empty one,
and nothing says so. Both `NameTaken` here ask the table the answer comes out of.
The type of a new template is checked too, although the picker cannot produce a
bad one — `Create` is callable, and a type outside the loader's rule (§4) is
written to the file happily and simply gone after the next load.

**A piece of infrastructure came with it: `XmlEdit.Append`.** Until now the port
only ever created *leaves* — `Ensure` writes a value into one, and a leaf has
nothing to indent. A template brings a `<Name>` and a `<Size>` with an `<X>` and
a `<Y>` inside it, and a freshly built `XElement` tree carries no whitespace at
all, so without this it lands as one long line in a file where everything else is
indented. The step is **read off the document** (`IndentUnitOf`): the reference
package has files on four spaces and files on tabs.

**And the real-package test earned its keep on the day it was written.** Every
synthetic case indented with single line breaks and passed. The real file keeps
**two blank lines between its top-level entries**, so the text node in front of
one reads `"\n\n\n    "` — and taking that whole string as "the indent" put two
empty lines in front of every field of the new template. Children are now laid
out from what stands behind the last line break, while the placement keeps the
full text node: the new entry inherits the file's spacing, its fields do not.
Recorded in SKILL §5b, with the lesson under it — **a test against real files is
worth writing even where a synthetic one already passes**.

**A Windows CI failure came in while this was being written, and it is fixed
here.** Ten tests were red on commit `40849f9` — all of them through
`PackageWriter.SerializeFile` — while the same tests passed on Linux.
`XNode.ToString()` leaves `NewLineHandling` at `Replace`, whose `NewLineChars`
default to `Environment.NewLine`, so **every line break the loader preserved was
being rewritten to the local one**: an LF package saved on Windows came back with
CRLF in all 105 files. That is the exact opposite of the promise the class is
built on, and it was invisible here because Linux's `Environment.NewLine` *is*
LF. `PackageWriter.Body` now serialises through an `XmlWriter` with
`NewLineHandling.None`, and the source bytes stay the only thing that decides a
line ending. Verified by driving the writer with Windows' `NewLineChars`
directly: `Replace` turns LF into CRLF, `None` leaves it alone. Two tests pin it
— one on the writer, one on `XmlEdit.Append` — and the **test helper had the
same fault**, which is why the new `Append` cases would have gone red on Windows
too.

**32 new tests**, **239/239 green**, smoke test unchanged at 107 windows / 3114
elements / 0 exceptions / 2 missing templates (both real package faults).
Counter-checked by breaking three rules on purpose — the case-sensitive name
check, the `WindowTemplate` exclusion, and the layout step — each fired. The new
`RealPackageTests` case is the strongest of them: it works out where the file
changed by comparing from both ends, and asserts that **every** old line is in
one half or the other, so the change is an insertion and nothing was rewritten.
It deliberately ignores blank lines in that comparison — how many a package keeps
between its entries is a fact about the package, not a promise of the code.

**Driven and looked at** against `ui-files/custom`: both buttons in the toolbar
and enabled, "Save changes…" correctly greyed with nothing dirty; the template
pane via `--template=button_bag` unchanged (1089 rows, Size 15 × 14, Font and
Texture folding open, the XML box). **The dialogs are unproven**, as the earlier
ones are — and this session settled that for good: **keyboard** XTEST is ignored
here too, not only the pointer. Three `Tab` presses through `python-xlib` moved
no focus ring.

**Two smaller deviations**, both under "decisions": the path suggested for a new
texture comes from the folder the package's other textures are in, not from the
original's fixed `custom/Assets/Textures/`; and `PromptDialog` runs its check
while you type, so a taken name is said under the field instead of after the
dialog has closed and the answer is gone.

**Next step:** the porting is done, so the choice is now between **localisation**
(English primary, German second — note that it needs `InvariantGlobalization`
off, which arms the decimal-separator trap) and the functions only the desktop
makes possible: `ClientLoadAction` (which would finally load
`ui-files/atlantis`), `CreateFontAction`, and **copying a texture file into the
package** rather than only declaring a path to one — the natural completion of
what was built today, and `Package.Files`/`OriginalPaths`/`SaveZip` would carry
it already.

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
