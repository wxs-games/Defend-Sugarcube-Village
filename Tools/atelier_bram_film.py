"""Composite the unscaled 1080p Cycles pass. Master RGB and PCM are round-trip checked."""
from pathlib import Path
import json,random,subprocess as sp,wave,hashlib,sys
from math import sin,cos,pi,tau
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
raw=Path('Library/AtelierMotion/Bram');out=Path('Docs/MiniatureGarden/Atelier/Bram')
track=json.loads((raw/'track.json').read_text());W,H=1920,1080
rng=np.random.default_rng(83);random.seed(69)
# A sunlit sorting table in the orchard. The whole background is static between frames.
def background():
    bg=Image.new('RGB',(W,H));d=ImageDraw.Draw(bg)
    def oval(x,y,w,h,c):d.ellipse((x-w,y-h,x+w,y+h),fill=c)
    for j in range(H):
        u=min(1,j/600);d.line((0,j,W,j),fill=tuple(round(a*(1-u)+b*u) for a,b in zip((124,197,193),(246,241,184))))
    for x in (84,1717):
        d.line((x,700,x+100,20),fill='#684b35',width=163);d.line((x,537,x-315,28),fill='#795237',width=83)
    for i in range(390):
        x=random.randrange(-200,2160);y=random.randrange(-160,530)
        if 360<x<1450 and y<262:continue
        r=random.randint(24,108);oval(x,y,r,r*.88,random.choice(['#55786a','#587955','#709e60','#adc65c','#c8d46e','#779c53','#b2ce76']))
    for i in range(120):
        x=random.randrange(W);y=random.randrange(530);r=random.randint(6,29);oval(x,y,r,r,'#fff5ac')
    for x,y in [(228,187),(1788,293),(1415,183),(1556,380),(83,346),(49,138),(1256,335),(1352,405)]:
        oval(x,y,69,68,'#dc6721');oval(x+9,y-11,59,55,'#ffab2f');oval(x+24,y-38,17,10,'#ffdd80');oval(x-33,y-63,43,20,'#39794b')
    bg=bg.filter(ImageFilter.GaussianBlur(23));d=ImageDraw.Draw(bg)
    for x in range(-35,2200,271):
        d.rounded_rectangle((x,446,x+97,785),radius=28,fill='#98603c');d.rounded_rectangle((x,448,x+91,785),radius=30,fill='#dd9956')
        oval(x+42,451,47,14,'#ffd59b');oval(x+42,451,32,9,'#cc8744');oval(x+42,451,23,7,'#f7b865')
        d.line((x+47,494,x+310,493),fill='#ac6e34',width=28);d.line((x+47,486,x+310,486),fill='#ffdb89',width=12)
    for i in range(190):
        x=random.randrange(-50,2000);y=random.randrange(562,719);r=random.randrange(21,78);oval(x,y,r,r,random.choice(['#2d7358','#5d9153','#99bc4d','#aac666']))
    for x,y in [(291,567),(127,485),(1603,586),(1761,525),(1442,597),(1850,617),(371,620)]:
        d.line((x-22,y+150,x,y),fill='#5c8b3c',width=15)
        for k in range(7):oval(x+30*cos(tau*k/7),y+30*sin(tau*k/7),20,21,'#fff8cb')
        oval(x,y,21,21,'#fba41e')
    bg=bg.filter(ImageFilter.GaussianBlur(10));d=ImageDraw.Draw(bg)
    d.rectangle((0,659,W,H),fill='#ba7141');d.rectangle((0,659,W,677),fill='#ffd497');d.rectangle((0,677,W,H),fill='#e9a765')
    for i in range(1000):
        x=random.randrange(-500,1930);y=random.randrange(684,H);length=random.randrange(28,540)
        pts=[(x+length*j/9,y+.174*length*j/9+2*sin(j*.9+i)) for j in range(10)]
        d.line(pts,fill=random.choice(['#f2b372','#e1a15e','#e6a05e','#f5b574']),width=random.randint(1,3))
    for y in range(345,1240,149):
        x=max(0,(679-y)/.174)
        for e,c,w in [(4,'#fec88a',10),(0,'#9a5431',6),(-5,'#d68143',4)]:d.line((x,y+.174*x+e,W,y+.174*W+e),fill=c,width=w)
    for x,y in [(190,741),(1728,881),(1546,714),(353,1053),(109,991)]:
        oval(x,y,24,11,'#ffcb8e');oval(x,y-3,23,10,'#ac683e');oval(x,y-2,18,8,'#ce8650');d.line((x-11,y-6,x+11,y+3),fill='#a46036',width=3)
    # Warm shafts of sunlight and soft foliage shade.
    mask=Image.new('L',bg.size);p=ImageDraw.Draw(mask)
    for x,y,w,h in [(37,880,275,65),(127,938,301,79),(20,775,156,86),(1592,733,255,22),(1657,768,356,30),(1910,846,211,76),(1772,1075,228,61)]:p.ellipse((x-w,y-h,x+w,y+h),fill=78)
    bg.paste((72,46,52),(0,0,W,H),mask.filter(ImageFilter.GaussianBlur(32)))
    return bg.filter(ImageFilter.GaussianBlur(1.3))
base=background()
forward=np.array([12,8.36,-4.004]);forward/=np.linalg.norm(forward);right=np.cross(forward,[0,0,1]);right/=np.linalg.norm(right);up=np.cross(right,forward)
def proj(p):
    p=np.asarray(p)-[0,-1.94,2.035];return 960+(p@right)*1920/10.36,540-(p@up)*1920/10.36
def compose(i):
    img=base.copy();feet,box=track[i];hero=Image.open(raw/f'take{i+1:04}.png');assert hero.size==(W,H) and hero.mode=='RGBA'
    bounds=hero.getbbox();assert min(bounds[0],bounds[1],W-bounds[2],H-bounds[3])>8
    def shade(pts,blur,amount):
        mask=Image.new('L',(W//2,H//2));d=ImageDraw.Draw(mask);d.polygon([(x*.5,y*.5) for x,y in map(proj,pts)],fill=round(amount));img.paste((58,22,34),(0,0,W,H),mask.filter(ImageFilter.GaussianBlur(blur*.5)).resize((W,H),Image.Resampling.BILINEAR))
    x,y,z=box;cx,cy=np.mean(feet,axis=0)[:2];shade([(cx+1.36*cos(j*tau/32),cy+.32+1.11*sin(j*tau/32),0) for j in range(32)],37,98)
    for x1,y1,z1 in feet:
        shade([(x1+.278*cos(j*tau/24),y1-.087+.495*sin(j*tau/24),0) for j in range(24)],6+58*(z1-.28),182-559*(z1-.28))
    shade([(x+.842*s,y+.483*t,0) for s,t in [(-1,-1),(1,-1),(1,1),(-1,1)]],7+38*(z+.032),171-99*(z+.032))
    img.paste(hero,(0,0),hero.getchannel('A'));return img
if '--check' in sys.argv:
    compose(int(sys.argv[-1])).save(raw/'proof.png');sys.exit()
test='--test' in sys.argv
total=12 if test else 180
if test:out=raw
for frame in range(1,total+1):
    assert (raw/f'take{frame:04}.png').is_file(),f'Incomplete render at frame {frame}'
rate=48000;aud=np.zeros((rate*6,2))
def sound(frame,length,freq,amp,decay,pan=0,noise=.35):
    i=round(frame*rate/30);n=min(round(length*rate),len(aud)-i);t=np.arange(n)/rate
    wavelet=np.convolve(rng.normal(size=n),np.ones(13)/13,mode='same')
    sig=(noise*wavelet+(1-noise)*(np.sin(tau*freq*t*(1+.14*np.exp(-t*27)))+.32*np.sin(tau*t*freq*2.51)))*amp*np.exp(-t*decay)*np.minimum(1,t*1400)*np.minimum(1,(t[-1]-t)*150)
    aud[i:i+n]+=sig[:,None]*[1-pan,1+pan]
for i in (9,31,52,67,85,99,114,135,153,163):sound(i,.34,122,.11,7,0,.98)
for j,i in enumerate([69,84,99,114,129]):
    sound(i,.32,103+j*2,.55 if j<4 else .34,19,(j-2)*.084);sound(i+.82,.22,237,.35,20,0,.81);sound(i-1.5,.16,540,.07,11,0,.96)
for i in (23,33,142,149):
    sound(i,.27,203,.36,21,.1,.45);sound(i+.88,.26,367,.19,19,.1,.36)
sound(142,.45,82,.74,16,.18);sound(144,.4,153,.28,13,.18)
for i in (37,143,147):sound(i,.19,589,.051,21,.1,.36)
for i in (2,5,12,104,109,113,171):sound(i,.17,2120+101*(i%4),.009,16,-.24,.05)
audio=(aud[:total*1600]*.86/abs(aud).max()*32767).astype('<i2').tobytes()
with wave.open(str(raw/'Foley.wav'),'wb') as w:w.setparams((2,2,rate,0,'NONE','NONE'));w.writeframes(audio)
master=out/'Bram-RGB.mkv';preview=out/'Bram.mp4';fmt=['-hide_banner','-v','error','-y']
encoder=sp.Popen(['ffmpeg',*fmt,'-f','rawvideo','-pix_fmt','rgb24','-s','1920x1080','-r','30','-i','-','-i',str(raw/'Foley.wav'),'-c:v','libx264rgb','-threads','6','-preset','medium','-qp','0','-c:a','flac',str(master)],stdin=sp.PIPE)
sha=hashlib.sha256()
for i in range(total):
    data=compose(i).tobytes();sha.update(data);encoder.stdin.write(data)
encoder.stdin.close();assert not encoder.wait()
def decode_hash(args):
    return sp.check_output(['ffmpeg',*fmt,'-i',str(master),*args,'-f','hash','-hash','sha256','-'],text=True).strip().split('=')[1]
assert decode_hash(['-an','-c:v','rawvideo','-pix_fmt','rgb24'])==sha.hexdigest()
assert decode_hash(['-vn','-c:a','pcm_s16le'])==hashlib.sha256(audio).hexdigest()
sp.run(['ffmpeg',*fmt,'-i',str(master),'-vf','scale=out_color_matrix=bt709,format=yuv420p','-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709','-c:v','libx264','-crf','14','-preset','medium','-threads','8','-c:a','aac','-b:a','192k','-movflags','+faststart',str(preview)],check=True)
print('RGB and PCM verified',sha.hexdigest(),master.stat().st_size,preview.stat().st_size)
