"""Standalone, offline Nightwatch hero asset. All dimensions in model units, +Y front."""
from math import pi,sin,cos,sqrt,radians
from pathlib import Path
import sys, subprocess, time
import numpy as np
from scipy.spatial.transform import Rotation as R
import moderngl as gl
from PIL import Image
game_bake="--game" in sys.argv
out=Path(__file__).resolve().parents[1]/'Build/nightbot/hero'
out.mkdir(exist_ok=True,parents=True)
V=lambda *a:np.array(a,float)
I=np.eye(3)
def rot(x=0,y=0,z=0): return R.from_euler('xyz',(x,y,z),degrees=True).as_matrix()
front=rot(-90);side=rot(y=90)
def unit(p):return p/np.maximum(1e-9,np.linalg.norm(p,axis=-1,keepdims=True))
# Lacquer, titanium, graphite, anodized brass, emissive glass.
vio='7142c9';lilac='a375f6';plum='442287';blue='31245e';ink='111327';rub='22243a'
gun='424961';silver='a7bad6';white='f2eada';gold='ffb438';copper='c26b27'
cyan='40efff';ice='beffff';sun='ffaf34';lens='057e99';black='070925'
verts=[];inds=[];count=0;groups=[]
def part(name):
    global idx
    idx=len(groups);groups.append(name)
def surface(p,n,tri,c):
    global count
    p=p.reshape(-1,3);n=n.reshape(-1,3)
    metal=.46 if c in (vio,lilac,plum,blue) else .82 if c in (gold,copper,silver,gun,steel) else .23
    rough=.22 if c in (gold,lens,black) else .32 if c not in (ink,rub,gun) else .45
    e={cyan:2.7,ice:4,sun:2,lens:.45}.get(c,0)
    a=np.empty((len(p),13),np.float32);a[:,:3]=p;a[:,3:6]=n
    a[:,6:9]=np.array(tuple(bytes.fromhex(c)))/255.;a[:,9:]=[idx,metal,rough,e]
    verts.append(a);inds.append((np.array(tri).reshape(-1)+count).astype('u4'));count+=len(p)
def grid(p,c,n=None,wrap=True):
    r,w=p.shape[:2]
    if n is None:
        dx=np.roll(p,-1,1)-np.roll(p,1,1) if wrap else np.gradient(p,axis=1)
        n=unit(np.cross(dx,np.gradient(p,axis=0)))
    a=np.arange(w*(r-1)).reshape(-1,w);b=np.roll(a,-1,1)
    if not wrap:a=a[:,:-1];b=b[:,:-1]
    surface(p,n,np.stack([a,b,b+w,a,b+w,a+w],-1),c)
def shell(o,outline,t,c,b,Q=I,rounds=4):
    a=np.array(outline,float)
    if sum(a[:,0]*np.roll(a[:,1],-1)-a[:,1]*np.roll(a[:,0],-1))<0:a=a[::-1]
    l=unit(np.roll(a,-1,axis=0)-a);norm=np.stack([l[:,1],-l[:,0]],1)
    m=unit(norm+np.roll(norm,1,0));den=np.maximum(.25,np.sum(m*norm,axis=1))
    b=min(t*.48,b)
    def ring(u,s):
        return np.column_stack((a-m*(b*(1-cos(u))/den)[:,None],np.full(len(a),s*(t*.5-b+b*sin(u)))))
    rings=[ring(u,s) for s in (-1,1) for u in np.linspace((pi/2 if s<0 else 0),(0 if s<0 else pi/2),rounds)]
    # Split flat side normals at corners while keeping the bevel smooth.
    rings=np.array(rings);edges=np.stack((rings,np.roll(rings,-1,1)),2)
    for j in (0,-1):
        cap=rings[j];tri=[[0,i,i+1] for i in range(1,len(a)-1)]
        surface(cap@Q.T+o,np.tile(Q[:,2]*(1 if j else -1),(len(a),1)),tri,c)
    ns=unit(np.cross(edges[:,:,1]-edges[:,:,0],np.gradient(edges.mean(2),axis=0)))
    ns[0]=[0,0,-1];ns[-1]=[0,0,1]
    ns=np.repeat(ns[:,:,None],2,axis=2)
    ii=np.arange((len(rings)-1)*len(a)*2).reshape(-1,2)[:,0];k=2*len(a)
    surface(edges@Q.T+o,ns@Q.T,np.stack((ii,ii+1,ii+k,ii+1,ii+1+k,ii+k),-1),c)
def box(o,sz,c,b=1,Q=I):
    x,y,t=np.array(sz)/[2,2,1];b=min(b,min(x,y)*.52)
    u=min(x,y)*.32
    shell(o,[(-x+u,-y),(x-u,-y),(x,-y+u),(x,y-u),(x-u,y),(-x+u,y),(-x,y-u),(-x,-y+u)],t,c,b,Q,3)
def plate(o,points,t,c,b=1,Q=I):
    shell(o,[(x,-z) for x,z in points],t,c,b,Q@front)
def tube(o,r,t,c,Q=I,inner=0,n=28,b=.36):
    b=min(b,t*.4,(r-inner)*.32)
    r0=max(.002,inner)
    profile=[(r0,-t*.5+b),(r0+b,-t*.5),(r-b,-t*.5),(r,-t*.5+b),(r,t*.5-b),(r-b,t*.5),(r0+b,t*.5),(r0,t*.5-b),(r0,-t*.5+b)]
    a=np.arange(n)*pi*2/n
    path=np.stack([np.cos(a),np.sin(a),np.zeros(n)],1)
    p=np.array([path*x+[0,0,z] for x,z in profile])
    tangent=np.array([[-sin(v),cos(v),0] for v in a])
    rings=np.stack([p[:-1],p[1:]],1).reshape(-1,n,3)
    normals=unit(np.cross(tangent,np.repeat(np.diff(p,axis=0),2,0)))
    grid(rings@Q.T+o,c,normals@Q.T)
def orb(o,size,c,Q=I,n=32):
    a=np.arange(n)*pi*2/n;h=np.linspace(-pi/2,pi/2,n//2+1)
    p=np.stack([np.cos(h)[:,None]*np.cos(a),np.cos(h)[:,None]*np.sin(a),np.sin(h)[:,None]*np.ones(n)],-1)
    grid((p*size)@Q.T+o,c,unit(p/size)@Q.T)
def stud(o,r=1.5,Q=front):
    tube(o,r,.9,ink,Q,n=12);tube(np.array(o)+Q[:,2]*.6,r*.64,.6,silver,Q,n=6)
def hub(o,Q,r):
    for z,f,h,c,ri in [(0,1,.21,ink,0),(.11,.9,.2,silver,0),(.2,.77,.19,gun,0),(.31,.66,.14,gold,.50),(.29,.46,.24,ink,0),(.40,.33,.10,plum,0),(.47,.17,.08,cyan,0)]:
        tube(np.array(o)+Q[:,2]*z*r,r*f,r*h,c,Q,r*ri,n=32)
    for a in range(6):
        tube(np.array(o)+Q@V(.8*r*cos(a*pi/3),.8*r*sin(a*pi/3),.22*r),r*.05,.6,ink,Q,n=6)
def cap():
    # Fitted purple ceramic shell, cream racing stripe and recessed crown seams.
    def panel(a,b,h,k,col,offset=0):
        u=np.radians(np.linspace(a,b,max(3,int((b-a)/2))))
        v=np.radians(np.linspace(h,k,max(3,int((k-h)/2))))
        p=np.stack([np.cos(v)[:,None]*np.sin(u),-np.cos(v)[:,None]*np.cos(u),np.sin(v)[:,None]*np.ones(len(u))],-1)
        size=V(52,43,42)+offset
        grid(p*size,col,unit(p/size))
    orb((0,0,0),(51.3,42.3,41.3),ink,n=72)
    for a,b,c in [(-180,-107,vio),(-105,-52,plum),(-51,-36,vio),(-36,-32,gold),(-32,-23,white),(-23,29,vio),(30,54,vio),(55,106,plum),(107,180,vio)]:
        panel(a,b,-25,9,c);panel(a,b,10,89.94,c)
    panel(-180,180,-40,-26,blue)
    for i in range(3):panel(5,24,-8+4*i,-6+4*i,gold,.25)
    for s in (-1,1):
        for j in range(5):
            m=s*(58+5*j)
            panel(m-1.3,m+1.3,15,37,ink,.4)
        def ear(p,y,t,c,b=1):plate((0,y,0),[(s*x,z) for x,z in p],t,c,b)
        ear([(29,19),(40,4),(55,20),(65,62),(37,41)],-2,14,ink,1.6)
        ear([(33,20),(42,9),(53,22),(63,58),(40,40)],-2,16,vio,1.1)
        ear([(44,36),(62,56),(55,33),(48,22)],-2,17,gold,.6)
        ear([(47,35),(58,47),(53,34),(49,30)],-2,18,shade,.4)
        hub((s*47,0,0),rot(y=s*90),17)
        # Overlapping cheek feathers.
        for k in range(3):
            ear([(29,-4-k*6),(50-k*4,5-k*8),(45-k*4,-10-k*9),(21,-28-k*4)],15+k*3,11,white if k==0 else (vio if k==1 else plum),1.3)
    orb((0,22,-5),(48,25,35),ink,n=64)
    for s in (-1,1):
        o=V(21*s,40,-3);Q=rot(z=-s*16)@front
        for y,r,h,c,ri in [(0,23,10,blue,0),(4,21,7,silver,0),(6,19.8,7,ink,0),(9,17.4,4,gun,14),(10,15.3,4,lens,0),(12,14,2,cyan,9.8),(13,9.9,2,black,0)]:
            tube(o+Q[:,2]*y,r,h,c,Q,ri,n=56,b=.7)
        orb(o+Q[:,2]*14,(9,9,3),black,Q)
        orb(o+Q@V(4,-4,17),(2.5,2.5,.7),ice,Q,16)
        for j in range(6):
            a=pi*(.12+.15*j)
            tube(o+Q@V(16.4*cos(a),16.4*sin(a),11.5),.64,.6,gold,Q,n=8)
        for j in range(32):
            a=2*pi*j/32
            box(o+Q@V(18.5*cos(a),18.5*sin(a),9.6),(1.7,.73,.75),silver if j%4 else gold,.2,Q@rot(z=j*11.25))
        part('brow')
        def brow(p,y,t,c,b):plate((0,y,0),[(s*x,z) for x,z in p],t,c,b)
        brow([(0,11),(19,28),(55,31),(43,15),(7,1)],41,17,ink,1.6)
        brow([(0,13),(19,30),(56,33),(42,17),(7,4)],43,17,white,1.9)
        brow([(8,8),(42,20),(47,24),(12,14)],52,2,gold,.45)
        brow([(21,26),(48,30),(39,26),(17,22)],52,1.5,silver,.28)
        stud((31*s,52,23),1.4)
        part('mask')
    plate((0,51,0),[(0,16),(11,-1),(0,-23),(-11,-1)],13,gold,3)
    plate((0,58,0),[(0,12),(7,-1),(0,-18)],2,copper,.4)
    plate((0,42,0),[(0,38),(13,25),(0,7),(-13,25)],15,plum,2)
    hub((0,51,24),front,8)
def wing(s,j):
    L=88-7*j
    def p(coords,o,t,col,b):plate((0,o,0),[(s*x,z) for x,z in coords],t,col,b)
    p([(0,7),(14,14),(L,11),(L-15,-10),(17,-14),(0,-7)],0,11,ink,1)
    p([(3,7),(15,13),(L-2,10),(L-15,-8),(19,-12),(3,-6)],0,13,vio,1.4)
    p([(10,6),(19,11),(L-6,9),(L-22,3),(22,1)],0,14.4,lilac,.65)
    p([(19,-3),(L-24,1),(L-33,-5),(22,-9)],0,15,plum,.5)
    p([(L-29,1),(L-3,10),(L-16,-7),(L-29,-8)],0,15,gold,.8)
    p([(L-26,-2),(L-10,6),(L-18,-3)],0,15.7,white,.28)
    for i in range(3):
        box((s*(21+5*i),0,-4),(2.5,16,5),ink,.45,rot(y=s*25))
    for i in (-1,1):
        hub((s*10,i*7,0),rot(x=-90*i),7)
        stud((s*(L-33),i*8,-3),1.2,rot(x=-90*i))
def build():
    part('hip')
    box((0,0,0),(68,46,21),ink,4)
    tube((0,0,9),30,8,gun)
    tube((0,0,12),28,3,gold)
    for s in [-1,1]:
        for j in range(3):box((s*(6+j*4),23.5,0),(1.8,3,8),steel,.5,rot(y=s*15))
        box((s*27,0,-2),(23,51,19),plum,3,rot(y=s*14))
        for h in [-1,1]:box((s*28,h*25,-3),(11,4,8),gold,1)
    part('chest')
    box((0,0,1),(87,61,58),plum,6)
    tube((0,0,34),24,16,ink);tube((0,0,37),25,4,silver)
    box((0,20,4),(77,32,44),vio,6)
    for s in (-1,1):
        plate((0,32,0),[(s*x,z) for x,z in [(0,7),(39,21),(32,3),(0,-13)]],15,white,2.6)
        plate((0,40,0),[(s*x,z) for x,z in [(4,5),(35,17),(27,9),(3,0)]],2,gold,.5)
        for x in [22,32]:
            stud((s*x,40.3,6+.44*(x-22)),1.25)
        for j in range(3):box((s*25,34,-11-4*j),(14,7,2),rub,.45,rot(y=-s*15))
        box((s*32,-24,0),(19,25,43),vio,3,rot(y=s*9))
        for i in range(4):box((s*32,-37,-14+6*i),(10,4,3),ink,.6)
    plate((0,40,0),[(0,11),(16,0),(0,-21),(-16,0)],8,ink,1.5)
    hub((0,45,-2),front,10)
    box((0,-32,2),(50,19,49),gun,3.5)
    box((0,-42,2),(44,6,42),ink,2)
    for j in range(-3,4):
        box((0,-45,j*5+1),(36-2*abs(j),4,3),silver,.5)
        box((0,-47.5,j*5+1),(28-2*abs(j),2,1.25),cyan if j%2 else lens,.3)
    for x in [-20,20]:
        for z in [-17,20]:stud((x,-46,z),1.5,rot(90))
    part('skull');cap()
    for s in (-1,1):
        part('thigh')
        box((0,0,-16),(24,28,32),rub,3)
        for i in range(3):box((0,0,-12-i*6),(26,30,3.6),gun,.8)
        part('shin')
        box((0,0,-15),(34,38,36),vio,4.5)
        box((0,14,-10),(32,18,26),plum,3.6)
        plate((0,23,-10),[(-14,9),(14,9),(10,-4),(0,-10),(-10,-4)],5,white,1.4)
        for j in range(3):box((0,19,-22-j*4),(19,3,1.8),ink,.4)
        box((0,26,-9),(17,3,3),gold,.6)
        for i in range(3):box((0,-19,-7-i*6),(21,5,3),silver,.5)
        hub((s*18,0,0),rot(y=90*s),12)
        part('sole')
        for z,w,l,c in [(-13,48,66,ink),(-9,47,66,steel),(-6,46,65,rub),(0,44,63,plum),(6,41,60,vio)]:
            box((0,6,z),(w,l,8),c,1.8)
        for i in range(3):
            box((13*(i-1),29,5),(11,21,15),white,2.5,rot(x=-14))
            box((13*(i-1),39,3),(7,3,3),gun,.7)
        box((0,-25,0),(33,8,11),rub,1.5)
        box((0,-29,0),(24,2,3),cyan,.6)
        part('upper')
        box((0,0,-17),(23,29,39),rub,3)
        for j in range(3):box((0,0,-22-j*5),(24,30,2.7),steel,.65)
        for j in (-1,1):tube((s*14,j*8,-25),2.2,19,copper)
        
        box((0,0,1),(46,51,37),vio,6,rot(y=s*13))
        for h in (-1,1):
            Q=rot(y=s*13)
            box((0,h*23,2),(34,11,23),white,2.5,Q)
            box((0,h*29,3),(23,3,6),gold,.6,Q)
            box((0,h*29,-3),(14,2,2),gun,.4,Q)
            for x in (-13,13):stud((x,h*29,-x*s*.23),1.4,rot(-h*90))
            for x in (-12,-7,-2):box((s*x,h*27,11-s*x*.22),(2.5,6,2),steel,.42,Q)
        hub((s*22,0,-1),rot(y=s*90),13)
        part('wrist')
        box((0,0,-15),(32,33,34),plum,4)
        box((0,0,-12),(34,35,23),vio,3,rot(y=s*12))
        box((0,17,-11),(24,8,15),silver,1.5)
        box((0,21,-11),(16,2,4),cyan,.4)
        hub((s*17,0,-8),rot(y=s*90),9)
        for j in range(3):box((0,17,-20-j*3),(19,3,1.5),steel,.38)
        tube((0,0,-30),15,6,gold)
        part('fist')
        box((0,0,-6),(26,21,16),ink,2)
        for x in [-9,-3,3,9]:
            box((x,6,-10),(5.3,15,16),gun,1,rot(x=-15))
            box((x,11,-6),(5,5,8),steel,.8)
        box((-s*12,5,-7),(9,16,10),rub,2,rot(z=15*s))
        for i in range(4):
            part('pinion');wing(s,i)
    print('character only:',sum(map(len,inds))//3,'triangles',flush=True)
    part('platform')
    if game_bake:return
    tube((0,0,-23),165,12,ink,n=128,b=2)
    tube((0,0,-18),155,4,gun,n=128,b=1)
    for r,w,c in [(154,3,ink),(149,1,silver),(144,2,lens),(132,6,rub),(118,2,ink),(114,.8,silver),(90,.8,rub)]:
        tube((0,0,-15.9),r,.45,c,inner=r-w,n=160,b=.12)
    for i in range(48):
        a=pi*i/24
        box((136*sin(a),136*cos(a),-15.5),(2,7,1),gold if i%4==0 else steel,.2,rot(z=-i*7.5))
    for i in range(12):
        a=pi*i/6
        box((126*sin(a),126*cos(a),-15.4),(19,6,1.4),ink,.3,rot(z=-i*30))
        box((126*sin(a),126*cos(a),-14.7),(14,2,1),cyan,.26,rot(z=-i*30))
    for i in range(16):
        a=pi*i/8
        box((103*sin(a),103*cos(a),-15.86),(.8,24,.25),rub,.08,rot(z=-i*22.5))
    box((0,0,-35),(2500,2500,10),rub,2)
shade=plum;steel='7988a6'
build()
print('mesh',count,'verts',sum(map(len,inds))//3,'triangles',len(groups),'parts',flush=True)

# Local rotations and a two-bone chain solver for each planted leg and wrist.
def chain(a,b,hint,L,right):
    d=unit(b-a)
    off=unit(hint-d*(hint@d))
    m=(a+b)*.5+off*sqrt(max(0,L*L-(a-b)@(a-b)*.25))
    def basis(z):
        z=unit(z);x=unit(right-z*(right@z))
        return np.column_stack((x,np.cross(z,x),z))
    return (a,basis(a-m)),(m,basis(m-b))
def smooth(t):
    u=np.clip(t,0,1)
    return u*u*u*(10+u*(-15+6*u))
def timing(t,a,b):return smooth((t-a)/(b-a))
def action(t, controls=None):
    def yaw(u):
        return -15+36*timing(u,.35,1.35)-53*timing(u,2.1,3.4)+86*timing(u,4.42,6.24)-91*timing(u,6.85,8.55)+22*timing(u,9.1,10.65)
    def open_at(u):
        return timing(u,1.7,3.68)-timing(u,4.7,5.9)+timing(u,6.4,7.84)-timing(u,8.58,10.5)
    if t>=12:
        def yaw(u):
            return -15-42*timing(u,12.1,13.12)+112*timing(u,13.44,15.13)-75*timing(u,15.61,16.57)+20*timing(u,16.76,17.87)
        def open_at(u):
            return .78*timing(u,12.22,13.3)-.40*timing(u,13.55,14.2)+.62*timing(u,14.25,15.2)-timing(u,15.74,17.49)
    if controls is not None:
        angle,spread,compression=controls
        def yaw(u):return angle
        def open_at(u):return spread
    y=yaw(t-.21);b=open_at(t);breath=sin(t*2.6)
    lean=sin(radians(y))
    settle=sum(sin(17*max(0,t-h))*np.exp(-5.5*max(0,t-h)) for h in (3.54,7.75,13.26,15.11))
    if controls is not None:settle=compression
    hip=V(6*lean,-3+3*b,61-9*b+1.8*breath-6*settle)
    belt=rot(y=2*lean,z=-.3*y)
    chest=rot(-5*b+1.8*breath,3*lean,-.72*y)
    center=hip+chest@V(0,0,29)
    tilt=9*timing(t,.1,1)-14*timing(t,1.45,2.42)+8*timing(t,3.1,4.2)-8*timing(t,5.1,6.8)+5*timing(t,7.55,8.45)
    head=rot(tilt-3*b+1.2*sin(t*3.4)+4*settle,-4*sin(t*1.34),-yaw(t))
    neck=center+chest@V(0,2,49)
    nodes=[(hip,belt),(center,chest),(neck,head)]
    blink=sum(np.exp(-((t-u)/.063)**2) for u in (1.62,4.4,6.6,9.17))
    for s in [-1,1]:
        nodes.extend([(neck+head@V(0,6,-4-b*3.9-blink*11),head@rot(y=-s*(b*3+blink*4))),(neck,head)])
    for s in [-1,1]:
        h=hip+belt@V(s*23,0,0);ankle=V(31*s,0,0)
        nodes.extend(chain(h,ankle,V(s*.36,1,0),33,I[:,0]))
        nodes.append((ankle,rot(z=-s*11)))
        shoulder=center+chest@V(s*52,0,14+2.7*b)
        reach=open_at(t-.12+.09*s)+settle*.12
        hand=shoulder+chest@V(s*(12+13*reach),14+33*reach+3*sin(t*2.6+s),-64+22*reach)
        arm,wrist=chain(shoulder,hand,chest@V(s*1.2,-.52,-.64),36,chest[:,0])
        nodes.extend([arm,wrist,(hand,wrist[1]@rot(x=-12+7*reach,z=s*reach*13))])
        for j in range(4):
            u=t-.115*j+.05*s
            f=open_at(u)
            sweep=-38-j*12+(91-6*j)*f+3*sin(2.6*u)+5*sin(u*4.2)*f+7*settle
            origin=center+chest@V(s*36,-28+j*2,30-9*j)
            nodes.append((origin,chest@rot(0,-s*sweep,s*(-23+16*f-6*lean*s))))
    nodes.append((V(0,0,0),I))
    assert len(nodes)==len(groups)
    return np.array([np.column_stack((r,p)) for p,r in nodes],dtype='f4')

def view(eye,target,aspect,half,far,ortho=False):
    z=unit(eye-target);x=unit(np.cross(V(0,0,1),z));y=np.cross(z,x)
    m=np.eye(4);m[:3,:3]=np.stack([x,y,z]);m[:3,3]=-m[:3,:3]@eye
    if ortho:return np.diag([1/half/aspect,1/half,-1/far,1])@m
    near=10
    return np.array([[1/half/aspect,0,0,0],[0,1/half,0,0],[0,0,(far+near)/(near-far),2*far*near/(near-far)],[0,0,-1,0]])@m
def camera(t):
    if t>=12: return 180,36,84,1300,146
    if t<3.75:
        az=-44+19*t;el=11+2*t;h=94+39*timing(t,.25,2.73);dist=575;span=148-53*timing(t,.32,2.8)
    elif t<8.75:
        u=(t-3.75)/5
        az=8+210*u;el=15+20*u;h=93;dist=620;span=158+4*sin(pi*u)
    else:
        u=(t-8.75)/3.25
        az=-51+41*u;el=14-5*u;h=94;dist=600;span=154-21*timing(u,0,.96)
    return az,el,h,dist,span
ctx=gl.create_standalone_context()
vs="""#version 330
in vec3 P,N,C;in vec4 M;
uniform mat4 VP;uniform vec4 bones[84];
out vec3 p,n,c;out vec3 material;
void main(){
    int j=int(M.x)*3;
    mat4x3 joint=transpose(mat3x4(bones[j],bones[j+1],bones[j+2]));
    p=joint*vec4(P,1.);n=joint*vec4(N,0.);c=C;material=M.yzw;
    gl_Position=VP*vec4(p,1.);
}"""
shadow=ctx.program(vertex_shader=vs,fragment_shader="""#version 330
void main(){}""")
lit=ctx.program(vertex_shader=vs,fragment_shader="""#version 330
in vec3 p,n,c,material;
uniform mat4 lightM;
uniform vec3 eye,light;
uniform sampler2DShadow sm;
out vec4 frag;
float shadowing(vec3 N){
    vec3 proj=(lightM*vec4(p+N*.27,1)).xyz*.5+.5;
    if(max(abs(proj.x-.5),abs(proj.y-.5))>.498) return 1.;
    float s=0.;
    for(int i=0;i<12;i++){
        float a=float(i)*2.39996;
        vec2 off=vec2(cos(a),sin(a))*sqrt(float(i)+.5)*.0012;
        s+=texture(sm,vec3(proj.xy+off,proj.z-.00055));
    }
    return s/12.;
}
float lobe(vec3 r,vec3 l,float power){return pow(max(dot(r,normalize(l)),0.),power);}
void main(){
    vec3 v=normalize(eye-p),N=normalize(n);if(dot(N,v)<0.)N=-N;
    vec3 r=reflect(-v,N);float m=material.x,rough=material.y;
    vec3 A=pow(c,vec3(2.2));
    vec3 F=mix(vec3(.052),A,m);
    float f=pow(1.-max(dot(v,N),0.),4.);
    vec3 spec=mix(F,vec3(1.),f*.63);
    float sh=shadowing(N);
    float nl=dot(N,light);
    vec3 diffuse=A*(.31+.15*N.z)*vec3(.87,.94,1.24);
    diffuse+=A*vec3(1.26,1.14,1.)*(.38*smoothstep(-.12,.08,nl)+.73*max(nl,0.))*sh;
    diffuse+=A*vec3(.24,.26,.46)*max(dot(N,normalize(vec3(-1,.35,.5))),0.);
    vec3 environment=mix(vec3(.15,.12,.22),vec3(.46,.57,.89),smoothstep(.05,.45,r.z));
    environment*=.48+.27*smoothstep(-.4,.12,r.z);
    float soft=rough*rough;
    float strip1=smoothstep(.93-soft,.965-soft,abs(r.x))*(1.-smoothstep(.18,.5,abs(r.z-.19)));
    vec3 lamps=vec3(1.,.76,.51)*lobe(r,light,5./soft)*sh*2.5;
    lamps+=vec3(.5,.75,1.)*strip1*1.08;
    lamps+=vec3(.85,.94,1.)*smoothstep(.68,.75,r.z)*(1.-smoothstep(.83,.9,r.z))*.86;
    lamps+=vec3(.16,.64,1.)*lobe(r,vec3(-1,-1,.32),18.)*3.3;
    lamps+=vec3(1.,.42,.125)*lobe(r,vec3(1,-1,.42),24.)*3.6;
    float rim=smoothstep(.25,1.,f);
    lamps+=vec3(.16,.52,1.)*pow(max(dot(N,normalize(vec3(-.65,-.75,.35))),0.),3.)*1.3;
    vec3 color=diffuse*(1.-.35*m)+spec*(environment+lamps)+rim*vec3(.12,.17,.34);
    color+=A*material.z; color*=.78;
    if(p.z<-15.2){
        float d=length(p.xy);
        float nearfeet=exp(-pow(length(vec2(abs(p.x)-31.,p.y-3.))/34.,2.));
        color=(color*.36+.012)* (1.-.91*nearfeet);
        color*=1.-.77*smoothstep(172.,480.,d);
        if(d>165.)color+=vec3(.015,.024,.048);
    }
    frag=vec4(color,length(p-eye));
}""")
post=ctx.program(vertex_shader="""#version 330
out vec2 uv;
void main(){vec2 a=vec2((gl_VertexID<<1)&2,gl_VertexID&2);uv=a;gl_Position=vec4(a*2.-1.,0,1);}""",fragment_shader="""#version 330
uniform bool transparent;uniform sampler2D img;uniform float focal,span,t;in vec2 uv;out vec4 frag;
vec3 bg(vec2 u){
    vec2 v=u+vec2(.032*t,0);
    vec3 col=mix(vec3(.012,.018,.04),vec3(.047,.103,.177),u.y);
    col+=.03*cos(v.x*18.)*vec3(.4,.55,1.);
    float x=fract(v.x*5.)-.5;
    col+=vec3(.04,.13,.2)*exp(-100.*x*x)*smoothstep(.05,.94,u.y);
    for(int i=0;i<4;i++){
        float j=float(i);
        vec2 p=vec2(fract(v.x*5.+j*.03)-.5,u.y-(.32+.045*j));
        col+=vec3(.75,.33,.09)*exp(-dot(p*p,vec2(115.,3600.)))*.48;
    }
    col+=vec3(.12,.23,.34)*exp(-2000.*pow(abs(u.y-.775),2.))*smoothstep(.3,.42,abs(x));
    col*=.32;
    col+=vec3(.021,.041,.088)*exp(-35.*pow(abs(v.y-.6),2.));
    col+=vec3(.007,.023,.04)*exp(-220.*pow(abs(u.y-.823),2.));
    return col;
}
void main(){
    vec4 main=texture(img,uv);
    vec2 px=1./vec2(textureSize(img,0));vec3 col=main.rgb;
    if(transparent && main.a<1.){frag=vec4(0);return;}
    if(main.a<1.)col=bg(uv);
    else {
        float occ=0.,edge=0.;
        for(int i=0;i<16;i++){
            float j=float(i),a=2.39996*j;
            vec2 dir=vec2(cos(a),sin(a));
            vec2 d=dir*px;
            float delta=main.a-texture(img,uv+d*(2.+j*2.1)).a;
            occ+=smoothstep(1.5,6.,delta)*(1.-smoothstep(10.,39.,delta));
            if(i<6){float adj=texture(img,uv+d*2.25).a;
                edge=max(edge,smoothstep(6.,17.,abs(main.a-adj)));}
        }
        col*=1.-occ*.043;
        col=mix(col,vec3(.005,.004,.017),.64*edge);
        col=mix(col,bg(uv),smoothstep(focal+125.,focal+405.,main.a));
    }
    vec3 bloom=vec3(0);
    for(int j=0;j<16;j++){
        float a=float(j)*2.39996;
        vec3 g=texture(img,uv+vec2(cos(a),sin(a))*px*(2.+float(j)*1.18)).rgb;
        bloom+=max(vec3(0),g-1.45);
    }
    col+=bloom*.006;
    col*=1.-.31*dot(uv-.5,uv-.5);
    col=clamp((col*(2.51*col+.03))/(col*(2.43*col+.59)+.14),0.,1.);
    frag=vec4(pow(col,vec3(1./2.2)),1.);
}""")
vbo=ctx.buffer(np.concatenate(verts).tobytes());ibo=ctx.buffer(np.concatenate(inds).tobytes())
vao=ctx.vertex_array(lit,[(vbo,'3f 3f 3f 4f','P','N','C','M')],ibo)
sv=ctx.vertex_array(shadow,[(vbo,'3f 24x 4f','P','M')],ibo)
screen=ctx.vertex_array(post,[])
sm=ctx.depth_texture((2048,2048));sm.repeat_x=sm.repeat_y=False
sfb=ctx.framebuffer(depth_attachment=sm)
light=unit(V(.52,.55,1))
lm=view(V(0,0,70)+light*500,V(0,0,70),1,248,1150,True)
def put(pr,name,x):pr[name].write(x.T.astype('f4').tobytes())
put(shadow,'VP',lm);put(lit,'lightM',lm);lit['light'].value=tuple(light);lit['sm'].value=1
def targets(w,h):
    global fb,img,final
    img=ctx.texture((w,h),4,dtype='f2');img.repeat_x=img.repeat_y=False
    fb=ctx.framebuffer(img,ctx.depth_renderbuffer((w,h)))
    final=ctx.framebuffer(ctx.texture((w,h),4))
def render(t,cam=None,controls=None):
    az,el,h,dist,span=camera(t) if cam is None else cam
    z=radians(az);e=radians(el);at=V(0,0,h)
    eye=at+dist*V(sin(z)*cos(e),cos(z)*cos(e),sin(e))
    pose=action(t,controls).tobytes()
    put(lit,'VP',view(eye,at,fb.width/fb.height,span/dist,2400))
    lit['eye'].value=tuple(eye)
    shadow['bones'].write(pose);lit['bones'].write(pose)
    ctx.enable(gl.DEPTH_TEST)
    sfb.use();sfb.clear();sv.render()
    fb.use();fb.clear();sm.use(1);vao.render()
    ctx.disable(gl.DEPTH_TEST);final.use();img.use(0)
    post['transparent'].value=game_bake
    post['t'].value=t;post['focal'].value=dist;screen.render(vertices=3)
    return final.read(components=4 if game_bake else 3,alignment=1)
def still(t,cam=None):
    return Image.frombytes('RGB',final.size,render(t,cam)).transpose(Image.Transpose.FLIP_TOP_BOTTOM)
def bake_game():
    # Project the original model without the studio set. 41 headings x 14 states.
    arena=out.parents[2]/'Assets/Resources/DefenseArena'
    sheets=arena/'NightwatchHD'
    sheets.mkdir(exist_ok=True)
    def tile(t,cam,controls,w,h):
        src=Image.frombytes('RGBA',final.size,render(t,cam,controls)).transpose(Image.Transpose.FLIP_TOP_BOTTOM)
        box=src.getbbox()
        assert box and min(box[0],box[1],src.width-box[2],src.height-box[3])>=3,(cam,controls,box)
        return src.resize((w,h),Image.Resampling.LANCZOS)
    targets(1024,1024)
    preview=Image.new('RGB',(768,512),'#354265')
    for i in range(48):
        t=i*2*pi/48
        pic=tile(.37+.57*sin(t),(0,12,94,1100,149),(25*sin(t),.32-.31*cos(2*t),0),256,256)
        pic.save(arena/'CardIdleSniper'/f'Idle_{i:02}.png')
        if i in [0,12,36]:preview.paste(pic,((0,12,36).index(i)*256,0),pic)
    w,h=168,168
    targets(w*5,h*5)
    for page in range(4):
        atlas=Image.new('RGBA',(w*12,h*12))
        for cell in range(144):
            index=page*144+cell
            if index>=574: break
            band=index//41
            angle=4*(index%41-20)
            spread=min(1,band/11)
            kick=max(0,(band-11)/2)
            pic=tile(0,(180,36,100,1700,138),(angle,spread,kick),w,h)
            atlas.paste(pic,(cell%12*w,cell//12*h))
            if band==12 and angle in (-56,0,56):
                z=pic.resize((256,256),Image.Resampling.LANCZOS)
                preview.paste(z,((-56,0,56).index(angle)*256,256),z)
        atlas.save(sheets/f'Pose{page}.png')
        print('page',page,flush=True)
    preview.save(out/'game.png')
if __name__=='__main__' and game_bake:
    bake_game()
elif __name__=='__main__':
    targets(3840,2160)
    for j,t in enumerate([.3,3.0,10.77,15.01]):
        still(t).save(out/f'hero{j}.png',compress_level=2)
    if '--film' in sys.argv:
        fps=60
        for name,start,stop in [('Nightwatch',0,12),('Rear',12,18)]:
            cmd=['ffmpeg','-loglevel','error','-y','-f','rawvideo','-pixel_format','rgb24','-s','3840x2160','-framerate',str(fps),'-i','-','-vf','vflip,scale=1920:1080:flags=lanczos:out_color_matrix=bt709,format=yuv420p','-c:v','libx264','-crf','15','-preset','veryfast','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-movflags','faststart',str(out/(name+'.mp4'))]
            if '--4k' in sys.argv:
                if start!=0: continue
                cmd[cmd.index('-vf')+1]='vflip,scale=3840:2160:out_color_matrix=bt709,format=yuv420p'
                cmd[-1]=str(out/'Nightwatch-4K.mp4')
            cmd[-1:-1]=['-threads','6','-x264-params','rc-lookahead=8']
            proc=subprocess.Popen(cmd,stdin=subprocess.PIPE)
            starttime=time.time()
            for i in range(start*fps,stop*fps):
                pixels=render(i/fps)
                for offset in range(0,len(pixels),1048576):
                    proc.stdin.write(pixels[offset:offset+1048576])
                if i%120==0:print(name,i,'elapsed',round(time.time()-starttime,2),flush=True)
            proc.stdin.close()
            assert proc.wait()==0
