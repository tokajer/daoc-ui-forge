/* Vollständige Merkmalsprüfung.
   Hintergrund: Beim Umbau des Ladefilters wurde colorRow versehentlich
   überschrieben. Syntaxprüfung und ID-Prüfung schlugen nicht an, weil
   auch alle Aufrufe mit verschwanden. Diese Datei prüft daher JEDE
   bisher gebaute Funktion gegen die Datei — nicht nur die zuletzt
   hinzugefügte. Vor jeder Auslieferung ausführen. */
const fs = require('fs');
const path = require('path');
const file = process.argv[2] ||
  process.env.DAOC_TOOL ||
  path.join(__dirname,'..','daoc-ui-editor.html');
const s = fs.readFileSync(file, 'utf8');
const js = s.split('<script>')[1].split('</script>')[0];

const F = {
  // --- Grundgerüst ---
  'TGA-Dekoder':                    /function decodeTGA/,
  'DDS-Dekoder':                    /function decodeDDS/,
  'ZIP-Leser':                      /DecompressionStream/,
  'Ordner-Upload':                  /webkitdirectory/,
  'Laden: nur Wurzelordner':        /Wir laden daher alle XML-Dateien im Wurzelordner/,
  'Fensterkennung über <Name>':     /<Name> die Kennung/,

  // --- Darstellung ---
  'Vorlagen-Auflösung':             /function findTpl/,
  'Sprite-Ausschnitt':              /function slice/,
  'FullResize zeichnen':            /function drawFullResize/,
  'Schrift aus TTF-Metrik':         /function ttfLineHeight/,
  'Zeilenhöhe -> Schriftgröße':     /function fontPx[\s\S]{0,200}lineHeight/,
  'Reiter (TabsDef)':               /tabMap\[String\(cid\)\]/,
  'Reiterleiste':                   /function drawTabBar/,
  'Größe nur sichtbarer Reiter':    /Elemente versteckter Reiter zählen nicht mit/,
  'Eckknöpfe (Close/Move)':         /Eckknöpfe \(Doku 3\.5\)/,
  'TextArea eigener Zweig':         /TextArea hat eine eigene Vorlage/,
  'ListBox nach DAoCEd-Modell':     /Aufbau laut DAoCEd-Modell/,
  'Zustände (Statuseffekte)':       /forceLevel=effect/,
  'Sprite-Stufe aus Adapter':       /levels-1/,
  'Farbadapter':                    /ColorAdapter/,
  'OffsetBottom-Regel':             /OffsetRight\/OffsetBottom legen fest/,
  'Grow-Verhalten':                 /GrowWidth/,
  'Titelzone statt Balken':         /Verschiebebereich/,
  'Visible=false':                  /Visible.*false.*blendet|blendet ein Element aus/,

  // --- Bedienung: Auswahllisten ---
  'Auswahlliste (pickFrom)':        /function pickFrom/,
  'Feld mit Liste (comboField)':    /function comboField/,
  'Vorlagen-Auswahl':               /tplItems/,
  'Adapter-Auswahl':                /adItems/,
  'Ereignis-Auswahl':               /evItems/,
  'Schrift-Auswahl':                /Schriftart w/,

  // --- Bedienung: Farbe ---
  'Farbzeile (colorRow)':           /function colorRow/,
  'Farbzeile CSS':                  /\.colrow\{/,
  'Farbzeile: Hex-Eingabe':         /colhex/,
  'Farbzeile: Alpha':               /colalpha/,
  'Farbzeile: Vorschau':            /colprev/,

  // --- Bedienung: Panels ---
  'Fensterliste':                   /function drawList/,
  'Vorlagenliste':                  /function drawTplList/,
  'Texturliste':                    /function drawTexList/,
  'Texturvorschau':                 /function renderTexInspector/,
  'Baumansicht':                    /function drawElTree/,
  'Eigenschaften':                  /function renderInspector/,
  'Vorlagen-Editor':                /function renderTplInspector/,

  // --- Aktionen ---
  '+ Element':                      /bAdd/,
  '+ Fenster':                      /bNewWin/,
  '+ Vorlage':                      /bNewTpl/,
  'Fenster löschen':                /Fenster löschen/,
  'Vorlage löschen':                /Vorlage löschen/,
  'Element löschen':                /Element entfernen/,
  'Kopieren/Ausschneiden/Einfügen': /Ausschneiden/,
  'Reihenfolge ändern':             /Ganz vorn/,
  'Sichtbarkeit umschalten':        /Sichtbarkeit des Elements/,
  'Textur einbinden':               /mAsset/,
  'XML-Kommentar':                  /mComment/,
  'Neu laden':                      /mReload/,
  'Alle schließen':                 /mCloseAll/,
  'Neues Projekt':                  /mNew/,
  'Einstellungen':                  /mSettings/,
  'Speichern':                      /bSave/,
  'ZIP-Export':                     /bZip/,
  'Prüfbericht':                    /bReport/,
  'Programminfo':                   /mAbout/,

  // --- zuletzt ergänzt ---
  'Baumlisten-Spalten':             /Column1Offset/,
  'Textpuffer (BufferName)':        /const BUFFERS=/,
  'Hotspots im Text':               /HotspotDelineator/,
  'Verhaltensfelder editierbar':    /Zustands-Adapter/,
  'Textur fehlt: Markierung':       /\.el\.notex\{/,
  'Zeichenzähler (renderSeq)':      /renderSeq/,
  'Architektur-Kopfkommentar':      /ARCHITEKTUR\.md/,
};

let ok = 0;
const missing = [];
for (const [name, re] of Object.entries(F)) {
  if (re.test(js) || re.test(s)) ok++;
  else missing.push(name);
}

console.log('Merkmale: ' + ok + '/' + Object.keys(F).length);
if (missing.length) {
  console.log('\nFEHLT:');
  missing.forEach(m => console.log('  ! ' + m));
  process.exitCode = 1;
} else {
  console.log('Alle Merkmale vorhanden.');
}

// Syntax + IDs gleich mitprüfen
try { new Function(js); console.log('Syntax: OK'); }
catch (e) { console.log('Syntax: FEHLER ' + e.message); process.exitCode = 1; }

const ids = [...js.matchAll(/\$\('#([a-zA-Z0-9]+)'\)/g)].map(m => m[1]);
const miss = [...new Set(ids)].filter(id => !s.includes('id="' + id + '"'));
console.log('Fehlende IDs: ' + (miss.join(', ') || 'keine'));
if (miss.length) process.exitCode = 1;
