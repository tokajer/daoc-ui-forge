# Prüfung und Arbeitsweise beim Portieren

Ergänzung zu `SKILL.md`. Wie im Original wird vor jeder Auslieferung
geprüft — nur laufen die Prüfungen jetzt als xUnit-Tests statt als
Node-Skripte.

## Vor jeder Änderung

1. Betroffene Original-Funktion in `daoc-ui-editor.html` lesen. Das
   Original ist maßgeblich.
2. Portieren, dabei die Format-Regeln aus `SKILL.md` §4 einhalten.
3. Test schreiben oder erweitern, **bevor** die Änderung als fertig gilt.

## Prüfen

```bash
dotnet test
```

Die Suite deckt bislang ab: TGA/DDS-Dekoder, TTF-Metrik, Ingest
(Wurzelfilter, `<n>`-Kurzform, „letzte Vorlage gewinnt", `WindowId` nicht
als Kennung), Referenzdaten. Beim Ausbau der Render-Schicht jeweils
mitwachsen lassen.

## Was aus dem Original noch als Test nachzubauen ist

Das Original hatte drei Node-Skripte. Ihre Idee überträgt sich so:

- **`features.js`** (68 Merkmale + Syntax + IDs): In C# ersetzt der
  Compiler die Syntax-/ID-Prüfung. Das „alle Funktionen noch vorhanden"
  wird durch Tests pro portierter Einheit abgedeckt. Beim Hinzufügen einer
  Render-Funktion einen Test ergänzen, der ihren Kernfall festnagelt.
- **`check.js`** (Render-Abdeckung an einem echten Paket): **erledigt
  2026-07-29**, zweigeteilt. `tools/DaocUiWerkstatt.Rauchtest` ist das
  Werkzeug zum Ansehen (Zahlen und PNG je Fenster),
  `EchtesPaketTests.cs` dasselbe im Testlauf. Der Test prüft absichtlich nur
  paketunabhängige Zusagen — keine Ausnahme, kein unbekannter Elementtyp,
  jede Elementlage innerhalb des Bildes, mindestens 80 % der Elementknoten
  gezeichnet. Feste Zählwerte wären mit einem anderen Paket bedeutungslos.
  Referenzwerte des Originals mit dem Paket *TokaZerkUI*: 121 Fenster, 35
  mit leeren Elementen, 111 leere Elemente (alle geprüft und legitim).
- **`audit.js`** (nicht ausgewertete XML-Felder): optionaler Test, der
  meldet, welche XML-Felder der Renderer ignoriert — nützlich, um
  Lücken zu finden.

Echte UI-Pakete **nicht** ins Repo einchecken (fremdes Urheberrecht). Für
lokale Integrationstests einen Ordner `testpackages/` nutzen; er ist in
`.gitignore`. Den Pfad über eine Umgebungsvariable (z. B. `DAOC_PKG`)
beziehen, damit die Tests ohne Paket sauber übersprungen werden.

## Golden-Image-Vergleich (empfohlen für Rendering)

Der stärkste Schutz gegen Render-Regressionen: einmal ein bekannt gutes
Fenster als PNG festhalten, danach bei jeder Änderung pixelweise
vergleichen. SkiaSharp kann `SKBitmap` direkt als PNG schreiben. Toleranz
klein halten (wenige Farbstufen), sonst schlüpfen Fehler durch.
