# FORTSCHRITT — laufendes Sitzungsprotokoll

> **Zweck.** Diese Datei ist das Gedächtnis über Sitzungen hinweg. Geht
> ein Chat oder eine Coding-Session verloren, lässt sich hier ablesen, wo
> genau weiterzumachen ist. Sie wird **am Ende jeder Sitzung
> aktualisiert** (siehe `.claude/skills/daoc-format/SKILL.md` §8).
>
> Beim Wiedereinstieg zuerst diese Datei lesen, dann den Skill.

---

## Momentaner Stand

**Datum der letzten Aktualisierung:** 2026-07-29
**Aktuelle Phase:** **Die Zeichenschicht ist vollständig.** `WindowRenderer`
portiert und getestet. Als Nächstes: das **Vorschau-Control** in der App —
`SKBitmap` anzeigen, Elemente über `RenderedElement.Bounds` auswählen.
**Branch:** main. Zwei Commits (`523ba09 init`, `2e63bc1 renderEl portiert`);
die Arbeit dieser Sitzung ist auf Wunsch des Nutzers **noch nicht
committet**.
**Baut/Tests laufen durch?** **Ja.** `dotnet build` fehlerfrei (0 Warnungen),
`dotnet test` 66/66 bestanden, .NET 10 auf Linux. Darin enthalten ist ein
Integrationstest gegen das echte Paket. Rauchtest über
`tools/DaocUiWerkstatt.Rauchtest`: **107 Fenster, 3114 Elemente,
0 Ausnahmen, 0 unbekannte Elementtypen.**

> Die 3114 sind kein Verlust gegenüber den 3331 der letzten Sitzung: das
> Paket hat 3331 Elementknoten, 217 davon gehören zu Reitern, die nicht der
> aktive sind. Die zählte der damalige Rauchtest mit, weil er `renderEl`
> ohne Fensterebene aufrief. `<Visible>false</Visible>` kommt im Paket kein
> einziges Mal vor.

> **Build auf dieser Maschine:** Das System-`dotnet` unter `/usr/bin/dotnet`
> ist verwaist (`dotnet-host` ohne SDK, `host/fxr` leer) und bricht mit
> „does not contain any version-numbered child folders" ab. Das SDK liegt
> im Benutzerverzeichnis. Vor jedem Aufruf setzen:
>
> ```bash
> export DOTNET_ROOT=$HOME/.dotnet
> export PATH=$HOME/.dotnet:$PATH
> ```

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
- [x] Umstieg auf **.NET 10** (`Directory.Build.props`, CI, Avalonia 11.3.18)
- [x] `Xml.Tx`/`Sub`/`NameOf` nehmen `null` an (wie `tx` im Original)
- [x] `SkiaSharp.NativeAssets.Linux` in den Tests — sonst kein headless Skia
- [x] Render-Grundlagen `Core/Render/` (siehe unten)

## Render-Schicht (`Core/Render/`, ~2700 Zeilen)

- [x] `RenderMath.cs` — `num`/`pt`/`rgba`; `Num` bildet `parseFloat` nach
      (führender Zahlteil, „16px" → 16, unvollständiger Exponent zählt
      nicht). Dazu **`JsRound`** — siehe „Entscheidungen"
- [x] `TextureCache.cs` — `loadTex` + `slice`. Fehlschläge werden mit
      gecacht; Nächster-Nachbar statt Glättung
- [x] `NineSlice.cs` — `drawHResize`/`drawVResize`/`drawFullResize`/`drawArea`.
      Dehnbare Bereiche werden **gekachelt**, letzte Kachel beschnitten
- [x] `FontProvider.cs` — `fontInfo`/`fontPx`/`fontLine`; `<Height>` ist
      Zeilenhöhe, Schriftgröße = `Height / LineHeightEm`
- [x] `TextDrawer.cs` — Labels mit halbem Durchschuss (CSS-Zeilenkasten
      nachgerechnet), 1-px-Schatten, abweichende Zeilenhöhe für den Chat,
      farbige Textstücke (`DrawRuns`) für Hotspots
- [x] `SampleData.cs` — `adapterOf`/`dummyFor`, Referenzdaten vor Regeln
- [x] `RenderContext.cs` / `RenderOptions.cs` — ersetzen die globalen
      Variablen des Originals; `RenderedElement` ersetzt die DOM-Knoten
- [x] **`Placeholders.cs`** (neu) — die Behelfsdarstellungen, die im
      Original CSS waren: Streifenmuster, gestrichelte Rahmen, Verläufe,
      „Textur liegt im Spielordner"-Markierung
- [x] **`ElementRenderer.cs` + `.Images` / `.Text` / `.Controls`** —
      `renderEl` vollständig, alle 24 Elementtypen. Aufgeteilt nach
      Familien, weil eine Datei mit 1400 Zeilen nicht mehr lesbar wäre
- [x] Tests: `ElementRendererTests.cs`, 27 Fälle — Geometrieregeln aus
      SKILL §4, Zustände, Prüfbericht, und **drei Pixeltests** für die
      Kette Aufzeichnen → Verschieben → Beschneiden
- [x] `Xml.TxDisplay` — Anzeigetexte ohne Trimmen (siehe „Entscheidungen")
- [x] **`WindowRenderer.cs`** — `renderWindow` vollständig: Reiter,
      Inhaltsausdehnung, Titelzone, Überstand über den Fensterrand.
      Ergebnis ist `RenderedWindow` (Bild, Lage, Reiter, Rahmenangaben,
      Prüfzahlen)
- [x] Tests: `WindowRendererTests.cs`, 19 Fälle — darunter der
      Community-Fall (versteckte Reiter dehnen das Fenster nicht) und drei
      Pixeltests für Titelzone, Überstand und `GrowWidth`
- [x] **`tools/DaocUiWerkstatt.Rauchtest`** — Rauchtest gegen ein echtes
      Paket, schreibt auf Wunsch alle Fenster als PNG. Ersetzt das
      Scratchpad-Skript der letzten Sitzung
- [x] `EchtesPaketTests.cs` — die `check.js`-Idee als Test. Pfad aus
      `DAOC_PKG`, Rückfall auf `ui-files/custom`; ohne Paket still übersprungen

## Offen (in empfohlener Reihenfolge)

- [ ] **Vorschau-Control in der App** (SKBitmap anzeigen, Element-Auswahl über
      `RenderedElement.Bounds`) — `MainWindow.axaml` hat dafür noch einen
      Text-Platzhalter. Dazu die Reiterleiste aus `RenderedWindow.Tabs` und
      die Statuszeile aus `DeclaredWidth`/`ContentWidth`/`MissingTemplateCount`
      (im Original der Text in `#dims`)
- [ ] Eigenschaften-Editor (Baum + Feldbearbeitung → XML-Baum)
- [ ] Speichern/Export (einzelne XML + ZIP)
- [ ] Prüfbericht (fehlende Vorlagen/Texturen)
- [ ] `ClientLoadAction` (aus Spielordner laden)
- [ ] `CreateFontAction` (TTF erzeugen)
- [ ] Eigene Tests für `NineSlice` (`drawHResize`/`drawVResize`) und
      `TextureCache` — bislang nur indirekt über die Pixeltests abgedeckt

---

## Offene Fragen / Prüfpunkte

- ~~SkiaSharp `GetPixel` bei `SKAlphaType.Unpremul`~~ — **geklärt
  2026-07-29:** liefert straight Alpha wie erwartet, die Dekoder-Tests
  bestehen unverändert. Dekoderarithmetik bleibt, wie sie ist.
- ~~`unsafe`-Block in `BitmapBuilder`~~ — **geklärt:** baut fehlerfrei,
  `AllowUnsafeBlocks` bleibt.
- ~~Paketversionen anheben~~ — **erledigt:** .NET 10, Avalonia 11.3.18,
  SkiaSharp 2.88.8. `System.Text.Encoding.CodePages` entfiel (ab .NET 10
  im Framework).
- `XDocument`-Serialisierung vs. saubere Diffs beim Speichern
  (ARCHITEKTUR §6). Entscheidung fällt erst beim Export-Feature.
  **Noch offen.**
- ~~Render-Schicht ist ungetestet~~ — **erledigt für `ElementRenderer` und
  `WindowRenderer`** (46 Fälle). `NineSlice` und `TextureCache` sind nur
  indirekt über die Pixeltests abgedeckt; eigene Fälle für
  `drawHResize`/`drawVResize` fehlen noch (steht in „Offen").
- ~~Kein Rauchtest gegen ein echtes Paket~~ — **erledigt 2026-07-29.**
  Ein echtes Paket liegt in `ui-files/` (gitignoriert): `ui-files/custom`
  ist das UI-Paket, `ui-files/atlantis` der Spielordner.
- ~~Der Rauchtest lag im Scratchpad und ist nicht im Repo~~ — **erledigt:**
  jetzt `tools/DaocUiWerkstatt.Rauchtest` (in der Solution) plus
  `EchtesPaketTests.cs` im Testlauf.
- **`ui-files/atlantis` wird noch nicht mitgeladen.** `emoticons` verweist
  auf `atlantis/emoticons.tga` und gilt darum als nicht ladbar — korrekt
  laut SKILL §4, aber der Ordner liegt jetzt vor. Das ist genau der Fall
  für `ClientLoadAction`.
- **Kosmetik im künftigen Prüfbericht:** `none` und nicht deklarierte Namen
  (`g_bghighlight`, `no_map`) landen in `MissingTextures`. Das ist
  originalgetreu (`slice` filtert „none" nicht, Zeile 924), im Bericht aber
  Rauschen. Beim Bau des Prüfberichts herausfiltern.
- Beim `ElementRenderer` ist die Trefferfläche von Elementen **ohne**
  `<Width>` die gemessene Textbreite (`ContentW`). Für mehrzeilige oder
  nachträglich geänderte Texte könnte sie danebenliegen — beim Bau des
  Vorschau-Controls prüfen, ob die Auswahl sich richtig anfühlt.
- **48 der 107 Fenster ragen über ihre deklarierte Größe hinaus**, das Bild
  ist dort größer als `<Width>`/`<Height>`. Das Vorschau-Control muss darum
  mit `RenderedWindow.Origin` rechnen (Fensterpunkt (0,0) im Bild) und darf
  Mauskoordinaten nicht direkt als Fensterkoordinaten nehmen. Beim Kompass
  ist der Unterschied groß: 14 × 14 deklariert, 66 × 66 gezeichnet.
- **Der Prüfbericht kann `RenderedWindow` direkt auswerten**:
  `Failures` (Ausnahmen je Element), `MissingTemplateCount`, `Clipped`.
  Beim echten Paket sind das genau die zwei schon bekannten Fälle
  (`nonefloating_healthbar_13`, `group_member_graphic`).
- Kleine Abweichung in den Referenzdaten: `Reference/a.json` hat 366
  Skalar-/146 Text-Adapter, `daoced/data/adapters/` zählt ~424/~157
  Zeilen. Vermutlich Leer- und Kommentarzeilen, evtl. auch echte Lücken.
  Maßgeblich ist die HTML-Fassung, daher unkritisch — bei fehlenden
  Beispielwerten aber der erste Ort zum Nachsehen.

---

## Entscheidungen (damit sie nicht neu diskutiert werden)

- Sprache/Stack: **C# / .NET, Avalonia, SkiaSharp.** Grund: ein Skia-
  Backend zeichnet plattformgleich. Tauri/WebView verworfen.
- Updates: **Velopack** (Windows exe/Setup, Linux AppImage).
- `Core` bleibt **UI-frei** (nur SkiaSharp), damit Tests headless laufen.
- Zielframework **zentral** in `Directory.Build.props` (aktuell `net8.0`).
- Referenzdaten als **eingebettete JSON**, nicht als Code.
- Maßgebliche Verhaltensreferenz: **`reference-original/daoc-ui-editor.html`**.
- Zielframework **`net10.0`** (2026-07-29). Damit entfällt das Paket
  `System.Text.Encoding.CodePages` — ISO-8859-1 kommt aus dem Framework.
- Der Textur-Zugriff heißt **`TextureCache`**, nicht `Slicer` wie in der
  ursprünglichen Planung: `loadTex` und `slice` gehören zusammen, weil der
  Cache genau zwischen ihnen sitzt.
- **Synchron zeichnen.** Im Original war `renderEl`/`renderWindow` `async`
  und brauchte einen `renderSeq`-Abbruchzähler. Die C#-Fassung lädt
  Texturen über den Cache und zeichnet synchron — der Zähler entfällt.
- Zustand der Zeichenschicht steckt in **`RenderContext`** (statt globaler
  Variablen), Ergebnis-Elemente in **`RenderedElement`** (statt DOM-Knoten).
  Darüber laufen später Mausauswahl, Elementbaum und Prüfbericht.
- **Elemente werden aufgezeichnet, nicht direkt gezeichnet.** Das Original
  baut einen losgelösten `<div>`, zeichnet in lokalen Koordinaten und setzt
  `left`/`top` erst danach — denn die Randausrichtung braucht die
  endgültige Größe, und die kommt meist erst aus der Vorlage. Ein `SKCanvas`
  will die Verschiebung vorher wissen. Lösung: `SKPictureRecorder`,
  anschließend verschoben und beschnitten abspielen. Das ist das direkte
  Gegenstück zum DOM-Knoten und hält den Port zeilenweise vergleichbar.
  **Nicht** in „erst messen, dann zeichnen" umbauen — dann läuft die
  Größenermittlung von der Zeichenlogik weg.
- **`RenderMath.JsRound` statt `Math.Round`.** C# rundet bankerskonform
  (0,5 → 0), JavaScript immer aufwärts, und bei negativen Werten weichen
  beide zusätzlich ab. Das verschiebt zentrierte Elemente und Sprite-Stufen
  um einen Pixel. Überall verwenden, wo das Original `Math.round` benutzt.
- **Abweichung beim Marker „Textur nicht im Paket".** Im Original hängt er
  an `el.childElementCount`, das aber nie 0 ist, weil `drawHResize` & Co.
  immer einen Host-`<div>` zurückgeben — der Marker greift dort also
  ausgerechnet bei einfachen Bild- und Knopfelementen nicht. Hier zählt
  stattdessen: keine Texturpixel gezeichnet **und** der Zweig hat keinen
  eigenen Ersatz gezeigt (`ElState.ShowedSubstitute`). Bewusste Abweichung,
  begründet im Kopfkommentar von `ElementRenderer.cs`.
- **Anzeigetexte werden nicht getrimmt** (`Xml.TxDisplay`). DAoC-Pakete
  richten Text über führende Leerzeichen aus: in `custom3_window.xml` steht
  `<Data>         %</Data>`, damit das Prozentzeichen hinter dem
  Zahlenwert landet. Das Original trimmt ausnahmslos (`tx`, Zeile 488) und
  zeigt dort „% 87" statt „87 %". Bewusste Abweichung, weil Ziel §1
  „pixelgenau wie im Spiel" lautet. Mehrzeilige Werte werden weiter
  getrimmt — dort ist der Umbruch nur XML-Einrückung. `Xml.Tx` bleibt
  unverändert, Zahlen und Namen brauchen das Trimmen.
- **`RenderContext.Tabs` und `.ActiveTab` sind öffentlich**, weil die App
  daraus die Reiterleiste über der Vorschau baut (im Original `drawTabBar`).
  `GrowW`/`GrowH` bleiben `internal` — die setzt nur der `WindowRenderer`.
- **Das Fenster wird ebenfalls aufgezeichnet und dann verschoben.** Derselbe
  Griff wie eine Ebene tiefer, aus demselben Grund: Elemente dürfen auf
  negativen Positionen liegen (Kompass in einem 14 × 14-Fenster), das
  Original schiebt dafür die Zeichenfläche im DOM nachträglich zurecht, ein
  `SKBitmap` braucht seine Größe aber vorher. `RenderedWindow.Origin` sagt,
  wo der Fensterpunkt (0,0) im Bild liegt; die Lage der Elemente ist schon
  umgerechnet.
- **Der Überstand wird an den tatsächlichen Elementkästen gemessen**, nicht
  an den deklarierten Größen wie im Original. Dort liest die Messung
  `el.style.width`, was ohne `<Width>` leer ist und als 0 zählt — im Browser
  ragte der Inhalt dann einfach unbemerkt aus dem Rahmen heraus. Ein Bild
  kann das nicht: was außerhalb liegt, ist weg. Darum zählt hier
  `RenderedElement.Bounds` (mit der gemessenen Inhaltsbreite). Bewusste
  Abweichung, im Kopfkommentar von `WindowRenderer.cs` begründet.
- **Eckknöpfe werden gemeldet, aber nicht gemalt** (`WindowChrome`). Das
  Original legt dafür `<div class="wbtn wclose">` & Co. an — zu denen es
  keine einzige CSS-Regel gibt, sie sind also ohne Größe und ohne Farbe.
  Das Format nennt nur den Versatz (`ResizeButtonOffsetX/Y`), keine Größe.
  Eine zu erfinden hieße, Pixel zu malen, die es nicht gibt; die Angaben
  gehen darum als Daten an die App.
- **Was ins Bild gehört und was nicht.** Im Bild: Fensterpixel, die
  Titelzone (nur bei `ShowZones`, im Original sonst durchsichtig) und die
  Hilfslinie um die deklarierte Größe bei Überstand. **Nicht** im Bild: der
  gestrichelte Auswahlrahmen (`.dw.sel`) und der schwache Umriss um die
  Zeichenfläche (`.dw .surface::before`) — beides Zubehör der Vorschau und
  Sache des Controls, sonst steckt es im Bildexport mit drin.
- **`WindowRenderer.MaxSurface` = 8192** als Notbremse. Eine vertippte
  fünfstellige `<Position>` würde sonst Hunderte Megabyte belegen. Greift
  sie, sagt `RenderedWindow.Clipped` das — beim echten Paket nie.
- **Ausnahmen einzelner Elemente werden gesammelt, nicht verschluckt.** Das
  Original hat `catch(e){ el=null; }`; ein kaputtes Element darf das Fenster
  nicht mitnehmen. Sichtbar bleibt der Fehlschlag hier trotzdem, über
  `RenderedWindow.Failures` — sonst sucht man ihn im Prüfbericht vergebens.
- **Original-DAoCEd (Java) liegt lokal in `daoced/`** als Vergleichs­referenz,
  ist aber **gitignoriert** (856 MB, fremdes Urheberrecht). Interessant sind
  daraus `daoced/data/` (Adapter-, Ereignis-, Pufferlisten, `uimain.xml`)
  und `daoced/help/`.

---

## Sitzungs-Logbuch (neueste zuerst)

### 2026-07-29 (3) — `WindowRenderer`: die Zeichenschicht ist vollständig

`renderWindow` (Original 1991–2186) portiert. Der Ablauf des Originals ist
zwingend: Reiter einsammeln → Inhalt messen → Elemente zeichnen → Überstand
ausgleichen. Die Messung muss vor dem Zeichnen stehen, weil `GrowWidth`
über `RenderContext.GrowW` darauf zugreift.

Ergebnis ist `RenderedWindow`: Bild, `Origin`, Inhaltsausdehnung, Reiter,
`WindowChrome`, `Failures`, `MissingTemplateCount`. Damit hat die App alles,
was das Original in Statuszeilen und Reiterleiste zeigte — und der spätere
Prüfbericht seine Quelle.

Fünf Dinge in „Entscheidungen" festgehalten: die **Aufzeichnung auch auf
Fensterebene** (negative Positionen), die Messung des Überstands an den
**tatsächlichen** Elementkästen statt an den deklarierten (ein Bild schneidet
ab, wo das DOM nur überlief), die **Eckknöpfe als Daten** (im Original
CSS-los und damit unsichtbar), die Grenze zwischen Bild und Vorschau-Zubehör
und die Notbremse `MaxSurface`.

19 neue Tests (`WindowRendererTests.cs`): Titelzone wird nicht gemalt,
Reiterfilter in beide Richtungen, der **Community-Fall** (versteckte Reiter
dürfen das Fenster nicht dehnen — 605 statt 690), dehnbare Elemente zählen
nur mit ihrem Startpunkt, Überstand nach links/oben und rechts/unten.
Gegengeprüft: Reiterfilter, Lageverschiebung und die Übergabe der
Inhaltsmessung je einzeln gebrochen → jedes Mal schlägt genau ein Test an.

**Rauchtest jetzt als Werkzeug im Repo** (`tools/DaocUiWerkstatt.Rauchtest`),
weil das Skript der letzten Sitzung im Scratchpad verloren ging. Gegen
`ui-files/custom`: **107 Fenster, 3114 Elemente, 0 Ausnahmen, 0 unbekannte
Elementtypen**, 5,7 s. Angesehen: `community` zeichnet genau 605 × 410 und
nur den aktiven Reiter, `clock` (200 × 15) ist nicht mehr von einem
Titelbalken zugedeckt, `compass` wächst von 14 × 14 auf 66 × 66,
`custom3_window` zeigt die Realm-Rank-Tabelle mit „87 %".
Dieselbe Prüfung läuft als `EchtesPaketTests.cs` im Testlauf mit — mit
paketunabhängigen Zusagen, damit sie auch mit einem anderen Paket etwas
bedeutet. Stand: **66/66 grün.**

**Nächster Schritt:** Vorschau-Control in der App. Das Bild aus
`RenderedWindow` anzeigen, Klick über `RenderedElement.Bounds` auf ein
Element abbilden (dabei `Origin` beachten — 48 der 107 Fenster sind größer
als deklariert), Reiterleiste aus `Tabs`/`ActiveTab` bauen und bei einem
Reiterwechsel `RenderOptions.ActiveTab` setzen und neu zeichnen.

### 2026-07-29 (2) — `ElementRenderer` portiert und getestet

`renderEl` (Original 1272–1986) vollständig übertragen: `ElementRenderer.cs`
plus die Partials `.Images`, `.Text`, `.Controls` — alle 24 Elementtypen.
Dazu `Placeholders.cs` für die Behelfsdarstellungen, die im Original CSS
waren, und zwei Erweiterungen an `TextDrawer` (abweichende Zeilenhöhe für
den Chat, farbige Textstücke für Hotspots).

Drei Dinge, die beim Portieren aufgefallen sind und in „Entscheidungen"
festgehalten sind: die **Aufzeichnung** über `SKPictureRecorder` (weil die
Randausrichtung erst nach dem Zeichnen möglich ist), **`JsRound`** (C#
rundet anders als JavaScript) und eine **bewusste Abweichung** beim Marker
„Textur nicht im Paket", der im Original wegen `childElementCount` bei
einfachen Bildelementen nie greift.

27 neue Tests (`ElementRendererTests.cs`), Schwerpunkt Geometrieregeln aus
SKILL §4 — `OffsetRight` nur ohne `TopLeft`, `OffsetBottom` immer vom
unteren Rand, `GrowWidth` ab Startpunkt, `<Height>` als Beschneidungsrahmen.
Dazu drei **Pixeltests**, die prüfen, dass Bilder wirklich an der Position
des Elements landen und beschnitten werden. Gegengeprüft: beide Kernregeln
(Verschiebung, JS-Runden) absichtlich gebrochen → Tests schlagen an.
Stand: **46/46 grün.**

**Rauchtest gegen ein echtes Paket** (`ui-files/custom`, vom Nutzer
bereitgestellt): 107 Fenster, 3331 Elemente, **0 Ausnahmen, 0 unbekannte
Elementtypen**. Acht Fenster als PNG angesehen — `custom3_window` zeichnet
die vollständige Realm-Rank-Tabelle, `merchant` und `chat` sehen aus wie im
Spiel. Dabei zwei Dinge gefunden:

1. Ein echter Befund im Paket, nicht im Code: `stats_group_window.xml:602`
   hat `<TemplateName>nonefloating_healthbar_13</TemplateName>` — ein
   Tippfehler („none" + Vorlagenname verschmolzen). Der Renderer meldet ihn
   korrekt als fehlende Vorlage. Ebenso fehlt `group_member_graphic`.
2. Führende Leerzeichen in `<Data>` gingen verloren, weil `Xml.Tx` trimmt.
   Dadurch stand „% 87" statt „87 %". Behoben über `Xml.TxDisplay`
   (siehe „Entscheidungen"), am vergrößerten Bildausschnitt nachgeprüft.

**Nächster Schritt:** `WindowRenderer.cs` (Original 1991–2186). Dabei
beachten: `GrowW`/`GrowH` nur aus **sichtbaren** Elementen berechnen (sonst
dehnen versteckte Reiter das Fenster), `TitleHeight` ist eine Ziehzone und
wird **nicht** gemalt, und Elemente in Dokumentreihenfolge zeichnen.
`RenderedElement.Bounds` liefert danach die Trefferflächen für die Auswahl.

### 2026-07-29 (1) — Erster echter Build, Render-Grundlagen

Erstmals auf einer Maschine mit .NET SDK gebaut. **`dotnet build` läuft
fehlerfrei durch, `dotnet test` besteht 19 von 19** — damit sind die drei
technischen Prüfpunkte aus SKILL §6 abgehakt (straight Alpha, `unsafe`,
Paketversionen). Umstieg auf .NET 10, Avalonia auf 11.3.18.

Untere Hälfte der Render-Schicht portiert: `RenderMath`, `TextureCache`,
`NineSlice`, `FontProvider`, `TextDrawer`, `SampleData` sowie
`RenderContext`/`RenderOptions` als Ersatz für die globalen Variablen des
Originals. **Alles noch ohne Test.**

Original-DAoCEd nach `daoced/` gelegt und gitignoriert (856 MB — ohne
Eintrag hätte ein `git add -A` das mitgenommen).

**Nächster Schritt:** `ElementRenderer.cs` — `renderEl` aus dem Original
(Zeile 1272–1990). Vorher SKILL §4 „Geometrie" lesen: `OffsetRight` nur
ohne `TopLeft`, `TitleHeight` nicht malen, `GrowWidth` nur am Startpunkt
messen, `<Height>` bei Labels ist Beschneidung. Danach `WindowRenderer.cs`
(Zeile 1991–2186) und Tests auf beides.

### 2026-07-22 — Grundgerüst
Repo von der HTML-Fassung aufgesetzt. Core mit Dekodern, Ingest, Modell,
Referenzdaten portiert und getestet. Avalonia-App mit Paketauswahl und
Fensterliste. Velopack verdrahtet. Doku (README, ARCHITEKTUR, RELEASE,
CONTRIBUTING) und Skill geschrieben. Original als Referenz beigelegt.
Erster Git-Commit auf `main`. **Nicht** kompiliert (kein SDK in der
Umgebung) — Build-Prüfung steht aus.
Nächster Schritt: `Slicer` in `Core/Render/`.
