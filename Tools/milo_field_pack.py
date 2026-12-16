"""Bake all three atelier_throw.py takes together so foot and release tracks cannot drift."""
from pathlib import Path
import json,struct,sys
from PIL import Image
from atelier_sheets import import_settings,dest
sys.path.insert(0,'Library/WatchEncoder')
import imagequant
depth='depth' in sys.argv
source=448 if depth else 768
root=Path('Library/Depth/Milo') if depth else Path('D:/GardenStride-DOUYIN/Milo')
def track(key):
    return json.loads((root/key/'track.json').read_text())
right,left,idle=map(track,['Throw','Turns','Idle'])
for offset,src,target in [(30,right,left),(45,left,right)]:
    for i in (0,1):
        assert abs(left['nut'][offset+13][i]-target['nut'][13][i])<1e-5
    assert max(abs(a-b) for a,b in zip(left['contacts'][offset],src['contacts'][0]))<.001
    assert max(abs(a-b) for a,b in zip(left['contacts'][offset+14],target['contacts'][14]))<.001
    assert all(max(c[2],c[5])>.999 for c in left['contacts'][offset:offset+15])
for start,take in [(0,right),(24,left)]:
    assert all(c==take['contacts'][0] for c in idle['contacts'][start:start+24])
out=root/'Pack'
out.mkdir(exist_ok=True)
def data(name,values):
    (out/(name+'.bytes')).write_bytes(struct.pack('<%df'%len(values),*values))
def flatten(rows):return [v for row in rows for v in row]
data('ScoutThrowTrack',right['foot']+right['nut'][13]+[13]+flatten(right['soles'][:2]))
data('ScoutTurnTrack',left['nut'][13]+flatten(left['contacts']))
data('ScoutPushTrack',flatten(right['contacts']))
if 'check' in sys.argv:sys.exit()
for key,atlas,start,count,cols,tile in [('Throw','ScoutThrow',0,30,6,320),('Turns','ScoutLeft',0,30,6,320),('Turns','ScoutTurn',30,30,6,320),('Idle','ScoutReady',0,48,8,256)]:
    page=Image.new('RGBA',(cols*tile,count//cols*tile))
    for j in range(count):
        with Image.open(root/key/f'f{j+1+start:04}.png') as im:
            assert im.mode=='RGBA' and im.size==(source,source)
            x,y,r,b=im.getchannel('A').getbbox()
            assert min(x,y,source-r,source-b)>4,(key,j,(x,y,r,b))
            page.paste(im.resize((tile,tile),Image.Resampling.LANCZOS),(j%cols*tile,j//cols*tile))
    if depth or key=='Idle':page=imagequant.quantize_pil_image(page,dithering_level=.13)
    f=out/(atlas+'.png')
    page.save(f,compress_level=6)
    print(atlas,f.stat().st_size,flush=True)
for f in out.iterdir():
    target=dest/(('Depth' if depth else '')+f.name)
    import_settings(target,dest/('ScoutThrowTrack.bytes.meta' if f.suffix=='.bytes' else 'ScoutThrow.png.meta'))
    target.write_bytes(f.read_bytes())
print('Published 138 poses. Turn endpoints and both planted idle loops verified.')
