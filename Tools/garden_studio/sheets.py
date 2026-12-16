"""Rebuild runtime sheets from the 1024px transparent source, retained outside of Assets.
Run from project root: python Tools/garden_studio/sheets.py --publish Pip Fern Hazel Kit
"""
import argparse,sys,struct,os,json,shutil,zipfile,hashlib
from pathlib import Path
from PIL import Image,ImageFilter
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from atelier_scout_pack import compact
from atelier_sheets import import_settings,dest

cache=Path(os.environ.get('GARDEN_STUDIO_CACHE','Library/VillageStudio'))
docs=Path('Docs/MiniatureGarden/Atelier/Village')
stage=cache/'Packed'
stage.mkdir(exist_ok=True,parents=True)
specs={'Pip':(3,40),'Fern':(3,40),'Hazel':(3,32),'Kit':(3,40)}
size=352

def tile(f):
    with Image.open(f) as pic:
        assert pic.mode=='RGBA' and pic.size==(1024,1024)
        a,b,c,d=pic.getbbox()
        if min(a,b,1024-c,1024-d)<5:raise ValueError((f,pic.getbbox()))
        # One warm contour at miniature scale, antialiased before resampling.
        shadow=Image.new('RGBA',pic.size,(65,29,22,0))
        shadow.putalpha(pic.getchannel('A').filter(ImageFilter.MaxFilter(7)).point(lambda x:x*.74))
        shadow.alpha_composite(pic)
        down=shadow.resize((size,size),Image.Resampling.LANCZOS)
    rgb=down.convert('RGB').filter(ImageFilter.UnsharpMask(.91,59,4))
    rgb.putalpha(down.getchannel('A'))
    return rgb

def build(name,publish=False):
    root=cache/name
    track=root/'track.json'
    meta=json.loads(track.read_text())
    n,per=specs[name]
    count=n*per
    assert sum(c for _,c in meta['clips'])==count==len(meta['frames'])
    art=[root/f'take{i+1:04}.png' for i in range(count)]
    if not all(p.is_file() for p in art):raise ValueError(f'Incomplete animation: {name}')
    master=docs/name/(name+'-RGBA.zip')
    with zipfile.ZipFile(master.with_suffix('.tmp'),'w',zipfile.ZIP_STORED) as z:
        for path in art+[track]:z.write(path,name+'/'+path.name)
    with zipfile.ZipFile(master.with_suffix('.tmp')) as z:
        assert z.testzip() is None and all(z.read(name+'/'+p.name)==p.read_bytes() for p in art+[track])
    master.with_suffix('.tmp').replace(master)
    index=bytearray()
    outputs=[];pixels=0
    stats=[];last=None
    for page in range(n):
        tiles=[tile(f) for f in art[per*page:per*(page+1)]]
        sheet,block=compact(tiles)
        assert max(sheet.size)<=2048
        path=stage/(name+(str(page) if page else '')+'.png')
        sheet.save(path,compress_level=7)
        with Image.open(path) as src:
            assert src.size==struct.unpack_from('<HH',block,0)
            pixels+=src.width*src.height
            for j,im in enumerate(tiles):
                x,y,w,h,left,top=struct.unpack_from('<6H',block,4+12*j)
                recovered=Image.new('RGBA',im.size)
                recovered.paste(src.crop((x,y,x+w,y+h)),(left,top))
                assert recovered.tobytes()==im.tobytes()
                rgb=np.asarray(im.convert('RGBa')).astype('int16')
                if last is not None:stats.append(float(np.abs(rgb-last).mean()))
                last=rgb
        outputs.append(path);index.extend(block)
        print(name,page,sheet.size,round(path.stat().st_size/1e6,3),'MB',flush=True)
    manifest=stage/(name+'Layout.bytes')
    manifest.write_bytes(index);outputs.append(manifest)
    if publish:
        for f in outputs:
            obj=dest/f.name
            import_settings(obj,dest/('Smith.png.meta' if f.suffix=='.png' else 'SmithLayout.bytes.meta'))
            shutil.copyfile(f,obj)
            assert obj.read_bytes()==f.read_bytes()
    print(name,'OK',count,'frames',pixels,'texels',sum(f.stat().st_size for f in outputs),'bytes',
          'largest frame delta',round(max(stats),3),'at',np.argmax(stats)+1,flush=True)

if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('names',nargs='*')
    cli.add_argument('--publish',action='store_true')
    args=cli.parse_args()
    for name in args.names or specs:build(name,args.publish)
