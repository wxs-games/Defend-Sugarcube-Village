"""Bake the crawler's quarter turn and straight/side travel loops with a depth buffer."""
from pathlib import Path
from math import sin,cos,pi
import cv2, moderngl as gl, numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[1]
out=root/'Assets/Resources/DefenseArena'
dest=root/'Build/pivot'
dest.mkdir(exist_ok=True,parents=True)
ctx=gl.create_standalone_context()
ctx.enable(gl.DEPTH_TEST)
s=3
fb=ctx.framebuffer(ctx.texture((256*s,256*s),4),ctx.depth_texture((256*s,256*s)))
fb.use()
prog=ctx.program(vertex_shader="""#version 330
in vec3 point; in vec3 tint; out vec3 color;
uniform vec2 spin;
void main(){
 vec3 p=vec3(point.x*spin.x-point.y*spin.y,point.x*spin.y+point.y*spin.x,point.z);
 gl_Position=vec4(p.x/128.,(60.+.39*p.y-.92*p.z)/128.,-(.92*p.y+.39*p.z)/250.,1.);
 color=tint;
}""",fragment_shader="""#version 330
in vec3 color; out vec4 frag;
void main(){frag=vec4(color,1.);}
""")
ink='171527';rubber='27283b';rail='474b61';steel='787b89';silver='c5bec1'
dark='591626';red='c1262e';bright='ed3d37';edge='ff8061'
def face(col,*v):
 rgb=tuple(c/255 for c in bytes.fromhex(col))
 for j in range(1,len(v)-1):
  for q in (v[0],v[j],v[j+1]):verts.append((*q,*rgb))
def join(a,b,col):
 for j in range(len(a)):
  face(col if isinstance(col,str) else col[j],a[j-1],a[j],b[j],b[j-1])
def block(x,y,z,w,h,t,k,cols,bev=1):
 def ring(a,b):
  u=w/2-a;v=h/2-a
  return [(x+i,y+j,b) for i,j in [(-u+k,-v),(u-k,-v),(u,-v+k),(u,v-k),(u-k,v),(-u+k,v),(-u,v-k),(-u,-v+k)]]
 lo=ring(0,z);mid=ring(0,z+t-bev);hi=ring(bev,z+t)
 join(lo,mid,cols[0]);join(mid,hi,cols[1]);face(cols[2],*hi)
def wheel(x,y,z,r,col,n=20):
 face(col,*[(x,y+r*cos(a*2*pi/n),z+r*sin(a*2*pi/n)) for a in range(n)])
def falcon_fairing(sign):
 # A single swept fairing with a rolled outer lip. Rows are authored nose to tail.
 # Each station carries inner and outer radii, shoulder height and brow height.
 stations=[
  (-72,55,75,47,50),(-67,50,82,48,55),(-56,46,87,50,62),
  (-35,45,90,51,69),(-10,46,90,52,71),(15,47,88,51,69),
  (38,48,85,49,64),(56,51,81,47,58),(65,55,76,45,51)]
 def row(y):
  for l,r in zip(stations,stations[1:]):
   if y<=r[0]:
    t=(y-l[0])/(r[0]-l[0])
    a,b,h,k=[u+t*(v-u) for u,v in zip(l[1:],r[1:])]
    return [(sign*x,y,z) for x,z in [
      (a,42),(a,h),(a+3,k-3),(a+7,k),(b-11,k-1),(b-5,k-4),
      (b,h+3),(b-1,h-2),(b-6,42),(a+4,42)]]
 palette=[ink,dark,'b42631','fe7250','e43b32','f14b3b','bf2531','771b2b',ink,rubber]
 rings=[row(s[0]) for s in stations]
 for i,(l,r) in enumerate(zip(rings,rings[1:])):
  cols=palette.copy()
  if i<2:cols[4:7]=['d62f2e','f95b42','b6292a']
  if i>4:cols[3:7]=['db4230','c02a2d','e34632','93212e']
  join(l,r,cols)
 for band in (rings[0],rings[-1]):face(dark,*band)
 # Surface-following graphics share the loft's breakpoints to avoid clipping.
 def skin(u,y,d):
  p=row(y)
  j=min(7,int(u));f=u-j
  a,b=p[j],p[j+1]
  return (a[0]+(b[0]-a[0])*f+sign*d*max(0,min(1,(u-4)*.5)),y,a[2]+(b[2]-a[2])*f+d)
 def strip(c,profile,d):
  for (y,a,b),(t,e,f) in zip(profile,profile[1:]):
   face(c,skin(a,y,d),skin(b,y,d),skin(f,t,d),skin(e,t,d))
 strip(ink,[(-58,3.28,3.88),(-48,3.12,4.14),(-35,3.13,4.31),(-14,3.49,4.16),(-8,3.91,4.05)],.55)
 strip('334056',[(-54,3.33,3.84),(-35,3.27,4.07),(-17,3.65,4.02)],.86)
 for i in range(5):
  y=-51+i*6.5
  u=3.24+max(0,i-2)*.105
  strip(steel,[(y,u,3.94),(y+1.9,u+.035,3.97)],1.15)
 # Paired ivory flashes form a swept wing insignia.
 for y,width in [(0,8),(12,3)]:
  for u,v,d0,d1 in [(2.4,3,0,2),(3,4,2,12),(4,5,12,15),(5,6,15,17)]:
   face('ffe3b0',skin(u,y+d0,.68),skin(v,y+d1,.68),skin(v,y+d1+width,.68),skin(u,y+d0+width,.68))
 strip('ff9464',[(-51,4.79,5),(-35,4.73,5),(-10,4.82,5),(-4,4.99,5)],.35)
 strip(rubber,[(-60,6,6.5),(-35,5.75,6.82),(-10,5.78,6.8),(15,5.83,6.74),(38,5.97,6.55),(51,6.2,6.3)],.43)
 strip('a33332',[(-43,6.18,6.42),(-10,6.09,6.39),(25,6.18,6.29)],.88)
 strip(ink,[(39,3.22,3.9),(56,3.05,4.56),(64,3.12,4.28)],.65)
 strip('ff9234',[(53,3.18,4.19),(56,3.16,4.24),(59,3.19,4.16)],1.05)
 strip('ffdf93',[(-70,3.24,4.13),(-67,3.14,4.29),(-64,3.39,4.24)],.8)
 for y in [-35,15]:
  X,_,z=skin(6.4,y,.4)
  wheel(X,y,z,2.3,ink,10);wheel(X+sign*.3,y,z,1.22,silver,8)


def model(turn,drive,include_belt=True):
 block(0,0,10,110,141,32,14,(ink,rail,rubber),5)
 for sign in [-1,1]:
  x=sign*66
  block(x,0,3,39,149,36,8,(rubber,rail,ink),4)
  # Track shoes follow a closed stadium around both sprockets.
  r=18;L=128;length=2*L+2*pi*r
  def belt(q):
   q%=length
   if q<L:return -64+q,39
   q-=L
   if q<pi*r:return 64+r*sin(q/r),21+r*cos(q/r)
   q-=pi*r
   if q<L:return 64-q,3
   q-=L
   return -64-r*sin(q/r),21-r*cos(q/r)
  shift=drive+sign*turn*66
  for j in range(44 if include_belt else 0):
   a=(j+shift*44/length)*length/44
   def tread(dx,off):
    y,z=belt(a+off)
    return x+dx,y,z
   face(rail,tread(-20,0),tread(20,0),tread(20,7),tread(-20,7))
   face(ink,tread(-20,7),tread(20,7),tread(20,9),tread(-20,9))
   for k in [-20,20]:
    a1=tread(k,0);a2=tread(k,7)
    face(steel,a1,a2,(a2[0],a2[1]*.94,21+.79*(a2[2]-21)),(a1[0],a1[1]*.94,21+.79*(a1[2]-21)))
  for j in range(6):
   y=-64+j*25.6
   for i,(rad,c) in enumerate([(13,ink),(11.5,steel),(10,rail),(8,rubber),(5,ink),(3,silver)]):
    wheel(sign*(86+i*.25),y,19,rad,c)
   for a in (0,2.094,4.189):
    a+=shift/11
    wheel(sign*88,y+7*cos(a),19+7*sin(a),1.35,steel,6)
  block(x,0,35,42,146,8,6,(ink,rail,rubber),2)
  falcon_fairing(sign)
 block(0,0,33,113,160,20,10,(ink,dark,red),5)
 # Sloping canopy and inset glazing, visible beyond the tracks in profile.
 def section(y,w,z):
  return [(-w+8,y,38),(w-8,y,38),(w,y,48),(w-3,y,z-7),(w-12,y,z),(-w+12,y,z),(-w+3,y,z-7),(-w,y,48)]
 cross=[(-92,38,51),(-78,49,59),(-47,52,78),(29,52,78),(67,48,67),(80,38,54)]
 for l,r in zip(cross,cross[1:]):
  join(section(*l),section(*r),['941827',ink,dark,'9c1e26','f24a36','bf282f','fa5a43','99232b'])
 face(wine,*section(*cross[-1]))
 face(red,*section(*cross[0]))
 for side in [-1,1]:
  def panel(c,v):face(c,*[(x*side,y,z) for x,y,z in v])
  panel(ink,[(1,-77,61),(35,-77,61),(40,-48,79),(1,-48,79)])
  panel('f07c21',[(3,-74,64),(34,-74,64),(36,-51,78),(3,-51,78)])
  panel('ffd65f',[(4,-70,67),(33,-70,67),(34,-54,77),(4,-54,77)])
  panel(ink,[(47,-76,51),(52,-46,54),(50,-46,70),(46,-74,58)])
  panel('ffb632',[(48,-71,54),(52,-50,58),(51,-50,67),(48,-69,59)])
  panel('ff8356',[(48,26,74),(48,-40,74),(41,-40,79),(41,26,79)])
  block(side*34,74,48,10,10,5,2,(dark,'ff482c','ff7146'),1)
 block(0,57,70,61,24,4,3,(wine,red,ink),1)
 for j in range(5):block(0,48+4*j,75,54,2,1,0,(ink,steel,rail),0)
 for side in (-1,1):
  block(26*side,37,75,11,10,4,2,(wine,bright,red),1)
  block(26*side,37,79,6,4,1,1,(rail,steel,rail),0)
  block(side*40,70,59,8,9,6,1,(ink,wine,bright),1)
 block(0,79,39,50,6,14,3,(ink,rail,rubber),2)
 for j in range(3):block(0,82,41+j*4,43,2,1,0,(steel,ink,rail),0)
 block(0,0,77,74,69,6,19,(ink,rail,steel),2)

def turret(tx,ty):
 # Project the same socket and bevels as the chassis under the fixed battle camera.
 def drum(r,z,c):
  ring=[(r*cos(i*pi/8),r*sin(i*pi/8),z) for i in range(16)]
  face(c,*ring)
  return ring
 a=drum(35,79,ink)
 for r,z,c in [(36,84,rail),(33,88,ink),(31,91,steel),(29,93,ink)]:
  b=drum(r,z,c);join(a,b,c);a=b
 block(0,0,87,61,58,21,12,(wine,red,bright),6)
 block(0,8,105,42,30,6,6,(dark,'ff6950',red),3)
 for j in range(4):block(0,1+5*j,111,28,3,1,1,(ink,ink,wine),0)
 for side in [-1,1]:
  block(side*26,0,95,12,32,12,3,(dark,bright,'ff6048'),2)
  block(side*21,27,94,7,3,4,1,(gold,gold,'fff2bc'),0)
 # Independent articulated top, with the original animation's screen-space endpoints.
 dx=tx-128;dy=ty-93
 length=(dx*dx+dy*dy)**.5
 def ring(t,r):
  return [(dx*t+cos(a)*r*(-dy)/length,-132*t+sin(a)*r*.55,
          (188-132*.39*t-93-dy*t-cos(a)*r*dx/length+sin(a)*r*.5)/.92)
         for a in (i*pi/6 for i in range(12))]
 for a,b,r,k,colors in [(0,.43,14,11,(dark,red,bright)),(.43,.9,8,6,(ink,rail,steel)),(.81,.86,8,8,(ink,steel,silver)),(.86,1,10,9,(ink,rubber,rail)),(.97,1,9,9,(rail,steel,silver))]:
  join(ring(a,r),ring(b,k),[colors[i] for i in [2,1,1,0,0,0,0,0,1,1,2,2]])
  face(ink,*ring(b,k))
 # Narrow longitudinal highlights give a readable barrel at gameplay scale.
 for lo,hi,u,v,col in [(.05,.4,.18,.7,'ec4e39'),(.46,.79,.12,.62,steel),(.88,.96,.14,.77,rail)]:
  def mark(t,k):
   return (dx*t+(-dy)*8*k/length,-132*t+10,(188-132*.39*t-93-dy*t-8*k*dx/length+3.9)/.92)
  face(col,mark(lo,u),mark(lo,v),mark(hi,v),mark(hi,u))
gold='ff962b'
wine='701a27'
atlas=Image.new('RGBA',(2048,1024))
import re
tips=re.findall(r'new Vector2\(([\d.]+)f?, ([\d.]+)f?\)',(root/'Assets/Scripts/DefensePrototype.CannonAim.cs').read_text(encoding='utf8').split('private static readonly Vector2[] CannonFootUv')[0])
assert len(tips)==24
src=Image.new('RGBA',(1024,1024))
proof=Image.new('RGBA',(256*4,256),'#354166')
for idx in range(-24,32):
 verts=[]
 angle=min(idx,19)/19*pi/2 if idx<20 else (0 if idx<26 else pi/2)
 if idx<0:angle=0;turret(*map(float,tips[idx+24]))
 else:model(angle,0 if idx<20 else ((idx-20)%6)/6*(256+36*pi)/44)
 buf=ctx.buffer(np.array(verts,'f4'))
 vao=ctx.vertex_array(prog,[(buf,'3f 3f','point','tint')])
 prog['spin'].value=cos(angle),sin(angle)
 fb.clear();vao.render()
 rgba=np.frombuffer(fb.read(components=4),np.uint8).reshape(256*s,256*s,4).copy()
 z=np.frombuffer(fb.read(attachment=-1,components=1,dtype='f4'),np.float32).reshape(256*s,256*s)
 mask=(z-cv2.erode(z,np.ones((7,7),np.uint8)))>.018
 rgba[mask]=[21,17,36,255]
 pic=Image.fromarray(rgba).resize((256,256),Image.Resampling.LANCZOS)
 if idx<0:src.paste(pic.crop((32,0,224,148)),((idx+24)%5*192,(idx+24)//5*148))
 else:atlas.paste(pic,(idx%8*256,idx//8*256))
 if idx in (0,6,12,19):
  u=(0,6,12,19).index(idx)*256
  proof.alpha_composite(pic,(u,0));proof.alpha_composite(src.crop((0,0,192,148)),(u+32,0))
 vao.release();buf.release()
proof.save(dest/'model.png')
atlas.save(out/'CrawlerPivot.png')

src.save(out/'CrawlerTop.png')
