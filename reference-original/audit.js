const fs=require('fs');
const path=require('path');
const ROOT=path.resolve(__dirname,'..');
const TOOL=process.env.DAOC_TOOL||path.join(ROOT,'daoc-ui-editor.html');
const PKG = process.env.DAOC_PKG || process.argv[2];
if(!PKG){
  console.error('Kein UI-Paket angegeben.\n'+
    'Aufruf:  node tools/audit.js <pfad-zum-paket>\n'+
    'oder:    DAOC_PKG=/pfad/zum/paket node tools/audit.js');
  process.exit(2);
}
if(!require('fs').existsSync(PKG)){
  console.error('Paketordner nicht gefunden: '+PKG); process.exit(2);
}

const tool=fs.readFileSync(TOOL,'utf8');
const js=tool.split('<script>')[1].split('</script>')[0];
const handled=new Set();
for(const m of js.matchAll(/(?:tx|sub|pt)\(\s*\w+\s*,\s*'([^']+)'/g)) handled.add(m[1].toLowerCase());
for(const m of js.matchAll(/getElementsByTagName\('([^']+)'\)/g)) handled.add(m[1].toLowerCase());
// Felder, die in Schleifen/Tabellen behandelt werden, z. B.
//   for(const [tag,label,hint] of [['OnHeaderClickEvent',...]])
for(const m of js.matchAll(/\['([A-Z][A-Za-z0-9]+)',\s*'[^']*',\s*'[^']*'\]/g)) handled.add(m[1].toLowerCase());
for(const m of js.matchAll(/setSub\(\w+,\s*\[([^\]]+)\]/g))
  for(const q of m[1].matchAll(/'([^']+)'/g)) handled.add(q[1].toLowerCase());
function walk(d,o=[]){for(const x of fs.readdirSync(d)){const p=path.join(d,x);fs.statSync(p).isDirectory()?walk(p,o):o.push(p);}return o;}
const IGNORE=new Set(['controlid','onclickevent','tooltipid','tabid','tabcontrol','tab','maxcharacters','sorting','columns','id','iconid','numticks','onrightclickevent','dontdrawwhenzero','dontdrawwhennegone','showdefaulttooltips','hashotspots','showindicator','hidelabel','coloradapter','linepadding','name','ondoubleclickevent','tooltipstring','allowdrag','allowdrop','quantityvisible','onmouseoverevent']);
const unhandled={}, byTag={};
for(const f of walk(PKG).filter(x=>x.toLowerCase().endsWith('.xml'))){
  const d=fs.readFileSync(f,'latin1');
  for(const wm of d.matchAll(/<WindowTemplate>([\s\S]*?)<\/WindowTemplate>/g)){
    for(const m of wm[1].matchAll(/<(\w+Def)>([\s\S]*?)<\/\1>/g)){
      const tag=m[1];
      const flat=m[2].replace(/<(Position|Alignment|Color|Size|Label[Aa]lignment|ImageOffset|Texture|Font|Dimensions|TextureCoords|TextOffset)>[\s\S]*?<\/\1>/g,'');
      for(const fm of flat.matchAll(/<(\w+)>/g)){
        const k=fm[1].toLowerCase();
        if(handled.has(k)||IGNORE.has(k)) continue;
        unhandled[fm[1]]=(unhandled[fm[1]]||0)+1;
        (byTag[fm[1]]=byTag[fm[1]]||new Set()).add(tag);
      }
    }
  }
}
const rows=Object.entries(unhandled).sort((a,b)=>b[1]-a[1]);
if(!rows.length) console.log('Alle darstellungsrelevanten Felder werden ausgewertet.');
else { console.log('NICHT ausgewertete Felder:'); rows.forEach(([k,v])=>console.log('  '+k.padEnd(24),String(v).padStart(5),' ['+[...byTag[k]].join(', ')+']')); }
