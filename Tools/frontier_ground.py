"""Bake the six campaign regions in 540 x 1170 design coordinates.
The extra 15.43 units on every edge cover the Unity camera shake envelope.
No external images, fonts, noise textures or runtime generation.
"""
from pathlib import Path
from math import sin,cos,pi
from random import Random
from PIL import Image,ImageDraw
import numpy as np
rng=Random(319)
rand=rng.uniform
S=4

def col(c):
 return "#"+c if isinstance(c,str) else c
def point(x,y):return round((x+15.5)*S),round((y+15.5)*S)
def path(c,*v,w=1):
 d.line([point(*p) for p in v],fill=col(c),width=round(w*S),joint="curve")
def poly(c,*v,edge=None,w=1):
 d.polygon([point(*p) for p in v],fill=col(c))
 if edge:path(edge,*v,v[0],w=w)
def rect(c,x,y,W,H,k=0,edge=None,w=1):
 k=min(k,W/2,H/2)
 poly(c,(x+k,y),(x+W-k,y),(x+W,y+k),(x+W,y+H-k),(x+W-k,y+H),(x+k,y+H),(x,y+H-k),(x,y+k),edge=edge,w=w)
def dot(c,x,y,r):
 d.ellipse([point(x-r,y-r),point(x+r,y+r)],fill=col(c))
ink='11192f'
def pine(x,y,h):
 for j in range(4):
  t=y-h*(.41+j*.19)
  b=h*(.23-j*.035)
  poly('102036',(x,t),(x-b,t+b*1.84),(x-b*.48,t+b*1.68),(x-b*.58,t+b*2),(x,t+b*1.8),(x+b*.6,t+b*2),(x+b*.48,t+b*1.7),(x+b,t+b*1.86),edge='0c1629')
  poly('214159',(x,t+1),(x-b*.82,t+b*1.55),(x-b*.34,t+b*1.24),(x-b*.43,t+b*1.48),(x+.04*b,t+b*1.32),(x+b*.32,t+b*1.45))
  poly('2c5065',(x,t+2),(x-b*.43,t+b),(x-b*.14,t+b*.75))
def rock(x,y,r):
 a=[(x+r*cos(j*pi/3)*rand(.7,1.25),y+r*sin(j*pi/3)*.57) for j in range(6)]
 poly('202b46',*[(u,v+r*.78) for u,v in a],edge=ink,w=2)
 for j,c in enumerate(['283959','314264','222e4a']):
  u,v=a[j];z,t=a[j+1]
  poly(c,(u,v),(u+2,v+r*.78),(z,t+r*.65),(z,t),edge=ink)
 poly('485673',*a,edge=ink,w=1.5)
 path('76809a',*a[2:5],w=1.5)
 poly('374663',a[0],a[1],(x-2,y),a[5])
def crest(c,x,y,z):
 def P(u,v):return x+u*z,y+v*z
 for s in (-1,1):
  for j in range(3):
   poly(c,P(35*s,-20+j*13),P((82-j*10)*s,-20+j*13),P((72-j*10)*s,-10+j*13),P(35*s,-10+j*13))
  path(c,P(0,-34),P(27*s,-24),P(24*s,12),P(0,34),w=z*5)
  for j in [0,14]:poly(c,P(0,-19+j),P(16*s,-11+j),P(16*s,-2+j),P(0,-10+j))
def edge(y):return 69-y*.049
def lane(s,y):return 270+s*(270-edge(y))
def forest():
 for side in [0,540]:
  for j in range(18):
   rock(side+rand(-24,24),j*57,rand(28,55))
  for j in range(25):
   pine(side+rand(-18,32)*(1 if not side else -1),j*35+rand(5,40),rand(49,115))
 # Asphalt with worn paint, inset expansion joints and a subdued old civil defence crest.
 poly('3c4966',(lane(-1,-20),-20),(lane(1,-20),-20),(510,850),(30,850))
 for j in range(8):
  y=-85+100*j+j*j*2.5
  path('53607a',(edge(y),y+1),(540-edge(y),y+1),w=1.1)
  path('2b3852',(edge(y),y),(540-edge(y),y),w=1.2)
  for s in [-1,1]:
   x=lane(s,y)
   path('2b3852',(x-s*26,y),(x-s*46,y-17),(x-s*46,y-42))
 for s in (-1,1):
  def R(u,y):return lane(s,y)-s*u,y
  def strip(c,u,v,y,z):poly(c,R(u,y),R(v,y),R(v,z),R(u,z))
  strip('323f5b',0,24,-16,845)
  strip('5e677e',23,24,-16,845)
  strip('28344f',6,8,-16,845)
  strip('b39762',28,30.5,-16,845)
  for j in range(32):
   strip('57627a',12,17,j*27,j*27+11)
  for u in (66,93):
   for j in range(75):
    y=rand(-15,813)
    strip((18,28,51,15),u+rand(-1,1),u+rand(6,10),y,y+rand(3,29))
  for y in (65,340,654):
   for j in range(3):
    t=y+10*j
    poly('788194',R(35,t),R(48,t-7),R(48,t-2),R(35,t+5))
  for j in range(6):
   y=33+139*j
   x=lane(s,y)-s*16
   rect('27334a',x-6,y,12,41,2,edge='63708a')
   for k in range(8):path('151f35',(x-4,y+3+k*5),(x+4,y+3+k*5),w=2.4)
 for y in range(-25,815,63):
  if 304<y<515:continue
  rect('78786c',267,y,6,32,1)
 for s in (-1,1):
  for y in [215,683]:
   for j in [0,17]:
    poly('56637b',(270,y+j),(270+s*42,y+j+19),(270+s*42,y+j+27),(270,y+j+8))
 crest('55627b',270,402,1.16)
 # Edge fractures and aggregate, kept out of the main aim path.
 for s in (-1,1):
  for y in [rand(30,795) for _ in range(8)]:
   x=lane(s,y)-s*3
   pts=[(x,y)]
   for j in range(rng.randint(4,11)):
    x-=s*rand(3,11);y+=rand(-10,10)
    pts.append((x,y))
    if j==2:path('27344b',(x,y),(x-s*3,y+13),(x-s*12,y+22))
   path('616d82',*[(x,y+1) for x,y in pts])
   path('25324b',*pts,w=1.5)
   poly('27354e',pts[0],pts[2],(pts[0][0],pts[0][1]+6))
  for j in range(115):
   y=rand(0,820);x=lane(s,y)-s*(rand(0,1)**3*70+6);r=rand(.5,3.4)
   poly('25324d',(x,y),(x+r,y-r),(x+2*r,y+r),(x-r,y+r))
   path('818797',(x,y),(x+r,y-r),w=.8)
 for i in range(4200):
  x=rand(26,511);y=rand(-15,817)
  if edge(y)<x<540-edge(y):
   path((50,60,83,rng.randint(40,150)),(x,y),(x+rand(1,5),y+rand(-1,1)),w=rand(.4,1.5))
 # Segmented curbs with cast shadows, drains and amber locator lamps.
 for s in (-1,1):
  def E(u,v):return lane(s,v)+s*u,v
  def curb(c,pts,outline=None,w=1):poly(c,*[E(*p) for p in pts],edge=outline,w=w)
  curb((13,20,42,62),[(1,-20),(-18,-20),(-19,830),(1,830)])
  curb('15213b',[(17,-20),(-2,-20),(-2,830),(17,830)])
  for j in range(11):
   y=-32+j*80
   if (s,j) in [(-1,3),(1,7)]:
    for i in range(6):
     rock(E(7,y)[0],y+rand(0,68),rand(5,12))
    continue
   curb('324363',[(0,y),(18,y),(18,y+76),(2,y+78),(-4,y+73),(-4,y+4)],ink,1.6)
   curb('7d89a0',[(2,y),(17,y),(17,y+70),(2,y+70),(-1,y+66),(-1,y+4)],ink)
   curb('a6a6ad',[(2,y+2),(7,y+2),(7,y+68),(2,y+68)],None)
   for k in (8,61):dot('36435e',*E(10,y+k),1.7)
   if j%3==0:
    for k in (19,34):
     curb('c47e37',[(0,y+k),(16,y+k+9),(16,y+k+19),(0,y+k+10)])
  for y in [75,275,475,675]:
   x=lane(s,y)+s*8
   rect('202c46',x-13,y-23,26,51,4,ink,1.6)
   rect('55647f',x-12,y-24,24,43,3,ink,1.5)
   rect('8991a2',x-10,y-22,20,5,1)
   rect('151b30',x-7,y-15,14,29,2,ink)
   rect('cc7635',x-4,y-12,8,24,1)
   rect('ffcc74',x-2.5,y-10,5,20,1)

def deck():
 # Reinforced apron, recessed cross member, stencilled lift-free work surface.
 rect('18233c',-20,811,580,390)
 for i in range(3):
  x=-20+i*194
  rect('56637e',x,818,192,325,6,ink,2)
  rect('38445f',x+2,824,188,315,5)
  for u in (x+9,x+183):
   for y in (866,935,989,1064):
    dot('1e2943',u,y,2.5);dot('738097',u,y-1,1)
  for y in (854,1044):
   path('27324d',(x+4,y+12),(x+20,y),(x+172,y),(x+188,y+12),w=2)
 for y in (948,1079):
  rect('142037',-20,y,580,21)
  rect('596981',-20,y,580,2)
  rect('546581',-20,y+17,580,2)
  for x in range(-3,555,14):poly('31405b',(x,y+4),(x+8,y+4),(x+2,y+15),(x-6,y+15))
  for x in (51,212,373):
   rect('697489',x,y+1,116,17,2,ink,1.5)
   rect('2c3953',x+3,y+4,110,12,2)
   for i in range(7):
    u=x+9+14*i
    poly('c99850',(u,y+6),(u+7,y+6),(u+1,y+14),(u-6,y+14))
 for x in (4,501):
  rect('172338',x,812,35,296,4,ink,2)
  for y in (817,909,1001):
   rect('505d76',x+2,y,31,86,4,ink,2)
   rect('1e2944',x+6,y+8,23,68,2)
   for k in range(10):rect('6a758a',x+7,y+10+6.4*k,20,3)
   rect('aeb0b1',x+3,y+1,27,3)
 for x in [1,480]:
  rect('23324c',x,795,59,68,8,ink,2)
  rect('56657e',x,790,59,58,7,ink,2)
  rect('a0a2ac',x+4,793,50,41,5,ink,1.5)
  rect('24304a',x+10,801,39,22,4,ink,2)
  for j in range(3):rect('fdb255',x+14+j*11,805,7,13,1)
  for u in (x+9,x+49):dot('212d40',u,841,2)

def finish(name):
 # Directional moonlight and broad shadow bands. Quantize to limit the source footprint.
 for t in [-20,314,670,967]:
  poly((6,13,40,29),(-16,t+167),(560,t-39),(560,t+13),(-16,t+218))
  poly((6,13,40,19),(-16,t+223),(560,t+18),(560,t+25),(-16,t+230))
 img=im.resize((960,2016),Image.Resampling.LANCZOS)
 a=np.array(img,dtype='float32')
 y,x=np.mgrid[:2016,:960]
 a*= (1-.21*((x/480-1)**4)-.13*(np.cos(y/2016*2*pi)**8))[:,:,None]
 img=Image.fromarray(np.clip(a,0,255).astype('uint8')).quantize(224,method=Image.Quantize.FASTOCTREE,dither=Image.Dither.NONE)
 img.save(Path('Assets/CombatArt/Chapters')/(name+'.png'),optimize=True)


# Chapter-specific terrain. All chapters share the same gate line and deck clearance.
def ring(c,x,y,r,w=1,h=1):
 d.ellipse([point(x-r,y-r*h),point(x+r,y+r*h)],outline=col(c),width=round(w*S))
def disc(c,x,y,r,h):
 d.ellipse([point(x-r,y-h),point(x+r,y+h)],fill=col(c))
def painted(c,x,y,w,h):
 rect(c,x,y,w,h)
 for _ in range(int(w*h*.09)):
  u=x+rand(0,w);v=y+rand(0,h)
  path((25,35,53,100),(u,v),(u+rand(1,4),v))
def mirror(s,x):return x if s==0 else 540-x
def cab(x,y,body,mid):
 rect('172139',x-19,y-28,41,75,9)
 for z in (y-19,y+19):
  rect(ink,x-19,z,38,11,2)
 rect(body,x-17,y-33,34,71,8,ink,2)
 rect(mid,x-14,y-30,28,62,6)
 poly('202f49',(x-13,y-16),(x+13,y-16),(x+10,y-3),(x-10,y-3),edge=ink)
 poly('516e85',(x-11,y-15),(x+3,y-15),(x-8,y-6))
 rect(body,x-10,y-2,20,17,2,ink)
 rect('182642',x-11,y+16,22,10,2,ink)
 for i in [-1,1]:
  rect('f2c685',x+10*i-3,y+32,6,4)
  rect('111c36',x+13*i-1.5,y-3,3,17)
 path('303349',(x-8,y+4),(x+1,y+7),(x+4,y+17),(x+9,y+11),w=1.4)
def city():
 rect('34405a',-20,-20,580,850)
 for y in (170,586):
  for j in range(13):
   painted('596480',99+27*j,y,16,53)
  rect('64718a',82,y-12,376,4)
  rect('64718a',82,y+62,376,4)
 for i in [266,273]:
  for y,h in [(-20,154),(259,289),(680,125)]:painted('908067',i,y,2.6,h)
 for s in (0,1):
  X=lambda u:mirror(s,u)
  for i in range(8):
   y=i*119-32
   if i in (2,5):
    for u in (7,26,45):rect('3e5470',X(u)-5,y+6,11,80)
    continue
   x=X(14)
   rect('101930',x-41,y,82,116,4)
   rect('25324b',x-34,y,68,106,3,ink,2)
   for j in range(5):
    for k in range(3):
     rect(rng.choice(['e4a462','1a2341','172440','6388a5']),X(8+13*k)-4,y+12+17*j,9,8,1,ink)
   rect('5c6480',x-34,y-3,68,29,3,ink,2)
   rect('38445c',x-30,y,60,20,2,ink)
   rect('69728b',X(24)-9,y+3,18,14,1,ink)
   for j in range(4):rect('242d47',X(24)-6,y+5+3*j,12,1.6)
   if (i+s)%3==1:
    rect('9c445b' if s else '327792',X(45)-10,y+20,20,56,3,ink,2)
    for k in range(3):
     path('f5c381' if s else '88e1e2',(X(39),y+29+15*k),(X(45),y+34+15*k),(X(51),y+29+15*k),w=3)
  for y in range(-15,820,38):
   x=X(57)
   rect('777a8c',x-6,y,12,36,2,ink)
   rect('525674',x-5,y+1,9,32,1)
  path('948267',(X(69),0),(X(69),808),w=2)
  for i in range(3):
   y=90+i*259+45*s
   pts=[(X(90+rand(-29,30)),y+rand(-14,15)) for j in range(16)]
   disc('24314e',X(109),y,49,15)
   for x,v in pts:path('51698d',(x,v),(x+rand(8,40),v))
   for j in range(10):
    v=y+rand(-13,13)
    path('786474' if s else '457798',(X(82),v),(X(rand(87,112)),v),w=rand(1,3))
  for y in (279,532):
   ring('252e48',X(153),y,15,3,.72)
   for k in range(-2,3):rect('25324a',X(153)+k*4,y-6,2,12)
  for j in range(34):
   x=X(rand(47,90));y=rand(0,797)
   rock(x,y,rand(1,5))
  cab(X(74),[352,495][s],'77634a' if s else '734457','c18c46' if s else 'a85856')
  for y in (38,380,708):
   path(ink,(X(-12),y),(X(25),y+19),(X(56),y+23),w=2)
   path(ink,(X(-12),y+7),(X(26),y+22),(X(56),y+24))
   rect('40506e',X(55)-6,y+16,12,16,2,ink)
   dot('f7be73',X(55),y+22,3)
def shard(x,y,h,lean,colors):
 dark,mid,bright,tip=colors
 def P(a,b):return x+(a+lean*b)*h,y-b*h
 poly(dark,P(-.19,.07),P(-.16,.73),P(0,1),P(.19,.77),P(.22,.1),P(0,-.04),edge=ink,w=1.6)
 poly(mid,P(-.15,.72),P(-.04,.63),P(-.05,.04),P(-.175,.1))
 poly(bright,P(-.04,.63),P(.165,.76),P(.1,.25),P(-.05,.04))
 poly(tip,P(-.15,.73),P(0,.975),P(.16,.77),P(-.04,.62))
 path(tip,P(-.04,.64),P(-.045,.3),w=1.2)
def glacier():
 rect('395774',-18,-20,580,840)
 for i in range(73):
  x=rand(0,540);y=rand(-36,810)
  poly((164,218,231,rng.randint(9,26)),(x,y),(x+rand(46,165),y-37),(x+32,y+30),(x-74,y+51))
 for j in range(9):
  a=pi*j/4.5;v=[(273,433)]
  for i in range(7):
   a+=rand(-.65,.65);x,y=v[-1]
   v.append((x+cos(a)*rand(22,54),y+sin(a)*rand(32,70)))
   if i%2:path('5e8199',(x,y),(x+34*sin(a),y+42*cos(a)),w=1.1)
  path('2e4662',*v,w=2.7)
  path('7898ad',*[(x,y-1.3) for x,y in v],w=1)
 for s in (0,1):
  X=lambda u:mirror(s,u)
  for j in range(10):
   y=j*88-30
   pts=[(X(rand(39,72)),y+22*k) for k in range(5)]
   poly('243f5e',(X(-16),y),*pts,(X(-16),y+90))
   path('7194ac',*pts,w=7)
   path('d1dce0',*pts,w=2)
   for k in range(4):rock(X(rand(-15,32)),y+rand(0,73),rand(19,42))
   x=X(rand(24,54))
   for k in range(-1,2):
    shard(x+k*12,y+65+abs(k)*10,rand(46,92)*(1-.29*abs(k)),k*.34,('225072','377899','6cb3c8','cbe6e5'))
   poly('819eb5',(X(-15),y+50),(X(36),y+70),(X(89),y+62),(X(55),y+84),(X(-15),y+99))
   poly('bcd3dc',(X(20),y+70),(X(95),y+62),(X(38),y+77))
  for y in (125,358,596,758):
   x=X(66)
   rect('354868',x-9,y-12,18,41,3,ink,2)
   rect('a4bdcf',x-8,y-14,16,13,2,ink)
   rect('eea845',x-6,y+4,12,7)
   rect('192940',x-4,y+14,8,11)
  for j in range(130):
   x=X(rand(61,152));y=rand(0,816)
   path('7b9db1',(x,y),(x+rand(1,11),y-2),w=rand(.6,2))
def furnace():
 rect('272336',-20,-20,580,850)
 for s in (0,1):
  X=lambda u:mirror(s,u)
  for j in range(19):
   y=j*48-38
   for k,c in enumerate(('913733','eb6130','ffa344')):
    x=X(rand(12,35))
    poly(c,(X(-15),y-30),(X(42-k*7),y),(x,y+25),(X(50-k*11),y+48),(X(-18),y+67))
   for i in range(5):rock(X(rand(-5,50)),y+rand(0,46),rand(3,14))
  for u,r in [(46,11),(11,6)]:
   x=X(u)
   rect('763c36',x-r,-19,r*2,850,0,ink,2)
   rect('c1613b',x-r*.74,-19,r,850)
   rect('e39552',x-r*.5,-19,2,850)
   for y in range(12,820,67):
    rect('585167',x-r-3,y,r*2+6,12,2,ink,2)
    rect('888296',x-r-1,y+2,r*2+2,3)
  for j in range(7):
   y=122*j-14
   x=58 if s==0 else 272
   rect('514454',x,y,211,119,7,ink,1.6)
   rect('443a4b',x+2,y+3,207,113,6)
   path('675564',(x+6,y+9),(x+12,y+4),(x+195,y+4),w=1.4)
   path('302939',(X(74),y+14),(X(105),y+14),(X(128),y+37),(X(128),y+90),(X(112),y+106),(X(75),y+106),w=2)
   for u in (65,260):
    for v in (11,109):dot('221f33',X(u),y+v,2.5);dot('93828a',X(u),y+v-1,1.2)
   rect('211e2c',X(85)-10,y+21,20,80,4,ink)
   for i in range(10):
    rect('9f4734',X(85)-6,y+25+i*7.5,12,4)
    rect('ee7844',X(85)-4,y+26+i*7.5,8,2)
   for i in range(4):
    h=y+i*18+23
    poly('94613f',(X(105),h),(X(117),h+10),(X(117),h+19),(X(105),h+9))
  for y in (112,392,672):
   x=X(35)
   rect('484254',x-36,y-45,72,90,9,ink,2.5)
   for r,c in [(35,'917366'),(32,ink),(29,'342d3d'),(27,'151727')]:dot(c,x,y,r)
   for i in range(12):
    t=pi*i/6
    dot('e6aa63',x+33*cos(t),y+33*sin(t),1.4)
 for y in range(60,813,244):
  for z,c in [(36,'776057'),(28,'312a3b'),(25,'5e4c53')]:ring(c,270,y,z,2)
  for i in range(3):
   a=i*2*pi/3
   poly('6d5148',*[(270+r*cos(t+a),y+r*sin(t+a)) for r,t in [(7,0),(23,.3),(23,1.55),(10,1.21)]])
  dot('8d6753',270,y,4)
def ocean():
 rect('143853',-20,-20,580,855)
 for s in range(2):
  def X(x):return mirror(s,x)
  for i in range(145):
   x=X(rand(-12,63));y=rand(-10,820);a=rand(8,26)
   poly(rng.choice(['1b5167','245d74','18324d','29748a']),(x-a,y),(x,y-5),(x+a,y-1),(x+5,y),(x-4,y+7))
   if i%4==0:path('51999f',(x-a,y),(x,y-5),(x+7,y-3),w=1.5)
  for y in (143,400,657):
   for i in range(3):ring('559298',X(60),y+4,48-i*6,1.5,.75)
   rect('293349',X(61)-34,y-30,68,64,12,ink,2)
   rect('667387',X(61)-34,y-37,68,59,12,ink,2)
   for i in (0,1):
    dot(ink,X(42),y-19+i*27,10)
    dot('b75540',X(42),y-20+i*27,8)
    rect('ffce94',X(42)-7,y-22+i*27,14,4)
 rect('23384c',59,-20,422,850,0,ink,3)
 for i in range(7):
  y=i*128-30
  for x in (68,206,344):
   rect('536c79',x,y,136,125,4)
   rect('364e61',x,y+2,136,123,4)
   for a in [x+7,x+129]:
    for b in (y+7,y+117):dot('1e3245',a,b,1.5)
  for j in range(30):
   x=rand(79,461);v=y+rand(0,125)
   path('41596a',(x,v),(x+rand(4,27),v))
 for s in range(2):
  for x in [68,89]:rect('ac7754',X(x)-2,-20,4,840)
  for y in range(-30,820,39):
   poly('85654e',(X(71),y),(X(86),y+19),(X(86),y+30),(X(71),y+11))
  for y in range(-26,815,86):
   x=X(58)
   rect('ab6141',x-8,y,16,82,2,ink,1.6)
   rect('e6a061',x-5,y+3,3,77)
   rect('6a7688',x-12,y,24,19,2,ink,2)
   rect('343a52',x-8,y+4,16,11)
  for y in (143,400,657):
   path('101d30',(X(60),y-103),(X(96),y-37),(X(96),y+38),(X(60),y+103),w=6)
   path('a19180',(X(60),y-103),(X(96),y-37),(X(96),y+38),(X(60),y+103),w=2)
   rect('8e483a',X(77)-26,y-38,52,76,7,ink,2)
   rect('da8351',X(77)-26,y-44,52,74,7,ink,2)
   rect('542f35',X(77)-19,y-35,38,57,3,ink)
   for j in range(3):rect('bd6947',X(77)-17,y-31+j*17,34,9,2)
   dot(ink,X(77),y-6,10);dot('ffc574',X(77),y-6,6)
  for y in range(10,824,57):painted('78878a',X(119)-2,y,4,33)
 for y in (161,417,673):
  c='536b79'
  ring(c,270,y,46,2)
  ring(c,270,y-25,8,4)
  path(c,(270,y-20),(270,y+28),w=6)
  path(c,(250,y-12),(290,y-12),w=4)
  path(c,(241,y+5),(250,y+20),(270,y+29),(290,y+20),(299,y+5),w=5)
  for s in range(2):
   poly(c,(X(237),y),(X(252),y+6),(X(240),y+14))

def rift():
 rect('191731',-20,-20,580,845)
 for i in range(500):
  x=rand(-10,550);y=rand(-10,817)
  dot(rng.choice(['c3a0ff','735da2','584190']),x,y,rand(.4,1.3))
 for i in range(-1,21):
  for j in range(-4,5):
   x=270+j*52+(i%2)*26;y=i*45
   if abs(x-270)>216:continue
   def hexagon(r,dy):return [(x+r*sin(pi*k/3),y+dy+r*cos(pi*k/3)) for k in range(6)]
   poly('201d39',*hexagon(30,10),edge=ink)
   poly('655584',*hexagon(29.7,0))
   poly(rng.choice(['393355','3a3455','403859','383354']),*hexagon(29,1))
   if rng.random()<.17:path('564772',*hexagon(24,0)[1:4],w=1.6)
 for s in range(2):
  def X(x):return mirror(s,x)
  # Reserve x=62..478 for the hex causeway (see RiftLaneInset in Unity).
  # Seats, facets and boulder tips must all stay outside it.
  rim=[(X(48+(i%4 in (1,2))*9),i*30-15) for i in range(30)]
  poly('24213d',(X(-20),-15),*rim,(X(-20),855),edge='15142b',w=3)
  path('706091',*rim,w=1.6)
  for i in range(7):
   y=i*137+18*s
   for j in range(9):
    r=rand(9,24)
    rock(X(rand(0,59-1.25*r)),y+rand(-30,76),r)
   for j in range(6):
    h=rand(62,90) if j==1 else rand(26,63)
    x=rand(7,57-.22*h)
    lean=min(rand(-.27,.27),(57-x)/h-.19)
    shard(X(x),y+20+j*7,h,lean if not s else -lean,('382761','5d449f','8757c3','c6a0f5') if j%3 else ('28416d','385899','537ec6','8cceff'))
   for j in range(4):rock(X(rand(4,38)),y+rand(60,87),rand(7,16))
 for r,c,w in [(131,'2c2749',7),(127,'615085',2),(112,'534872',2),(78,'615082',3),(36,'645289',2),(24,'302749',4)]:ring(c,270,400,r,w)
 for k in range(60):
  t=k*pi/30
  def P(z):return (270+cos(t)*z,400+sin(t)*z)
  path('746094',P(115),P(124 if k%5==0 else 119),w=1.8)
  if k%10==0:
   x,y=P(131)
   poly('7959a1',(x,y-12),(x+7,y),(x,y+12),(x-7,y),edge='292040',w=2)
 for s in (-1,1):
  for y in range(169,354,53):
   v=400+s*y
   path('554578',(260,v),(270,v+s*13),(280,v),w=3)

if __name__=='__main__':
 import uuid,re,sys
 root=Path('Assets/CombatArt/Chapters')
 for i,draw in enumerate((forest,city,glacier,furnace,ocean,rift)):
  name=('Frontier','City','Glacier','Furnace','Ocean','Rift')[i]
  if len(sys.argv)>1 and name not in sys.argv:continue
  rng.seed(319+i)
  im=Image.new("RGB",(571*S,1201*S),"#101b32")
  d=ImageDraw.Draw(im,'RGBA')
  draw()
  deck()
  if i:
   rect([None,(8,26,65,34),(103,194,225,42),(131,58,27,50),(40,132,129,34),(97,44,138,46)][i],-16,862,575,335)
   for s in range(2):
    for y in (817,909,1001):
     rect(['','80bfd3','bdedf7','fc9e51','4fc1ba','cfa4fa'][i],mirror(s,21)-11,y+2,22,2)
  meta=root/(name+'.png.meta')
  if not meta.exists():
   data=re.sub('guid: [a-f0-9]{32}','guid: '+uuid.uuid4().hex,(root/'Frontier.png.meta').read_text(),count=1)
   meta.write_text(re.sub('spriteID: [a-f0-9]{32}','spriteID: '+uuid.uuid4().hex,data))
  finish(name)
