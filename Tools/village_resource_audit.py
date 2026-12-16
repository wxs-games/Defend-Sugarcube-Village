"""Read the most recent completed Unity resource list. No asset moves or imports."""
import os,re,csv,collections
from pathlib import Path
log=Path(os.environ['LOCALAPPDATA'])/'Unity/Editor/Editor.log'
section=log.read_text(encoding='utf8',errors='replace').rsplit('Used Assets and files from the Resources folder, sorted by uncompressed size:',1)[1]
rows=[]
totals=collections.Counter()
for line in section.splitlines():
    m=re.match(r'^\s*([\d.]+)\s+([km]b|b|bytes)\s+[\d.]+%\s+(Assets/Resources/.*)$',line,re.I)
    if not m:continue
    value,unit,path=m.groups()
    size=float(value)*dict(mb=1024,kb=1,b=1/1024,bytes=1/1024)[unit.lower()]
    key=path.split('/')[2]
    if key=='MiniGarden':
        name=Path(path).stem
        groups={'Smith|Gardener|Scout|Bram|Fern|Hazel|Kit|Pip':'residents','DepthWatch|DepthScout':'depth','Watch':'watch','Stride':'monsters','rooms|roomKit|clearing|yards|houses':'village','GardenPath':'terrain'}
        key+='/'+next((v for k,v in groups.items() if re.match(k,name)),'other')
    rows.append([key,round(size,2),path])
    totals[key]+=size
assert len(rows)>200,len(rows)
out=Path('Docs/MiniatureGarden/Bench')
with (out/'Resources.csv').open('w',newline='',encoding='utf-8-sig') as f:
    csv.writer(f).writerows([['category','approx_kib_before_compression','path'],*rows])
print(len(rows),'assets',round(sum(totals.values())/1024,2),'MiB (rounded per asset)')
for key,n in totals.most_common(18):print(key,round(n/1024,2))
