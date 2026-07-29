/* Prüft für JEDES Fenster, ob die Renderer-Logik etwas Sichtbares
   erzeugen würde. Bildet die Regeln aus dem Tool nach. */
const fs=require('fs');
const path=require('path');
const ROOT=path.resolve(__dirname,'..');
const TOOL=process.env.DAOC_TOOL||path.join(ROOT,'daoc-ui-editor.html');
const PKG = process.env.DAOC_PKG || process.argv[2];
if(!PKG){
  console.error('Kein UI-Paket angegeben.\n'+
    'Aufruf:  node tools/check.js <pfad-zum-paket>\n'+
    'oder:    DAOC_PKG=/pfad/zum/paket node tools/check.js');
  process.exit(2);
}
if(!require('fs').existsSync(PKG)){
  console.error('Paketordner nicht gefunden: '+PKG); process.exit(2);
}

const root=PKG;
function walk(d,o=[]){for(const x of fs.readdirSync(d)){const p=path.join(d,x);fs.statSync(p).isDirectory()?walk(p,o):o.push(p);}return o;}
const all=walk(root);
const xmls=all.filter(f=>f.toLowerCase().endsWith('.xml'));

const files=new Map(all.map(f=>[path.relative(root,f).replace(/\\/g,'/').toLowerCase(),f]));
function findFile(p){
  const n=p.replace(/\\/g,'/').toLowerCase().replace(/^\.?\//,'');
  if(files.has(n))return files.get(n);
  for(const[k,v]of files)if(k.endsWith('/'+n))return v;
  const s=n.replace(/^custom\//,'');
  if(files.has(s))return files.get(s);
  for(const[k,v]of files)if(k.endsWith('/'+s))return v;
  const seg=s.split('/');
  if(seg.length>=2){const t=seg.slice(-2).join('/');for(const[k,v]of files)if(k.endsWith('/'+t))return v;}
  const b=seg.pop();for(const[k,v]of files)if(k.split('/').pop()===b)return v;
  return null;
}

// --- generisches Einsammeln wie im Tool ---
const byName={}, byNameLc={}, textures={}, texturesLc={}, fonts={}, wins=[];
function inner(body,tag){const m=new RegExp('<'+tag+'>([\\s\\S]*?)<\\/'+tag+'>').exec(body);return m?m[1].trim():'';}
for(const f of xmls){
  const t=fs.readFileSync(f,'latin1');
  for(const m of t.matchAll(/<Texture>\s*<Name>([^<]+)<\/Name>\s*<File>([^<]+)<\/File>/g)) {const tn=m[1].trim();textures[tn]=m[2].trim();texturesLc[tn.toLowerCase()]=m[2].trim();}
  for(const m of t.matchAll(/<TTFFont>([\s\S]*?)<\/TTFFont>/g)){
    const n=inner(m[1],'Name')||inner(m[1],'n'); if(n) fonts[n.toLowerCase()]={file:inner(m[1],'File'),h:+inner(m[1],'Height')||11};
  }
  for(const m of t.matchAll(/<(\w+Template)>([\s\S]*?)<\/\1>/g)){
    if(m[1]==='WindowTemplate') continue;
    const n=inner(m[2],'Name')||inner(m[2],'n'); if(n){byName[n]={type:m[1],body:m[2]};byNameLc[n.toLowerCase()]={type:m[1],body:m[2]};}
  }
  for(const m of t.matchAll(/<WindowTemplate>([\s\S]*?)<\/WindowTemplate>/g)){
    const id=inner(m[1],'WindowId')||inner(m[1],'Name')||inner(m[1],'n');
    if(id) wins.push({id,file:path.relative(root,f),body:m[1]});
  }
}

// Template aufloesen inkl. indirektem Verweis (HorizontalResizeButtonTemplate)
function resolve(name){
  let t=byName[name]||byNameLc[(name||'').toLowerCase()];
  if(t&&t.type==='HorizontalResizeButtonTemplate'){
    const ref=inner(t.body,'Normal')||inner(t.body,'NormalHighlit');
    if(ref&&byName[ref]) return byName[ref];
  }
  return t;
}
// Liefert der Template-Body eine auffindbare Textur?
function drawable(t,depth){
  depth=depth||0;
  if(!t||depth>4) return false;
  // Icons holen ihren Inhalt zur Laufzeit -> Platzhalter ist korrekt
  if(t.type==='IconTemplate'||t.type==='IconSetTemplate') return true;
  const tn=inner(t.body,'TextureName');
  if(tn==='none') return true;
  if(tn) return !!findFile(textures[tn]||texturesLc[tn.toLowerCase()]||tn);
  const m=/<Texture>([\s\S]*?)<\/Texture>/.exec(t.body);
  if(m){ const n=inner(m[1],'TextureName'); if(n) return !!findFile(textures[n]||texturesLc[n.toLowerCase()]||n); }
  // Verweise auf andere Templates aufloesen
  for(const f of ['BackgroundHResizeTemplate','ForegroundHResizeTemplate',
                  'BackgroundImage','ForegroundImage',
                  'BackgroundVResizeTemplate','ForegroundVResizeTemplate',
                  'LabelButtonTemplate','DownButtonTemplate','Normal','NormalHighlit']){
    const r=inner(t.body,f);
    const rt=byName[r]||byNameLc[(r||'').toLowerCase()];
    if(r&&rt&&drawable(rt,depth+1)) return true;
  }
  return false;
}

const TEXTY=new Set(['LabelDef','ScalarLabelDef','TextAreaDef','ChatControlDef']);
const NOTEX=new Set(['InvisibleButtonDef','HorizontalSliderDef','VerticalSliderDef',
  'CompassControlDef','TabsDef','EditBoxDef','ClickableEditBoxDef','IconSetDef',
  'ListBoxDef','TreeControlDef']);

let totalBlank=0; const perWin=[]; const missTpl=new Map(); const badTex=new Map();
for(const w of wins){
  const defs=[...w.body.matchAll(/<(\w+Def)>([\s\S]*?)<\/\1>/g)];
  let blank=0, n=0;
  for(const [,tag,body] of defs){
    n++;
    if(TEXTY.has(tag)){
      const hasText=inner(body,'Data')||inner(body,'Label')||inner(body,'Adapter');
      if(!hasText) blank++;
      continue;
    }
    if(NOTEX.has(tag)) continue;
    const tn=inner(body,'TemplateName')||inner(body,'Templatename')||inner(body,'HRButtonTemplateName')||inner(body,'ImageAreaTemplateName');
    if(!tn||tn==='none'){ blank++; continue; }
    const t=resolve(tn);
    if(!t){ missTpl.set(tn,(missTpl.get(tn)||0)+1); blank++; continue; }
    if(!drawable(t)){ badTex.set(tn,(badTex.get(tn)||0)+1); blank++; }
  }
  totalBlank+=blank;
  if(blank) perWin.push({id:w.id,file:w.file,blank,n});
}
console.log('Fenster gesamt:',wins.length);
console.log('Fenster mit leeren Elementen:',perWin.length);
console.log('Leere Elemente gesamt:',totalBlank);
console.log('\n--- Top-Fenster ---');
perWin.sort((a,b)=>b.blank-a.blank).slice(0,12).forEach(x=>console.log(`  ${x.id}: ${x.blank}/${x.n}  (${x.file})`));
console.log('\n--- Vorlage fehlt ---');
[...missTpl].sort((a,b)=>b[1]-a[1]).slice(0,12).forEach(([k,v])=>console.log('  ',k,'x'+v));
console.log('\n--- Vorlage da, Textur nicht ladbar ---');
[...badTex].sort((a,b)=>b[1]-a[1]).slice(0,12).forEach(([k,v])=>console.log('  ',k,'x'+v));
