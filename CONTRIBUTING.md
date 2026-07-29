# Mitwirken

## Erste Schritte

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/DaocUiWerkstatt.App
```

## Wichtigste Regel

Vor Arbeiten an Ingest, Rendering, Dekodern oder Geometrie **den Skill
lesen**: `.claude/skills/daoc-format/SKILL.md`. Er enthält Ziel, Quelle
und die nicht offensichtlichen Format-Eigenheiten des DAoC-UI-Formats,
die schon einmal teuer wiederentdeckt wurden.

Die maßgebliche Referenz für jedes Verhalten ist die ursprüngliche
HTML-Fassung `daoc-ui-editor.html`. Im Zweifel dort nachsehen, nicht aus
dem Gedächtnis rekonstruieren.

## Grundsätze

- `DaocUiWerkstatt.Core` referenziert **keine** UI-Bibliothek. Diese
  Trennung hält die Formatlogik headless testbar.
- Jede portierte Einheit bekommt einen Test, der ihren Kernfall
  festnagelt — bevor sie als fertig gilt.
- Textblöcke nie über Zeichenpositionen ersetzen, immer über eindeutige
  Suchmuster (Lehre aus dem Original).
- Echte UI-Pakete nicht einchecken (fremdes Urheberrecht). Lokale
  Testpakete in `testpackages/` (steht in `.gitignore`).

## Stil

`.editorconfig` wird angewandt: 4 Leerzeichen in C#, 2 in XML/JSON/YAML,
dateiweite Namespaces, System-Usings zuerst.
