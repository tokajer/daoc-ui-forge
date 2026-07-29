---
name: daoc-format
description: >
  Wissensspeicher für die Weiterentwicklung der DAoC UI Werkstatt
  (Desktop-Portierung nach C#/.NET, Avalonia, SkiaSharp). Enthält Ziel,
  Quelle, Architekturentscheidungen und die mühsam erarbeiteten
  Eigenheiten des DAoC-UI-Formats. IMMER konsultieren, bevor an Ingest,
  Rendering, Dekodern oder Geometrie gearbeitet wird — diese Regeln sind
  nicht offensichtlich und schon einmal teuer wiederentdeckt worden.
---

# DAoC UI Werkstatt — Entwickler-Skill

## 1. Ziel

Eine plattformübergreifende Desktop-Anwendung (Windows + Linux), die
DAoC-Oberflächenpakete lädt, die Fenster **pixelgenau wie im Spiel**
zeichnet und das Bearbeiten von Fenstern, Elementen, Vorlagen, Farben und
Texturen erlaubt. Ergebnis wird als geänderte XML-Dateien oder als ZIP
ausgegeben.

Vorbild ist DAoCEd von Brad Townsend. Vorgänger dieses Projekts ist eine
vollständige Ein-Datei-HTML-App (`daoc-ui-editor.html`, ~3500 Zeilen), die
offline im Browser lief. Diese Desktop-Fassung übernimmt deren gesamte
Formatlogik und hebt zwei Grenzen auf, die nur der Browser hatte.

## 2. Quelle

Die HTML-Fassung ist die **maßgebliche Referenz** für jedes Verhalten.
Wenn beim Portieren etwas unklar ist, gilt: erst im Original nachsehen,
dann übertragen — nicht aus dem Gedächtnis rekonstruieren.

- Original: `daoc-ui-editor.html` (im ursprünglichen Repo `daoc-ui-werkstatt.zip`)
- Architektur-/Formatnotizen des Originals: dort `docs/ARCHITEKTUR.md`
- Prüfskripte des Originals: `tools/features.js`, `check.js`, `audit.js`
- DAoC-Doku: <https://www.darkageofcamelot.com/xml-user-interface/>

Portierte Entsprechungen im aktuellen Repo:

| Original (JS)                       | Portiert (C#)                                   | Status |
|-------------------------------------|-------------------------------------------------|--------|
| `decodeTGA`                         | `Core/Formats/TgaDecoder.cs`                    | fertig, getestet |
| `decodeDDS`                         | `Core/Formats/DdsDecoder.cs`                    | fertig, getestet |
| `ttfLineHeight`                     | `Core/Formats/TtfMetrics.cs`                    | fertig, getestet |
| `putImageData` + Spiegeln           | `Core/Formats/BitmapBuilder.cs`                 | fertig |
| `ingest`, `findTpl`                 | `Core/Ingest/PackageLoader.cs`                  | fertig, getestet |
| `normPath`, `findFile`              | `Core/Ingest/FileResolver.cs`                   | fertig |
| `tx`, `sub`, `nameOf`               | `Core/Model/Xml.cs`                             | fertig |
| `windows[]`, `templates{}`, `fonts{}` | `Core/Model/Package.cs`, `WindowDef.cs`       | fertig |
| `A`, `COLORS`, `EVENTS`, `BUFFERS`  | `Core/Reference/*.json` + `ReferenceData.cs`    | fertig |
| `slice`, `loadTex`                  | `Core/Render/TextureCache.cs`                   | fertig, indirekt getestet |
| `drawHResize/VResize/FullResize/Area`| `Core/Render/NineSlice.cs`                     | fertig, indirekt getestet |
| `num`, `pt`, `rgba`, `Math.round`   | `Core/Render/RenderMath.cs`                     | fertig, getestet |
| `fontInfo`, `fontPx`, `fontLine`    | `Core/Render/FontProvider.cs`                   | fertig, getestet |
| Label-Zeichnen (CSS-Zeilenkasten)   | `Core/Render/TextDrawer.cs`                     | fertig, indirekt getestet |
| `adapterOf`, `dummyFor`             | `Core/Render/SampleData.cs`                     | fertig, getestet |
| globale Schalter, DOM-Knoten        | `Core/Render/RenderContext.cs`, `RenderOptions.cs` | fertig |
| CSS-Behelfe (Streifen, Rahmen)      | `Core/Render/Placeholders.cs`                   | fertig |
| `renderEl` (Kern, Typverzweigung)   | `Core/Render/ElementRenderer{,.Images,.Text,.Controls}.cs` | fertig, getestet |
| `renderWindow`                      | `Core/Render/WindowRenderer.cs`                 | fertig, getestet |
| `check.js` (Rauchtest am Paket)     | `tools/DaocUiWerkstatt.Rauchtest`, `EchtesPaketTests.cs` | fertig |
| Vorschau-Control, Reiterleiste      | `App/` — **offen, als Nächstes**                | **offen** |
| Eigenschaften/Baum/Listen/Speichern | `App/` (Avalonia-ViewModels)                    | **offen** |
| `ClientLoadAction` (Spielordner)    | neu in Desktop möglich                          | **offen** |
| `CreateFontAction` (TTF erzeugen)   | neu in Desktop möglich                          | **offen** |

## 3. Technische Entscheidungen (und warum)

- **C# / .NET, Avalonia, SkiaSharp.** Ein einziges Rendering-Backend
  (Skia) zeichnet auf Windows und Linux identisch. Das ist bei einem
  pixelgenauen UI-Nachbau der entscheidende Punkt. Tauri/WebView wurde
  verworfen, weil Windows (WebView2) und Linux (WebKitGTK) sich genau in
  der Darstellung unterscheiden.
- **Core ohne UI-Referenz.** `DaocUiWerkstatt.Core` referenziert nur
  SkiaSharp, niemals Avalonia. So laufen Format-Tests headless. Das ist
  die Regressionsprüfung, die im Original einen stillen Funktionsverlust
  aufdeckte (siehe `features.js`). Diese Trennung nicht aufweichen.
- **Zielframework zentral** in `Directory.Build.props`. Umstieg auf .NET 10
  = eine Zeile.
- **Referenzdaten als eingebettete JSON**, nicht als Codeblock. Die
  DAoCEd-Tabellen sind groß und reine Daten.
- **Standardbibliothek statt Fremdpaketen**, wo möglich:
  `System.IO.Compression` (ZIP), `System.Xml.Linq` (XML).
- **Updates über Velopack.** Windows = Setup/exe, Linux = AppImage.
  `VelopackApp.Build().Run()` MUSS vor jeder Avalonia-Initialisierung in
  `Program.Main` laufen. Feed-Quelle (GitHub Releases) in
  `App/UpdateService.cs`, `RepoUrl`.

## 4. DAoC-Format — die harten Regeln

Diese Punkte sind mühsam erarbeitet. Beim Weiterbauen unbedingt erhalten.
Details und Herkunft in `docs/ARCHITEKTUR.md` §3; hier die Kurzfassung als
Checkliste.

### Laden
- **uimain.xml im Paket ist nicht maßgeblich** — der Patch überschreibt
  sie. Nicht als Include-Wurzel verwenden.
- **Nur XML im Wurzelordner laden** (geringste Pfadtiefe). Unterordner
  (`NF`, `OF`, `Options`) sind Varianten → überspringen. Ein früherer
  Include-Ketten-Ansatz versteckte 54 von 107 Fenstern.
- Vorlagen **generisch** einsammeln: alles, was auf `Template` endet
  (außer `WindowTemplate`). Feste Typliste übersieht welche (~40 Typen).

### Namen
- Fenster-Kennung ist `<Name>` bzw. Kurzform `<n>`, **nicht** `<WindowId>`
  (nicht eindeutig — vier Fenster teilen sich eine in `context_window.xml`).
- Bei doppelten Vorlagennamen gewinnt die **zuletzt geladene**.
- Groß-/Kleinschreibung irrelevant → `ByNameLc`.

### Geometrie (kommt beim Rendering-Port dran)
- `OffsetRight`/`OffsetBottom` sind **Verankerungen**, keine gespiegelten
  Positionen. `OffsetBottom` misst immer vom unteren Rand. `OffsetRight`
  **nur** ohne `TopLeft` anwenden, sonst kippen Knopfreihen.
- `TitleHeight` ist eine **Ziehzone**, kein sichtbarer Balken. Nicht malen.
- `GrowWidth`/`GrowHeight`: Element füllt Fenster. Bei Inhaltsberechnung
  zählt nur der **Startpunkt**, sonst schaukelt sich die Größe hoch.
- Inhaltsausdehnung nur aus **sichtbaren** Elementen (versteckte Reiter
  würden das Fenster dehnen).
- `<Height>` bei Labels ist ein **Beschneidungsrahmen**, keine
  Layoutgröße. Überlappungen sind normal.

### Schrift
- `<TTFFont><Height>` ist die **Zeilenhöhe in Pixeln**, nicht die
  Schriftgröße. Schriftgröße = `Height / Zeilenhöhe_em`, wobei
  `Zeilenhöhe_em = (ascender − descender + lineGap) / unitsPerEm`
  (aus `TtfMetrics.LineHeightEm`). Ohne Umrechnung ~25 % zu groß.

### Texturen
- TGA/DDS werden selbst dekodiert (fertig). Neun-Felder-Hintergründe
  (`FullResizeImage`) werden **gekachelt, nicht gedehnt**.
- Texturen mit Verweis auf den Atlantis-Spielordner
  (`atlantis/emoticons.tga`, `atlantis/smallarrows.dds`) sind **korrekt**,
  nur ohne Spielordner nicht ladbar → Element schraffiert markieren, im
  Prüfbericht getrennt ausweisen. (In der Desktop-Fassung via
  `ClientLoadAction` später doch ladbar.)

### Zustände und Adapter
- Statuseffekt-Vorlagen (`*_mez`, `*_diz`, `*_psn`, `*_ns`): Effekt N auf
  Sprite-Stufe N, Stufe 0 leer. Zwei Familien mit 16-px- bzw. 10-px-Zeilen.
- Mehrstufige `StatusIcon`: `Stufe = round(Wert/Max × (Stufen−1))`.
- `<ColorAdapter>group_colorN` überschreibt festes `<Color>`.
- Laufzeitfelder (`StateAdapterName`, `OnHeaderClickEvent`, `BufferName`)
  ohne Spiel wirkungslos, aber im Editor bearbeitbar.

## 5. Fallen aus dem Original (nicht wiederholen)

- **Textblöcke nie über Zeichenpositionen ersetzen**, immer über
  eindeutige Suchmuster. Im Original wurde so `colorRow` samt Aufrufen
  überschrieben, ohne dass Syntax- oder ID-Prüfung anschlug.
- Im Original war `renderWindow` `async` und wurde ohne `await`
  aufgerufen; ein `renderSeq`-Zähler brach überholte Läufe ab. **In der
  C#-Fassung Texturen vorab laden und synchron zeichnen** — dann entfällt
  diese Nebenläufigkeitsfalle. Falls doch async gerendert wird, den
  Abbruchmechanismus nachbauen.
- **`Math.Round` ist nicht `Math.round`.** C# rundet bankerskonform
  (0,5 → 0), JavaScript immer aufwärts (0,5 → 1), und im Negativen weichen
  beide zusätzlich ab (−1,5 → −2 gegen −1). Wo das Original rundet, gehört
  `RenderMath.JsRound` hin — sonst sitzen zentrierte Elemente und
  Sprite-Stufen einen Pixel daneben. 2026-07-29 beim `ElementRenderer`
  eingeführt und mit Test abgesichert.
- **`childElementCount` im Original heißt nicht „es wurde etwas
  gezeichnet".** `drawHResize`/`drawVResize`/`drawFullResize`/`drawArea`
  geben immer einen Host-`<div>` zurück, den der Aufrufer meist
  bedingungslos anhängt. Die Zahl ist deshalb bei einfachen Bild- und
  Knopfelementen nie 0, und die daran hängende Markierung „Textur nicht im
  Paket" greift ausgerechnet dort nicht, wo sie gedacht war. Nur die
  Zweige, in denen der Autor zusätzlich `if(...childElementCount)`
  geschrieben hat, markieren überhaupt. Wer daraus portiert: erst prüfen,
  was die Bedingung tatsächlich bedeutet.
- **`tx` trimmt — und zerstört damit Ausrichtung.** DAoC-Pakete richten
  Text über führende Leerzeichen aus: `<Data>         %</Data>` in
  `custom3_window.xml` schiebt das Prozentzeichen hinter den Zahlenwert
  davor. Weil `tx` im Original ausnahmslos trimmt, zeigt die HTML-Fassung
  „% 87" statt „87 %". In der C#-Fassung lesen Anzeigetexte
  (`<Data>`/`<Label>`/`<Text>`) darum über **`Xml.TxDisplay`**: einzeilige
  Werte bleiben unangetastet, mehrzeilige werden getrimmt (dort ist der
  Umbruch nur XML-Einrückung). `Xml.Tx` trimmt weiter — Zahlen, Namen und
  Ja/Nein-Felder brauchen das.
- **Eine CSS-Klasse im Original heißt nicht, dass es dazu eine Regel gibt.**
  Die Eckknöpfe des Fensterrahmens (`MoveButton`, `CloseButton`, die
  Resize-Knöpfe) erzeugen `<div class="wbtn wclose">` und Verwandte — im
  ganzen Stilblock steht zu `.wbtn`, `.wmove`, `.wclose`, `.wsize` **keine
  einzige Regel**. Die Knöpfe sind dort also ohne Größe und ohne Farbe,
  sichtbar wird nichts. Wer sie „nachbaut", erfindet Pixel: das Format nennt
  nur `ResizeButtonOffsetX/Y`, keine Größe. Deshalb gibt der
  `WindowRenderer` die Angaben als `WindowChrome` weiter und malt nichts.
  Vor dem Portieren einer CSS-getragenen Darstellung immer erst prüfen, ob
  es die Regel überhaupt gibt.
- **`el.style.width` ist im Original oft leer — und leer zählt als 0.** Die
  Überstandsmessung in `renderWindow` liest die Stilwerte zurück; ohne
  `<Width>` ist da nichts, `parseFloat('')||0` ergibt 0. Im Browser ragte
  der Inhalt dann unbemerkt aus dem Rahmen (nichts schneidet ihn ab), in ein
  Bild passt er aber nicht mehr hinein. Beim Portieren einer Messung, die
  Stilwerte zurückliest, immer fragen, ob dort überhaupt je ein Wert stand.
- **Der Kasten eines Elements ist nicht immer so groß wie `<Width>`.**
  `renderEl` setzt `el.style.width` nur bei `if(w)`. Ohne `<Width>` war der
  Kasten inhaltsbreit (CSS shrink-to-fit) — dort schneidet `overflow:hidden`
  also nichts ab, und waagerechte Ausrichtung bleibt wirkungslos. Wer auf
  0 beschneidet, lässt Textfelder verschwinden. Für die Ausrichtung gilt
  trotzdem weiter `w = 0` (das Original schreibt bewusst `w||0`).

## 6. Bauen und Testen

Der erste echte Build lief am 2026-07-29: **fehlerfrei, 19/19 Tests grün**
auf .NET 10 unter Linux.

Auf der Entwicklungsmaschine ist das System-`dotnet` unter `/usr/bin/dotnet`
verwaist (`dotnet-host` ohne SDK). Vor jedem Aufruf:

```bash
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$HOME/.dotnet:$PATH
```

Damit erledigte Prüfpunkte (nicht neu aufrollen):

1. ~~**SkiaSharp `GetPixel` bei `SKAlphaType.Unpremul`**~~ — liefert
   straight Alpha wie erwartet. Die Dekoderarithmetik bleibt unverändert.
2. ~~**`unsafe`-Block** in `BitmapBuilder`~~ — baut fehlerfrei,
   `AllowUnsafeBlocks` bleibt gesetzt.
3. ~~**Paketversionen**~~ — .NET 10, Avalonia 11.3.18, SkiaSharp 2.88.8.
   `System.Text.Encoding.CodePages` wurde entfernt (ab .NET 10 im
   Framework). Tests brauchen `SkiaSharp.NativeAssets.Linux`, sonst fehlt
   `libSkiaSharp.so` und der headless Testlauf scheitert.

Noch offen:

4. **`XDocument.Parse` mit `PreserveWhitespace`**: prüft, ob die
   Formatierung beim späteren Speichern erhalten bleibt. Für saubere Diffs
   ggf. nur geänderte Knoten textuell ersetzen statt den ganzen Baum neu zu
   serialisieren (siehe `docs/ARCHITEKTUR.md` §4).
5. ~~**Die Render-Schicht hat keinen einzigen Test.**~~ — `ElementRenderer`
   und `WindowRenderer` haben zusammen 46 Fälle, die Geometrieregeln aus §4
   sind festgenagelt. Offen bleiben eigene Tests für `NineSlice`
   (`drawHResize`/`drawVResize`) und `TextureCache`; die laufen bislang nur
   indirekt über die Pixeltests mit.

### Lokale Prüfmittel (beide **gitignoriert**, nicht im Repo)

- **`ui-files/`** — ein echtes UI-Paket. `ui-files/custom` ist das Paket
  (107 Fenster, 1086 Vorlagen, 10 439 Dateien), `ui-files/atlantis` der
  Spielordner. **Immer hiergegen rauchtesten**, bevor eine Änderung an der
  Zeichenschicht als fertig gilt: synthetische Test-XML findet keine
  falschen Annahmen über echte Vorlagenstrukturen. Als Paketwurzel
  `ui-files/custom` laden, nicht `ui-files/` — sonst greift die
  Wurzeltiefen-Regel (§4) falsch und mischt Varianten.
- **`daoced/`** — Original-DAoCEd (Java), 856 MB. Brauchbar sind
  `daoced/data/` (Adapter-, Ereignis-, Pufferlisten, `uimain.xml`) und
  `daoced/help/`.

Der Rauchtest ist ein Werkzeug im Repo:

```bash
dotnet run --project tools/DaocUiWerkstatt.Rauchtest -- ui-files/custom /tmp/vorschau
```

Ohne Zielordner wird nur gezählt, mit Fensternamen als weiteren Argumenten
nur diese als PNG geschrieben. Rückgabewert 1, sobald etwas geworfen hat.
Dieselbe Prüfung läuft als `EchtesPaketTests.cs` im normalen Testlauf mit
(Pfad aus `DAOC_PKG`, Rückfall `ui-files/custom`, ohne Paket still
übersprungen) — dort aber nur mit paketunabhängigen Zusagen, keine festen
Zählwerte.

Stand am 2026-07-29 nach dem `WindowRenderer`: **107 Fenster, 3114
Elemente, 0 Ausnahmen, 0 unbekannte Elementtypen**, 2 fehlende Vorlagen
(beides echte Paketfehler). Die Zahl der Elemente ist niedriger als die
3331 Elementknoten des Pakets, weil 217 davon zu nicht aktiven Reitern
gehören — richtig so.

## 7. Nächste Schritte (empfohlene Reihenfolge)

Die Zeichenschicht ist seit 2026-07-29 vollständig. Ab hier wird die App
gebaut; `Core` bleibt dabei UI-frei (§3).

1. **Vorschau-Control** in der App: das Bild aus `RenderedWindow` anzeigen,
   Klick über `RenderedElement.Bounds` auf ein Element abbilden. Dabei
   `RenderedWindow.Origin` beachten — 48 der 107 Fenster des Testpakets sind
   größer als deklariert (der Kompass: 14 × 14 deklariert, 66 × 66
   gezeichnet), Mauskoordinaten sind also keine Fensterkoordinaten.
   Reiterleiste aus `Tabs`/`ActiveTab` (im Original `drawTabBar`); ein
   Reiterwechsel setzt `RenderOptions.ActiveTab` und zeichnet neu.
2. **Eigenschaften-Editor**: Baumansicht + Feldbearbeitung, Änderungen auf
   den XML-Baum.
3. **Speichern/Export**: einzelne XML oder ZIP.
4. **Prüfbericht**: `RenderedWindow.Failures`, `MissingTemplateCount`,
   `Clipped` sowie `Package.MissingTemplates`/`MissingTextures`. Dabei `none`
   und nicht deklarierte Namen herausfiltern — originalgetreu, aber Rauschen.
5. **Neue Funktionen**: `ClientLoadAction` (aus Spielordner laden),
   `CreateFontAction` (TTF erzeugen).

Nach jeder Render-Änderung die portierten Prüfungen laufen lassen (siehe
`.claude/skills/daoc-format/pruefung.md`).

## 8. Sitzungskontinuität (WICHTIG)

Damit nach einem verlorenen Chat oder einer abgebrochenen Coding-Session
nahtlos weitergearbeitet werden kann, wird der Stand fortlaufend in
`FORTSCHRITT.md` (im Repo-Wurzelverzeichnis) festgehalten.

**Zu Beginn jeder Sitzung:**
1. `FORTSCHRITT.md` lesen — zeigt den momentanen Stand, das nächste
   To-do und offene Prüfpunkte.
2. Diesen Skill lesen (Format-Regeln, Entscheidungen).
3. Bei Unklarheit die Original-HTML in `reference-original/` heranziehen.

**Während der Sitzung:**
- Getroffene Entscheidungen sofort im Abschnitt „Entscheidungen" von
  `FORTSCHRITT.md` notieren, nicht erst am Ende.

**Am Ende jeder Sitzung `FORTSCHRITT.md` aktualisieren:**
- „Datum der letzten Aktualisierung" und „Aktuelle Phase" setzen.
- Erledigte Punkte in „Fertig" abhaken, neue offene Punkte ergänzen.
- Neuen Logbuch-Eintrag oben anfügen: Was gemacht, was als Nächstes.
- Offene Fragen/Prüfpunkte aktuell halten.
- Änderungen committen (aussagekräftige Nachricht auf Deutsch).

So genügt beim Wiedereinstieg das Repo allein — der Gesprächsverlauf wird
nicht gebraucht. Der passende Wiedereinstiegs-Prompt steht in
`docs/WIEDEREINSTIEG.md`.
