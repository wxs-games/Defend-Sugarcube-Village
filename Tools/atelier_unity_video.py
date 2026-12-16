"""Encode the Unity Game view and the two room close-ups with their in-game audio assets."""
from pathlib import Path
import subprocess, shutil
folder=Path('Library/GardenCrafts')
out=Path('Docs/MiniatureGarden/Atelier')
assert 'Done' in (folder/'checks.txt').read_text(encoding='utf-8')
assert all((folder/f'{i:03}.jpg').is_file() for i in range(450))
def encode(close):
    args=[shutil.which('ffmpeg'),'-hide_banner','-loglevel','error','-y','-framerate','30','-i',str(folder/'%03d.jpg')]
    for name in ['Smith','Gardener']:
        args+=['-stream_loop','1','-i',f'Assets/Resources/MiniGarden/{name}Room.wav']
    # Framebuffer reads are silent. Reattach the same mono loops on the capture timeline.
    audio='[1:a]atrim=duration=4.5,afade=t=out:st=4.38:d=0.12[s];[2:a]atrim=duration=5.5,afade=t=out:st=5.38:d=0.12[g];'
    if close:
        graph=audio+'[0:v]crop=1080:590:0:0,select=between(n\\,90\\,224)+between(n\\,270\\,434),setpts=N/(30*TB)[v];[s][g]concat=n=2:v=0:a=1,volume=0.75[a]'
    else:
        graph=audio+'[s]adelay=3000:all=1[a1];[g]adelay=9000:all=1[a2];[a1][a2]amix=inputs=2:normalize=0,apad=whole_dur=15,volume=0.75[a]'
    dest=out/('Craft-Rooms.mp4' if close else 'Craft-Village.mp4')
    subprocess.run(args+['-filter_complex',graph,'-map','[v]' if close else '0:v','-map','[a]','-threads','8','-c:v','libx264','-crf','11','-pix_fmt','yuv420p','-preset','medium','-c:a','aac','-b:a','96k','-movflags','+faststart',str(dest)],check=True)
for close in [True,False]:encode(close)
