from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.varLib.instancer import instantiateVariableFont
import re, sys
dst=Path("Assets/Resources")
scripts=Path("Assets/Scripts")
growth=(scripts/"DefensePrototype.CharacterGrowth.cs").read_text(encoding="utf8")
story=growth.split("private void DrawFieldJournal")[1].split("Color previous")[0]
def chars(text):
 return set(map(ord,re.findall(r'[^\x00-\x7f\ufeff]',text)))|set(range(32,127))
allchars=chars(''.join(p.read_text(encoding="utf8") for p in scripts.rglob("*.cs")))
fonts=[('n.ttf','GateDefenseUI'),('bold.otf','GateBold'),('sm.ttf','GateDisplay'),('wen.ttf','GateJournal')]
def verify():
 errors=[]
 for name,alias in fonts+[('impact.ttf','GateImpact')]:
  required=chars(story) if alias=='GateJournal' else allchars
  if alias=='GateImpact':
   words=(scripts/'DefensePrototype.Impact.cs').read_text(encoding='utf8').split('ImpactWords =')[1].split(';')[0]
   required=chars(words)-set(range(32,127))
  with TTFont(dst/(alias+Path(name).suffix)) as font:
   missing=required-set(font.getBestCmap())
  print(alias,len(required),'required, missing',len(missing))
  if missing:errors.append(alias+' '+''.join(map(chr,sorted(missing))))
 if errors:raise SystemExit('\n'.join(errors))
if '--check' in sys.argv:
 verify()
 sys.exit(0)
src=Path("Build/typetest")
# Run from the repository root with fonttools installed. Cache upstream files outside Assets.
src.mkdir(parents=True,exist_ok=True)
def fetch(name,url):
 path=src/name
 if not path.exists():
  from urllib.request import urlopen
  with urlopen(url,timeout=90) as response:
   data=response.read()
  path.write_bytes(data)
 return path
raw="https://raw.githubusercontent.com/"
if not (src/"sm.ttf").exists():
 from zipfile import ZipFile
 with ZipFile(fetch("s.zip","https://github.com/atelier-anchor/smiley-sans/releases/download/v2.0.1/smiley-sans-v2.0.1.zip")) as z:
  (src/"sm.ttf").write_bytes(z.read("SmileySans-Oblique.ttf"))
for name,url in {
 "n.ttf":"google/fonts/main/ofl/notosanssc/NotoSansSC%5Bwght%5D.ttf",
 "bold.otf":"adobe-fonts/source-han-sans/release/OTF/SimplifiedChinese/SourceHanSansSC-Bold.otf",
 "wen.ttf":"lxgw/LxgwWenKai/main/fonts/TTF/LXGWWenKai-Regular.ttf",
 "n.txt":"google/fonts/main/ofl/notosanssc/OFL.txt",
 "bold.txt":"adobe-fonts/source-han-sans/release/LICENSE.txt",
 "wen.txt":"lxgw/LxgwWenKai/main/OFL.txt",
 "sm.txt":"atelier-anchor/smiley-sans/main/LICENSE"
}.items():fetch(name,raw+url)
for name,alias in fonts:
 path=dst/(alias+Path(name).suffix)
 if '--repair' in sys.argv and path.exists():
  with TTFont(path) as installed:
   if (chars(story) if alias=='GateJournal' else allchars)<=set(installed.getBestCmap()):continue
 f=TTFont(src/name)
 needed=chars(story) if alias=='GateJournal' else allchars
 missing=needed-set(f.getBestCmap())
 if missing: raise ValueError((alias, sorted(missing)))
 print(alias,'missing',repr(''.join(map(chr,missing))))
 opts=subset.Options()
 opts.hinting=False
 opts.name_IDs=[0,1,2,3,4,5,6,13,14]
 sub=subset.Subsetter(options=opts);sub.populate(unicodes=needed);sub.subset(f)
 if name=='n.ttf':instantiateVariableFont(f,{'wght':500},inplace=True)
 family='Gate Defense UI' if alias=='GateDefenseUI' else alias
 for rec in f['name'].names:
  if rec.nameID in [1,3,4,6]:rec.string=(alias if rec.nameID==6 else family).encode(rec.getEncoding())
 if 'CFF ' in f:
  cff=f['CFF '].cff
  cff.fontNames[0]=alias
  cff[0].FullName=cff[0].FamilyName=alias
 f.save(path)
 print(path.stat().st_size,len(TTFont(path).getBestCmap()))
 (dst/(alias+'-OFL.txt')).write_bytes((src/(Path(name).stem+'.txt')).read_bytes())

verify()
