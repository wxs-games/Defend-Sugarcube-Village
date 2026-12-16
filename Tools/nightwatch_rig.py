"""Nightwatch rigid skin, local joint poses and GPU turntable. Coordinates: +Y forward, +Z up."""
from pathlib import Path
from math import sin,cos,radians,pi,sqrt
import struct
import numpy as np
from scipy.spatial.transform import Rotation as R
from PIL import Image
import moderngl as gl, cv2
root=Path(__file__).resolve().parents[1]
work=root/'Build/nightbot/rig'
work.mkdir(exist_ok=True,parents=True)
dest=root/'Assets/Resources/DefenseArena/NightBot'
V=lambda *v:np.array(v,dtype=float)
def rot(x=0,y=0,z=0):return R.from_euler('xyz',[x,y,z],degrees=True).as_matrix()
I=np.eye(3)
ink='15132b';rub='27283e';dark='3f405d';steel='7e8cab';pale='cbd6ea'
white='fff5de';vio='7747cb';iris='ad78f7';shade='46227a';gold='ffae2d';sun='ffe599';aqua='54f7fc';blue='27769c'
points=[];inds=[];bones=[]
def bone(name,parent=-1):
    global k
    k=len(bones);bones.append((name,parent));return k
def face(c,p):
    start=len(points)
    n=np.cross(p[1]-p[0],p[2]-p[0])
    n/=max(1e-9,np.linalg.norm(n))
    rgb=tuple(bytes.fromhex(c))
    points.extend([(*v,*n,*rgb,k) for v in p])
    for i in range(2,len(p)):inds.extend((start,start+i-1,start+i))
def loft(o,rings,cols,Q=I):
    loops=[np.array(r)@Q.T+o for r in rings]
    face(cols[0],loops[0][::-1])
    for a,b,c in zip(loops,loops[1:],cols):
        for i in range(len(a)):face(c if isinstance(c,str) else c[i],[a[i-1],a[i],b[i],b[i-1]])
    face(cols[-1],loops[-1])
def box(o,size,c,b=1,Q=I,edge=None):
    w,h,t=np.array(size)*.5;b=min(b,.7*min(w,h,t))
    def ring(z,d):
        x=w-d;y=h-d;a=.32*min(x,y)
        return [(-x+a,-y,z),(x-a,-y,z),(x,-y+a,z),(x,y-a,z),(x-a,y,z),(-x+a,y,z),(-x,y-a,z),(-x,-y+a,z)]
    loft(o,[ring(-t,b),ring(-t+b,0),ring(t-b,0),ring(t,b)],[c,c,edge or c,c],Q)
def disk(o,r,t,c,Q=I,n=10):
    loft(o,[[(r*cos(i*2*pi/n),r*sin(i*2*pi/n),z) for i in range(n)] for z in (-t/2,t/2)],[c,c],Q)
def patch(o,path,c,Q=I):
    face(c,np.array(path,dtype=float)@Q.T+o)
def feather(s,i):
    # overlapping feather plates, each hinged to the shoulder yoke
    l=74-i*7
    def blade(coords,y,c):
        a=[(s*x,y-4,z) for x,z in coords]
        loft((0,0,0),[a,[(x,y+4,z) for x,_,z in a]],[c,c])
    blade([(-4,-6),(15,-13),(l-13,-9),(l,10),(16,13),(-5,6)],0,shade)
    blade([(4,-4),(18,-9),(l-13,-5),(l-2,9),(15,10)],-1.2,vio)
    patch((0,0,0),[(s*x,-5.6,z) for x,z in [(11,8),(l-4,9),(l-19,4),(17,4)]],iris)
    patch((0,0,0),[(s*x,-5.8,z) for x,z in [(l-27,3),(l-2,9),(l-14,-4),(l-26,-5)]],gold)
    patch((0,0,0),[(s*x,-5.9,z) for x,z in [(15,-1),(l-31,0),(l-35,-3),(19,-4)]],ink)
def helmet():
    # Lathe with inset seam, asymmetrical enamel stripe and front visor.
    prof=[(-31,26),(-26,38),(-17,46),(-10,48),(-8,46),(-6,49),(7,48),(19,43),(29,32),(35,18),(37,4)]
    n=32
    def shell(i,z,r):
        a=2*pi*i/n
        return V(sin(a)*r,-cos(a)*r*.93,z)
    for j,((z,r),(h,w)) in enumerate(zip(prof,prof[1:])):
        for i in range(n):
            c=[rub,dark,shade,ink,shade,vio,vio,vio,vio,iris][j]
            if j>=5 and i in [28,29]:c=white if i==29 else gold
            if j>=5 and i==5:c=shade
            if 9<=i<=22 and 2<=j<=6:c=ink
            if 10<=i<=21 and j==5:c=aqua
            face(c,[shell(i,z,r),shell(i+1,z,r),shell(i+1,h,w),shell(i,h,w)])
    disk((0,0,36),5,2,iris)
    for s in [-1,1]:
        for x,r,c in [(43,16,ink),(47,13,steel),(50,10,shade),(52,6,gold)]:
            disk((s*x,0,-2),r,4,c,rot(y=90),12)
        for y,c in [(0,shade),(-2,vio)]:
            loft((0,y,0),[[(s*x,-5,z) for x,z in [(34,3),(45,0),(60,47),(42,31)]],
                           [(s*x,6,z) for x,z in [(34,3),(45,0),(60,47),(42,31)]]],[c,c])
        patch((0,0,0),[(s*x,-7.5,z) for x,z in [(46,27),(59,46),(53,25),(47,18)]],gold)
        patch((0,0,0),[(s*x,-7.6,z) for x,z in [(40,11),(46,27),(49,14)]],iris)
    for s in (-1,1):
        # Nape vents and small hinge fasteners
        for i in range(3):
            box((s*(21+i*5),-37+i*3,-15),(3,5,7),ink,.6,rot(z=s*33))
        disk((s*53,0,-2),3.5,4,dark,rot(y=90))
    for j in range(3):
        z=1+j*4
        patch((0,0,0),[V(x,-46.2+.08*z,z+dz) for x,dz in [(2,0),(14,0),(14,2),(2,2)]],sun)
    box((0,-38,-23),(37,8,10),ink)
    for i in range(-2,3):box((6*i,-43,-23),(3,2,7),steel,.4)
def build():
    bone('pelvis')
    box((0,0,0),(64,42,23),rub,4,edge=steel)
    box((0,-20,1),(49,11,16),shade,2,edge=iris)
    bone('ribcage',0)
    box((0,0,3),(82,56,55),vio,6,edge=iris)
    box((0,-25,4),(60,22,48),shade,4,edge=iris)
    box((0,-36,3),(42,9,38),ink,2,edge=steel)
    for i in range(-2,3):
        box((0,-41,3+i*6),(30-abs(i)*3,3,3.5),aqua if i%2==0 else steel,.5)
    for s in (-1,1):
        box((s*32,-25,-8),(13,19,29),vio,2,rot(y=12*s),iris)
        box((s*32,-35,-12),(8,3,5),gold)
    disk((0,0,33),22,15,rub)
    bone('head',1);helmet()
    bone('focus',1)
    box((0,55,0),(21,108,22),shade,3,edge=iris)
    box((0,89,12),(16,64,6),ink,1)
    box((0,89,16),(5,60,3),aqua)
    box((0,123,0),(14,42,15),dark,2)
    for i in [90,98,106]:box((0,i,1),(24,4,24),gold if i==106 else vio,1)
    box((0,143,0),(20,32,22),pale,3,edge=white)
    box((0,145,11),(10,29,4),ink)
    box((0,145,14),(4,22,2),aqua)
    for s in [-1,1]:
        a=bone('thigh',0)
        box((0,0,-13),(27,27,28),dark,3)
        bone('shin',a)
        box((0,0,-13),(32,32,27),vio,4,edge=iris)
        box((0,-15,-10),(24,9,15),pale,2)
        disk((s*16,0,0),9,6,steel,rot(y=90))
        bone('boot')
        box((0,4,-7),(41,54,15),ink,2)
        box((0,4,0),(39,51,17),shade,3,edge=iris)
        box((0,-14,5),(33,18,12),vio,2,edge=iris)
        box((0,-23,1),(24,3,4),aqua,.5)
        # Separate foot skids stay planted while the knee flexes.
        box((0,3,-16),(47,60,8),dark,2,edge=steel)
        box((0,3,-22),(44,57,6),ink,1)
        box((0,-26,-19),(31,3,3),aqua,.6)
        box((s*21,0,-19),(3,33,3),gold,.6)
        shoulder=bone('arm',1)
        box((0,0,-14),(22,22,32),rub,2)
        box((0,0,-2),(43,49,35),vio,5,rot(y=15*s),iris)
        box((0,-23,0),(29,9,22),white,2,rot(y=15*s))
        box((0,-28,0),(16,3,6),gold,1,rot(y=15*s))
        disk((s*18,0,-1),13,9,shade,rot(y=90))
        disk((s*23,0,-1),8,4,steel,rot(y=90))
        bone('forearm',shoulder)
        box((0,0,-13),(29,32,31),vio,4,edge=iris)
        box((0,0,-32),(27,25,14),rub,2)
        for x in (-8,0,8):box((x,-10,-33),(5,9,11),steel)
        disk((s*14,0,-8),9,5,dark,rot(y=90))
        disk((s*17,0,-8),5,3,gold,rot(y=90))
        for i in range(3):
            bone('wing',1);feather(s,i)
def normalize(v):return v/np.linalg.norm(v)
def limb(a,b,pole,length,right=V(1,0,0)):
    """Equal length, two-link IK; pole places elbow or knee in bend plane."""
    assert np.linalg.norm(a-b)<=length*2+.001
    n=normalize(b-a)
    m=(a+b)*.5+normalize(pole-(pole@n)*n)*sqrt(max(0,length*length-.25*((b-a)@(b-a))))
    def basis(d):
        z=normalize(d)
        x=normalize(right-(right@z)*z)
        return np.column_stack((x,np.cross(z,x),z))
    return basis(a-m),basis(m-b)
def pose(yaw,b,kick):
    t=radians(yaw)
    hip=V(4*sin(t),-1-4*kick,53-8*b-5*kick)
    belt=rot(z=-.25*yaw)
    chest=rot(-5*b+7*kick,3*sin(t),-.74*yaw)
    center=hip+chest@V(0,0,25)
    head=rot(-6*b+6*kick,0,-yaw)
    # Camera projection of the tip follows the player's drag ray.
    forward=V(sin(t),cos(t),0)
    base=center+V(0,0,19)+forward*15
    height=194-18*kick
    u=height*sin(t)-base[0]
    v=height*cos(t)-.6*base[1]-.8*base[2]
    depth=sqrt(max(0,159**2-u*u-v*v))
    d=normalize(V(u,.6*v+.8*depth,.8*v-.6*depth))
    x=normalize(np.cross(d,V(0,0,1)))
    focus=np.column_stack((x,d,np.cross(x,d)))
    nodes=[(hip,belt),(center,chest),(center+chest@V(0,3,46),head),(base,focus)]
    for s in [-1,1]:
        h=hip+belt@V(21*s,0,0)
        ankle=V(s*29,0,0)
        upper,lower=limb(h,ankle,V(.25*s,1,0),28)
        nodes.extend([(h,upper),(h+upper@V(0,0,-28),lower),(ankle,rot(z=-s*10))])
        shoulder=center+chest@V(48*s,0,13)
        hand=shoulder+chest@V(s*(13-12*b),10+39*b,-56+31*b+4*kick)
        arm,fore=limb(shoulder,hand,chest@V(s*1.1,-.55,-.64),31,chest[:,0])
        nodes.extend([(shoulder,arm),(shoulder+arm@V(0,0,-31),fore)])
        for i in range(3):
            opening=np.clip((b-.115*i)/.77,0,1)
            sweep=-32-17*i+opening*(67-i*4)-kick*(12+4*i)
            origin=center+chest@V(s*37,-11,29-8*i)
            nodes.append((origin,chest@rot(0,-s*sweep,s*(-8+11*b))))
    local=[]
    for (p,q),(_,parent) in zip(nodes,bones):
        if parent>=0:
            o,r=nodes[parent];p=r.T@(p-o);q=r.T@q
        local.append([*p,*R.from_matrix(q).as_quat()])
    return np.array(local),np.array([np.column_stack((q,p)) for p,q in nodes])
build()
packed=np.array([(*[round(v*16) for v in row[:3]],*[round(v*127) for v in row[3:6]],*row[6:]) for row in points],dtype=np.int32)
def export():
    # 13 bytes per vertex, 16-bit indices. Keep rigid pivots and local quaternions.
    with (dest/'Nightwatch.bytes').open('wb') as f:
        f.write(struct.pack('<4i',len(points),len(inds),len(bones),33))
        f.write(bytes(parent+1 for _,parent in bones))
        for row in packed:f.write(struct.pack('<3h3b4B',*row))
        f.write(np.array(inds,'<u2').tobytes())
        for b,kick in [(0,0),(.33,0),(.67,0),(1,0),(0,1),(1,1)]:
            for yaw in range(-80,81,5):f.write(pose(yaw,b,kick)[0].astype('<f4').tobytes())
    print(len(points),'vertices',len(inds)//3,'triangles',len(bones),'joints')
def verify():
    bindings=[]
    for turn in range(-80,81,5):
        for b in [0,.33,.67,1]:
            local,world=pose(turn,b,0)
            assert np.isfinite(local).all()
            assert np.allclose(world[[6,14],:,3],[[-29,0,0],[29,0,0]])
            bindings.append(local[:,3:])
    qs=np.array(bindings).reshape(-1,4,len(bones),4)
    change=2*np.degrees(np.arccos(np.clip(abs((qs[1:]*qs[:-1]).sum(-1)),0,1)))
    print('Max joint rotation per yaw sample:',change.max())
    assert change.max()<10
verify()
export()
ctx=gl.create_standalone_context()
ctx.enable(gl.DEPTH_TEST)
fb=ctx.framebuffer(ctx.texture((1024,1024),4),ctx.depth_texture((1024,1024)))
fb.use()
prog=ctx.program(vertex_shader="""#version 330
in vec3 P;in vec3 N;in vec4 C;uniform vec4 B[60];out vec3 tint;out vec3 normal;
void main(){
 int i=int(C.w)*3;
 mat4x3 M=transpose(mat3x4(B[i],B[i+1],B[i+2]));
 vec3 p=M*vec4(P,1);
 normal=M*vec4(N,0);tint=C.rgb/255.;
 gl_Position=vec4(p.x/168.,(.6*p.y+.8*p.z-82.)/168.,(.8*p.y-.6*p.z)/400.,1.);
}""",fragment_shader="""#version 330
in vec3 normal;in vec3 tint;out vec4 color;
void main(){
 float l=dot(normal,normalize(vec3(-.52,-.48,.78)));
 color=vec4(tint*(l>.76?1.10:l>.22?.97:l>-.33?.79:.63),1.);
}""")
vao=ctx.vertex_array(prog,[(ctx.buffer(np.array(points,'f4')),'3f 3f 4f','P','N','C')],ctx.buffer(np.array(inds,'i4')))
def render(yaw,b,k):
    prog['B'].write(pose(yaw,b,k)[1].astype('f4'))
    fb.clear();vao.render()
    rgba=np.frombuffer(fb.read(components=4),np.uint8).reshape(1024,1024,4).copy()
    z=np.frombuffer(fb.read(attachment=-1,components=1,dtype='f4'),np.float32).reshape(1024,1024)
    mask=z-cv2.erode(z,np.ones((11,11),np.uint8))>.021
    rgba[mask]=[17,15,38,255]
    return Image.fromarray(rgba[::-1]).resize((384,384),Image.Resampling.LANCZOS)
proof=Image.new('RGB',(1152,768),'#39476b')
for i,(a,b,k) in enumerate([(0,0,0),(-55,.7,0),(55,.7,0),(0,1,0),(34,1,0),(34,1,1)]):
    pic=render(a,b,k)
    proof.paste(pic,(384*(i%3),384*(i//3)),pic)
proof.save(work/'poses.png')

# Small fallback for devices that cannot run the joint shader.
fallback=Image.new("RGBA",(9*192,192))
for i in range(9):
    tile=Image.new('RGBA',(480,480))
    tile.paste(render(i*18-72,.6,0),(48,48))
    fallback.paste(tile.resize((192,192),Image.Resampling.LANCZOS),(192*i,0))
fallback.save(dest/'NightwatchFallback.png')
