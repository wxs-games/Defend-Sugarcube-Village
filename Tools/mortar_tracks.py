"""Bake the ivory tracked unit. Poses 0..14, tread loop 15..22 and outriggers 23..38."""
from pathlib import Path
from math import sin,cos,pi
import sys, numpy as np
root=Path(__file__).resolve().parents[1]
out=root/'Assets/Resources/DefenseArena'
dest=root/'Build/mortar'
dest.mkdir(exist_ok=True,parents=True)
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
ivory='e4e4ed';snow='fff9ec';slate='9297ae';amber='ff951d';sun='ffe294';bronze='a85222'
def drum(r,z,c,n=32):
 ring=[(r*cos(i*2*pi/n),r*sin(i*2*pi/n),z) for i in range(n)]
 face(c,*ring)
 return ring
def fairing(sign):
 # A single swept shoulder wraps the turntable, tapering over each end of the belt.
 def pt(x,y,z):return (sign*x,y,z)
 def strip(col,*points):face(col,*(pt(*q) for q in points))
 stations=[(-80,58,72,49),(-62,49,84,65),(-39,53,91,77),
           (-23,58,94,80),(17,60,95,80),(35,54,91,77),
           (54,50,87,72),(72,53,80,61),(79,58,75,51)]
 prev=None
 for y,u,v,h in stations:
  profile=[(u-3,43),(u-3,h-9),(u+1,h-3),(u+5,h),(v-10,h),(v-3,h-6),
           (v,h-12),(v,46),(v-3,40),(u-1,40)]
  row=[pt(xx,y,z) for xx,z in profile]
  if prev:
   colors=[ink,rubber,rail,snow,ivory,slate,steel,rail,ink,ink]
   if y==72:colors[4:7]=['bcc2d5','878fa9','565e7b']
   if y==79:colors[4:7]=['727c98','535d78',rail]
   join(prev,row,colors)
  else:face(rail,*row)
  prev=row
 face(rubber,*row)
 # Concentric shoulders with an inset grille and one continuous amber chevron.
 strip(slate,(61,-28,80),(81,-28,80),(84,10,80.2),(65,18,80.2))
 strip(ink,(62,-25,80.6),(80,-25,80.6),(82,9,80.6),(66,15,80.6))
 for i in range(4):
  y=-15+7*i
  strip('58647c',(64+i,y,81),(80,y-5,81),(80,y-2,81),(64+i,y+3,81))
  strip('adb6ca',(64+i,y,81.4),(80,y-5,81.4),(80,y-4,81.4),(64+i,y+1,81.4))
 strip(amber,(64,22,80),(84,12,81),(83,20,80.5),(62,30,79))
 strip(sun,(64,22,80.5),(84,12,81.5),(84,14,81.5),(64,24,80.5))
 strip('d57622',(84,12,81),(93,15,69),(93,23,68),(83,20,80.5))
 strip(ink,(56,53,73),(78,53,73),(76,71,63),(59,71,63))
 strip(amber,(59,56,72),(76,56,72),(74,63,68),(60,63,68))
 strip(sun,(59,56,72.5),(76,56,72.5),(75,59,71),(60,59,71))
 for x in (62,76):
  face(rail,*[pt(x+1.65*cos(i*pi/3),41+2*sin(i*pi/3),76.7-.6*sin(i*pi/3)) for i in range(6)])

def chassis(phase,open,include_belts=True):
 block(0,0,8,122,151,39,16,(ink,rail,rubber),5)
 for sign in [-1,1]:
  x=sign*69
  block(x,0,2,37,167,43,6,(ink,rail,rubber),5)
  # Each link wraps around a pair of 22-unit end rollers.
  def path(q):
   q%=288+44*pi
   if q<144:return -72+q,46
   q-=144
   if q<22*pi:return 72+22*sin(q/22),24+22*cos(q/22)
   q-=22*pi
   if q<144:return 72-q,2
   return -72-22*sin(q/22),24-22*cos(q/22)
  for j in range(32 if include_belts else 0):
   step=(288+44*pi)/32
   def pt(k,t):
    y,z=path((j+phase+t)*step)
    return x+k,y,z
   for lo,hi,c in [(0,.22,steel),(.22,.78,rail),(.78,1,ink)]:
    face(c,pt(-19,lo),pt(19,lo),pt(19,hi),pt(-19,hi))
   for k in [-16,9]:
    face(rubber,pt(k,.22),pt(k+7,.22),pt(k+7,.78),pt(k,.78))
   face(steel,pt(19*sign,0),pt(19*sign,.8),(x+19*sign,pt(0,.8)[1]*.89,24+(pt(0,.8)[2]-24)*.7))
  start=len(verts)
  fairing(sign)
  sprung.append((start,len(verts)))
  # Swing back along the flanks first, then seat each foot under its cap.
  a=min(1,open*16/7);a=a*a*(3-2*a)
  b=max(0,min(1,(16*open-8)/3))**2
  u=69+40*a
  y=18+65*a
  leg=sign*u
  h=47+6*a
  def brace(width,z,thickness,top,side):
   dx=u-77;dy=y-23;dist=(dx*dx+dy*dy)**.5
   vx=dy/dist*width;vy=-dx/dist*width
   def outline(level):
    return [(sign*(xx+vx*k),yy+vy*k,level) for xx,yy,k in [(77,23,-1),(77,23,1),(u,y,1),(u,y,-1)]]
   join(outline(z),outline(z+thickness),side)
   face(top,*outline(z+thickness))
  brace(12,32,17,steel,ink)
  brace(8,49,5,silver,rail)
  brace(4,54,1,rail,ink)
  if a>0:
   foot=32*(1-b)*min(1,a*3)
   block(leg,y,foot+7,14,16,39-foot,3,(steel,silver,ivory),2)
   block(leg,y,foot+10,20,23,5,3,(rubber,amber,rail),1)
   block(leg,y,foot+2,37,36,11,7,(ink,steel,rail),3)
   block(leg,y,foot+9,33,29,5,6,(bronze,amber,sun),2)
   for dx in (-11,0,11):
    block(leg+dx,y+13,foot,8,11,6,1,(ink,rail,steel),1)
  block(leg,y,h-14,30,33,25,7,(rubber,steel,ivory),3)
  block(leg,y,h-8,31,34,10,6,(bronze,amber,sun),2)
  block(leg,y,h+9,19,20,4,5,(rail,slate,snow),1)
  block(leg,y,h+12,10,10,2,3,(steel,rail,rubber),1)
  block(leg,y+16,h-6,17,3,6,1,(ink,rail,ink),1)
  if b==1:block(leg,y+18,h-5,13,2,3,1,('138e9e','54ded7','c2ffea'),0)
 start=len(verts)
 block(0,0,33,114,150,19,22,(rubber,steel,ivory),6)
 # Deep, tapered rear apron following the round roof instead of a straight crossbar.
 block(0,62,17,91,45,24,10,(ink,rail,steel),5)
 block(0,61,37,100,45,12,12,(rail,slate,ivory),4)
 block(0,76,25,47,19,13,4,(rubber,steel,rail),2)
 for i in range(3):block(0,86,25+i*4,41,2,1.8,0,(steel,rail,slate),0)
 for s in (-1,1):
  block(s*32,85,25,10,10,12,2,(bronze,amber,sun),1)
  block(s*32,85,37,9,7,3,1,(ink,rail,steel),1)
 block(0,69,51,48,13,2,4,(ink,rail,rail),.6)
 for i in range(5):block((i-2)*8,70,53,4,7,1,1,(bronze,amber,sun),.4)
 a=drum(56,50,ink)
 for r,z,c in [(58,57,rail),(56,59,snow),(54,60,ink),(54,64,amber),(52,65,sun),(51,69,ink),(48,73,slate),(46,74,rail)]:
  b=drum(r,z,c);join(a,b,c);a=b
 sprung.append((start,len(verts)))
def upper(yaw,bay=False):
 for sign in (-1,1):
  block(sign*34,0,71,24,55,27,6,(steel,slate,ivory),5)
  block(sign*31,1,90,11,42,18,3,(rail,snow,slate),2)
  block(sign*34,23,95,11,6,5,2,(bronze,amber,sun),1)
  for j in range(3):block(sign*35,28,78+j*4,11,2,2,1,(ink,rail,ink),0)
 block(0,19,71,57,24,13,3,(ink,slate,ivory),2)
 # Elevated barrel with cool shadows on the right side and narrow enamel highlights.
 def band(t,r):
  t*=.84
  return [(r*cos(i*pi/12),5-t*.63+.7766*r*sin(i*pi/12),93+t*.7766+.63*r*sin(i*pi/12)) for i in range(24)]
 def segment(a,b,r,k,colors):
  join(band(a,r),band(b,k),[colors[j] for j in (0,0,1,1,2,2,3,2,2,1,1,0,0,0,1,1,2,2,3,2,2,1,1,0)])
 iron=[ink,rubber,rail,steel];white=[steel,slate,ivory,snow];trim=[bronze,'ef7218',amber,sun]
 face(ink,*band(-9,24))
 for a,b,r,k,m in [(-9,-5,24,27,iron),(-5,26,27,27,iron),(26,30,28,28,trim),(30,34,28,26,iron),(34,90,25,25,white),(90,96,27,27,iron),(96,101,27,27,trim),(101,104,27,27,iron),(104,112,28,28,white),(112,115,28,25,iron)]:
  segment(a,b,r,k,m);face(ink,*band(b,k))
 for a in (77,83):segment(a,a+2,25.6,25.6,trim)
 if bay:
  # Front-facing rim and recessed shading for the close-up.
  join(band(115,25),band(116,22),slate)
  join(band(116,22),band(116,19),rail)
  join(band(116,19),band(115,17),rubber)
 def mark(x,y):return (x,5-y*.84*.63+20.3,93+y*.84*.7766+16.5)
 for sign in (-1,1):
  face(amber,mark(0,43),mark(sign*3,54),mark(0,66),mark(-sign*3,54))
  face(amber,mark(-10,54),mark(0,57),mark(10,54),mark(0,51))
def bay_front():
 # The front apron is hidden from the overhead battle camera.
 block(0,-73,17,89,20,22,6,(rubber,rail,steel),3)
 block(0,-73,39,88,21,11,7,(rail,slate,ivory),3)
 block(0,-83,22,40,6,14,2,(ink,rail,steel),1)
 for z in (25,29,33):block(0,-86,z,34,2,1.6,0,(steel,rail,slate),0)
 for s in (-1,1):
  block(s*31,-82,26,20,7,13,2,(ink,steel,slate),1)
  block(s*31,-86,31,15,2,5,0,(amber,sun,sun),0)
  def panel(col,*points):face(col,*[(s*x,y,z) for x,y,z in points])
  panel(rail,(56,-50,72.3),(77,-50,72.3),(72,-69,59.5),(58,-69,59.5))
  panel(amber,(58,-54,70.8),(75,-54,70.8),(74,-61,66.7),(59,-61,66.7))
  panel(sun,(58,-54,71),(75,-54,71),(75,-56,69.9),(58,-56,69.9))
  panel(amber,(0,-58,52.5),(18,-61,52.5),(0,-68,52.5))
  panel(amber,(0,-74,52.5),(5,-64,52.5),(0,-54,52.5))
# The hangar shows the same stowed pose as the first travel frame.
# Its links move independently in Unity, so only export the two rigid meshes.
def export_bay():
 import gzip,struct
 global verts,sprung
 with gzip.GzipFile(root/'Assets/Resources/DefenseUI/StarBay.bytes','wb',mtime=0) as stream:
  for head in (False,True):
   verts=[];sprung=[]
   if head:upper(0,bay=True)
   else:
    chassis(0,0,include_belts=False)
    bay_front()
   faces=np.array(verts).reshape(-1,3,6)
   stream.write(struct.pack('<i',len(faces)))
   for tri in faces:
    # The battle camera sees the rear. Rotate both meshes 180 degrees
    # about Unity Y so their forward axis follows the bay exit (-Z).
    position=tri[:,[0,2,1]]*[-1,1,1]
    stream.write(np.rint(position*64).astype('<i2').tobytes())
    stream.write(np.rint(tri[0,3:]*255).astype('u1').tobytes())

export_bay()
if '--bay-only' in sys.argv:
 raise SystemExit
import cv2, moderngl as gl
from PIL import Image
ctx=gl.create_standalone_context()
ctx.enable(gl.DEPTH_TEST)
s=3
fb=ctx.framebuffer(ctx.texture((320*s,256*s),4),ctx.depth_texture((320*s,256*s)))
fb.use()
prog=ctx.program(vertex_shader="""#version 330
in vec3 point; in vec3 tint; out vec3 color;
uniform vec2 spin;
void main(){
 vec3 p=vec3(point.x*spin.x-point.y*spin.y,point.x*spin.y+point.y*spin.x,point.z);
 gl_Position=vec4(p.x/160.,(64.+.55*p.y-.835*p.z)/128.,-(.835*p.y+.55*p.z)/250.,1.);
 color=tint;
}""",fragment_shader="""#version 330
in vec3 color; out vec4 frag;
void main(){frag=vec4(color,1.);}
""")
dirname=out/'StarCrawler'
dirname.mkdir(exist_ok=True)
proof=Image.new('RGBA',(1280,256),'#303952')
for i in range(39):
 verts=[];sprung=[]
 chassis((i-15)/8 if 15<=i<23 else 0,1 if i<15 else max(0,(i-22)/16))
 n=len(verts)
 upper(0)
 sprung.append((n,len(verts)))
 angle=(7-i)*pi/28 if i<15 else 0
 for j in range(n,len(verts)):
  x,y,*rest=verts[j];verts[j]=(cos(angle)*x-sin(angle)*y,sin(angle)*x+cos(angle)*y,*rest)
 # Compress the sprung body at contact while keeping shoes and tracks planted.
 dip={34:0,35:8,36:5,37:-2,38:0}.get(i,0)
 if dip:
  for first,last in sprung:
   for j in range(first,last):
    x,y,z,*rgb=verts[j]
    verts[j]=(x,y,z-dip*min(1,max(0,(z-36)/22)),*rgb)
 buf=ctx.buffer(np.array(verts,'f4'))
 vao=ctx.vertex_array(prog,[(buf,'3f 3f','point','tint')])
 prog['spin'].value=1,0
 fb.clear();vao.render()
 rgba=np.frombuffer(fb.read(components=4),np.uint8).reshape(256*s,320*s,4).copy()
 z=np.frombuffer(fb.read(attachment=-1,components=1,dtype='f4'),np.float32).reshape(256*s,320*s)
 mask=(z-cv2.erode(z,np.ones((6,6),np.uint8)))>.015
 rgba[mask]=[21,17,36,255]
 pic=Image.fromarray(rgba).resize((320,256),Image.Resampling.LANCZOS)
 pic.save(dirname/f'Star_{i:02}.png')
 if i in (15,29,33,7):proof.alpha_composite(pic,((15,29,33,7).index(i)*320,0))
 vao.release();buf.release()
proof.save(dest/'model.png')
