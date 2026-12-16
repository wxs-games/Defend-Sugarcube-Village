"""Package the portrait Game view and a closer crop from Tools/MiniGarden/Record scout."""
from pathlib import Path
import subprocess
import sys
import re
import numpy as np

folder=Path('Library/ScoutSound')
output=Path('Docs/MiniatureGarden/Atelier/Scout-Ranger')
info=(folder/'check.txt').read_text(encoding='utf-8')
assert 'Complete' in info and '1080x2340' in info
rate=int(re.search(r'(\d+) Hz',info)[1])
channels=2 if 'Stereo' in info else 1
mix=np.fromfile(folder/'mix.f32',np.float32)
assert np.isfinite(mix).all() and abs(len(mix)/(rate*channels)-24.2)<.023
peak=np.max(abs(mix))
assert peak>.0001
gain=min(.88/peak,6)
args=['ffmpeg','-hide_banner','-loglevel','error','-y','-framerate','30','-i',str(folder/'%03d.jpg'),
      '-f','f32le','-ar',str(rate),'-ac',str(channels),'-i',str(folder/'mix.f32')]
walk='--walk' in sys.argv or '--reply' in sys.argv
reply='--reply' in sys.argv
for close in [True, False]:
    video=['-vf',"crop=500:500:'if(lt(n,576),290,252)':'if(lt(n,576),1130,96)',scale=800:800:flags=lanczos"] if close else []
    dest=output/('Unity-Sound-Detail.mp4' if close else 'Unity-Sound.mp4')
    duration=24.2
    if walk:
        dest=output/('Garden-Greeting-Detail.mp4' if close else 'Garden-Greeting.mp4')
        duration=19.2
        video=['-vf','crop=420:420:332:1174,scale=840:840:flags=lanczos'] if close else []
    if reply:
        prefix='Scout-Packed' if '--packed' in sys.argv else 'Garden-Reply'
        dest=output/(prefix+('-Detail.mp4' if close else '.mp4'))
        if close:
            duration=7
            video=['-vf','trim=start_frame=60:end_frame=270,setpts=PTS-STARTPTS,crop=412:412:402:1180,scale=824:824:flags=lanczos']
    trim='atrim=start=2:end=9,asetpts=PTS-STARTPTS,' if reply and close else ''
    subprocess.run(args+video+['-t',str(duration),'-af' ,f'{trim}volume={gain},apad=whole_dur={duration},atrim=duration={duration},afade=t=in:d=0.05,afade=t=out:st={duration-.11}:d=0.11',
                         '-threads','8','-c:v','libx264','-crf','13','-pix_fmt','yuv420p','-preset','medium',
                         '-c:a','aac','-b:a','192k','-movflags','+faststart',str(dest)],check=True)
    print(dest,dest.stat().st_size)

