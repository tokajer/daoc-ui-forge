# DAoC UI Werkstatt — architecture (the HTML original)

As of 2026-07-21 · Audience: further development, in particular a possible move
away from the browser (a desktop application).

The tool is a single HTML file (~180 KB) without external dependencies. It reads
DAoC user-interface packages (XML + textures + fonts) and draws their windows the
way they look in the game.

> This document describes the **original HTML version** and is kept unchanged in
> substance as the record of how the format was worked out. The desktop structure
> is in [`ARCHITEKTUR.md`](ARCHITEKTUR.md).

---

## 1. Overview

```
package (folder or ZIP)
   |
   v
[ ingest ]  collect files, parse XML
   |
   +--> templates{}   templates by type and name
   +--> windows[]     windows
   +--> textures{}    texture name -> file path
   +--> fonts{}       font name -> file + height
   |
   v
[ renderWindow ]  draw one window
   |
   +--> renderEl()      per element, dispatched by type
          +--> drawArea / drawHResize / drawVResize / drawFullResize
                 +--> slice()  sprite slice out of a texture
                        +--> loadTex()  decode TGA/DDS
```

Everything happens in memory; XML files are only serialised on save.

---

## 2. The central data structures

| Name | Content |
|---|---|
| `windows[]` | `{id, name, wid, file, doc, node, dirty, text}` — one entry per `<WindowTemplate>` |
| `templates{}` | `templates['ButtonTemplate']['my_button'] = <Element>` |
| `byName{}` / `byNameLc{}` | type-independent fast access to templates (case-insensitive) |
| `textures{}` / `texturesLc{}` | texture name → path from `<Texture><File>` |
| `fonts{}` | font name → `{file, height, bold, family, lineHeight}` |
| `tabList[]` / `tabMap{}` | tabs of the current window, ControlId → tab ids |
| `missingTpls` / `missingTex` | sets for the inspection report |
| `A`, `COLORS`, `EVENTS`, `BUFFERS` | reference data from DAoCEd (sample values, colours, events, chat buffers) |

`doc` is a DOM document; every change goes straight onto that tree. That is why
saving is so simple: the tree is serialised and nothing is tracked alongside.

---

## 3. Important findings about the DAoC format

These points were worked out the hard way and must be preserved in any rebuild.
Most of them come from the official documentation
(<https://www.darkageofcamelot.com/xml-user-interface/>) or from taking DAoCEd
apart.

### 3.1 Files and loading
- The `uimain.xml` **inside the package** is not authoritative. Per the
  documentation it must not be modified (the patch overwrites it). What counts is
  the game's `uimain.xml`.
- A package contains **only the files one wants to change**. Everything else the
  game takes from the Atlantis folder.
- **Consequence:** we load every XML file in the package's root folder. Subfolders
  (`NF`, `OF`, `Options`) are variants and stay out of it.
- An earlier approach through the `<Include>` chain hid 54 of 107 windows (among
  them community and training) — do not reintroduce it.

### 3.2 Names
- `<Name>` is the id of a window, **not** `<WindowId>`. `WindowId` is not unique:
  in `context_window.xml` four windows carry the same `WindowId` but different
  names.
- Some packages write `<n>` instead of `<Name>` (a short form). `nameOf()` reads
  both.
- With duplicate template names the documentation says the **last one loaded**
  wins.
- Case is irrelevant → `byNameLc`.

### 3.3 Geometry
- `OffsetRight`/`OffsetBottom` are **anchors**, not mirrored positions: they decide
  which edge the element sticks to when the window is enlarged.
  - Vertically: `OffsetBottom` always measures from the bottom edge — together with
    `TopLeft` as well (the footer in custom3).
  - Horizontally: `OffsetRight` **only** without `TopLeft`. Otherwise button rows
    such as the one in `stats_index_window` would come out in reverse order.
- `TitleHeight` is a **drag zone**, not a visible bar. A grey bar used to be drawn
  here, which covered flat windows.
- `GrowWidth`/`GrowHeight`: the element fills the window. In the content
  calculation only the **starting point** of such elements counts, otherwise the
  size ratchets up.
  > **Superseded 2026-08-04** — the format rule is in skill §4: the element grows
  > by **what the window gained** over its declared size, it does not stretch to
  > the window edge. The reading above is the original's, and it made
  > `community_window` come out unlike the game.

- The content extent may only take **visible elements** into account. Otherwise
  hidden tabs stretch the window (community: 690 instead of 605).
- A label's `<Height>` is a **clipping frame**, not a layout size. 185 of 944
  labels overlap vertically — that is normal.

### 3.4 Fonts
- `<TTFFont><Height>` is the **line height**, not the font size.
- Conversion: `font size = Height / line height`, where the line height comes from
  the TTF metrics: `(ascender - descender + lineGap) / unitsPerEm`.
- The fonts of this package: 1.30 em → `Height 12` gives about 9.2 px. Without the
  conversion everything is drawn about 25 % too large.
- `ttfLineHeight()` reads the `head` and `hhea` tables straight out of the TTF.

> **Superseded 2026-08-07** — the format rule is in skill §4: `<TTFFont><Height>`
> is the **font size in pixels**, and the line advance follows from it as
> `Height × lineHeightEm`. The division above is the original's approximation,
> because a browser can be given a font size and a `line-height` but never a
> baseline; carried into the port it drew every label ~25 % too small and 1-3 px
> too high. Settled by measuring `summary.xml` against the running game.
> `ttfLineHeight()` itself is unchanged and lives on as `TtfMetrics.LineHeightEm`.

### 3.5 Textures
- Browsers cannot read TGA and DDS natively → decoders of our own
  (`decodeTGA`: types 2 and 10/RLE, 24/32 bit; `decodeDDS`: DXT1/3/5, BGRA).
- Two textures of the package refer into the game folder
  (`atlantis/emoticons.tga`, `atlantis/smallarrows.dds`). That is **correct**,
  merely unloadable here → the elements are marked with hatching (`.el.notex`) and
  reported separately.
- Nine-slice backgrounds (`FullResizeImage`) are tiled, not stretched. That is
  checked and right — `g_window_background_transparent` is deliberately almost
  transparent.

### 3.6 States and adapters
- Effect templates (`*_mez`, `*_diz`, `*_psn`, `*_ns`): effect N sits on sprite
  level N, level 0 is empty. This holds for both families
  (`toka_statuseffects_*` with 16 px rows, `health_status_*` with 10 px).
- Multi-level `StatusIcon` with an adapter: `level = round(value/max × (levels-1))`.
- `<ColorAdapter>group_colorN` overrides the fixed `<Color>`.
- Purely run-time fields (`StateAdapterName`, `BaseAdapterName`,
  `OnHeaderClickEvent`, `BufferName`) have no effect without the game, but stay
  editable in the properties pane.

---

## 4. Browser dependencies (for a rebuild)

These are the places that would have to be replaced when moving to the desktop.
They are deliberately few.

| Place | Uses | Replacement, e.g. |
|---|---|---|
| `readZip` / `inflateRaw` | `DecompressionStream('deflate-raw')` | a zip library of the target language |
| `loadTex` | `Canvas`, `ImageData` | an image library |
| `slice` / `draw*` | `Canvas 2D` | the drawing surface of the target language |
| `loadFonts` | `FontFace` | font loading of the target language |
| `ingest` | `File`, `webkitdirectory` | file-system access (which also makes `ClientLoadAction` possible) |
| XML | `DOMParser` / `XMLSerializer` | an XML library |
| interface | DOM + CSS | native widgets |
| `download` | `Blob` + `<a download>` | writing a file |

**What is portable:** all of the format logic — `renderEl` with its type dispatch,
the geometry rules, `ttfLineHeight`, the TGA/DDS decoders (plain byte arithmetic),
the reference data. That is the valuable part and it makes up the bulk.

**Two functions are impossible in the browser alone** and would become possible by
themselves in a rebuild:
- `ClientLoadAction` — load straight from the game folder
- `CreateFontAction` — create a TTF (needs a font library)

---

## 5. Layout of the file

| Lines (approx.) | Content |
|---|---|
| 1–370 | CSS |
| 370–420 | HTML skeleton |
| 425–560 | state, helper functions (`tx`, `sub`, `pt`, `nameOf`, …) |
| 560–620 | reference data (`A`, `COLORS`, `EVENTS`, `CHATLINES`, `BUFFERS`) |
| 620–780 | fonts (`fontInfo`, `fontPx`, `ttfLineHeight`, `loadFonts`) |
| 780–1000 | TGA/DDS decoders, `loadTex`, `slice` |
| 1000–1130 | ZIP reader |
| 1130–1300 | `ingest` — reading a package |
| 1300–1400 | drawing helpers (`drawHResize`, `drawFullResize`, `drawArea`) |
| 1400–1740 | `renderEl` — the core: one `case` per element type |
| 1740–1930 | `renderWindow` — window with tabs, alignment, corner buttons |
| 1930–2160 | interface building blocks (`pickFrom`, `comboField`, `colorRow`) |
| 2160–2600 | properties, tree view, lists (windows/templates/textures) |
| 2600–3050 | actions, saving, inspection report, menu |

---

## 6. Inspection tools

Run before every release:

```
node tools/features.js                     # 68 features + syntax + ids
node tools/check.js  /path/to/ui-package   # render coverage
node tools/audit.js  /path/to/ui-package   # XML fields never evaluated
```

`check.js` and `audit.js` need a UI package (as an argument or through the
environment variable `DAOC_PKG`). For `check.js` the textures have to be there
too — with XML files alone everything counts as invisible.

Reference values with the package *TokaZerkUI* (complete, with textures): 121
windows, 35 with empty elements, 111 empty elements. All 111 are checked and
legitimate (placeholders, hidden tabs and so on).

`features.js` came about after the function `colorRow` was accidentally
overwritten while rebuilding the load filter, without the syntax or id check
noticing — every call site had disappeared with it. The check therefore covers
**every** function, not just the one built last.

**The lesson:** never replace blocks of text by character position, always by a
unique search pattern with an `assert`.

---

## 7. Known limits

- No undo (`UndoAction` does not exist in DAoCEd either).
- Purely run-time fields are shown and editable, but naturally not simulated.
- Subfolder variants (`NF`, `OF`, `Options`) are deliberately not loaded — a tool
  of its own is intended for that.
- `renderWindow` is `async` and called without `await` in many places. A counter
  (`renderSeq`) aborts superseded runs. **Important:** honour that mechanism at
  new call sites, otherwise two runs draw on top of each other.
