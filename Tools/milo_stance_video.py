"""Encode both views of the same Unity recording with the unedited game mix."""
from pathlib import Path
import subprocess as sp
import json
import numpy as np
src=Path('D:/GardenStride-DOUYIN/Stance')
out=Path('Docs/MiniatureGarden')
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and 'FAILED' not in log and all(s in log for s in ['OK Audio 48000','OK Both idle cycles','OK Palm releases','Pivot ']),log
pcm=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
if len(pcm):
    assert abs(len(pcm)-672000)<=1024 and np.isfinite(pcm).all()
    rms=np.sqrt(np.mean(pcm**2))
    assert rms>1e-4
    log+=f'Audio samples {len(pcm)}, RMS {rms:.5f}\n'
else:
    log+='Unity mixer returned no samples. Both exports are silent.\n'
views=[('full',out/'Milo-Stance.mp4',2340),('detail',out/'Milo-Stance-Close.mp4',840)]
cmd=['ffmpeg','-v','error','-y','-framerate','60','-i',src/'%03d.jpg']
if len(pcm):
    cmd+=['-f','f32le','-ar','48000','-ac','2','-i',src/'mix.f32']
cmd+=['-filter_complex','[0:v]split=2[full][x];[x]crop=480:420:300:1656,scale=960:840:flags=lanczos[detail]']
for key,path,_ in views:
    cmd+=['-map',f'[{key}]']
    if len(pcm):
        cmd+=['-map','1:a','-af','apad','-c:a','aac','-b:a','192k']
    cmd+=['-t','14','-c:v','libx264','-threads','5','-crf','15','-preset','fast','-pix_fmt','yuv420p','-movflags','+faststart',path]
sp.run(cmd,check=True)
for key,path,height in views:
    v,*audio=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries','stream=nb_frames,width,height,r_frame_rate,duration,channels,sample_rate',path]))['streams']
    assert v['height']==height and v['nb_frames']=='840' and v['r_frame_rate']=='60/1'
    assert bool(audio)==bool(len(pcm))
    if audio:
        a=audio[0]
        assert a['channels']==2 and a['sample_rate']=='48000' and abs(float(a['duration'])-14)<.03
    log+=key+' '+str(v)+' '+str(audio)+'\n'
print(log)
(out/'Milo-Stance-checks.txt').write_text(log,encoding='utf8')
