# DAoC UI Werkstatt (Desktop)

Vorschau und Editor für Oberflächenpakete von *Dark Age of Camelot* —
als plattformübergreifende Desktop-Anwendung für Windows und Linux.

Das Werkzeug liest ein UI-Paket (XML, Texturen, Schriften) und zeichnet
die Fenster so, wie sie im Spiel aussehen — mit den echten Texturen und
Schriften des Pakets. Fenster und Vorlagen lassen sich bearbeiten und
wieder ausgeben.

Vorbild ist [DAoCEd](http://www.bradtownsend.com/daoced) von Brad
Townsend. Dies ist die Neufassung der ursprünglichen Ein-Datei-HTML-App
als native Anwendung (C# / .NET, Avalonia, SkiaSharp).

## Warum Desktop

Die HTML-Fassung war vollständig und lief offline im Browser, hatte aber
zwei prinzipielle Grenzen: sie konnte nicht direkt aus dem Spielordner
laden (`ClientLoadAction`) und keine TTF-Schriften erzeugen
(`CreateFontAction`). Beide Funktionen werden in der Desktop-Fassung
möglich. Zudem rendert SkiaSharp auf allen Plattformen identisch — anders
als zwei verschiedene System-WebViews.

## Aufbau des Repos

```
src/
  DaocUiWerkstatt.Core/   plattformfreie Logik, nur SkiaSharp, testbar
    Formats/    TGA-/DDS-Dekoder, TTF-Metriken
    Model/      Package, WindowDef, FontRef, XML-Helfer
    Ingest/     PackageLoader (Ordner + ZIP), Pfadauflösung
    Render/     Element- und Fenster-Rendering (im Aufbau)
    Reference/  Beispieldaten aus DAoCEd (eingebettete JSON)
  DaocUiWerkstatt.App/    Avalonia-Oberfläche, Velopack-Updates
tests/
  DaocUiWerkstatt.Tests/  xUnit-Tests (Dekoder, Ingest, Metriken)
docs/
  ARCHITEKTUR.md          Aufbau, Format-Eigenheiten, Portierungsstand
.claude/skills/           Wissensspeicher für die Weiterentwicklung
```

Der `Core` referenziert bewusst **keine** UI-Bibliothek. So laufen die
Format-Tests headless — das ist die Regressionsprüfung, die schon in der
HTML-Fassung Funktionsverluste aufgedeckt hat.

## Bauen und Ausführen

Voraussetzung: .NET SDK 8 (oder neuer; Zielframework zentral in
`Directory.Build.props`).

```bash
dotnet restore
dotnet build
dotnet test                       # alle Format- und Ingest-Tests
dotnet run --project src/DaocUiWerkstatt.App
```

## Ausliefern mit Velopack

Updates laufen über [Velopack](https://velopack.io): Windows als
Setup/exe, Linux als AppImage. Vor dem ersten Release die Feed-Quelle in
`src/DaocUiWerkstatt.App/UpdateService.cs` (`RepoUrl`) auf das echte
GitHub-Repository setzen.

```bash
# einmalig
dotnet tool install -g vpk

# Windows
dotnet publish src/DaocUiWerkstatt.App -c Release -r win-x64 -o publish
vpk pack --packId DaocUiWerkstatt --packVersion 0.1.0 --packDir publish --mainExe DaocUiWerkstatt.exe

# Linux
dotnet publish src/DaocUiWerkstatt.App -c Release -r linux-x64 -o publish
vpk pack --packId DaocUiWerkstatt --packVersion 0.1.0 --packDir publish --mainExe DaocUiWerkstatt
```

Genaueres in [`docs/RELEASE.md`](docs/RELEASE.md).

## Stand der Portierung

Der jeweils aktuelle Stand steht in [`FORTSCHRITT.md`](FORTSCHRITT.md) —
diese Datei wächst mit jeder Arbeitssitzung und ist der Einstiegspunkt,
falls eine Session verlorengeht.

Fertig und getestet: TGA-/DDS-Dekoder, TTF-Zeilenhöhe, Paket-Einlesen
(Ordner + ZIP) mit allen Format-Regeln, Referenzdaten, Grundgerüst der
Oberfläche mit Paketauswahl und Fensterliste.

Als Nächstes: `renderEl`/`renderWindow` von DOM auf `SKCanvas`
übertragen. Der Wissensstand dazu liegt in `docs/ARCHITEKTUR.md` und im
Skill unter `.claude/skills/daoc-format/`.

## Weiterarbeiten nach unterbrochener Sitzung

Falls ein Chat verlorengeht: neuen Chat öffnen, dieses Repo hochladen und
den fertigen Prompt aus [`docs/WIEDEREINSTIEG.md`](docs/WIEDEREINSTIEG.md)
als erste Nachricht senden. Er bringt die Arbeit genau dort wieder in
Gang, wo sie aufgehört hat — der Stand kommt aus `FORTSCHRITT.md`, das
Format-Wissen aus dem Skill.

## Lizenz

Siehe [`LICENSE`](LICENSE) (MIT). *Dark Age of Camelot* ist ein
Warenzeichen seiner jeweiligen Rechteinhaber; dieses Werkzeug steht in
keiner Verbindung zu ihnen.
