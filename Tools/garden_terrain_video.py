"""Encode the isolated GardenTerrain playtest without changing timing."""
from pathlib import Path
import numpy as np
import subprocess as sp
import json
src=Path('D:/GardenStride-DOUYIN/Terrain')
out=Path('Docs/MiniatureGarden')
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and log.count('OK Plate')==9 and 'FAILED' not in log and 'Audio 48000' in log,log
pcm=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(pcm)-36*48000)<=1024 and np.isfinite(pcm).all()
for part in range(9):
    rms=np.sqrt(np.mean(pcm[part*192000:(part+1)*192000]**2))
    assert rms>1e-4
    log+=f'Take {part} rms {rms:.5f}\n'
def encode(*args):
    sp.run(['ffmpeg','-v','error','-y',*args],check=True)
settings=['-c:v','libx264','-threads','6','-crf','15','-preset','fast','-pix_fmt','yuv420p','-movflags','+faststart']
path=out/'Garden-Terrain.mp4'
encode('-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ar','48000','-ac','2','-i',src/'mix.f32','-af','apad','-t','36',*settings,'-c:a','aac','-b:a','192k',path)
v,a=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries','stream=nb_frames,width,height,r_frame_rate,duration,channels,sample_rate',path]))['streams']
assert v['height']==2340 and v['nb_frames']=='1080' and a['channels']==2 and abs(float(a['duration'])-36)<.03
print(v,a)
(out/'Garden-Terrain-checks.txt').write_text(log+str(v)+'\n'+str(a),encoding='utf8')
encode('-i',path,'-vf',"select='eq(n,28)+eq(n,148)+eq(n,268)+eq(n,388)',scale=432:936,tile=4x1:padding=4:color=0x143537",'-frames:v','1','-q:v','2',out/'Garden-Recovery.jpg')
