# DAoC UI Werkstatt (Desktop) — Architektur

Stand der Portierung von der HTML-Fassung nach C#/.NET (Avalonia,
SkiaSharp). Die vollständigen Format-Erkenntnisse des Originals liegen
unverändert in [`ARCHITEKTUR-original.md`](ARCHITEKTUR-original.md) bei;
dieses Dokument beschreibt den Desktop-Aufbau und verweist für die
Format-Details dorthin und auf den Skill.

---

## 1. Überblick

```
Paket (Ordner oder ZIP)
   |
   v
PackageLoader.Load()          Dateien einsammeln, XML parsen
   |
   +--> Package.Windows[]     Fenster
   +--> Package.Templates{}   Vorlagen nach Typ und Name
   +--> Package.ByNameLc{}    case-insensitiver Schnellzugriff
   +--> Package.Textures{}    Texturname -> Pfad
   +--> Package.Fonts{}       Schriftname -> Metadaten (inkl. Zeilenhöhe)
   +--> Package.Files{}       normalisierter Pfad -> Rohbytes
   |
   v
WindowRenderer (offen)        ein Fenster auf SKCanvas zeichnen
   |
   +--> ElementRenderer       je Element, nach Typ verzweigt
          +--> Slicer          Sprite-Ausschnitt aus Textur
                 +--> TgaDecoder / DdsDecoder   dekodieren zu SKBitmap
```

Alles läuft im Speicher; erst beim Speichern werden XML-Dateien
serialisiert. Alle Änderungen gehen direkt auf den XML-Baum
(`WindowDef.Doc`) — das Speichern serialisiert nur, nichts wird
nachgeführt.

---

## 2. Projekte

| Projekt | Zweck | Abhängigkeiten |
|---|---|---|
| `DaocUiWerkstatt.Core` | gesamte Formatlogik, plattformfrei, testbar | nur SkiaSharp + CodePages |
| `DaocUiWerkstatt.App` | Avalonia-Oberfläche, Velopack-Updates | Core, Avalonia, Velopack |
| `DaocUiWerkstatt.Tests` | xUnit-Tests der Formatlogik | Core |

Die strikte Trennung — **Core referenziert keine UI** — ist Absicht: sie
hält die Formatlogik headless testbar. Nicht aufweichen.

---

## 3. Zentrale Datenstrukturen

Entsprechen den globalen Objekten der HTML-Fassung; siehe
`Core/Model/Package.cs` und `WindowDef.cs`.

| Typ | Inhalt |
|---|---|
| `Package.Windows` | ein `WindowDef` je `<WindowTemplate>` |
| `Package.Templates` | `Templates["ButtonTemplate"]["mein_knopf"]` → `XElement` |
| `Package.ByNameLc` | typunabhängiger Schnellzugriff, case-insensitiv |
| `Package.Textures` | Texturname → Pfad aus `<Texture><File>` |
| `Package.Fonts` | Schriftname → `FontRef` (File, Height, Bold, LineHeight) |
| `Package.Files` | normalisierter Pfad → Rohbytes (Auflösung von Textur/Schrift) |
| `Package.MissingTemplates/Textures` | Sets für den Prüfbericht |

`WindowDef.Doc` ist ein `XDocument`; Änderungen gehen direkt darauf.

---

## 4. Format-Eigenheiten

Vollständig in [`ARCHITEKTUR-original.md`](ARCHITEKTUR-original.md) §3 und
kompakt als Checkliste im Skill (`.claude/skills/daoc-format/SKILL.md` §4).
Die wichtigsten, weil sie beim Rendering-Port sofort gebraucht werden:

- **Laden:** nur Wurzel-XML, Unterordner sind Varianten. Vorlagen
  generisch über die Endung `Template`. Kennung ist `<Name>`/`<n>`, nicht
  `<WindowId>`. Letzte Vorlage gewinnt.
- **Geometrie:** `OffsetRight`/`OffsetBottom` sind Verankerungen;
  `OffsetRight` nur ohne `TopLeft`. `TitleHeight` ist Ziehzone, kein
  Balken. `GrowWidth/Height` zählen nur mit Startpunkt. Label-`<Height>`
  ist Beschneidung, keine Layoutgröße.
- **Schrift:** `<TTFFont><Height>` ist Zeilenhöhe in Pixeln, Schriftgröße
  = Height / Zeilenhöhe_em (`TtfMetrics`).
- **Texturen:** Neun-Felder gekachelt, nicht gedehnt. Atlantis-Verweise
  sind korrekt, nur ohne Spielordner nicht ladbar.

---

## 5. Was noch von Browser-APIs zu ersetzen ist

Der Core hat die reine Byte-/Format-Logik bereits (Dekoder, Metriken,
Ingest). Offen ist die Zeichenschicht. Zuordnung der verbliebenen
Browser-Abhängigkeiten:

| Original (Browser) | Desktop-Ersatz | Status |
|---|---|---|
| `DecompressionStream` | `System.IO.Compression.ZipArchive` | erledigt |
| `DOMParser`/`XMLSerializer` | `System.Xml.Linq` | erledigt (Parsen) |
| TGA/DDS-Dekoder | eigener Byte-Dekoder → `SKBitmap` | erledigt |
| `FontFace` | `SKTypeface.FromData` | offen (Render) |
| `Canvas 2D` (`slice`, `draw*`) | `SKCanvas` | offen (Render) |
| DOM + CSS (Oberfläche) | Avalonia (XAML) | Grundgerüst steht |
| `Blob` + `<a download>` | `File.WriteAllBytes` / Save-Dialog | offen (Export) |
| `File`/`webkitdirectory` | `StorageProvider` / Dateisystem | erledigt (Laden) |

Zwei Funktionen, die der Browser prinzipiell nicht konnte und die jetzt
möglich werden: `ClientLoadAction` (aus dem Spielordner laden) und
`CreateFontAction` (TTF erzeugen).

---

## 6. Speichern und Diffs

`System.Xml.Linq` normalisiert beim Serialisieren die Formatierung. Da
Pakete von Menschen bearbeitet werden, sind saubere Diffs wünschenswert.
Zwei Wege:

1. `XmlWriterSettings` mit passender Einrückung — einfach, aber ändert
   ggf. die gesamte Datei.
2. Nur geänderte Knoten textuell im Originaltext ersetzen — beste Diffs,
   mehr Aufwand.

Empfehlung: mit (1) beginnen, auf (2) wechseln, falls die Diffs stören.

---

## 7. Bekannte Grenzen (wie im Original)

- Kein Rückgängig (hatte auch DAoCEd nicht).
- Laufzeitfelder werden angezeigt und sind bearbeitbar, aber nicht
  simuliert.
- Unterordner-Varianten (`NF`, `OF`, `Options`) werden bewusst nicht
  geladen.
