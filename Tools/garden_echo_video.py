"""Check timing against source effects. Encode only the original Unity stereo bus."""
from pathlib import Path
import subprocess as sp
import json
import numpy as np
from scipy import signal
from scipy.io import wavfile
root=Path(__file__).resolve().parents[1]
src=root/'Library/VillageEcho'
dest=root/'Docs/MiniatureGarden/First-Echo.mp4'
report=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert report.strip().endswith('Done') and 'FAILED' not in report,report
bus=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(bus)-720000)<=1024 and np.isfinite(bus).all(),bus.shape
mono=bus.mean(axis=1)
for key,frame in [('EchoKnock',30),('EchoDistant',173),('EchoRivet',265)]:
    hz,y=wavfile.read(root/f'Assets/Resources/MiniGarden/{key}.wav')
    ref=signal.resample_poly(y.astype(float)/32768,48000,hz)
    start=frame*1600
    lo=start-16000
    x=mono[lo:start+len(ref)+16000]
    c=signal.correlate(x,ref,mode='valid')
    j=c.argmax()
    peak=c[j]/(np.linalg.norm(ref)*np.linalg.norm(x[j:j+len(ref)]))
    line=f'{key} offset {(lo+j-start)/48:.1f} ms, correlation {peak:.3f}'
    print(line,flush=True)
    report+=line+'\n'
    assert peak>.10 and abs(lo+j-start)<6000,line
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg',
        '-f','f32le','-ar','48000','-ac','2','-i',src/'mix.f32','-af','apad','-t','15',
        '-c:v','libx264','-crf','15','-preset','fast','-threads','6','-pix_fmt','yuv420p',
        '-c:a','aac','-b:a','224k','-movflags','+faststart',dest],check=True)
streams=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries',
       'stream=nb_frames,width,height,r_frame_rate,duration,channels,sample_rate',dest]))['streams']
print(streams)
assert streams[0]['nb_frames']=='450' and streams[1]['channels']==2 and float(streams[1]['duration'])>=14.98
dest.with_name('First-Echo-checks.txt').write_text(report+str(streams),encoding='utf8')
