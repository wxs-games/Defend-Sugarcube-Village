"""Pack Blender's continuous patrol into four 9x8 pages with a matching floor track."""
from atelier_stride import frames, track
from PIL import Image, ImageFilter
from atelier_sheets import root, dest
from atelier_scout_pack import build

grids=root/'ScoutGrids'

def render_tile(frame):
    with Image.open(frame) as src:
        assert src.mode=='RGBA' and src.size==(448,512),frame
        x,y,r,b=src.getbbox()
        assert x>=6 and y>=6 and r<=442 and b<=506,(frame,src.getbbox())
        tile=Image.new('RGBA',src.size,(60,26,13,0))
        tile.putalpha(src.getchannel('A').filter(ImageFilter.MaxFilter(9)).point(lambda a:a*.88))
        tile.alpha_composite(src)
        tile=tile.resize((224,256),Image.Resampling.LANCZOS)
        detail=tile.convert('RGB').filter(ImageFilter.UnsharpMask(.85,67,3))
        detail.putalpha(tile.getchannel('A'))
        return detail

def pack_quiet():
    sheet=Image.new('RGBA',(8*224,5*256))
    for i in range(40):
        frame=root/'Scout'/f'quiet{128+i:03}.png'
        sheet.paste(render_tile(frame),(i%8*224,i//8*256))
    asset=grids/'ScoutQuiet.png'
    sheet.save(asset,optimize=True)
    print(asset,sheet.size,asset.stat().st_size)

def pack():
    pages=[]
    for p in range(frames//72):
        sheet=Image.new('RGBA',(9*224,8*256))
        for i in range(72):
            frame=root/'Scout'/f'{72*p+i:03}.png'
            sheet.paste(render_tile(frame),(i%9*224,i//9*256))
        pages.append(sheet)
    for page,sheet in enumerate(pages):
        asset=grids/('Scout'+(str(page) if page else '')+'.png')
        sheet.save(asset,optimize=True)
        print(asset,sheet.size,asset.stat().st_size)

    (dest/'ScoutTrack.bytes').write_bytes(b''.join(track(i) for i in range(frames)))

if __name__=='__main__':
    grids.mkdir(parents=True,exist_ok=True)
    pack()
    pack_quiet()
    build(grids,publish=True)
