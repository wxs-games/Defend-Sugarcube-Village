"""Shared stage for the original miniature village cast. Front is -Y, feet lie on Z=0.
Units and the daylight rig match the original Smith and Gardener masters.
The masters are native Blender armatures. Neither the armatures nor the offline
renderer is needed by the phone client.
"""
import bpy as b
from mathutils import Vector as V, Matrix as M
from math import sin,cos,exp,sqrt,pi,tau,asin,atan2
from pathlib import Path
import os,sys,runpy,math,json,random

ROOT=Path.cwd()
v=runpy.run_path(str(ROOT/'Tools/atelier_villagers.py'),run_name='atelier_cast')
scene=v['scene']
cam=v['camera']
for ob in list(scene.objects):
    if ob.type not in ('LIGHT','CAMERA'):
        b.data.objects.remove(ob,do_unlink=True)
for c in list(b.data.collections):
    if not c.objects:b.data.collections.remove(c)
b.ops.outliner.orphans_purge(do_recursive=True)
mat,loft,rings,box,ell,curve,trim,seam,sweep,blade,sheet,group,aim,col=(v[k] for k in
    'mat loft rings box ell curve trim seam sweep blade sheet group aim col'.split())
cache=Path(os.environ.get('GARDEN_STUDIO_CACHE',ROOT/'Library/VillageStudio'))
out=ROOT/'Docs/MiniatureGarden/Atelier/Village'
I=M.Identity(4)
def T(*p):return M.Translation(V(p[0] if len(p)==1 else p))
def X(a):return M.Rotation(a,4,'X')
def Y(a):return M.Rotation(a,4,'Y')
def Z(a):return M.Rotation(a,4,'Z')
def S(x,y=None,z=None):return M.Diagonal((x,x if y is None else y,x if z is None else z,1))
def about(p,r):return T(p)@r@T(-V(p))
def u01(t):return max(0.,min(1.,t))
def smooth(t):t=u01(t);return t*t*(3-2*t)
def ease(t,a,b):return smooth((t-a)/(b-a))
def win(t,a,b,c,d):return ease(t,a,b)-ease(t,c,d)
def pulse(t,a,b):return exp(-((t-a)/b)**2)
def side(s):return '.L' if s>0 else '.R'
def pos(x):return x.to_translation()
def p(m,x,y,z):return m@V((x,y,z))
def put(o,m):
    o.matrix_world=m@o.matrix_basis
    return o
def ball(m,p,r):return ell(m,p,(r,r,r))
def roll(m,z,rx,ry,r,cy=0,cx=0):
    return trim(m,r,lambda a:(cx+rx*sin(a),cy-ry*cos(a),z))
def line(m,r,*points):return curve(m,r,list(points))
def bar(m,a,b,r):
    a,b=V(a),V(b)
    d=b-a
    o=ell(m,(a+b)/2,(r,r,d.length*.5+.38*r))
    o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    return o
def tube(m,a,b,r,r2=None,name='Turned spindle'):
    a,b=V(a),V(b)
    d=b-a;h=d.length
    if r2 is None:r2=r
    return put(loft(name,m,[(0,r*.8,r*.8),(h*.012,r,r),(h*.075,r,r),
        (h*.925,r2,r2),(h*.988,r2,r2),(h,.8*r2,.8*r2)],n=32,sub=1),
        T(a)@d.to_track_quat('Z','Y').to_matrix().to_4x4())
def orient(d,axis=(0,1,0)):
    z=V(d).normalized()
    x=V(axis).cross(z)
    if x.length<.00001:x=V((1,0,0)).cross(z)
    x.normalize()
    return M((x,z.cross(x),z)).transposed().to_4x4()
def span(a,b,axis=(1,0,0)):
    d=V(b)-V(a)
    return T(a)@orient(d,axis)@S(1,1,d.length)
def hinge(a,b,pole,l=.61):
    a,b=V(a),V(b)
    d=b-a
    v=V(pole)
    v-=d*v.dot(d)/max(1e-6,d.length_squared)
    # A soft extension prevents a straight limb from popping through its pole.
    x=l*l-.25*d.length_squared
    return (a+b)*.5+v.normalized()*sqrt(.5*(sqrt(x*x+.0006)+x)+.001)
def ringfront(m,ctr,rx,rz,r,tilt=0):
    x,y,z=ctr
    return trim(m,r,lambda a:(x+rx*sin(a),y+tilt*rx*sin(a),z+rz*cos(a)))
def heartleaf(x,y,z,scale,m,vein):
    for s in (-1,1):
        blade((x,y,z),(x+s*.3*scale,y-.02,z+(.25+.06*s)*scale),.106*scale,(0,-1,0),m,vein)
    line(vein,.022*scale,(x,y,z-.15*scale),(x,y-.023,z+.05*scale))
def inkdot(m,p,r):return ell(m,p,(r,r*.53,r))
def seg(m,name,rows):
    return loft(name,m,[(z,r,r) for z,r in rows],n=28,sub=1)
def taper(m,name,pts,axis=(0,-1,0)):
    return sweep(name,m,pts,axis,sub=2,n=18)
def local_batch(m,fn):
    layer=v['obj'].__globals__['layer'];n=len(layer.objects)
    fn()
    for o in list(layer.objects)[n:]:put(o,m)

# Shared hardware and materials. All pigment comes from surfaces under light.
ink=mat('Roasted cocoa ink','301b24',.56)
charcoal=mat('Ink blue twill','24344a',.86,grain=98)
white=mat('Eye catchlight','fff9eb',.31)
vanilla=mat('Vanilla cotton','fff0ce',.79,grain=128)
honey=mat('Golden yellow piping','ffbb38',.59)
tan=mat('Caramel leather','be672c',.56,grain=74)
dark=mat('Boot leather','5d2f26',.55,grain=88)
sole=mat('Shoe sole','35222a',.71)
gold=mat('Warm brass','ed9f31',.35,.63)
edge=mat('Polished bevel','ffdb7d',.28,.54)
fold=mat('Cotton in shade','d7a468',.72)
paper=mat('Vellum','ffdfa2',.82,grain=149)
red=mat('Poppy','d63b26',.64,grain=87)
teal=mat('Kingfisher','118e86',.65,grain=104)
petrol=mat('Pine','095556',.7,grain=117)
mint=mat('Verdigris','52c2a6',.57)
green=mat('Leaf green','5b9e3d',.64)
lime=mat('Seedling','d1e45c',.65)
wood=mat('Pearwood','b96029',.61,grain=71)
oak=mat('Linden end grain','ecaa57',.52,grain=93)
bronze=mat('Burnt brass','a45a1d',.4,.52)
copper=mat('Vermilion bobbin','e86439',.52)
navy=mat('Thread blue','243a66',.75,grain=108)
sky=mat('Sky seam','7fc5db',.66)
iron=mat('Pen nib','405163',.31,.54)

class Cast:
    def __init__(self,name):
        self.name=name;self.parts={};self.previous={};self.default={};self.pivots={}
        self.bodyH=1.31;self.shoulder=.55;self.armLen=.615;self.legLen=.565
        self.eyeZ=.03;self.eyeX=.356;self.lipZ=-.359
        self.zoom=5.62;self.angle=.31;self.centre=(0,0,2.29);self.elev=2.6
        self.marks=[];self.take=[];self.keys=[]
        self.size=1024
    def part(self,name,pivot=(0,0,0)):
        assert name not in self.parts,name
        group(name)
        self.parts[name]=v['obj'].__globals__['layer']
        self.pivots[name]=V(pivot)
    def bind(self):
        arm=b.data.armatures.new(self.name+' | performance rig')
        rig=b.data.objects.new(self.name+' | controls',arm)
        self.rig=rig;scene.collection.objects.link(rig)
        b.context.view_layer.objects.active=rig
        b.ops.object.mode_set(mode='EDIT')
        root=arm.edit_bones.new('Stage');root.head=(0,0,0);root.tail=(0,.12,0)
        for name,ctr in self.pivots.items():
            bone=arm.edit_bones.new(name);bone.head=ctr;bone.tail=ctr+V((0,.16,0));bone.parent=root
        b.ops.object.mode_set(mode='OBJECT');b.context.view_layer.update()
        for name,layer in self.parts.items():
            bone=arm.bones[name]
            bind=(bone.matrix_local@T(0,bone.length,0)).inverted()
            for ob in layer.objects:
                ob.parent=rig;ob.parent_type='BONE';ob.parent_bone=name;ob.matrix_parent_inverse=bind
                for mod in ob.modifiers:
                    if mod.type=='SUBSURF':mod.render_levels=min(2,mod.render_levels)
        rig.show_in_front=False;arm.display_type='STICK';rig.hide_render=False
        self.bindMatrices={a.name:a.matrix_local.copy() for a in arm.bones}
    def key(self,name,m):
        pb=self.rig.pose.bones[name];bind=self.bindMatrices[name]
        v,q,s=(bind.inverted()@m@bind).decompose()
        if name in self.previous and q.dot(self.previous[name])<0:q.negate()
        self.previous[name]=q.copy()
        pb.rotation_mode='QUATERNION';pb.location=v;pb.rotation_quaternion=q;pb.scale=s
        for path in ('location','rotation_quaternion','scale'):pb.keyframe_insert(data_path=path)
        self.written.add(name)
    def leg(self,s,hip,ankle,shoe,aim=(0,-1,.14)):
        k=side(s);knee=hinge(hip,ankle,aim,self.legLen)
        self.key('Thigh'+k,span(hip,knee))
        self.key('Shin'+k,span(knee,ankle))
        self.key('Knee'+k,T(knee))
        self.key('Boot'+k,T(ankle)@shoe)
    def arm(self,s,sh,wrist,hand,pole=None):
        k=side(s);wrist=V(wrist)
        el=hinge(sh,wrist,pole or (s*.78,.42,-1),self.armLen)
        self.key('Sleeve'+k,span(sh,el))
        self.key('Cuff'+k,span(el,wrist))
        self.key('Elbow'+k,T(el));self.key('Shoulder'+k,T(sh))
        self.key('Hand'+k,T(wrist)@hand)
    def face(self,m,blink=0,brow=0,open_mouth=0,gaze=0):
        self.key('Head',m)
        for s in (-1,1):
            k=side(s);ctr=(s*self.eyeX,-.72,self.eyeZ)
            self.key('Eye'+k,m@T(gaze,0,0)@about(ctr,S(1,1,1-.968*u01(blink))))
            self.key('Brow'+k,m@T(0,0,brow*.062)@about((s*self.eyeX,-.687,self.eyeZ+.188),Y(s*brow*.12)))
        self.key('Smile',m@about((0,-.739,self.lipZ),S(1,1,1+open_mouth)))
    def setup(self):
        tar=V(self.centre)
        cam.location=tar+V((14*sin(self.angle),-14*cos(self.angle),self.elev))
        aim(cam,tar);cam.data.ortho_scale=self.zoom
        scene.render.film_transparent=True
        scene.render.resolution_percentage=100;scene.render.resolution_x=self.size;scene.render.resolution_y=self.size
        scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA'
        scene.render.image_settings.color_depth='8';scene.render.image_settings.compression=42
        scene.render.fps=30;scene.render.use_persistent_data=True
        scene.cycles.samples=18;scene.cycles.adaptive_threshold=.037;scene.cycles.max_bounces=4
        scene.cycles.use_denoising=True;scene.view_settings.exposure=-.13
        for name,xyz,watts,sz in [('Window',(-3.3,-5.3,7.4),815,3.25),('Sky bounce',(4.1,-3.1,4.1),240,3.7),
                                 ('Afternoon rim',(2.7,3.9,6.3),680,2.9),('Rear bounce',(-4,3.5,3.8),215,3.5)]:
            ob=b.data.objects[name];ob.location=xyz;aim(ob,(0,0,2.26));ob.data.energy=watts;ob.data.size=sz
        scene.world.node_tree.nodes['Background'].inputs[1].default_value=.31
        b.context.view_layer.update()
    def project(self,pt):
        delta=cam.matrix_world.inverted()@V(pt)
        return [round(.5+delta.x/self.zoom,6),round(.5-delta.y/self.zoom,6)]
    def perform(self):
        self.setup();self.bind()
        data=[]
        scene.frame_start=1;scene.frame_end=sum(n for _,n in self.take)
        for clip,n in self.take:
            scene.timeline_markers.new(clip,frame=len(data)+1)
            for j in range(n):
                scene.frame_set(len(data)+1);self.written=set()
                record=self.animate(clip,j,n)
                assert self.written==set(self.parts),set(self.parts)-self.written
                data.append(record)
        self.data=data
        scene.frame_set(1);b.context.view_layer.update()
        self.rig.animation_data.action.name=self.name+' | '+' / '.join(name for name,_ in self.take)
        return {'role':self.name,'clips':self.take,'view':[self.angle,self.zoom,self.centre,self.elev],
                'foot':self.project((0,0,0)), 'frames':data}
