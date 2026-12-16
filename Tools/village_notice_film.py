import subprocess as sp,json
from pathlib import Path
import numpy as np
src=Path('Library/NoticeFilm')
out=Path('Docs/MiniatureGarden/Notices/Rounds')
out.mkdir(parents=True,exist_ok=True)
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and log.count('OK event ')==3 and 'FAILED' not in log
mix=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(mix)-72*48000)<1025 and np.isfinite(mix).all()
for i in range(3):
    a=mix[i*1152000:(i+1)*1152000]
    rms=np.sqrt((a*a).mean())
    assert rms>.0005
    log+=f'Event {i+1} RMS {rms:.4f} peak {abs(a).max():.4f}\n'
video=out/'Village.mp4'
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ac','2','-ar','48000','-i',src/'mix.f32','-af','apad','-t','72','-c:v','libx264','-threads','8','-crf','17','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart',video],check=True)
streams=json.loads(sp.check_output(['ffprobe','-v','error','-show_entries','stream=width,height,nb_frames,duration,sample_rate,channels','-of','json',video]))['streams']
assert streams[0]['nb_frames']=='2160' and streams[1]['channels']==2 and abs(float(streams[1]['duration'])-72)<.04
log+=str(streams)+'\n'
print(log)
(out/'Checks.txt').write_text(log,encoding='utf8')

# Cut only the menus and waits. Preserve the editor's original playback speed and sound.
parts=[]
for i,seconds in enumerate((12,13,15)):
    start=24*i+6.2
    parts.extend([f'[0:v]trim=start={start}:duration={seconds},setpts=PTS-STARTPTS,crop=1000:1270:40:720[v{i}]',
                  f'[0:a]atrim=start={start}:duration={seconds},asetpts=PTS-STARTPTS[a{i}]'])
parts.append('[v0][a0][v1][a1][v2][a2]concat=n=3:v=1:a=1[v][a]')
sp.run(['ffmpeg','-loglevel','error','-y','-i',video,'-filter_complex',';'.join(parts),'-map','[v]','-map','[a]','-c:v','libx264','-crf','16','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart',out/'Close.mp4'],check=True)
