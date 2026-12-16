"""Red workshop crawler, projected from the rear for the vertical playfield."""
from PIL import Image,ImageDraw
from pathlib import Path
import re,math
tips=re.findall(r'new Vector2\(([\d.]+)f?, ([\d.]+)f?\)',Path('Assets/Scripts/DefensePrototype.CannonAim.cs').read_text(encoding='utf8').split('private static readonly Vector2[] CannonFootUv')[0])
assert len(tips)==24
S=4
ink='#160f21'; black='#242235'; steel='#53566b';light='#9da3b2'; red='#c42a31';hot='#fa4c3f';shine='#ff9971';shadow='#741e2b';wine='#461828';gold='#ffaf28'
def points(a):return [(S*(256-x if mirror else x),S*y) for x,y in zip(a[::2],a[1::2])]
def line(c,w,*a):d.line(points(a),c,int(w*S),joint='curve')
def p(c,*a,b=0):
 d.polygon(points(a),c)
 if b:line(ink,b,*a,*a[:2])
def disk(x,y,r,c):
 x=256-x if mirror else x
 d.ellipse(((x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S),c)
layers=Image.new('RGBA',(1024,1024))
for i,(x,y) in enumerate(tips):
 im=Image.new('RGBA',(256*S,256*S));d=ImageDraw.Draw(im);mirror=False
 p(black,61,119,195,119,200,210,173,226,83,226,56,210,b=4)
 for mirror in (False,True):
  p(black,45,113,77,110,84,217,77,231,39,231,29,218,30,155,b=4)
  for j in range(12):
   a=117+j*9;u=32+max(0,152-a)*.38+max(0,a-209)*.42
   p(steel,u,a,76,a,77,a+6,u+2,a+6,b=1)
   line(light,1.5,u+2,a+1,u+11,a+1);line(black,2,u+17,a+1,u+21,a+6)
  p(wine,26,155,46,96,78,77,109,89,99,192,75,205,36,200,25,183,b=4)
  for j in range(3):
   a=97+32*j;u=[47,34,27][j];v=[37,27,31][j]
   p(red,u,a,u+10,a-10,84,a-9,80,a+20,v+6,a+28,v,a+17,b=2.5)
   p(hot,u,a,u+10,a-9,84,a-8,78,a-2,u+6,a+3,v+5,a+19,v+1,a+16)
   p(shadow,v+5,a+20,75,a+14,81,a-3,80,a+19,v+6,a+26)
   line(shine,1.6,u+2,a+1,u+11,a-7,u+21,a-7)
  p(black,36,177,70,180,68,191,41,189,b=2)
  line(gold,3,41,181,55,182);line('#ffe589',2,42,180,49,181)
  for u in (42,65):disk(u,195,2,ink);disk(u,194,1,light)
 mirror=False
 p(shadow,67,110,98,79,158,79,189,110,191,183,172,214,84,214,65,183,b=4)
 p(red,69,113,95,79,161,79,187,113,183,175,165,201,91,201,73,175,b=2)
 p(black,86,187,170,187,159,208,97,208,b=3)
 for a in (191,196,201):line(steel,2,99,a,157,a)
 for mirror in (False,True):
  p(hot,69,115,86,90,94,95,84,150,91,178,80,184,70,169,b=2)
  p(wine,76,146,88,110,104,125,96,172,85,177,b=2)
  p(black,77,170,94,139,126,145,126,181,90,181,b=3)
  p('#bc4826',82,169,96,147,124,150,124,177,91,177)
  p(gold,86,168,98,152,120,155,121,173,93,173)
  p('#fff0a4',93,170,102,154,111,155,101,171)
  line(shine,2,72,121,79,103,87,96)
 mirror=False
 hull=im
 if i==0:
  layers.paste(hull.resize((256,256),Image.Resampling.LANCZOS),(0,752))
 im=Image.new('RGBA',(256*S,256*S));d=ImageDraw.Draw(im)
 disk(128,119,40,ink);disk(128,117,37,steel);disk(128,117,32,black)
 x=float(x);y=float(y);dx=128-x;dy=119-y;length=math.hypot(dx,dy)
 def bar(c,a,w,h,k):
  q=[]
  for u,v in [(-w,a),(w,a),(k,a+h),(-k,a+h)]:
   q.extend((x+(dx*v+dy*u)/length,y+(dy*v-dx*u)/length))
  p(c,*q,b=2)
 bar(steel,0,7,length,11)
 line(light,3,x-3,y+3,124,116)
 bar(black,0,9,16,9);bar(steel,3,9,7,9);bar(black,43,10,26,13)
 bar(red,58,13,37,20);bar(hot,65,14,6,15)
 p(shadow,96,116,111,96,145,96,160,116,154,139,102,139,b=3)
 p(red,100,114,113,98,143,98,156,114,148,130,108,130,b=2)
 line(shine,2,103,114,114,100,140,100)
 for a in (112,118,124):line(wine,3,116,a,140,a)
 # Five columns, 192 x 148 per turret. Leave padding around each silhouette.
 layers.paste(im.crop((32*S,0,224*S,148*S)).resize((192,148),Image.Resampling.LANCZOS),((i%5)*192,(i//5)*148))
 im=Image.alpha_composite(hull,im)
 im.resize((256,256),Image.Resampling.LANCZOS).save(f'Assets/Resources/DefenseArena/CardIdleCannon/Idle_{i:02}.png')

# Near belt in side elevation. Its top lip sits under the segmented red fender.
im=Image.new('RGBA',(S*192,S*48));d=ImageDraw.Draw(im)
p(black,6,7,14,2,177,2,186,12,184,29,169,45,25,45,7,30,b=3)
p(steel,8,10,15,4,177,4,184,11,166,15,28,15)
for x in range(18,180,10):line(ink,2,x,5,x-4,11)
for x in [25,48,72,96,120,144,167]:
 y=22 if x in [25,167] else 27
 disk(x,y,13,ink);disk(x,y,11,steel);disk(x,y+2,9,black);disk(x,y,6,ink)
 disk(x,y,4,light);disk(x,y+1,3,steel)
line(steel,3,9,27,26,42,167,42,183,27)
for x in range(30,164,8):line(ink,2,x,40,x+1,44)
layers.paste(im.resize((192,48),Image.Resampling.LANCZOS),(280,760))
im=Image.new('RGBA',(S*192,S*40));d=ImageDraw.Draw(im)
p(wine,7,25,17,10,154,5,184,22,174,35,20,35,b=3)
for a in (20,62,104):
 p(red,a-6,22,a+2,7,a+37,7,a+41,23,a+34,31,a,31,b=2)
 p(hot,a-4,20,a+3,8,a+35,8,a+32,12,a+6,13,a+1,20)
 p(shadow,a,23,a+39,21,a+33,29,a+2,29)
 line(shine,1.5,a+2,11,a+8,8,a+24,8)
 disk(a+30,24,2,ink)
p(red,143,8,161,11,183,23,175,31,149,31,b=2)
p(gold,151,13,161,15,172,22,159,22,b=1)
layers.paste(im.resize((192,40),Image.Resampling.LANCZOS),(280,820))
layers.save('Assets/Resources/DefenseArena/CrawlerLayers.png')
