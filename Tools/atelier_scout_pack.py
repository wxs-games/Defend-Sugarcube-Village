"""Repack original Scout grids without re-rendering. Run from project root."""
from pathlib import Path
import struct
import shutil
from PIL import Image

originals = Path('Docs/MiniatureGarden/Atelier/Scout-Ranger/OriginalSheets')
stage = Path('Library/ScoutCompare/packed')
assets = Path('Assets/Resources/MiniGarden')
names = ['Scout.png', 'Scout1.png', 'Scout2.png', 'Scout3.png', 'ScoutQuiet.png']
index = 'ScoutLayout.bytes'


def tiles(sheet, page, grid=None):
    cols, rows, w, h = grid or ((8,5,224,256) if page == 4 else (9,8,224,256))
    assert sheet.mode == 'RGBA' and sheet.size == (cols*w, rows*h)
    for y in range(0, sheet.height, h):
        for x in range(0, sheet.width, w):
            yield sheet.crop((x, y, x+w, y+h))


def layout(sizes, width):
    # Keep all origins on the same DXT block grid, never rotate tiles.
    coords = [None]*len(sizes)
    x = y = row = used = 0
    for i in sorted(range(len(sizes)), key=lambda i: -sizes[i][1]):
        w, h = sizes[i]
        if x+w > width:
            x, y, row = 0, y+row, 0
        coords[i] = x, y
        x += w
        row = max(row, h)
        used = max(used, x)
    return used, y+row, coords


def compact(frames):
    crops, offsets = [], []
    for frame in frames:
        x, y, r, b = frame.getbbox(alpha_only=False)
        # Leave a full transparent block for alpha dilation and bilinear filtering.
        left, top = max(0, x//4*4-4), max(0, y//4*4-4)
        crops.append(frame.crop((left, top, min(frame.width, (r+7)//4*4), min(frame.height, (b+7)//4*4))))
        offsets.append((left, top))
    sizes = [c.size for c in crops]
    w, h, coords = min((v for v in (layout(sizes, width) for width in range(512, 2049, 4))
                        if v[1] <= 2048), key=lambda v: v[0]*v[1])
    sheet = Image.new('RGBA', (w, h))
    table = bytearray(struct.pack('<HH', w, h))
    for tile, pos, offset in zip(crops, coords, offsets):
        sheet.paste(tile, pos)
        table.extend(struct.pack('<6H', *pos, *tile.size, *offset))
    return sheet, table


def verify(source, packed, manifest, gpu=False, files=names, grid=None):
    import numpy as np
    data = manifest.read_bytes()
    offset = differences = count = pixels = 0
    for page, name in enumerate(files):
        sheet = Image.open(packed/name)
        assert sheet.size == struct.unpack_from('<HH', data, offset)
        pixels += sheet.width*sheet.height
        offset += 4
        for tile in tiles(Image.open(source/name), page, grid):
            x,y,w,h,l,t = struct.unpack_from('<6H', data, offset)
            offset += 12
            assert x+w <= sheet.width and y+h <= sheet.height and l+w <= tile.width and t+h <= tile.height
            restored = Image.new('RGBA', tile.size)
            restored.paste(sheet.crop((x,y,x+w,y+h)), (l,t))
            diff = np.any(np.asarray(tile) != np.asarray(restored), axis=2)
            if gpu:
                # Include the transparent RGB immediately adjacent to every visible pixel.
                from PIL import ImageFilter
                diff &= (np.asarray(tile.getchannel('A').filter(ImageFilter.MaxFilter(3)))>0) | (np.asarray(restored)[:,:,3]>0)
            differences += int(diff.sum())
            count += 1
    print('frames', count, 'different pixels', differences, 'atlas pixels', pixels)
    expected = len(files)*grid[0]*grid[1] if grid else 328
    assert offset == len(data) and count == expected and not differences


def build(source=originals, publish=False):
    stage.mkdir(exist_ok=True, parents=True)
    data = bytearray()
    for page, name in enumerate(names):
        sheet, table = compact(tiles(Image.open(source/name), page))
        sheet.save(stage/name, optimize=True)
        print(name, sheet.size, (stage/name).stat().st_size)
        data.extend(table)
    (stage/index).write_bytes(data)
    verify(source, stage, stage/index)
    if publish:
        for name in names+[index]:
            shutil.copyfile(stage/name, assets/name)


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--publish', action='store_true', help='install verified pages in Unity')
    build(publish=parser.parse_args().publish)
