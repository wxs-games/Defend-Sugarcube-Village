"""Validate a naturally targeted first-wave take. No synthetic shots or pose interpolation."""
import subprocess as sp, numpy as np, wave
from scipy.signal import correlate,resample_poly
from atelier_bram_capture import ROOT,verify
src=ROOT/'Library/GardenTurns'
out=ROOT/'Docs/MiniatureGarden'
checks=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert checks.strip().endswith('Done') and 'Audio 48000' in checks
turns=[(int(row.split()[1]),row.split()[2]) for row in checks.splitlines() if row.startswith('Turn ')]
shots=[(int(row.split()[1]),float(row.split()[2])) for row in checks.splitlines() if row.startswith('Release ')]
assert {d for _,d in turns}=={'left','right'}
assert all(a[1]!=b[1] for a,b in zip(turns,turns[1:]))
for f,d in turns:
    release=next(((i,x) for i,x in shots if f<=i<=f+18),None)
    # The last target can die during windup. Report unmatched turns explicitly.
    if not release:
        print("Turn without projectile", f,d)
        assert f>shots[-1][0]
    if release:assert (release[1]<0)==(d=='left')
mix=src/'mix.f32'
audio=np.fromfile(mix,dtype='<f4').reshape(-1,2).mean(axis=1)
source='Unity stereo mix'
with wave.open(str(ROOT/'Assets/Resources/MiniGarden/BloomCast.wav'),'rb') as sound:
    signal=resample_poly(np.frombuffer(sound.readframes(sound.getnframes()),dtype='<i2')/32768,2,1)
if not len(audio):
    source='Empty mixer. BloomCast only, timed to Unity Release events.'
    audio=np.zeros(672000,dtype='<f4')
    for i,x in shots:
        part=audio[i*800:i*800+len(signal)]
        part+=signal[:len(part)]*.21
    mix=src/'cast-only.f32'
    np.repeat(audio,2).tofile(mix)
assert abs(len(audio)-672000)<=1024 and np.isfinite(audio).all()
lags=[]
for i,x in shots:
    if i<4 or i>826:continue
    scores=correlate(audio[i*800-2400:i*800+2400+len(signal)],signal,mode='valid')/np.dot(signal,signal)
    if scores.max()>.045:lags.append((scores.argmax()-2400)/48)
print(turns,'audio',len(lags),'of',len(shots),'max abs ms',max(map(abs,lags)),flush=True)
# Keep the full-height video and the uninterrupted, half-speed detail at native scale.
full=out/'Garden-Turns.mp4'
close=out/'Garden-Turns-Close.mp4'
opts=['-c:v','libx264','-preset','fast','-threads','5','-crf','15','-pix_fmt','yuv420p','-movflags','+faststart']
sp.run(['ffmpeg','-v','error','-y','-framerate','60','-i',src/'%03d.jpg','-ar','48000','-ac','2','-f','f32le','-i',mix,
        '-filter_complex','[0:v]split=2[main][copy];[copy]crop=480:480:300:1604,setpts=2*PTS,fps=30:round=up[detail]',
        '-map','[main]','-map','1:a',*opts,'-af','apad=whole_len=672000,atrim=end_sample=672000',
        '-c:a','aac','-b:a','192k',full,'-map','[detail]',*opts,'-an',close],check=True)
verify(full,1080,2340,840,60)
(out/'Garden-Turns-checks.txt').write_text(checks+source+'\n'+f'Mix samples {len(audio)} per channel. Matched {len(lags)} throws. Maximum offset {max(map(abs,lags)):.2f} ms.\n')
