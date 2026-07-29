# DAoC UI Forge (desktop) — architecture

The state of the port from the HTML version to C#/.NET (Avalonia, SkiaSharp).
The complete format findings of the original are included unchanged in
[`ARCHITEKTUR-original.md`](ARCHITEKTUR-original.md); this document describes the
desktop structure and points there and to the skill for the format details.

---

## 1. Overview

```
package (folder or ZIP)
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
| `DaocUiWerkstatt.Core` | all format logic, platform-free, testable | SkiaSharp only |
| `DaocUiWerkstatt.App` | Avalonia interface, Velopack updates | Core, Avalonia, Velopack |
| `DaocUiWerkstatt.Tests` | xUnit tests of the format and drawing logic | Core |
| `DaocUiWerkstatt.SmokeTest` | renders a real package, writes PNGs | Core |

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

In full in [`ARCHITEKTUR-original.md`](ARCHITEKTUR-original.md) §3 and compactly
as a checklist in the skill (`.claude/skills/daoc-format/SKILL.md` §4). The most
important ones, because the rendering port needs them immediately:

- **Loading:** root XML only, subfolders are variants. Templates generically
  through the `Template` suffix. The id is `<Name>`/`<n>`, not `<WindowId>`. The
  last template wins.
- **Geometry:** `OffsetRight`/`OffsetBottom` are anchors; `OffsetRight` only
  without `TopLeft`. `TitleHeight` is a drag zone, not a bar. `GrowWidth/Height`
  count with their starting point only. A label's `<Height>` clips, it is not a
  layout size.
- **Fonts:** `<TTFFont><Height>` is the line height in pixels; font size =
  Height / line height in em (`TtfMetrics`).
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
| `Blob` + `<a download>` | `File.WriteAllBytes` / save dialog | open (export) |
| `File`/`webkitdirectory` | `StorageProvider` / file system | done (loading) |

Two functions the browser fundamentally could not do and that now become
possible: `ClientLoadAction` (loading from the game folder) and
`CreateFontAction` (creating a TTF).

---

## 6. Saving and diffs

`System.Xml.Linq` normalises the formatting when it serialises. Since packages
are edited by people, clean diffs are desirable. Two routes:

1. `XmlWriterSettings` with matching indentation — simple, but may change the
   whole file.
2. Replace only changed nodes textually in the original text — the best diffs,
   more work.

Recommendation: start with (1), move to (2) should the diffs get in the way.

---

## 7. Known limits (as in the original)

- No undo (DAoCEd had none either).
- Run-time fields are shown and editable, but not simulated.
- Subfolder variants (`NF`, `OF`, `Options`) are deliberately not loaded.
