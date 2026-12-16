"""Encode the isolated Unity Record names take; do not interpolate poses."""
from pathlib import Path
import json
import subprocess as sp

root = Path(__file__).resolve().parents[1]
source = root/'Library/VillageNames'
out = root/'Docs/MiniatureGarden'
checks = (source/'check.txt').read_text(encoding='utf-8-sig')
if not checks.strip().endswith('Done') or 'FAIL' in checks or checks.count('OK Swap') != 3:
    raise ValueError(checks)
movie = out/'Village-Names.mp4'
sp.run(['ffmpeg','-v','error','-y','-framerate','24','-i',source/'%03d.jpg',
        '-frames:v','576','-c:v','libx264','-crf','14','-preset','fast','-threads','5',
        '-pix_fmt','yuv420p','-movflags','+faststart','-an',movie],check=True)
info = json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries',
       'stream=nb_frames,width,height,r_frame_rate,duration',movie]))['streams'][0]
assert (info['width'],info['height'],info['nb_frames'],info['r_frame_rate']) == (1080,2340,'576','24/1'), info
(out/'Village-Names-checks.txt').write_text(checks,encoding='utf8')
print(info,movie.stat().st_size)
