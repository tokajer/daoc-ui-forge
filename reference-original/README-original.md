# DAoC UI Werkstatt

Vorschau und Editor für Oberflächenpakete von *Dark Age of Camelot*.

Das Werkzeug liest ein UI-Paket (XML, Texturen, Schriften) und zeichnet
die Fenster so, wie sie im Spiel aussehen — mit den echten Texturen und
Schriften des Pakets. Fenster und Vorlagen lassen sich bearbeiten und
wieder ausgeben.

Vorbild ist [DAoCEd](http://www.bradtownsend.com/daoced) von Brad
Townsend.

## Benutzung

`daoc-ui-editor.html` im Browser öffnen — mehr ist nicht nötig. Es gibt
keine Installation, keinen Server und keine externen Abhängigkeiten. Die
Datei arbeitet vollständig offline; Pakete werden lokal gelesen und
verlassen den Rechner nicht.

Ein Paket lässt sich auf zwei Wegen laden:

- **Ordner** per Klick oder Ziehen (Desktop-Browser)
- **ZIP-Datei** (auch auf Android und iOS, wo Ordnerauswahl fehlt)

Geladen werden alle XML-Dateien im Wurzelverzeichnis des Pakets.
Unterordner wie `NF`, `OF` oder `Options` enthalten Varianten und bleiben
außen vor.

## Was es kann

- Fenster originalgetreu darstellen: Vorlagen, Texturen (TGA/DDS),
  TrueType-Schriften, Reiter, Statuseffekte, Farbadapter
- Elemente bearbeiten, hinzufügen, löschen, in der Zeichenreihenfolge
  verschieben
- Vorlagen anlegen und ändern, mit filterbarer Auswahl unter ~1000
  Einträgen
- Farben mit Vorschau, Farbwähler, Hex-Eingabe und Deckkraft
- Texturen ansehen und erkennen, welche Vorlage welchen Ausschnitt nutzt
- Prüfbericht über fehlende Vorlagen und Texturen
- Änderungen einzeln oder als ZIP ausgeben

## Aufbau

```
daoc-ui-editor.html    das gesamte Programm (eine Datei)
docs/ARCHITEKTUR.md    Aufbau, Format-Eigenheiten, Portierungshinweise
tools/                 Prüfskripte für die Entwicklung
```

## Prüfskripte

Vor Änderungen am Programm sinnvollerweise ausführen (Node.js nötig):

```bash
node tools/features.js                      # 68 Merkmale, Syntax, IDs
node tools/check.js   /pfad/zum/ui-paket    # Render-Abdeckung
node tools/audit.js   /pfad/zum/ui-paket    # nicht ausgewertete XML-Felder
```

`features.js` prüft, ob alle Funktionen noch vorhanden sind. Der Anlass
dafür: Bei einem Umbau ging eine Funktion samt ihrer Aufrufe verloren,
ohne dass Syntaxprüfung oder ID-Prüfung anschlugen.

`check.js` und `audit.js` brauchen ein UI-Paket als Argument oder in der
Umgebungsvariablen `DAOC_PKG`. Für `check.js` sollten die Texturen
mitliegen, sonst gilt alles als unsichtbar.

## Grenzen

- Laufzeitverhalten wird nicht simuliert: Adapter liefern Beispielwerte,
  Ereignisse werden angezeigt, aber nicht ausgeführt.
- Zwei Funktionen aus DAoCEd sind im Browser nicht möglich — direkt aus
  dem Spielordner laden und TTF-Schriften erzeugen. Beide wären bei einer
  Desktop-Fassung machbar; siehe `docs/ARCHITEKTUR.md`.
- Texturen, die auf den Atlantis-Ordner des Spiels verweisen, können
  nicht geladen werden, solange sie nicht im Paket liegen. Betroffene
  Elemente werden schraffiert markiert.

## Lizenz

Siehe `LICENSE`. *Dark Age of Camelot* ist ein Warenzeichen seiner
jeweiligen Rechteinhaber; dieses Werkzeug steht in keiner Verbindung zu
ihnen.
