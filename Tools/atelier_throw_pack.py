"""Encode a lossless alpha movie. Decode whole video frames for deterministic in-game seeking."""
import subprocess as sp,json,struct
from pathlib import Path
if Path('Assets/Resources/MiniGarden/ScoutReady.png').exists():
    raise SystemExit('Legacy atlas. Bake all three Milo takes together with Tools/milo_field_pack.py.')
from PIL import Image
from atelier_sheets import dest,import_settings
cache=Path('Library/ScoutThrow')
out=Path('Docs/MiniatureGarden/Atelier/Scout-Ranger')
movie=out/'Scout-Throw.mov'
assert all((cache/f'f{i:04d}.png').exists() for i in range(1,31))
sp.run(['ffmpeg','-y','-v','error','-framerate','60','-start_number','1','-i',cache/'f%04d.png','-frames:v','30','-c:v','png','-pix_fmt','rgba',movie],check=True)
raw=sp.check_output(['ffmpeg','-v','error','-i',movie,'-pix_fmt','rgba','-f','rawvideo','-'])
n=768*768*4
assert len(raw)==30*n
sheet=Image.new('RGBA',(1920,1600))
for i in range(30):
    im=Image.frombytes('RGBA',(768,768),raw[n*i:n*(i+1)])
    assert im.tobytes()==Image.open(cache/f'f{i+1:04d}.png').tobytes()
    a,b,c,d=im.getbbox()
    assert min(a,b,768-c,768-d)>6,(i,im.getbbox())
    sheet.paste(im.resize((320,320),Image.Resampling.LANCZOS),((i%6)*320,(i//6)*320))
target=dest/'ScoutThrow.png'
import_settings(target,dest/'Scout.png.meta')
sheet.save(target)
track=json.loads((cache/'track.json').read_text())
release=track['release']
data=dest/'ScoutThrowTrack.bytes'
import_settings(data,dest/'ScoutTrack.bytes.meta')
data.write_bytes(struct.pack('<9f',*track['foot'],*track['nut'][release],release,*track['soles'][0],*track['soles'][1]))
(out/'Scout-Throw.json').write_text(json.dumps(track,indent=2))
print('Verified lossless RGBA movie and 30 full frames',target.stat().st_size)
