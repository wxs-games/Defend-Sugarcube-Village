"""Encode the two consecutive, in-editor guard takes with Unity mixer audio."""
import subprocess as sp, json, sys
motion="--motion" in sys.argv
from pathlib import Path
import numpy as np
src=Path('Library/CrewMotion' if motion else 'Library/VillageCrew')
out=Path('Docs/MiniatureGarden/Crew')
out.mkdir(parents=True,exist_ok=True)
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith("Done") and 'FAILED' not in log and 'Audio 48000' in log,log
assert all((src/f'{i:03d}.jpg').stat().st_size>20000 for i in range(1200))
samples=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(samples)-40*48000)<=1024 and np.isfinite(samples).all()
for start in (2,22):
    sound=samples[start*48000:(start+18)*48000]
    rms=np.sqrt(np.mean(sound**2))
    assert rms>1e-4
    log+=f'Seconds {start}-{start+18}: RMS {rms:.5f} peak {abs(sound).max():.5f}\n'
# One constant gain for both takes. No replacement Foley or sound re-timing.
gain=min(1,.96/max(.001,abs(samples).max()))
log+=f'Gain {gain:.4f}\n'
opts=['-map','1:a','-af',f'volume={gain:.6f},apad','-t','40','-c:v','libx264','-threads','6','-crf','16','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart']
full=out/('CrewMotion.mp4' if motion else 'CrewBattle.mp4')
close=out/('CrewMotionClose.mp4' if motion else 'CrewClose.mp4')
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ar','48000','-ac','2','-i',src/'mix.f32',
    '-filter_complex',f"[0:v]split=2[game][x];[x]crop=1080:1080:0:'if(lt(mod(n,600),60),48,{1120 if motion else 1000})'[close]",
    '-map','[game]',*opts,full,'-map','[close]',*opts,close],check=True)
for f,h in [(full,2340),(close,1080)]:
    streams=json.loads(sp.check_output(['ffprobe','-v','error','-show_entries','stream=width,height,duration,nb_frames,r_frame_rate,channels,sample_rate','-of','json',f]))['streams']
    v,a=streams
    assert v['height']==h and v['nb_frames']=='1200' and v['r_frame_rate']=='30/1' and a['channels']==2 and abs(float(a['duration'])-40)<.03
    print(f,streams)
    log+=str(streams)+'\n'
(out/('MotionChecks.txt' if motion else 'Capture.txt')).write_text(log,encoding='utf8')

