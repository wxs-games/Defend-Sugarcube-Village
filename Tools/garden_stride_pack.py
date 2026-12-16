"""Pack one UV grid per original 3D performance. No frame-by-frame recentering.
Install imagequant==1.1.6 under Library/WatchEncoder as for the village cast."""
from pathlib import Path
import sys
sys.path.insert(0,'Library/WatchEncoder')
import imagequant
from atelier_sheets import import_settings,dest
from PIL import Image
for r,size in [('lady',248),('ant',128),('beetle',168),('wing',160)]:
    source=Path('Library/GardenStride')/r
    count=16 if r=='wing' else 32
    sheet=Image.new('RGBA',(8*size,count//8*size))
    edge=999
    hashes=set()
    for i in range(count):
        with Image.open(source/f'{i:02}.png') as im:
            assert im.mode=='RGBA'
            x,y,right,bottom=im.getchannel('A').point(lambda a:255 if a>130 else 0).getbbox()
            edge=min(edge,x,y,im.width-right,im.height-bottom)
            tile=im.resize((size,size),Image.Resampling.LANCZOS)
            hashes.add(hash(tile.tobytes()))
            sheet.paste(tile,((i%8)*size,(i//8)*size))
    print(r,len(hashes),'poses; margin',edge,flush=True)
    assert len(hashes)==count and edge>1
    pic=dest/('Stride'+r.capitalize()+'.png')
    imagequant.quantize_pil_image(sheet,dithering_level=.14).save(pic,compress_level=8)
    import_settings(pic,dest/'Smith.png.meta')
    print(pic.stat().st_size,flush=True)
