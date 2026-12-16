"""Two hand-authored game sprites in a small RGBA atlas. Ant uses its walking sheet."""
from PIL import Image,ImageDraw
from atelier_sheets import dest,import_settings
import math
S=6
im=Image.new("RGBA",(256*S,128*S))
d=ImageDraw.Draw(im)
def oval(x,y,w,h,c,line=None):
 d.ellipse(tuple(round(v*S) for v in (x-w,y-h,x+w,y+h)),fill='#'+c,outline='#'+line if line else None,width=3*S)
def shape(v,c,line=None):
 q=[(int(x*S),int(y*S)) for x,y in v]
 d.polygon(q,'#'+c)
 if line:d.line(q+[q[0]],'#'+line,3*S,joint="curve")
pts=[]
for i in range(128):
 a=i*math.pi/64
 pts.append((64+39*math.sin(a)*(1-.33*math.cos(a)),63-54*math.cos(a)))
shape(pts,'2180ae','173e57')
oval(62,73,34,34,'53cce1')
shape([(30,70),(64,14),(93,70)],'53cce1')
oval(51,59,13,23,'96f1f5')
oval(48,54,6,10,'fffdf3')
oval(78,94,9,4,'d1fbfc')
ink='672f24'
shape([(139,64),(210,30),(243,56),(241,99),(211,117),(139,98)],'d07638',ink)
shape([(140,64),(211,76),(211,115),(140,96)],'ffcb66')
shape([(140,78),(210,92),(241,74),(241,85),(210,103),(140,88)],'fff0cd')
shape([(140,84),(210,98),(241,81),(241,85),(210,103),(140,88)],'cd4040')
shape([(137,60),(202,24),(244,49),(244,65),(216,83),(205,81),(200,90),(192,90),(186,78),(138,70)],'f6c496',ink)
shape([(139,60),(202,25),(242,49),(211,72)],'fff7da','985334')
for x,y in [(173,53),(210,50),(198,59)]:
 oval(x,y,11,8,'fffcef','cc8960')
oval(192,35,16,19,'af2534',ink)
oval(189,31,12,14,'f04742')
oval(183,25,4,5,'ffb6a2')
for x,y in [(191,36),(198,29),(186,42),(201,39),(193,23)]:oval(x,y,1,2,'ffe688')
shape([(189,20),(175,15),(183,13),(183,6),(193,14),(205,9),(201,17),(210,19),(194,22)],'7fad42','355332')
f=dest/'VillageWeather.png'
im.resize((512,256),Image.Resampling.LANCZOS).save(f)
import_settings(f,dest/'StrideAnt.png.meta')
