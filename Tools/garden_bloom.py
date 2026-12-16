"""Build the compact combat glyphs and procedural sound bank."""
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import numpy as np, wave, math
from scipy.signal import butter,sosfilt
from atelier_sheets import dest,import_settings
atlas=Image.new('RGBA',(512,512))
ink='#512919'
def begin():
    global pic,d
    pic=Image.new('RGBA',(512,512));d=ImageDraw.Draw(pic)
def xy(points):return [round(i*4) for i in points]
def oval(box,c,b=ink,w=3):d.ellipse(xy(box),fill=c,outline=b,width=4*w)
def path(points,c,w=3):d.line(xy(points),c,w*4,joint='curve')
def shape(points,c,w=3):
    d.polygon(xy(points),c)
    if w:path(points+points[:2],ink,w)
def tile(n):
    atlas.paste(pic.resize((124,124),Image.Resampling.LANCZOS),(2+128*(n%4),2+128*(n//4)))
begin()
shape([27,48,98,44,101,73,93,95,76,107,68,118,57,110,40,105,28,90,24,70],'#a44921',4)
oval([28,43,91,101],'#e8812d',None)
oval([33,53,67,93],'#ffb943',None)
oval([40,63,50,80],'#ffe99a',None)
path([60,33,64,15,79,8],ink,12);path([60,33,64,15,79,8],'#d59140',6)
oval([16,23,110,68],'#87421f',ink,4)
oval([23,26,101,56],'#b9652a',None)
for j in range(2):
    for i in range(4-j):
        x=30+17*i+j*9;y=40+j*11
        path([x,y,x+7,y+6,x+14,y-1],'#613719',3)
        path([x,y-3,x+6,y+1],'#ffbe54',2)
tile(0)
begin()
for b in [[27,8,62,66],[55,14,103,58]]:
    oval(b,'#c0f1ff');oval([b[0]+6,b[1]+5,b[0]+15,b[1]+17],'white',None)
shape([30,67,4,83,35,88],ink)
oval([17,44,99,105],'#ffb71b',ink,4)
for x in [38,59]:
    path([x+3,49,x-3,69,x-1,88,x+6,101],'#572a1a',11)
oval([60,43,119,102],'#f48c18',ink,4)
oval([65,46,115,91],'#ffda49',None)
for x in [81,105]:
    oval([x-4,64,x+4,78],ink,None);oval([x-2,65,x+1,69],'white',None)
path([88,79,94,83,99,79],ink,2)
for x in [72,102]:
    path([x+4,49,x,34,x-8,29],ink,3);oval([x-13,24,x-4,33],ink)
tile(1)
begin()
for flip,y in [(1,0),(-1,-12)]:
    q=[(64+flip*(x-64),h+y) for x,h in [(65,109),(40,88),(12,89),(26,78),(14,45),(39,61),(53,57),(51,73),(66,89)]]
    shape([c for ab in q for c in ab],'#57a83e')
    path([64,102+y,64-22*flip,79+y,64-40*flip,60+y],'#c5ed58',5)
path([57,118,64,86,60,57,68,35],ink,17);path([57,118,64,86,60,57,68,35],'#7bc33c',10)
for t in np.arange(5)*math.tau/5:
    x=64+18*math.sin(t);y=38-18*math.cos(t)
    oval([x-15,y-15,x+15,y+15],'#ff6465')
oval([51,25,77,51],'#ffcd2c');oval([56,29,65,37],'#fff7aa',None)
tile(2)
begin()
shape([64,6,93,41,105,67,105,83,98,101,83,114,64,120,42,115,27,103,21,85,22,66,36,42],'#227ab4',4)
oval([26,43,96,108],'#40c9f2',None)
shape([64,12,39,42,29,66,91,66,88,45],'#40c9f2',0)
oval([34,42,78,92],'#83efff',None)
oval([39,47,54,70],'white',None);oval([55,36,63,45],'white',None)
path([58,108,78,104,92,91],'#c4ffff',5)
tile(3)
begin()
for x,y,r in [(83,35,18),(32,39,12)]:
    path([x,y,x-12,y+37],ink,4)
    for a in np.arange(10)*math.tau/10:
        xx=x+r*math.cos(a);yy=y+r*math.sin(a)
        path([x,y,xx,yy],ink,4);path([x,y,xx,yy],'#fff6cd',2)
        oval([xx-5,yy-5,xx+5,yy+5],'#fffde6',ink,1)
    oval([x-6,y-6,x+6,y+6],'#ffb430',ink,2)
for j in range(3):
    x=10+13*j;y=63+j*19
    shape([x,y,51,y+6,102-10*j,y-2,121-14*j,y-13,110-10*j,y+5,79,y+15,44,y+17,x+7,y+11],'#66d8b2')
    path([x+10,y+5,56,y+10,90-j*7,y+6],'#eeffdc',3)
tile(4)
begin()
oval([9,9,119,119],None,'#ffe9a2',5);oval([16,16,112,112],None,'#fa9b30',2)
tile(5)
begin()
shape([64,2,76,48,113,30,86,63,126,81,79,79,70,124,53,86,13,111,38,70,2,49,49,52],'#ffac27',2)
shape([65,35,73,57,93,61,74,73,66,94,55,73,32,59,57,58],'#fffbc6',0)
tile(6)
begin()
shape([62,121,31,81,33,53,47,57,40,27,51,33,65,5,76,38,100,25,92,62,110,54,98,91],'#44863e',4)
shape([59,110,42,68,57,72,64,21,75,58,91,47,79,93],'#b3df46',0)
path([62,118,64,63],ink,3)
tile(7)
import_settings(dest/'BloomArt.png',dest/'PathCast.png.meta')
atlas.crop((0,0,512,256)).save(dest/'BloomArt.png')
rng=np.random.default_rng(811)
for k,(name,duration) in enumerate(zip(['Fall','Bees','Briar','Rain','Gust','Cast','Thud'],[.46,.68,.52,.68,1.12,.15,.27])):
    t=np.arange(round(duration*24000))/24000
    sound=np.zeros(len(t))
    def add(at,a,decay,gain,hz,end=0):
        u=np.maximum(t-at,0)
        if type(hz)==tuple:
            z=sosfilt(butter(2,hz,btype='bandpass',fs=24000,output='sos'),rng.normal(size=len(t)))
            z/=z.std()
        else:
            f=hz+((end or hz)-hz)*(1-np.exp(-u/.089))
            if k==1:f+=15*np.sin(2*np.pi*u*13)
            z=np.sin(np.cumsum(f)*math.tau/24000)
        sound[:]+=z*(1-np.exp(-u/a))*np.exp(-u/decay)*gain
    if k==0:
        add(0,.063,.19,1,1660,330);add(.03,.05,.16,.48,(600,2500))
    elif k==1:
        for i in range(3):
            for j in range(1,5):add(.11*i,.042,.19,1/j,(176+16*i)*j,268*j)
    elif k==2:
        for i in range(6):
            add(.057*i,.002,.029,.47,(600,4800));add(.057*i,.001,.041,1,148+i*45,60)
    elif k==3:
        for i,f in enumerate([880,1320,990,1760,1320,1980]):
            add(.082*i,.002,.061,1,f,f*1.6);add(.082*i,.001,.015,.15,(2300,5400))
    elif k==4:
        for i in range(3):add(.22*i,.092,.21,.51,(250+i*180,1130+i*502));add(.22*i,.073,.24,.29,430+i*115,900)
    elif k==5:add(0,.015,.038,.54,(650,2600));add(0,.003,.03,.8,290,970)
    else:add(0,.001,.055,1,188,56);add(.002,.001,.038,.45,(100,820))
    sound[-960:]*=np.linspace(1,0,960)
    pathout=dest/('Bloom'+name+'.wav')
    import_settings(pathout,dest/'PadJab.wav.meta')
    with wave.open(str(pathout),'wb') as f:
        f.setparams((1,2,24000,0,'NONE','NONE'))
        f.writeframes((sound*24000/abs(sound).max()).astype('<i2').tobytes())
