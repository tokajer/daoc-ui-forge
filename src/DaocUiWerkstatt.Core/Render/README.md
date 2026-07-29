# Render-Schicht (im Aufbau)

Hier entsteht die Portierung der Zeichenschicht aus der HTML-Fassung.
Reihenfolge und Vorgaben stehen im Skill
(`.claude/skills/daoc-format/SKILL.md`, §7) und in
`docs/ARCHITEKTUR.md` §5.

Vorhanden:

- `RenderMath.cs` — `num` / `pt` / `rgba`. `Num` bildet `parseFloat` nach.
- `TextureCache.cs` — `slice` / `loadTex`: dekodierte Texturen mit Cache,
  Ausschnitt direkt auf die Zielfläche. (Hieß in der Planung `Slicer`;
  Laden und Ausschneiden gehören zusammen, weil der Cache dazwischen sitzt.)
- `NineSlice.cs` — `drawHResize` / `drawVResize` / `drawFullResize` /
  `drawArea` (dehnbare Bereiche werden gekachelt, nicht gedehnt).
- `FontProvider.cs` — Schriftschnitt und Größe. `<Height>` ist die
  Zeilenhöhe, nicht die Schriftgröße.
- `TextDrawer.cs` — Labels mit halbem Durchschuss und 1-px-Schatten.
- `SampleData.cs` — `adapterOf` / `dummyFor`: Beispielinhalte für Felder,
  die im Spiel erst die Engine füllt. Verändert die XML nie.
- `RenderContext.cs`, `RenderOptions.cs` — ersetzen die globalen Variablen
  des Originals; `RenderedElement` ersetzt dessen DOM-Knoten.

- `Placeholders.cs` — die Behelfsdarstellungen, die im Original CSS waren:
  Streifenmuster für „Inhalt kommt erst im Spiel", gestrichelte Rahmen für
  fehlende Vorlagen, Verläufe als Ersatz fehlender Knopfbilder.
- `ElementRenderer.cs` + `.Images` / `.Text` / `.Controls` — `renderEl`,
  alle 24 Elementtypen. Nach Familien aufgeteilt, weil eine Datei mit 1400
  Zeilen nicht mehr lesbar wäre. Der Kopfkommentar in `ElementRenderer.cs`
  erklärt, warum der Inhalt aufgezeichnet und erst danach verschoben wird —
  das bitte vor Umbauten lesen.

Noch zu bauen:

- `WindowRenderer.cs` — ganzes Fenster mit Reitern, Ausrichtung,
  Eckknöpfen. Ergebnis als `SKBitmap` (Original Zeile 1991–2186).

Synchron zeichnen: Im Original war das `async` und brauchte einen
`renderSeq`-Abbruchzähler. Hier lädt der `TextureCache` vorab, damit
entfällt die Nebenläufigkeit (Skill §5).

Maßgeblich ist immer `daoc-ui-editor.html`. Vor dem Zeichnen die
Geometrie- und Texturregeln im Skill §4 lesen.
