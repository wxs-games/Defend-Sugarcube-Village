"""Pack 30 Hz transparent Cycles renders into 1-second Unity pages.
Render Tools/atelier_motion.py -- atlas (and -- atlas garden) first.
The pages stay below 2048 in both dimensions, even on the WebGL importer.
"""
import re
import shutil
import subprocess
import sys
import uuid
from pathlib import Path
from PIL import Image, ImageFilter
from atelier_craft_pack import process

root=Path('Library/AtelierMotion')
dest=Path('Assets/Resources/MiniGarden')
tile=(336,388)
cols,rows=6,5

def import_settings(asset,original):
    meta=asset.with_name(asset.name+'.meta')
    if meta.exists():return
    data=original.read_text()
    data=re.sub(r'guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,data)
    if asset.suffix=='.png':
        data=data.replace('enableMipMap: 1','enableMipMap: 0')
    else:
        data=data.replace('quality: 1','quality: 0.6').replace('3D: 1','3D: 0').replace('sampleRateOverride: 44100','sampleRateOverride: 24000')
    meta.write_text(data)

def render_tile(path,left,size=tile):
    with Image.open(path) as pic:
        assert pic.size==(768,768) and pic.mode=='RGBA'
        x,y,r,b=pic.getbbox()
        assert x>=left+6 and y>=30 and r<=left+618 and b<=738,(path,pic.getbbox())
        art=pic.crop((left,24,left+624,744))
    # Coverage is filtered in premultiplied alpha to avoid bright fringes.
    ink=Image.new('RGBA',art.size,(63,27,16,0))
    ink.putalpha(art.getchannel('A').filter(ImageFilter.MaxFilter(9)).point(lambda a:a*.8))
    ink.alpha_composite(art)
    down=ink.resize(size,Image.Resampling.LANCZOS)
    # Compensate for bilinear sampling at 1:1 without expanding coverage.
    rgb=down.convert('RGB').filter(ImageFilter.UnsharpMask(1.05,72,3))
    rgb.putalpha(down.getchannel('A'))
    return rgb

def pack(role,pages,left):
    src=root/role
    grids=root/'CraftGrids'
    grids.mkdir(parents=True,exist_ok=True)
    for p in range(pages):
        sheet=Image.new('RGBA',(cols*tile[0],rows*tile[1]))
        for j in range(30):
            image=render_tile(src/'alphaHD'/f'{30*p+j:03}.png',left)
            sheet.paste(image,(j%cols*tile[0],j//cols*tile[1]))
        texture=grids/(role+(str(p) if p else '')+'.png')
        sheet.save(texture,compress_level=4)
        import_settings(dest/texture.name,dest/'poses.png.meta')
        print(texture,sheet.size,flush=True)
    process(role,grids,publish=True)
    clip=dest/(role+'Room.wav')
    subprocess.run([shutil.which('ffmpeg'),'-v','error','-y','-i',src/'foley.wav','-ar','24000','-ac','1',clip],check=True)
    import_settings(clip,dest.parent/'DefenseAudio'/'UiClick.wav.meta')

def pack_reply():
    # Only visible on the village map. The crop and foot anchor are the
    # same as the high-resolution indoor cycle, so no jump at the cut.
    size=(208,240)
    atlas=Image.new('RGBA',(9*size[0],8*size[1]))
    for i in range(72):
        tile_image=render_tile(root/'Gardener'/'Reply'/f'{i:03}.png',70,size)
        atlas.paste(tile_image,(i%9*size[0],i//9*size[1]))
    asset=root/'CraftGrids'/'GardenerReply.png'
    asset.parent.mkdir(parents=True,exist_ok=True)
    import_settings(dest/asset.name,dest/'Gardener.png.meta')
    atlas.save(asset,optimize=True)
    process('GardenerReply',asset.parent,publish=True)
    print(asset,atlas.size,asset.stat().st_size)

if __name__=='__main__':
    if 'reply' in sys.argv or (len(sys.argv)==1 and (root/'Gardener'/'Reply').is_dir()):
        pack_reply()
    for name,count,x in [('Smith',4,128),('Gardener',5,70)]:
        if len(sys.argv)==1 or name in sys.argv:pack(name,count,x)
