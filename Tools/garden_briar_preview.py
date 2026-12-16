"""Unity capture with actual auto-targeting. Only ranks, spawn pattern, durability and cooldown are staged."""
from pathlib import Path
import numpy as np, subprocess as sp, json
src=Path('D:/GardenStride-DOUYIN/GardenBriar')
out=Path('Docs/MiniatureGarden')
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and log.count('OK Rank')==3 and 'OK Bound' in log and 'FAILED' not in log,log
mix=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(mix)-12*48000)<=1024 and np.isfinite(mix).all() and np.std(mix)>.001
log+=f'Stereo 48 kHz, RMS {np.std(mix):.4f}\n'
cmd=['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ar','48000','-ac','2','-i',src/'mix.f32','-filter_complex','[0:v]split=2[full][x];[x]crop=1080:960:0:700[detail]']
views=[('full',out/'Briar.mp4',2340),('detail',out/'Briar-Close.mp4',960)]
for key,path,_ in views:
    cmd+=['-map',f'[{key}]','-map','1:a','-af','apad','-t','12','-c:v','libx264','-threads','5','-crf','14','-preset','fast','-pix_fmt','yuv420p','-movflags','+faststart','-c:a','aac','-b:a','192k',path]
sp.run(cmd,check=True)
for key,path,height in views:
    v,a=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries','stream=nb_frames,width,height,r_frame_rate,duration,channels,sample_rate',path]))['streams']
    assert v['height']==height and v['nb_frames']=='360' and v['r_frame_rate']=='30/1'
    assert a['channels']==2 and a['sample_rate']=='48000' and abs(float(a['duration'])-12)<.03
    log+=key+' '+str(v)+' '+str(a)+'\n'
print(log)
(out/'Briar-checks.txt').write_text(log,encoding='utf8')
