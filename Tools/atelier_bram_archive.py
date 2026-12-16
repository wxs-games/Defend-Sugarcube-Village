"""Lossless RGBA frame archive, not a Unity runtime asset. Python 3 + Pillow."""
from pathlib import Path
import hashlib, io, json, zipfile
from PIL import Image
raw=Path('Library/AtelierMotion/Bram')
out=Path('Docs/MiniatureGarden/Atelier/Bram/Bram-RGBA.zip')
meta={'size':[1920,1080], 'fps':30,'origin':'upper left','frames':[]}
original=0
with zipfile.ZipFile(out,'w') as z:
    for n in range(1,181):
        source=raw/f'take{n:04}.png';original+=source.stat().st_size
        with Image.open(source) as im:
            assert im.mode=='RGBA' and list(im.size)==meta['size']
            box=im.getbbox(alpha_only=False);tile=im.crop(box);data=io.BytesIO()
            tile.save(data,format='WEBP',lossless=True,quality=90,method=4,exact=True)
            name=f'{n:04}.webp';z.writestr(name,data.getvalue())
            meta['frames'].append(dict(file=name,x=box[0],y=box[1],sha256=hashlib.sha256(im.tobytes()).hexdigest()))
    z.writestr('layout.json',json.dumps(meta,indent=2),compress_type=zipfile.ZIP_DEFLATED)
with zipfile.ZipFile(out) as z:
    index=json.loads(z.read('layout.json'))
    for item in index['frames']:
        full=Image.new('RGBA',tuple(index['size']));tile=Image.open(io.BytesIO(z.read(item['file'])))
        full.paste(tile,(item['x'],item['y']))
        assert hashlib.sha256(full.tobytes()).hexdigest()==item['sha256'],item['file']
print('Validated RGBA',len(index['frames']),'source',original,'archive',out.stat().st_size)
