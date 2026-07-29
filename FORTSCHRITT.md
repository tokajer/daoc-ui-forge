# FORTSCHRITT — laufendes Sitzungsprotokoll

> **Zweck.** Diese Datei ist das Gedächtnis über Sitzungen hinweg. Geht
> ein Chat oder eine Coding-Session verloren, lässt sich hier ablesen, wo
> genau weiterzumachen ist. Sie wird **am Ende jeder Sitzung
> aktualisiert** (siehe `.claude/skills/daoc-format/SKILL.md` §8).
>
> Beim Wiedereinstieg zuerst diese Datei lesen, dann den Skill.

---

## Momentaner Stand

**Datum der letzten Aktualisierung:** 2026-07-22
**Aktuelle Phase:** Grundgerüst steht. Als Nächstes: Render-Schicht.
**Branch:** main
**Baut/Tests laufen durch?** Noch nicht auf einer echten Maschine geprüft
(die Aufbauumgebung hatte kein .NET SDK). Erster `dotnet build` /
`dotnet test` steht beim Nutzer aus.

---

## Fertig (portiert und mit Test)

- [x] Projektstruktur, Solution, `Directory.Build.props`, CI, .gitignore
- [x] TGA-Dekoder (`Core/Formats/TgaDecoder.cs`) — Typ 2 + RLE, 24/32 Bit
- [x] DDS-Dekoder (`Core/Formats/DdsDecoder.cs`) — DXT1/3/5 + BGRA
- [x] `BitmapBuilder` (RGBA→SKBitmap, TGA-Spiegelung)
- [x] TTF-Metriken (`Core/Formats/TtfMetrics.cs`) — Zeilenhöhe
- [x] Modell (`Package`, `WindowDef`, `FontRef`, `Xml`-Helfer)
- [x] Ingest (`Core/Ingest/PackageLoader.cs`) — Ordner + ZIP, alle Regeln
- [x] Pfadauflösung (`Core/Ingest/FileResolver.cs`)
- [x] Referenzdaten (`Core/Reference/*.json` + `ReferenceData.cs`)
- [x] App-Grundgerüst (Avalonia): Paket laden, Fensterliste anzeigen
- [x] Velopack-Anbindung (`App/UpdateService.cs`, Hook in `Program.cs`)
- [x] Tests: Dekoder, Metrik, Ingest, Referenzdaten

## Offen (in empfohlener Reihenfolge)

- [ ] **Render-Schicht** `Core/Render/` (siehe SKILL §7):
  - [ ] `Slicer` — Sprite-Ausschnitt + Textur-Cache (`slice`/`loadTex`)
  - [ ] `NineSlice` — `drawHResize`/`drawVResize`/`drawFullResize` (kacheln!)
  - [ ] `ElementRenderer` — Typverzweigung aus `renderEl`
  - [ ] `WindowRenderer` — ganzes Fenster → `SKBitmap`
- [ ] Vorschau-Control in der App (SKBitmap anzeigen, Element-Auswahl)
- [ ] Eigenschaften-Editor (Baum + Feldbearbeitung → XML-Baum)
- [ ] Speichern/Export (einzelne XML + ZIP)
- [ ] Prüfbericht (fehlende Vorlagen/Texturen)
- [ ] `ClientLoadAction` (aus Spielordner laden)
- [ ] `CreateFontAction` (TTF erzeugen)
- [ ] Integrationstest gegen echtes Paket (check.js-Idee, siehe pruefung.md)

---

## Offene Fragen / Prüfpunkte

- SkiaSharp `GetPixel` bei `SKAlphaType.Unpremul`: liefert es straight
  Alpha wie in den Dekoder-Tests erwartet? Beim ersten Testlauf klären
  (SKILL §6.1). **Noch offen.**
- Paketversionen in den `.csproj` sind plausible Stände, ggf. beim Restore
  anheben (Avalonia 11.x, Velopack). **Noch offen.**
- `XDocument`-Serialisierung vs. saubere Diffs beim Speichern
  (ARCHITEKTUR §6). Entscheidung fällt erst beim Export-Feature.

---

## Entscheidungen (damit sie nicht neu diskutiert werden)

- Sprache/Stack: **C# / .NET, Avalonia, SkiaSharp.** Grund: ein Skia-
  Backend zeichnet plattformgleich. Tauri/WebView verworfen.
- Updates: **Velopack** (Windows exe/Setup, Linux AppImage).
- `Core` bleibt **UI-frei** (nur SkiaSharp), damit Tests headless laufen.
- Zielframework **zentral** in `Directory.Build.props` (aktuell `net8.0`).
- Referenzdaten als **eingebettete JSON**, nicht als Code.
- Maßgebliche Verhaltensreferenz: **`reference-original/daoc-ui-editor.html`**.

---

## Sitzungs-Logbuch (neueste zuerst)

### 2026-07-22 — Grundgerüst
Repo von der HTML-Fassung aufgesetzt. Core mit Dekodern, Ingest, Modell,
Referenzdaten portiert und getestet. Avalonia-App mit Paketauswahl und
Fensterliste. Velopack verdrahtet. Doku (README, ARCHITEKTUR, RELEASE,
CONTRIBUTING) und Skill geschrieben. Original als Referenz beigelegt.
Erster Git-Commit auf `main`. **Nicht** kompiliert (kein SDK in der
Umgebung) — Build-Prüfung steht aus.
Nächster Schritt: `Slicer` in `Core/Render/`.
