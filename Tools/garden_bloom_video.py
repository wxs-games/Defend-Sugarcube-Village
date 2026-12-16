"""Encode the actual Unity capture and check the seven cues against its PCM mix."""
import wave, subprocess as sp
from pathlib import Path
import numpy as np
from scipy.signal import correlate,resample_poly
from atelier_bram_capture import ROOT,verify
src=ROOT/'Library/GardenBlooms'
out=ROOT/'Docs/MiniatureGarden'
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and 'Audio 48000' in log
mix=src/'mix.f32'
pcm=np.fromfile(mix,dtype='<f4').reshape(-1,2).mean(axis=1)
assert abs(len(pcm)-960000)<=1024 and np.isfinite(pcm).all()
for clip in sorted((ROOT/'Assets/Resources/MiniGarden').glob('Bloom*.wav')):
    with wave.open(str(clip),'rb') as f:
        ref=resample_poly(np.frombuffer(f.readframes(f.getnframes()),dtype='<i2')/32768,2,1)
    scores=correlate(pcm,ref,mode='valid')/np.dot(ref,ref)
    print(clip.stem,round(scores.argmax()/48000,3),round(scores.max(),3),flush=True)
    assert scores.max()>.045
full=out/'Garden-Blooms.mp4'
detail=out/'Garden-Throw.mp4'
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-ar','48000','-ac','2','-f','f32le','-i',mix,
        '-c:v','libx264','-crf','15','-threads','5','-preset','fast','-pix_fmt','yuv420p','-af','apad=whole_len=960000,atrim=end_sample=960000',
        '-c:a','aac','-b:a','192k','-movflags','+faststart',full],check=True)
verify(full,1080,2340,600,30)
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg',
        '-vf','trim=end_frame=75,crop=512:512:284:1536,setpts=2*PTS,fps=30','-frames:v','150',
        '-c:v','libx264','-crf','14','-pix_fmt','yuv420p','-movflags','+faststart',detail],check=True)
