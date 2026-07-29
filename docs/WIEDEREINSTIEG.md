# Wiedereinstiegs-Prompt

Wenn ein Chat oder eine Coding-Session verlorengeht: neuen Chat öffnen,
das Repo-Zip hochladen (oder das Repo öffnen) und den folgenden Text als
erste Nachricht senden. Er bringt Claude in genau den Stand, an dem wir
zuletzt waren.

---

## Zum Kopieren

```
Wir entwickeln gemeinsam die "DAoC UI Werkstatt" weiter — eine Desktop-
Portierung (C#/.NET, Avalonia, SkiaSharp) eines Editors für Dark-Age-of-
Camelot-Oberflächenpakete. Ich habe dir das Repo hochgeladen.

Bitte arbeite so:
1. Lies zuerst FORTSCHRITT.md im Wurzelverzeichnis — dort steht der
   aktuelle Stand, das nächste To-do und offene Prüfpunkte.
2. Lies dann .claude/skills/daoc-format/SKILL.md (Ziel, Quelle,
   Format-Regeln, Entscheidungen) und pruefung.md.
3. Die maßgebliche Referenz für jedes Verhalten ist die Original-App
   unter reference-original/daoc-ui-editor.html. Im Zweifel dort
   nachsehen statt aus dem Gedächtnis zu rekonstruieren.

Halte dich an die Grundsätze: Core bleibt UI-frei und testbar, jede
portierte Einheit bekommt einen Test, Textblöcke nur über eindeutige
Suchmuster ersetzen.

Aktualisiere FORTSCHRITT.md am Ende unserer Sitzung (erledigte Punkte,
neuer Logbuch-Eintrag, nächster Schritt) und committe nicht die Änderungen.

Sag mir zu Beginn kurz, wo wir laut FORTSCHRITT.md stehen und was der
nächste sinnvolle Schritt ist. Dann fangen wir damit an.
```

---

## Tokens sparen

- Für jede größere Etappe (z. B. die Render-Schicht) einen **neuen Chat**
  beginnen und das Repo neu hochladen. Der alte Gesprächsverlauf wird
  nicht gebraucht — `FORTSCHRITT.md` und der Skill liefern den Kontext
  kompakt.
- Nicht die ganze Original-HTML einlesen lassen, wenn nur eine Funktion
  gebraucht wird. Claude kann gezielt die betreffenden Zeilen ansehen.
