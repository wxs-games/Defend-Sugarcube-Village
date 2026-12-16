"""Verify and encode Unity's stereo village take. No dub or time stretching."""
import subprocess as sp
import sys, wave
from scipy.signal import correlate, resample_poly
from pathlib import Path
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from atelier_bram_capture import verify, ROOT

base=ROOT/'Library/VillageCast'
out=ROOT/'Docs/MiniatureGarden/Atelier/Village'
checks=(base/'checks.txt').read_text(encoding='utf-8-sig').splitlines()
assert checks[-1]=='Done'
w,h,fps,n,rate=next(map(int,row.split()[1:]) for row in checks if row.startswith('Capture '))
assert (w,h,fps,n)==(1080,2340,30,675)
mix=base/'mix.f32'
audio=np.fromfile(mix,dtype='<f4').reshape(-1,2)
total=n*rate//fps
assert np.all(np.isfinite(audio)) and abs(len(audio)-total)<=1024
report=[f'Unity stereo {len(audio)} samples per channel. Tail adjustment {total-len(audio)} samples.']
for line in checks:
    if not line.startswith('Sound '):continue
    _,i,name=line.split()
    a=int(i)*rate//fps
    region=audio[max(0,a-rate//30):a+rate//6]
    peak=abs(region).max()
    assert peak>1e-4
    # Identify the *actual* Foley in the stereo mix, even over background music.
    with wave.open(str(ROOT/'Assets/Resources/MiniGarden'/(name+'.wav')),'rb') as src:
        pcm=np.frombuffer(src.readframes(src.getnframes()),dtype='<i2')/32768
        ref=resample_poly(pcm,rate,src.getframerate())
    margin=rate//10
    signal=audio[a-margin:a+len(ref)+margin].mean(axis=1)
    match=correlate(signal,ref,mode='valid')/np.dot(ref,ref)
    lag=(match.argmax()-margin)/rate
    assert match.max()>.05 and abs(lag)<1/fps,(name,i,lag,match.max())
    report.append(f'{name} {int(i)/fps:.3f}s peak {20*np.log10(peak):.1f} dBFS source offset {lag*1000:.1f} ms')
print(*report,sep='\n',flush=True)
# Viewport crop at 1:1. The foreground chat and building interiors need different heights.
graph=(f"[0:v]trim=end_frame={n},split=2[full][crop];"
       "[crop]crop=1080:588:0:'if(lt(n,60),246,if(between(n,525,557)+gte(n,633),1436,0))'[close]")
opts=['-c:v','libx264','-threads','6','-crf','15','-preset','fast','-x264-params','rc-lookahead=16','-pix_fmt','yuv420p',
      '-af',f'apad=whole_len={total},atrim=end_sample={total}','-c:a','aac','-b:a','192k','-movflags','+faststart']
names=['Village-Cast','Village-Cast-Close']
files=[out/(name+'.partial.mp4') for name in names]
sp.run(['ffmpeg','-v','error','-y','-framerate',str(fps),'-start_number','0','-i',base/'%03d.jpg',
        '-ar',str(rate),'-ac','2','-f','f32le','-i',mix,'-filter_complex',graph,
        '-map','[full]','-map','1:a',*opts,files[0],'-map','[close]','-map','1:a',*opts,files[1]],check=True)
for file,height in zip(files,[2340,588]):verify(file,1080,height,n,fps)
for file,name in zip(files,names):file.replace(out/(name+'.mp4'))
(out/'Village-Cast-checks.txt').write_text('\n'.join(checks+report)+'\n',encoding='utf-8')
