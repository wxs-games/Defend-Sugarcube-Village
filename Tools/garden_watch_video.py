"""Encode real-time Unity mixer output. Close-up retains the original pixels and frame timing."""
from pathlib import Path
import json,subprocess as sp,numpy as np
src=Path('Library/VillageWatch')
out=Path('Docs/MiniatureGarden')
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and 'FAILED' not in log and 'Audio 48000' in log,log
pcm=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(pcm)-26*48000)<=1024 and np.isfinite(pcm).all()
for start in (3,16):
    rms=np.sqrt(np.mean(pcm[start*48000:(start+9)*48000]**2))
    assert rms>1e-4
    log+=f'Squad at {start}s rms {rms:.5f}\n'
opts=['-map','1:a','-af','apad','-t','26','-c:v','libx264','-threads','5','-crf','15','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart']
signatures='OK All eight signatures 255' in log
name='Village-Impacts' if 'No enemy health renderers encountered' in log else 'Village-Signatures' if signatures else 'Village-Watch'
main=out/(name+'.mp4')
detailHeight,detailTop=(930,1170) if signatures else (660,1440)
close=out/(name+'-Close.mp4')
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ar','48000','-ac','2','-i',src/'mix.f32',
        '-filter_complex',f"[0:v]split=2[game][x];[x]crop=1080:{detailHeight}:0:'if(lt(mod(n,390),72),64,{detailTop})'[detail]",
        '-map','[game]',*opts,main,'-map','[detail]',*opts,close],check=True)
for movie,height in [(main,2340),(close,detailHeight)]:
    v,a=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries',
       'stream=nb_frames,width,height,r_frame_rate,duration,channels,sample_rate',movie]))['streams']
    assert v['height']==height and v['nb_frames']=='780' and a['channels']==2 and abs(float(a['duration'])-26)<.03
    print(movie,v,a)
    log+=f'{movie.name} {v} {a}\n'
(out/(name+'-checks.txt')).write_text(log,encoding='utf8')
