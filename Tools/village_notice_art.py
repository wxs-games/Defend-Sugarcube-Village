"""Paint the event board and sprite cells at 4x. Generate short mono foley."""
from PIL import Image,ImageDraw
from atelier_sheets import dest,import_settings
import random,math,wave
import numpy as np
rng=random.Random(37)
S=4
im=Image.new('RGBA',(512*S,640*S))
d=ImageDraw.Draw(im)
def coords(a):return tuple(round(v*S) for v in a)
def tile(a,r,c,edge=None,w=1):
 d.rounded_rectangle(coords(a),r*S,'#'+c,'#'+edge if edge else None,round(w*S))
def oval(a,c,edge=None,w=1):
 d.ellipse(coords(a),'#'+c,'#'+edge if edge else None,round(w*S))
def line(a,c,w=1):d.line(coords(a),'#'+c,round(w*S),joint='curve')
for j in range(-1,7):
 for i in range(-1,6):
  x=i*106-(j%2)*53
  y=j*82-29+rng.randrange(4)
  tile((x,y,x+107,y+100),15,'243d50','193244',2)
  tile((x+1,y,x+105,y+92),14,'3b5972','233852',2)
  tile((x+3,y,x+103,y+86),12,rng.choice(['5a90a2','689cab','538297','518298','567e9a']),'274d60',2)
  line((x+7,y+46,x+7,y+74,x+14,y+81,x+86,y+81),'8dc3ce',2)
  for u in (20,78):
   oval((x+u,y+29,x+u+9,y+38),'da9954','443c3c',1.6)
   line((x+u+2,y+32,x+u+5,y+31),'ffe6a3',2)
  for _ in range(11):
   u=x+rng.randrange(10,94);v=y+rng.randrange(41,73)
   line((u,v,u-2,v+rng.randrange(2,10)),rng.choice(['89b9bf','456c84']),.8)
  for u,v in [(24,48),(72,65)]:
   if rng.random()>.6:continue
   oval((x+u,y+v,x+u+8,y+v+12),'397294','396680')
   oval((x+u+2,y+v+1,x+u+5,y+v+4),'c8f7ff')
im.paste((0,0,0,0),coords((0,512,512,640)))
# Split shingle
for a in [(16,537,38,559,34,565,63,578,50,594,76,616),(52,580,88,566,85,554,111,543),(77,571,101,588,99,601)]:
 line(a,'abc9cb',9);line(a,'152e43',6)
oval((38,552,90,596),'c59463','24384d',4)
oval((43,555,87,590),'182b3a','62412f',3)
# Sewn patch
tile((138,530,247,626),15,'5b3c33','283a43',4)
tile((137,525,246,620),13,'bd6536','572e26',3)
tile((141,528,242,615),12,'f4ae49','ffda75',3)
tile((150,537,233,606),8,'399684','6e4028',3)
for i in range(6):
 for y in (543,600):line((159+i*12,y,164+i*12,y),'fff0b4',2)
for i in range(4):
 for x in (156,227):line((x,551+i*12,x,556+i*12),'fff0b4',2)
line((171,571,186,586,214,555),'1c524a',11);line((171,568,186,583,214,552),'fff3bd',7)
# Acorn
oval((280,547,360,630),'a14a25','502b21',5)
oval((286,554,348,619),'f3953d')
oval((296,568,307,599),'ffdf86')
line((320,543,327,525,337,522),'542e22',10)
tile((272,537,368,570),15,'723421','48251a',5)
tile((277,540,363,560),9,'b76430')
for x in (283,304,325,346):line((x,546,x+8,553,x+14,546),'efaa54',4)
# Plate
oval((388,532,508,629),'89452c','613425',3)
oval((389,525,507,621),'f7edbc','8f5435',3)
oval((395,531,501,615),'fdf8db','30877a',3)
oval((406,541,490,604),'ebc991','c59064',2)
f=dest/'NoticeBoard.png'
im.resize((1024,1280),Image.Resampling.LANCZOS).save(f)
import_settings(f,dest/'StrideAnt.png.meta')
rate=24000
g=np.random.default_rng(458)
for name in ['Sling','Patch','Pack']:
 t=np.arange(int(.41*rate))/rate
 tone=lambda freq:np.sin(math.tau*freq*t)
 noise=g.normal(size=len(t))
 if name=='Sling':v=(tone(640-540*t)*.6+noise*.14)*np.exp(-23*t)+noise*.13*np.exp(-130*(t-.092)**2)
 if name=='Patch':v=(noise*.35+tone(174)*.51+tone(334)*.31)*np.exp(-28*t)+tone(955)*.12*np.exp(-750*(t-.1)**2)
 if name=='Pack':v=(tone(698)+tone(1047)*.55)*np.exp(-14*t)+tone(1396)*.31*np.exp(-180*(t-.091)**2)
 v*=np.minimum(1,t*620)*np.minimum(1,(t[-1]-t)*110)
 with wave.open(str(dest/('Notice'+name+'.wav')),'wb') as w:
  w.setparams((1,2,rate,0,'NONE',''));w.writeframes((v*21000/max(abs(v))).astype('<i2').tobytes())

