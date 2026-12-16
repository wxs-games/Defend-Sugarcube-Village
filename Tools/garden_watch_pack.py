"""Pack 638 complete 3D renders. pip install --target Library/WatchEncoder imagequant==1.1.6"""
import sys,struct
from pathlib import Path
sys.path.insert(0,'Library/WatchEncoder')
import imagequant
from PIL import Image
from atelier_scout_pack import compact
from atelier_sheets import dest,import_settings
cast=['Hazel','Duke','Pip','Bram','Fern','Lily','Kit','Milo']
def frame(role,view,i):
    layer='WatchWide' if role=='Duke' else 'WatchRefined' if role=='Lily' else 'Watch' if role=='Milo' else 'WatchRig'
    path=Path('Library')/layer/role/f'{view}-{i:02}.png'
    with Image.open(path) as src:
        assert src.mode=='RGBA'
        rect=src.getchannel('A').point(lambda a:255 if a>28 else 0).getbbox()
        if min(rect[:2])<1 or max(rect[2:])>=src.width: print('edge',path,rect)
        return src.resize((208,208),Image.Resampling.LANCZOS)
def pack(name,tiles):
    sheet,data=compact(tiles)
    assert len(data)==4+12*len(tiles)
    pic=dest/(name+'.png')
    table=dest/(name+'Layout.bytes')
    refined=imagequant.quantize_pil_image(sheet,dithering_level=.23)
    refined.save(pic,compress_level=8)
    with Image.open(pic) as decoded:
        assert decoded.size==sheet.size and 'transparency' in decoded.info
    table.write_bytes(data)
    import_settings(pic,dest/'Smith.png.meta')
    import_settings(table,dest/'BramLayout.bytes.meta')
    print(name,sheet.size,pic.stat().st_size,flush=True)
if __name__=='__main__':
    # Keep the historical entry point, but never publish obsolete 82-frame pages.
    import runpy
    requested=sys.argv[1:] or cast[:-1]+['Line']
    if 'Line' in requested:
        pack('WatchLine',[frame(r,0,i) for r in cast for i in range(8)])
    jobs=[r for r in requested if r!='Line']
    if jobs:
        sys.argv[1:]=jobs
        runpy.run_path(str(Path(__file__).with_name('garden_duet_pack.py')),run_name='__main__')
