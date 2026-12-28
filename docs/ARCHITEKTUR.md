# TokaZerk DAoC UI Forge (desktop) — architecture

The state of the port from the HTML version to C#/.NET (Avalonia, SkiaSharp).
The complete format findings of the original are included unchanged in
`reference-original/ARCHITEKTUR-original.md` (not in git, last in commit add32e9); this document describes the
desktop structure and points there and to the skill for the format details.

---

## 1. Overview

```
package (folder, ZIP or 7z)
   |
   v
PackageLoader.Load()          collect files, parse XML
   |
   +--> Package.Windows[]     windows
   +--> Package.Templates{}   templates by type and name
   +--> Package.ByNameLc{}    case-insensitive fast access
   +--> Package.Textures{}    texture name -> path
   +--> Package.Fonts{}       font name -> metadata (line height included)
   +--> Package.Files{}       normalised path -> raw bytes
   |
   v
WindowRenderer                draw one window into an SKBitmap
   |
   +--> ElementRenderer       per element, dispatched by type
          +--> TextureCache    sprite slice out of a texture
                 +--> TgaDecoder / DdsDecoder   decode to SKBitmap
   |
   v
PreviewControl (App)          show the image, pick elements
```

Everything happens in memory; XML files are only serialised on save. Every change
goes straight onto the XML tree (`WindowDef.Doc`) — saving only serialises,
nothing is tracked alongside.

---

## 2. Projects

| Project | Purpose | Dependencies |
|---|---|---|
| `DaocUiForge.Core` | all format logic, platform-free, testable | SkiaSharp, SharpCompress (7z) |
| `DaocUiForge.App` | Avalonia interface, Velopack updates | Core, Avalonia, Velopack |
| `DaocUiForge.Tests` | xUnit tests of the format and drawing logic | Core |
| `DaocUiForge.SmokeTest` | renders a real package, writes PNGs | Core |

The strict separation — **Core references no UI** — is deliberate: it keeps the
format logic testable headless. Do not soften it.

---

## 3. The central data structures

They correspond to the global objects of the HTML version; see
`Core/Model/Package.cs` and `WindowDef.cs`.

| Type | Content |
|---|---|
| `Package.Windows` | one `WindowDef` per `<WindowTemplate>` |
| `Package.Templates` | `Templates["ButtonTemplate"]["my_button"]` → `XElement` |
| `Package.ByNameLc` | type-independent fast access, case-insensitive |
| `Package.Textures` | texture name → path from `<Texture><File>` |
| `Package.Fonts` | font name → `FontRef` (File, Height, Bold, LineHeight) |
| `Package.Files` | normalised path → raw bytes (resolving textures and fonts) |
| `Package.MissingTemplates/Textures` | sets for the inspection report |

`WindowDef.Doc` is an `XDocument`; changes go straight onto it.

The drawing layer adds `RenderedWindow` (image, origin, content extent, tabs,
frame data, findings) and `RenderedElement` (XML node plus place in the image).
Those two replace the DOM nodes of the original and carry mouse picking, the
element tree and the inspection report.

---

## 4. Format quirks

In full in `reference-original/ARCHITEKTUR-original.md` (not in git, last in commit add32e9) §3 and compactly
as a checklist in the skill (`.claude/skills/daoc-format/SKILL.md` §4). The most
important ones, because the rendering port needs them immediately:

- **Loading:** root XML only, subfolders are variants. Templates generically
  through the `Template` suffix. The id is `<Name>`/`<n>`, not `<WindowId>`. The
  last template wins.
- **Geometry:** `OffsetRight`/`OffsetBottom` are anchors; `OffsetRight` only
  without `TopLeft`. `TitleHeight` is a drag zone, not a bar. `GrowWidth/Height`
  count with their starting point only. A label's `<Height>` is not a layout size and
  does not clip.
- **Fonts:** `<TTFFont><Height>` is the font size in pixels; the line advance is
  Height * line height in em (`TtfMetrics`). Glyphs advance by whole pixels.
- **Textures:** nine-slice tiled, not stretched. Atlantis references are correct,
  merely unloadable without the game folder.

---

## 5. What was replaced from the browser APIs

| Original (browser) | Desktop replacement | Status |
|---|---|---|
| `DecompressionStream` | `System.IO.Compression.ZipArchive` | done |
| `DOMParser`/`XMLSerializer` | `System.Xml.Linq` | done (parsing) |
| TGA/DDS decoders | byte decoders of our own → `SKBitmap` | done |
| `FontFace` | `SKTypeface.FromData` | done (`FontProvider`) |
| `Canvas 2D` (`slice`, `draw*`) | `SKCanvas` | done (`TextureCache`, `NineSlice`) |
| DOM nodes for elements | `SKPicture` + `RenderedElement` | done |
| DOM + CSS (interface) | Avalonia (XAML) | preview done, editor open |
| `Blob` + `<a download>` | `File.WriteAllBytes` / save dialog | done (`PackageWriter`) |
| `File`/`webkitdirectory` | `StorageProvider` / file system | done (loading) |

Two functions the browser fundamentally could not do and that now become
possible: `ClientLoadAction` (loading from the game folder) and
`CreateFontAction` (creating a TTF).

---

## 6. Saving and diffs — **settled 2026-07-31**

Neither of the two routes sketched here is needed. The loader parses with
`LoadOptions.PreserveWhitespace`, so every line break and indent of the file is
in the tree as a text node; serialising them back out reproduces the file
exactly. An untouched file comes out **byte for byte** as it went in — measured
against all 105 XML files of the reference package — and a changed one differs
only where it was changed.

Two things that had to follow from it, both in `Core/Editing/PackageWriter.cs`:

- **The encoding is taken from the bytes, not from the declaration.** 97 of the
  105 files hold UTF-8 under `encoding="ISO-8859-1"`, because a browser `Blob`
  writes UTF-8 whatever the header says — that is what the original leaves
  behind. Writing them "as declared" would rewrite every umlaut in files nobody
  opened.
- **Structural edits carry their indentation** (`XmlEdit.MoveAfter`,
  `InsertAfter`, `RemoveWithIndent`). With the whitespace preserved, an element
  moved on its own leaves its indent behind and two elements end up on one line.
  None of that is visible in the editor; it shows up in the file.

The old routes for the record: (1) `XmlWriterSettings` with matching
indentation — simple, but rewrites the whole file. (2) Replacing changed nodes
textually — the best diffs, much more work. Preserved whitespace gives (2)'s
result for less than (1)'s effort.

---

## 7. Known limits

- Run-time fields are shown and editable, but not simulated.
- Subfolder variants (`NF`, `OF`, `Options`) are deliberately not loaded.

Undo was on this list until 2026-08-06 (neither the original nor DAoCEd had it).
`Core/Editing/UndoStack.cs` records snapshots of the documents an action touched,
so one stack covers every editor at once.
