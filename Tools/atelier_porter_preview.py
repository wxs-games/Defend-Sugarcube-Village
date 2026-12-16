"""Build an animated proof and a losslessly packed transparent production trial."""
from pathlib import Path
import subprocess, wave, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from atelier_scout_pack import compact, verify
out=Path('Docs/MiniatureGarden/Atelier/Porter')
raw=Path('Library/AtelierMotion/Porter')
frames=[]
for i in range(1,73):
    im=Image.open(raw/f'{i:04}.png').convert('RGBA')
    x,y,r,b=im.getbbox()
    assert min(x,y,512-r,576-b)>5 and r-x>140
    frames.append(im)
files=[];layout=bytearray()
for i in range(6):
    tiles=frames[i*12:i*12+12];name=f'Porter{i}.png';files.append(name)
    grid=Image.new('RGBA',(2048,1728))
    for j,tile in enumerate(tiles):grid.paste(tile,(512*(j%4),576*(j//4)))
    grid.save(raw/name);atlas,table=compact(tiles);atlas.save(out/name);layout.extend(table)
(out/'PorterLayout.bytes').write_bytes(layout)
verify(raw,out,out/'PorterLayout.bytes',False,files,(4,3,512,576))
# A tracking camera: floor marks move opposite the planted boot's projected motion.
W,H=960,720
rng=np.random.default_rng(73)
back=Image.new('RGB',(W,H));p=ImageDraw.Draw(back)
for y in range(H):
    u=min(1,y/500);p.line((0,y,W,y),fill=tuple(round(a+(b-a)*u) for a,b in zip((105,161,158),(245,231,181))))
for i in range(80):
    x,y=rng.integers(-70,1020),rng.integers(130,440);r=int(rng.integers(16,112));p.ellipse((x-r,y-r,x+r,y+r),fill=['#80a978','#6b9b76','#bbcb7f','#57937c'][i%4])
for i in range(40):
    x,y=rng.integers(0,W),rng.integers(0,340);r=int(rng.integers(3,22));p.ellipse((x-r,y-r,x+r,y+r),fill='#ffeaba')
back=back.filter(ImageFilter.GaussianBlur(14));p=ImageDraw.Draw(back)
p.rectangle((0,446,W,H),fill='#dfab6e');p.rectangle((0,446,W,454),fill='#f9d698')
shadow=Image.new('L',(W,H));ImageDraw.Draw(shadow).ellipse((280,555,660,638),fill=112);shadow=shadow.filter(ImageFilter.GaussianBlur(20))
rate=48000;audio=np.zeros(216*rate//30)
for i in range(12):
    t=np.arange(12000)/rate;noise=rng.standard_normal(len(t));v=np.convolve(noise,np.ones(18)/18,'same');idx=round((i*.6+.014)*rate)
    audio[idx:idx+len(t)]+=(.45*np.sin(6.283*(137*t-163*t*t))+.67*v)*np.exp(-33*t)+.094*np.sin(6.283*337*t)*np.exp(-40*abs(t-.061))+.05*noise*np.exp(-31*abs(t-.103))
with wave.open(str(raw/'steps.wav'),'wb') as f:
    f.setparams((1,2,rate,0,'NONE','NONE'));f.writeframes((audio*26000).astype('<i2').tobytes())
proc=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','960x720','-r','30','-i','-','-i',str(raw/'steps.wav'),'-c:v','libx264','-crf','14','-pix_fmt','yuv420p','-c:a','aac','-movflags','+faststart',str(out/'Porter-Walk.mp4')],stdin=subprocess.PIPE)
for j in range(216):
    frame=back.copy();d=ImageDraw.Draw(frame);dx=-j*1.296/36*576/5.36*.6*1.2
    dy=dx*(.8/.6)*3.51/(9**2+11.67**2+3.51**2)**.5
    for i in range(-5,12):
        x=i*182+dx-dy*490/270
        for off,color in [(0,'#bc8355'),(4,'#f6c788')]:d.line((x+off,455,x+off+490,725),fill=color,width=3)
    for i in range(44):
        x=(i*97+dx)%1080-60;y=464+(i*37+dx*.305)%251;d.line((x,y,x+30,y+9),fill='#d49a61',width=2)
    frame.paste((69,34,27),(0,0,W,H),shadow)
    hero=frames[j%72].resize((614,691),Image.Resampling.LANCZOS);frame.paste(hero,(173,0),hero)
    proc.stdin.write(frame.tobytes())
proc.stdin.close();assert proc.wait()==0
