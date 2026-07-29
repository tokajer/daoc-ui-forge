# Ausliefern und Aktualisieren

Die Anwendung wird mit [Velopack](https://velopack.io) verpackt und
aktualisiert: Windows als Setup/exe, Linux als AppImage.

## Einmalige Vorbereitung

1. Velopack-Werkzeug installieren:
   ```bash
   dotnet tool install -g vpk
   ```
2. Feed-Quelle setzen: in `src/DaocUiWerkstatt.App/UpdateService.cs` die
   Konstante `RepoUrl` auf das GitHub-Repository setzen, z. B.
   `https://github.com/DEIN_NUTZER/daoc-ui-werkstatt`.

## Windows

```bash
dotnet publish src/DaocUiWerkstatt.App -c Release -r win-x64 --self-contained -o publish
vpk pack \
  --packId DaocUiWerkstatt \
  --packVersion 0.1.0 \
  --packDir publish \
  --mainExe DaocUiWerkstatt.exe
```

Erzeugt im Ordner `Releases/`: ein Setup, ein Voll- und ein Delta-Paket
sowie `RELEASES` (die Feed-Datei).

## Linux

```bash
dotnet publish src/DaocUiWerkstatt.App -c Release -r linux-x64 --self-contained -o publish
vpk pack \
  --packId DaocUiWerkstatt \
  --packVersion 0.1.0 \
  --packDir publish \
  --mainExe DaocUiWerkstatt
```

Erzeugt ein AppImage. Reine `.deb`/`.rpm`-Pakete verwaltet Velopack nicht;
die liefen getrennt über die Distributions-Paketverwaltung und werden von
der eingebauten Updateprüfung nicht aktualisiert.

## Veröffentlichen

Die Dateien aus `Releases/` als GitHub-Release hochladen. Die laufende
Anwendung prüft beim Start über `UpdateService` gegen diesen Feed, lädt
ein Update im Hintergrund und wendet es beim nächsten Start an.

## Versionsnummer

Zentral in `Directory.Build.props` (`<Version>`). Beim Packen
`--packVersion` passend mitgeben. Konvention: [SemVer](https://semver.org).

## Signierung (später)

Ohne Codesignatur warnt Windows SmartScreen bei der Installation. Für die
Weitergabe lohnt ein Zertifikat; Velopack kann beim Packen signieren
(`--signParams`). Für den Anfang nicht nötig.

## Zielplattform-Hinweis

`net8.0` ist LTS. Beim Umstieg auf eine neuere LTS genügt die eine Zeile
in `Directory.Build.props`; die Publish-Befehle bleiben gleich.
