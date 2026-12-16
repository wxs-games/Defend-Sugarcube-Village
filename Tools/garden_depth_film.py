"""Two controlled Unity takes at 30 fps, stereo game sound from the depth pass."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import subprocess as sp, json, numpy as np
src=Path('Library/DepthBattle')
out=Path('Docs/MiniatureGarden/Depth')
out.mkdir(parents=True,exist_ok=True)
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.rstrip().endswith('Done') and 'FAILED' not in log and '48000' in log
audio=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
assert abs(len(audio)-48000*30)<1025
sample=audio[15*48000:]
assert np.isfinite(sample).all() and np.sqrt((sample**2).mean())>.001
log+=f'New take RMS {np.sqrt((sample**2).mean()):.4f}, peak {abs(sample).max():.4f}\n'
sample.tofile(src/'new.f32')
for i in range(900):assert (src/f'{i:03d}.jpg').stat().st_size>20000
# Bail out on unpainted camera clear, even if the renderer loaded.
for index in [0,90,450,540]:
    with Image.open(src/f'{index:03d}.jpg') as f:
        region=np.asarray(f.crop((12,18,1068,355)),dtype=np.float32)
        contrast=region.std(axis=(0,1)).mean()
        assert contrast>15,(index,contrast)
        log+=f'Frame {index} painted top contrast {contrast:.2f}\n'
header=Image.new('RGB',(1440,90),'#133f3c')
d=ImageDraw.Draw(header)
font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',38)
for x,label,c in [(360,'原版  /  俯角混合','#f5e8cd'),(1080,'新版  /  统一 36° 俯角','#ffd084')]:
    d.text((x,44),label,font=font,anchor='mm',fill=c)
header.save(src/'title.png')
opts=['-map','2:a','-af','apad','-t','15','-c:v','libx264','-threads','6','-preset','fast','-crf','16','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart']
inputs=['ffmpeg','-v','error','-y']
for start in [0,450]:inputs+=['-framerate','30','-start_number',str(start),'-i',src/'%03d.jpg']
inputs+=['-f','f32le','-ac','2','-ar','48000','-i',src/'new.f32','-i',src/'title.png']
filt='[0:v]scale=720:1560[a];[1:v]split=2[main][b];[b]scale=720:1560[c];[a][c]hstack=shortest=1,pad=1440:1650:0:90[ab];[ab][3:v]overlay=0:0[dual]'
sp.run(inputs+['-filter_complex',filt,'-map','[dual]',*opts,out/'Compare.mp4','-map','[main]',*opts,out/'Chapter1.mp4'],check=True)
for key in ['Compare','Chapter1']:
    file=out/(key+'.mp4')
    meta=json.loads(sp.check_output(['ffprobe','-v','error','-show_entries','stream=width,height,nb_frames,duration,sample_rate,channels','-of','json',file]))['streams']
    print(key,meta)
    assert meta[0]['nb_frames']=='450' and meta[1]['channels']==2 and abs(float(meta[1]['duration'])-15)<.04
    log+=str(meta)+'\n'
(out/'Checks.txt').write_text(log,encoding='utf8')
