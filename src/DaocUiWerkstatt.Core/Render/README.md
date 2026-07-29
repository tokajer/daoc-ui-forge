# Render-Schicht (im Aufbau)

Hier entsteht die Portierung der Zeichenschicht aus der HTML-Fassung.
Reihenfolge und Vorgaben stehen im Skill
(`.claude/skills/daoc-format/SKILL.md`, §7) und in
`docs/ARCHITEKTUR.md` §5.

Geplante Dateien:

- `Slicer.cs` — Sprite-Ausschnitt aus einer dekodierten Textur, mit
  Cache. Entspricht `slice` / `loadTex` des Originals.
- `NineSlice.cs` — `drawHResize` / `drawVResize` / `drawFullResize`
  (Neun-Felder wird gekachelt, nicht gedehnt).
- `ElementRenderer.cs` — Kern: Typverzweigung aus `renderEl`.
- `WindowRenderer.cs` — ganzes Fenster mit Reitern, Ausrichtung,
  Eckknöpfen. Ergebnis als `SKBitmap`.

Maßgeblich ist immer `daoc-ui-editor.html`. Vor dem Zeichnen die
Geometrie- und Texturregeln im Skill §4 lesen.
