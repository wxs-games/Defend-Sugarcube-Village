"""Pack left throw and two directed step/throw transitions, preserving full RGBA frames."""
import json,struct,subprocess as sp
from pathlib import Path
if Path('Assets/Resources/MiniGarden/ScoutReady.png').exists():
    raise SystemExit('Legacy atlas. Bake all three Milo takes together with Tools/milo_field_pack.py.')
from PIL import Image
from atelier_sheets import dest, import_settings
cache=Path('Library/ScoutTurns')
out=Path('Docs/MiniatureGarden/Atelier/Scout-Ranger')
track=json.loads((cache/'track.json').read_text())
right=json.loads((out/'Scout-Throw.json').read_text())
assert all((cache/f'f{i:04d}.png').is_file() for i in range(1,61))
def same(a,b):return all(abs(x-y)<.0001 for x,y in zip(a,b))
for offset,source,target in [(30,right,track),(45,track,right)]:
    for j in (0,1):
        assert same(track['contacts'][offset][3*j:3*j+2],source['soles'][j])
        assert same(track['contacts'][offset+13][3*j:3*j+2],target['soles'][j])
    assert same(track['nut'][offset+13],target['nut'][13])
    for row in track['contacts'][offset:offset+15]:
        assert max(row[2],row[5])>.999
movie=out/'Scout-Turns.mov'
sp.run(['ffmpeg','-y','-v','error','-framerate','60','-start_number','1','-i',cache/'f%04d.png','-frames:v','60','-c:v','png','-pix_fmt','rgba',movie],check=True)
with sp.Popen(['ffmpeg','-v','error','-i',movie,'-pix_fmt','rgba','-f','rawvideo','-'],stdout=sp.PIPE) as proc:
    for page in range(2):
        sheet=Image.new('RGBA',(1920,1600))
        for i in range(30):
            frame=page*30+i
            im=Image.frombytes('RGBA',(768,768),proc.stdout.read(768*768*4))
            assert im.tobytes()==Image.open(cache/f'f{frame+1:04d}.png').tobytes()
            a,b,c,d=im.getbbox()
            assert min(a,b,768-c,768-d)>6,(frame,im.getbbox())
            sheet.paste(im.resize((320,320),Image.Resampling.LANCZOS),((i%6)*320,(i//6)*320))
        target=dest/('ScoutTurn.png' if page else 'ScoutLeft.png')
        import_settings(target,dest/'ScoutThrow.png.meta')
        sheet.save(target)
        print(target,target.stat().st_size)
    assert proc.wait()==0
data=dest/'ScoutTurnTrack.bytes'
import_settings(data,dest/'ScoutThrowTrack.bytes.meta')
data.write_bytes(struct.pack('<362f',*track['nut'][13],*(x for frame in track['contacts'] for x in frame)))
(out/'Scout-Turns.json').write_text(json.dumps(track,indent=2))
print('Checked both handoffs, support foot, release, and all 60 full poses.')
