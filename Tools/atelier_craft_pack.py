"""Build per-role animation atlases from full-size source grids."""
from atelier_scout_pack import assets, compact, tiles, verify
from pathlib import Path
from PIL import Image
import shutil

originals = Path('Docs/MiniatureGarden/Atelier/CraftOriginalSheets')
work = Path('Library/CraftCompare')
groups = {'Smith':4, 'Gardener':5, 'GardenerReply':1}


def process(role, source=originals, publish=False, gpu=False):
    files = [role+(str(i) if i else '')+'.png' for i in range(groups[role])]
    grid = (9,8,208,240) if role=='GardenerReply' else (6,5,336,388)
    index = role+'Layout.bytes'
    if gpu:
        return verify(work/'before',work/'after',assets/index,True,files,grid)
    stage = work/'packed'
    stage.mkdir(exist_ok=True, parents=True)
    data = bytearray()
    for name in files:
        sheet, table = compact(tiles(Image.open(source/name),0,grid))
        sheet.save(stage/name,optimize=True)
        print(name,sheet.size,(stage/name).stat().st_size,flush=True)
        data.extend(table)
    (stage/index).write_bytes(data)
    verify(source,stage,stage/index,False,files,grid)
    if publish:
        for name in files+[index]:
            shutil.copyfile(stage/name,assets/name)


if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--publish', action='store_true')
    parser.add_argument('--gpu', action='store_true')
    args=parser.parse_args()
    for role in groups:
        process(role,publish=args.publish,gpu=args.gpu)
