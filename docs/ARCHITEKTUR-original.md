# DAoC UI Werkstatt — Architektur

Stand: 2026-07-21 · Zielgruppe: Weiterentwicklung, insbesondere ein
möglicher Umbau weg vom Browser (Desktop-Anwendung).

Das Werkzeug ist eine einzelne HTML-Datei (~180 KB) ohne externe
Abhängigkeiten. Es liest DAoC-Oberflächenpakete (XML + Texturen +
Schriften) und zeichnet die Fenster so, wie sie im Spiel aussehen.

---

## 1. Überblick

```
Paket (Ordner oder ZIP)
   |
   v
[ ingest ]  Dateien einsammeln, XML parsen
   |
   +--> templates{}   Vorlagen nach Typ und Name
   +--> windows[]     Fenster
   +--> textures{}    Texturname -> Dateipfad
   +--> fonts{}       Schriftname -> Datei + Höhe
   |
   v
[ renderWindow ]  ein Fenster zeichnen
   |
   +--> renderEl()      je Element, nach Typ verzweigt
          +--> drawArea / drawHResize / drawVResize / drawFullResize
                 +--> slice()  Sprite-Ausschnitt aus Textur
                        +--> loadTex()  TGA/DDS dekodieren
```

Alles läuft im Speicher; erst beim Speichern werden XML-Dateien
serialisiert.

---

## 2. Zentrale Datenstrukturen

| Name | Inhalt |
|---|---|
| `windows[]` | `{id, name, wid, file, doc, node, dirty, text}` — ein Eintrag je `<WindowTemplate>` |
| `templates{}` | `templates['ButtonTemplate']['mein_knopf'] = <Element>` |
| `byName{}` / `byNameLc{}` | typunabhängiger Schnellzugriff auf Vorlagen (case-insensitiv) |
| `textures{}` / `texturesLc{}` | Texturname → Pfad aus `<Texture><File>` |
| `fonts{}` | Schriftname → `{file, height, bold, family, lineHeight}` |
| `tabList[]` / `tabMap{}` | Reiter des aktuellen Fensters, ControlId → Reiter-IDs |
| `missingTpls` / `missingTex` | Sets für den Prüfbericht |
| `A`, `COLORS`, `EVENTS`, `BUFFERS` | Referenzdaten aus DAoCEd (Beispielwerte, Farben, Ereignisse, Chatpuffer) |

`doc` ist ein DOM-Dokument; alle Änderungen gehen direkt auf diesen
Baum. Das ist der Grund, warum Speichern so einfach ist: der Baum wird
serialisiert, nichts wird nachgeführt.

---

## 3. Wichtige Erkenntnisse über das DAoC-Format

Diese Punkte sind mühsam erarbeitet und beim Umbau unbedingt zu
erhalten. Die meisten stammen aus der offiziellen Doku
(<https://www.darkageofcamelot.com/xml-user-interface/>) oder aus der
Zerlegung von DAoCEd.

### 3.1 Dateien und Laden
- Die `uimain.xml` **im Paket** ist nicht maßgeblich. Sie darf laut Doku
  nicht verändert werden (der Patch überschreibt sie). Maßgeblich ist
  die `uimain.xml` des Spiels.
- Ein Paket enthält **nur die Dateien, die man ändern will**. Alles
  Übrige holt das Spiel aus dem Atlantis-Ordner.
- **Konsequenz:** Wir laden alle XML-Dateien im Wurzelordner des Pakets.
  Unterordner (`NF`, `OF`, `Options`) sind Varianten und bleiben außen vor.
- Ein früherer Ansatz über die `<Include>`-Kette versteckte 54 von 107
  Fenstern (u. a. Community und Training) — nicht wieder einführen.

### 3.2 Namen
- `<Name>` ist die Kennung eines Fensters, **nicht** `<WindowId>`.
  `WindowId` ist nicht eindeutig: In `context_window.xml` tragen vier
  Fenster dieselbe `WindowId`, aber verschiedene Namen.
- Manche Pakete schreiben `<n>` statt `<Name>` (Kurzform). `nameOf()`
  liest beides.
- Bei doppelten Vorlagennamen gewinnt laut Doku die **zuletzt geladene**.
- Groß-/Kleinschreibung ist irrelevant → `byNameLc`.

### 3.3 Geometrie
- `OffsetRight`/`OffsetBottom` sind **Verankerungen**, keine gespiegelten
  Positionen: Sie legen fest, an welchem Rand das Element beim
  Vergrößern klebt.
  - Senkrecht: `OffsetBottom` misst immer vom unteren Rand — auch
    zusammen mit `TopLeft` (Fußzeile in custom3).
  - Waagerecht: `OffsetRight` **nur** ohne `TopLeft`. Sonst würden
    Knopfreihen wie in `stats_index_window` in der Reihenfolge kippen.
- `TitleHeight` ist eine **Ziehzone**, kein sichtbarer Balken. Früher
  wurde hier ein grauer Balken gezeichnet, der flache Fenster verdeckte.
- `GrowWidth`/`GrowHeight`: Element füllt das Fenster. Bei der
  Inhaltsberechnung zählt nur der **Startpunkt** solcher Elemente, sonst
  schaukelt sich die Größe hoch.
- Die Inhaltsausdehnung darf **nur sichtbare Elemente** einbeziehen.
  Sonst dehnen versteckte Reiter das Fenster (Community: 690 statt 605).
- `<Height>` bei Labels ist ein **Beschneidungsrahmen**, keine Layoutgröße.
  185 von 944 Labels überlappen sich senkrecht — das ist normal.

### 3.4 Schrift
- `<TTFFont><Height>` ist die **Zeilenhöhe**, nicht die Schriftgröße.
- Umrechnung: `Schriftgröße = Height / Zeilenhöhe`, wobei die Zeilenhöhe
  aus den TTF-Metriken kommt: `(ascender - descender + lineGap) / unitsPerEm`.
- Die Schriften dieses Pakets: 1,30 em → `Height 12` ergibt ~9,2 px.
  Ohne Umrechnung wird alles ~25 % zu groß gezeichnet.
- `ttfLineHeight()` liest `head`- und `hhea`-Tabelle direkt aus der TTF.

### 3.5 Texturen
- Browser können TGA und DDS nicht nativ → eigene Dekoder
  (`decodeTGA`: Typ 2 und 10/RLE, 24/32 Bit; `decodeDDS`: DXT1/3/5, BGRA).
- Zwei Texturen des Pakets verweisen auf den Spielordner
  (`atlantis/emoticons.tga`, `atlantis/smallarrows.dds`). Das ist
  **korrekt**, nur hier nicht ladbar → Elemente werden schraffiert
  markiert (`.el.notex`), im Prüfbericht getrennt ausgewiesen.
- Neun-Felder-Hintergründe (`FullResizeImage`) werden gekachelt, nicht
  gedehnt. Das ist geprüft und richtig — `g_window_background_transparent`
  ist absichtlich fast durchsichtig.

### 3.6 Zustände und Adapter
- Statuseffekt-Vorlagen (`*_mez`, `*_diz`, `*_psn`, `*_ns`): Effekt N
  liegt auf Sprite-Stufe N, Stufe 0 ist leer. Gilt für beide Familien
  (`toka_statuseffects_*` mit 16-px-Zeilen, `health_status_*` mit 10 px).
- Mehrstufige `StatusIcon` mit Adapter: `Stufe = round(Wert/Max × (Stufen-1))`.
- `<ColorAdapter>group_colorN` überschreibt die feste `<Color>`.
- Reine Laufzeitfelder (`StateAdapterName`, `BaseAdapterName`,
  `OnHeaderClickEvent`, `BufferName`) haben ohne Spiel keine Wirkung,
  sind aber im Eigenschaften-Bereich bearbeitbar.

---

## 4. Browser-Abhängigkeiten (für den Umbau)

Diese Stellen müssten bei einem Wechsel auf Desktop ersetzt werden.
Sie sind bewusst eng begrenzt.

| Stelle | Verwendet | Ersatz z. B. |
|---|---|---|
| `readZip` / `inflateRaw` | `DecompressionStream('deflate-raw')` | Zip-Bibliothek der Zielsprache |
| `loadTex` | `Canvas`, `ImageData` | Bildbibliothek |
| `slice` / `draw*` | `Canvas 2D` | Zeichenfläche der Zielsprache |
| `loadFonts` | `FontFace` | Schriftladen der Zielsprache |
| `ingest` | `File`, `webkitdirectory` | Dateisystem-Zugriff (dann auch `ClientLoadAction` möglich) |
| XML | `DOMParser` / `XMLSerializer` | XML-Bibliothek |
| Oberfläche | DOM + CSS | native Widgets |
| `download` | `Blob` + `<a download>` | Datei schreiben |

**Was portabel ist:** die gesamte Formatlogik — `renderEl` mit seiner
Typverzweigung, die Geometrieregeln, `ttfLineHeight`, die Dekoder für
TGA/DDS (reine Byte-Arithmetik), die Referenzdaten. Das ist der
wertvolle Teil und macht den Großteil aus.

**Zwei Funktionen sind nur im Browser unmöglich** und würden bei einem
Umbau von selbst möglich:
- `ClientLoadAction` — direkt aus dem Spielordner laden
- `CreateFontAction` — TTF erzeugen (braucht Schriftbibliothek)

---

## 5. Aufbau der Datei

| Zeilen (ca.) | Inhalt |
|---|---|
| 1–370 | CSS |
| 370–420 | HTML-Gerüst |
| 425–560 | Zustand, Hilfsfunktionen (`tx`, `sub`, `pt`, `nameOf`, …) |
| 560–620 | Referenzdaten (`A`, `COLORS`, `EVENTS`, `CHATLINES`, `BUFFERS`) |
| 620–780 | Schriften (`fontInfo`, `fontPx`, `ttfLineHeight`, `loadFonts`) |
| 780–1000 | Dekoder TGA/DDS, `loadTex`, `slice` |
| 1000–1130 | ZIP-Leser |
| 1130–1300 | `ingest` — Paket einlesen |
| 1300–1400 | Zeichenhilfen (`drawHResize`, `drawFullResize`, `drawArea`) |
| 1400–1740 | `renderEl` — Kern: je Elementtyp ein `case` |
| 1740–1930 | `renderWindow` — Fenster mit Reitern, Ausrichtung, Eckknöpfen |
| 1930–2160 | Bedienbausteine (`pickFrom`, `comboField`, `colorRow`) |
| 2160–2600 | Eigenschaften, Baumansicht, Listen (Fenster/Vorlagen/Texturen) |
| 2600–3050 | Aktionen, Speichern, Prüfbericht, Menü |

---

## 6. Prüfwerkzeuge

Vor jeder Auslieferung ausführen:

```
node tools/features.js                     # 68 Merkmale + Syntax + IDs
node tools/check.js  /pfad/zum/ui-paket    # Render-Abdeckung
node tools/audit.js  /pfad/zum/ui-paket    # nicht ausgewertete XML-Felder
```

`check.js` und `audit.js` brauchen ein UI-Paket (Argument oder
Umgebungsvariable `DAOC_PKG`). Für `check.js` müssen die Texturen
mitliegen — mit reinen XML-Dateien gilt alles als unsichtbar.

Referenzwerte mit dem Paket *TokaZerkUI* (vollständig, mit Texturen):
121 Fenster, 35 mit leeren Elementen, 111 leere Elemente. Alle 111 sind
geprüft und legitim (Platzhalter, ausgeblendete Reiter usw.).

`features.js` entstand, nachdem beim Umbau des Ladefilters die Funktion
`colorRow` versehentlich überschrieben wurde, ohne dass Syntax- oder
ID-Prüfung anschlugen — alle Aufrufe waren mit verschwunden. Die Prüfung
deckt daher **alle** Funktionen ab, nicht nur die zuletzt gebaute.

**Lehre daraus:** Textblöcke nie über Zeichenpositionen ersetzen, immer
über eindeutige Suchmuster mit `assert`.

---

## 7. Bekannte Grenzen

- Kein Rückgängig (`UndoAction` gibt es auch in DAoCEd nicht).
- Reine Laufzeitfelder werden angezeigt und sind bearbeitbar, aber
  naturgemäß nicht simuliert.
- Unterordner-Varianten (`NF`, `OF`, `Options`) werden bewusst nicht
  geladen — dafür ist ein eigenes Werkzeug vorgesehen.
- `renderWindow` ist `async` und wird an vielen Stellen ohne `await`
  aufgerufen. Ein Zähler (`renderSeq`) bricht überholte Durchläufe ab.
  **Wichtig:** Bei neuen Aufrufstellen diesen Mechanismus beachten,
  sonst zeichnen zwei Durchläufe übereinander.
