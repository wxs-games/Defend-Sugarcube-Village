"""Rebuild the battle pages. Preserve the 21 existing idle/alert frames per view."""
from garden_watch_pack import frame,cast,pack,Image,Path,sys
import shutil
out=Path('Docs/MiniatureGarden/Crew/Rigs')
out.mkdir(exist_ok=True,parents=True)
for role in sys.argv[1:] or cast[:7]:
    src=Path('Library/Duet')/role
    tiles=[]
    for view in [1,2]:
        tiles.extend(frame(role,view,i) for i in range(21))
        for i in range(21,65):
            with Image.open(src/f'{view}-{i:02}.png') as im:
                im.load()
                bounds=im.getchannel('A').point(lambda x:255 if x>60 else 0).getbbox()
                assert min(bounds[:2])>0 and max(bounds[2:])<288,(role,view,i,bounds)
                tiles.append(im.resize((208,208),Image.Resampling.LANCZOS))
        for a,z in ((21,39),(39,65)):
            block=tiles[-65:][a:z]
            assert len(set(x.tobytes() for x in block))>=len(block)-2,(role,view,a)
        assert tiles[-36].tobytes()!=tiles[-14].tobytes()
    pack('Watch'+str(cast.index(role)),tiles)
    shutil.copyfile(src/(role+'.blend'),out/(role+'.blend'))
