"""Blender -b -P Tools/garden_watch.py -- [role ...]. All motion is posed before rendering."""
import bpy as b, sys, math
from pathlib import Path
from mathutils import Vector as V, Matrix as M
from math import sin, cos, pi
sys.path.insert(0,str(Path.cwd()/'Tools'))
from garden_muster import setup,roles
base=Path('Library').resolve()
T=M.Translation
X=lambda a:M.Rotation(a,4,'X')
Y=lambda a:M.Rotation(a,4,'Y')
Z=lambda a:M.Rotation(a,4,'Z')
def pivot(p,r):return T(p)@r@T(-V(p))
def smooth(t):
    u=min(1,max(0,t))
    return u*u*(3-2*u)
def win(t,a,b,c,d):return smooth((t-a)/(b-a))-smooth((t-c)/(d-c))
def motion(i):
    breath=sin(i*pi/14) if i<8 else 0
    t=i-8
    scan=win(t,0,4,7,12)
    j=i-21
    wind=win(j,0,4,4,8)
    thrust=win(j,4,8,10,18)
    recover=win(j,10,14,14,19)
    side=1 if role in ('Duke','Pip','Kit','Milo') else -1
    strength={'Duke':1,'Bram':.63,'Lily':.57,'Pip':.33,'Fern':.21,'Kit':1,'Hazel':.74}.get(role,1)
    swing=side*strength*(.33*wind-.38*thrust+.055*recover)
    yaw=side*(.51*(win(t,0,3,6,11))-.12*win(t,6,8,9,12))
    rise=.074*breath-.065*scan-.153*wind+.063*thrust-.046*recover
    torso=T((.044*breath+side*(.12*wind-.07*thrust),0,rise))@pivot((0,0,1.34),Z(swing+.14*yaw)@X(-.038*breath+.107*scan-.12*wind+.18*thrust*strength))
    neck=torso@pivot((0,0,2.5),Z(yaw-.63*swing-.055*breath)@X(.039*breath-.149*scan+.118*wind-.16*thrust))
    if role in ('Duke','Lily'):
        k=1.22 if role=='Duke' else 1
        for c in (1,2):move(c,neck)
        for c in (4,5):move(c,torso)
        for s in (-1,1):
            sh=V((s*.537*k,0,2.21*(1.15 if role=='Duke' else 1)))
            elbow=V((s*.83*k,0,1.8*(1.15 if role=='Duke' else 1)))
            lift=(thrust if role=='Lily' or s>0 else .29*thrust)
            ready=(wind if role=='Lily' or s>0 else .2*wind)
            overhead=1.22 if role=="Lily" else 1.92
            a=torso@pivot(sh,Z(s*lift*(1.15 if role=="Duke" else .54))@Y(-s*(.052*breath+.12*scan+.37*ready+.59*lift))@X(.26*ready-overhead*lift-.19*scan))
            f=a@pivot(elbow,X(-.43*ready-.26*lift-.055*breath-.26*scan+.14*recover))
            cut=0 if s<0 else 12
            for n,o in enumerate(groups[6][cut:cut+12]):o.matrix_world=(a if n<3 else f)@rest[o]
            if s>0 and role=='Duke':move(7,f)
    elif role=='Milo':
        for o in actor['head']:o.matrix_world=neck@rest[o]
        for o in actor['vest']+actor['bag']+actor['scarf']:o.matrix_world=torso@rest[o]
    elif role=='Bram':
        for n,p in actor['parts'].items():
            if n.startswith(('Boot','Leg','Thigh','Crate')):continue
            tr=neck if n in ('Face','Mouth','Whiskers','Eyes') else torso
            if n.startswith(('Upper','Fore','Hand')):
                s=-1 if '-' in n else 1
                tr=torso@pivot((s*.69,0,2.21),Z(s*.96*thrust)@Y(-s*(.14*scan+.32*wind+.56*thrust))@X(.41*wind-1.4*thrust-.23*scan))
            bone(n,tr)
    else:
        if role=='Pip':actor.animate('Practice',max(0,min(27,(j-1)*1.5+6)) if j>=1 and j<18 else 0,84)
        if role=='Fern':actor.animate('Search',min(89,j*4.9) if j>0 and j<19 else 0,90)
        rig.animation_data_clear()
        for n in actor.parts:
            if n.startswith(('Boot','Shin','Knee','Thigh','Hips')):continue
            tr=neck if n.startswith(('Head','Eye','Brow','Smile','Cap','Crown','Quiff','Band','Feather')) else torso
            if role=='Fern' and j>=0:tr=torso
            if role in ('Kit','Hazel') and n.startswith(('Hand','Shoulder','Cuff','Elbow','Sleeve')):
                s=1 if n.endswith('.L') else -1
                k=thrust if s==1 or role=='Hazel' else .2*thrust
                tr=torso@pivot((s*.53,0,2.22),Y(-s*(.25*scan+.52*wind+1.86*k))@X(-.26*scan-.51*k+.25*wind))
            bone(n,tr,role in ('Fern','Pip'))
    b.context.view_layer.update()
def move(c,m):
    for o in groups[c]:o.matrix_world=m@rest[o]
def bone(n,m,fresh=False):
    pb=rig.pose.bones[n]
    k=rig.data.bones[n].matrix_local
    pb.matrix_basis=k.inverted()@m@k@(pb.matrix_basis.copy() if fresh else initial[n])
def prepare_watch(name):
    global role,actor,folder,scene,groups,rest,rig,initial,cam
    role=name
    actor=setup(role)
    folder=base/('WatchWide' if role=='Duke' else 'WatchRefined' if role=='Lily' else 'Watch' if role=='Milo' else 'WatchRig')/role
    folder.mkdir(exist_ok=True,parents=True)
    scene=b.context.scene
    groups={int(c.name[:2]):list(c.objects) for c in b.data.collections if c.name[:2].isdigit()}
    rest={o:o.matrix_world.copy() for o in scene.objects}
    rig=actor.get('rig') if isinstance(actor,dict) else actor.rig
    if rig:rig.animation_data_clear()
    if rig:initial={pb.name:pb.matrix_basis.copy() for pb in rig.pose.bones}
    scene.render.film_transparent=True
    scene.render.resolution_x=scene.render.resolution_y=336
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGBA'
    scene.render.use_persistent_data=True
    scene.render.use_simplify=True;scene.render.simplify_subdivision_render=1
    scene.cycles.samples=8;scene.cycles.max_bounces=3
    scene.cycles.use_denoising=True
    cam=scene.camera;cam.data.type='ORTHO';cam.data.ortho_scale=6.92 if role=='Duke' else 6.18
if __name__=='__main__':
    for role in ([r for r in sys.argv[sys.argv.index("--")+1:] if r in roles] or roles[1:]+roles[:1]):
        prepare_watch(role)
        for i in ([0,7,12,25,29,34] if 'proof' in sys.argv[:sys.argv.index('--')] else range(8 if role=='Milo' else 41)):
            motion(i)
            for view in range(1 if role=='Milo' else 3):
                if view==0 and i>=8:continue
                angle=[.29 if role in ('Duke','Fern','Hazel') else -.27,pi-.53,pi+.53][view]
                target=V((0,0,2.42))
                cam.location=target+V((14*sin(angle),-14*cos(angle),2.65 if not view else 5.8))
                cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
                scene.render.filepath=str(folder/f'{view}-{i:02}.png')
                if "force" in sys.argv or not Path(scene.render.filepath).exists():b.ops.render.render(write_still=True)
