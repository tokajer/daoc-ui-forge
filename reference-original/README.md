# Ursprungsfassung (maßgebliche Referenz)

Diese Dateien sind die ursprüngliche Ein-Datei-HTML-App und ihre
Prüfskripte. Sie sind die **maßgebliche Referenz** für jedes Verhalten
der Desktop-Portierung. Beim Portieren gilt: erst hier nachsehen, dann
übertragen.

- `daoc-ui-editor.html` — die vollständige Original-App (~3500 Zeilen).
  Enthält alle Format-Eigenheiten, Dekoder, Rendering und Referenzdaten.
- `features.js`, `check.js`, `audit.js` — die Node-Prüfskripte des
  Originals. Ihre Idee wird in der Portierung durch xUnit-Tests ersetzt
  (siehe `.claude/skills/daoc-format/pruefung.md`).
- `README-original.md` — die ursprüngliche Bedienungsanleitung.

Diese Dateien werden **nicht** gebaut und sind nicht Teil der Anwendung.
Sie liegen bei, damit die Portierung jederzeit gegen das Original
abgeglichen werden kann, ohne aus dem Gedächtnis zu rekonstruieren.
