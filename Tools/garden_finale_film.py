import subprocess as sp,json
from pathlib import Path
import numpy as np
src=Path('Library/GaitFilm')
out=Path('Docs/MiniatureGarden/Gait')
out.mkdir(parents=True,exist_ok=True)
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and log.count('OK Stage ')==6 and 'FAILED' not in log
mix=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(mix)-36*48000)<1025 and np.isfinite(mix).all()
for i in range(6):
    a=mix[i*288000:(i+1)*288000]
    rms=np.sqrt((a*a).mean())
    assert rms>.0005
    log+=f'Chapter {i+1} RMS {rms:.4f} peak {abs(a).max():.4f}\n'
video=out/'Leaders.mp4'
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ac','2','-ar','48000','-i',src/'mix.f32','-af','apad','-t','36','-c:v','libx264','-threads','8','-crf','16','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart',video],check=True)
streams=json.loads(sp.check_output(['ffprobe','-v','error','-show_entries','stream=width,height,nb_frames,duration,sample_rate,channels','-of','json',video]))['streams']
assert streams[0]['nb_frames']=='1080' and streams[1]['channels']==2 and abs(float(streams[1]['duration'])-36)<.04
log+=str(streams)+'\n'
print(log)
(out/'Checks.txt').write_text(log,encoding='utf8')
