"""Build and verify delivery and warehouse atlases. Add --publish to install in Unity."""
import argparse
import json
import shutil
import struct
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

from atelier_sheets import import_settings, dest
from atelier_scout_pack import compact

raw = Path('Library/AtelierMotion/Bram')
stage = raw/'Packed'


def projected_track(folder):
    # The dots on the ground use the same orthographic camera as the render.
    # Keep them in 640x360 space, even for half-resolution delivery art.
    forward = np.array([-8.2, -12.1, -6.3] if folder == 'Trail' else [12., 8.36, -4.004])
    forward /= np.linalg.norm(forward)
    right = np.cross(forward, [0, 0, 1])
    right /= np.linalg.norm(right)
    up = np.cross(right, forward)

    def project(x, y, z):
        delta = np.array([x, y, 0]) - np.array([0, -1.94, 2.035])
        return 320 + delta@right*640/10.36, 180 - delta@up*640/10.36, z

    track = json.loads((raw/folder/'track.json').read_text())
    anchors = np.array([[*project(*feet[0]), *project(*feet[1]), *project(*crate)]
                        for feet, crate in track], dtype='<f4')
    if anchors.shape != (180, 9) or not np.isfinite(anchors).all():
        raise ValueError(f'Invalid {folder} track')
    return anchors


def tile_from(path, size):
    with Image.open(path) as art:
        if art.mode != 'RGBA' or art.size != (size[0]*3, size[1]*3) or not art.getbbox():
            raise ValueError(f'Unexpected render: {path}')
        tile = art.resize(size, Image.Resampling.LANCZOS)
    rgb = tile.convert('RGB').filter(ImageFilter.UnsharpMask(1, 52, 3))
    rgb.putalpha(tile.getchannel('A'))
    return rgb


def pack(role, folder, count, length, size):
    outputs = []
    index = bytearray()
    for p in range(count):
        frames = [tile_from(raw/f'{folder}/take{i+1:04}.png', size)
                  for i in range(p*length, (p+1)*length)]
        sheet, data = compact(frames)
        path = stage/(role + (str(p) if p else '') + '.png')
        sheet.save(path, optimize=True)
        # Validate the decoded PNG, including every transparent edge and layout offset.
        with Image.open(path) as check:
            if (max(check.size) > 2048 or check.size != struct.unpack_from('<HH', data)
                    or len(data) != length*12+4):
                raise ValueError(f'Invalid atlas: {path}')
            for n, tile in enumerate(frames):
                x, y, w, h, left, top = struct.unpack_from('<6H', data, 4+12*n)
                restored = Image.new('RGBA', tile.size)
                restored.paste(check.crop((x, y, x+w, y+h)), (left, top))
                if (not w or not h or x+w > check.width or y+h > check.height
                        or left+w > tile.width or top+h > tile.height
                        or restored.tobytes() != tile.tobytes()):
                    raise ValueError(f'Invalid crop: {path}, frame {n}')
        outputs.append(path)
        index.extend(data)
        print(path, sheet.size, path.stat().st_size, flush=True)
    layout = stage/(role+'Layout.bytes')
    layout.write_bytes(index)
    return outputs + [layout]


def build(publish=False, trail=False, wait=False, depart=False):
    stage.mkdir(parents=True, exist_ok=True)
    role, folder = ('BramTrail', 'Trail') if trail else ('Bram', 'Freight')
    if depart:
        outputs = pack(role+'Depart', folder+'/Depart', 1, 45, (320,180))
    elif wait:
        folder += '/Wait'
        track = json.loads((raw/folder/'track.json').read_text())
        if len(track)!=60 or any(entry!=track[0] for entry in track):
            raise ValueError('Waiting feet or crate drifted')
        outputs = pack(role+'Wait', folder, 1, 60, (320,180))
    else:
        anchors = projected_track(folder)
        path = stage/(role+'Track.bytes')
        path.write_bytes(anchors.tobytes())
        outputs = [path] + pack(role, folder, 5, 36, (320, 180))
    if not trail and not wait and not depart:
        outputs += pack('BramLedger', 'Ledger', 1, 30, (640, 360))
    if publish:
        for path in outputs:
            target = dest/path.name
            template = 'Smith.png.meta' if path.suffix == '.png' else 'BramLayout.bytes.meta'
            import_settings(target, dest/template)
            shutil.copyfile(path, target)
            if target.read_bytes() != path.read_bytes():
                raise OSError(f'Copy failed: {target}')
        print('Installed', len(outputs), 'assets,', sum(p.stat().st_size for p in outputs), 'bytes')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--publish', action='store_true')
    parser.add_argument('--trail', action='store_true', help='pack only the uphill delivery')
    parser.add_argument('--wait', action='store_true')
    parser.add_argument('--depart', action='store_true')
    build(**vars(parser.parse_args()))
