"""Local Unity source snapshot including untracked artwork. Run at project root."""
from pathlib import Path
from datetime import datetime
import hashlib,zipfile,sys
roots=['Assets','Packages','ProjectSettings','Docs','ArtReferences','Tools','tt-minigame']
files=[Path(n) for n in ['.gitignore','HANDOFF.md','HANDOFF-BRAM.md','game.json','project.config.json']]
for name in roots:
 files.extend(p for p in Path(name).rglob('*') if p.is_file() and '__pycache__' not in p.parts)
files=sorted(files)
dest=Path(sys.argv[1])
dest.mkdir(exist_ok=True,parents=True)
archive=dest/datetime.now().strftime('Village-%Y%m%d-%H%M%S.zip')
digest={}
with zipfile.ZipFile(archive,'x',allowZip64=True) as z:
 for p in files:
  data=p.read_bytes()
  digest[p.as_posix()]=hashlib.sha256(data).hexdigest()
  method=zipfile.ZIP_STORED if p.suffix.lower() in ('.png','.jpg','.zip','.mp4','.ogg','.gz','.webp') else zipfile.ZIP_DEFLATED
  z.writestr(p.as_posix(),data,compress_type=method,compresslevel=1)
 z.writestr('Snapshot.sha256',''.join(v+'  '+k+'\n' for k,v in digest.items()))
print('saved',archive,archive.stat().st_size,len(digest),flush=True)
with zipfile.ZipFile(archive) as z:
 for name,h in digest.items():
  if hashlib.sha256(z.read(name)).hexdigest()!=h:raise ValueError(name)
 print('verified',len(digest),'files')

