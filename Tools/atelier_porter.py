"""Blender -b --factory-startup -P Tools/atelier_porter.py -- [render]"""
import runpy,sys
from pathlib import Path
from math import sin,cos,pi,tau,sqrt
import bpy as b
from mathutils import Matrix as M,Vector as V
# Reuse the village material palette, modelling helpers and lighting rig only.
v=runpy.run_path('Tools/atelier_villagers.py',run_name='atelier_cast')
scene=v['scene']; camera=v['camera']; cam=v['cam']
for o in list(scene.objects):
    if o.type not in ('LIGHT','CAMERA'): b.data.objects.remove(o,do_unlink=True)
for c in list(b.data.collections):
    if not c.objects: b.data.collections.remove(c)
b.ops.outliner.orphans_purge(do_recursive=True)
# Recreate materials after orphan removal.
mat,ell,box,curve,group=[v[n] for n in ('mat','ell','box','curve','group')]
cream,navy,blue,orange,yellow,leather,ink,skin,pink,hair,honey,white,green,edge,wood,rope=[mat(n,c) for n,c in zip('Linen Indigo Denim Marmalade Sunshine Leather Espresso Peach Rose Walnut Honey Milk Mint Pine Cedar Twine'.split(),'fff1bf 203653 30749c e96019 ffa819 98461f 311b22 ffb787 f28261 65281e a24922 fffff1 58b694 19645d c1793d f1ba67'.split())]
out=Path.cwd()/'Docs/MiniatureGarden/Atelier/Porter';out.mkdir(parents=True,exist_ok=True)
raw=Path.cwd()/'Library/AtelierMotion/Porter';raw.mkdir(parents=True,exist_ok=True)
parts={}
def part(name,p):
    group(name);parts[name]=V(p)
def rod(m,a,d,r):
    vec=V(d)-V(a);o=ell(m,(V(a)+V(d))/2,(r,r,vec.length*.5+r*.55));o.rotation_euler=vec.to_track_quat('Z','Y').to_euler()
def ring(m,p,x,y,r):
    curve(m,r,[(p[0]+x*sin(i*tau/32),p[1]+y*cos(i*tau/32),p[2]) for i in range(32)],loop=True)
part('Chest',(0,0,1.04))
ell(blue,(0,0,1.43),(.62,.47,.66));ell(cream,(0,0,1.85),(.6,.416,.47))
ring(leather,(0,0,1.29),.587,.446,.067)
for s in (-1,1):
    curve(navy,.095,[(s*.41,.28,1.42),(s*.42,0,2.21),(s*.37,-.34,2.04),(s*.37,-.44,1.52)])
    box(yellow,(s*.37,-.422,1.91),(.095,.035,.105),.034)
    box(leather,(s*.572,.03,1.21),(.123,.196,.17),.06);box(wood,(s*.59,.03,1.29),(.127,.21,.08),.04)
    ell(yellow,(s*.722,.03,1.26),(.02,.041,.041))
ring(orange,(0,0,2.106),.51,.406,.124)
part('Head',(0,0,2.17))
ell(hair,(0,.12,3.06),(1.04,.88,.94));ell(skin,(0,-.08,2.965),(.981,.856,.887))
for s in (-1,1):
    ell(skin,(s*.961,-.055,2.825),(.212,.145,.235));ell(pink,(s*1.012,-.183,2.83),(.106,.038,.121))
    ell(hair,(s*.882,-.326,3.155),(.156,.234,.321),(0,-s*.23,0))
    ell(pink,(s*.584,-.738,2.805),(.16,.044,.078),(0,0,s*.57))
    for j in range(3): ell(leather,(s*(.495+.071*j),-.798+j*.042,2.82+.026*(j%2)),(.021,.018,.021))
    curve(hair,.044,[(s*.223,-.866,3.279,.66),(s*.383,-.846,3.338),(s*.55,-.75,3.31,.45)])
    for j in range(3):ell(honey if j==1 else hair,(s*(.21+.24*j),-.756+j*.082,3.481),(.233,.142,.181),(0,s*.51,0))
ell(skin,(0,-.936,2.84),(.092,.056,.063));curve(ink,.023,[(-.155,-.869,2.691,.55),(0,-.874,2.641),(.148,-.869,2.697,.55)])
# Ribbed bottle-cap hard hat, enamel two-hole button and webbing.
ell(yellow,(0,.026,3.664),(1.122,.982,.754));ell(orange,(0,-.125,3.516),(1.205,1.122,.116));ring(yellow,(0,-.122,3.55),1.157,1.084,.055)
for i in range(32):
    a=tau*i/32;ell(orange,(1.081*sin(a),.026+.953*cos(a),3.731),(.053,.055,.16))
for z,m,r in [(3.847,edge,.276),(3.847,green,.234)]:ell(m,(0,-.982 if m==edge else -1.025,z),(r,.061,r))
for s in (-1,1):ell(navy,(s*.089,-1.086,3.847),(.042,.018,.042))
curve(cream,.023,[(-.09,-1.1,3.847),(0,-1.12,3.856),(.09,-1.1,3.847)])
ell(orange,(0,.03,4.413),(.18,.164,.065))
part('Eyes',(0,-.862,3.02))
for s in (-1,1):
    ell(ink,(s*.367,-.864,3.021),(.109,.052,.161));ell(white,(s*.367-.026,-.915,3.086),(.035,.016,.039))
part('Parcel',(0,-.949,1.5))
box(wood,(0,-.96,1.512),(.676,.414,.428),.062)
for i in range(3):box(rope,(0,-1.377,1.247+i*.268),(.66,.023,.123),.021)
for s in (-1,1):
    box(leather,(s*.57,-1.405,1.51),(.068,.035,.433),.018)
    for z in [1.2,1.822]:ell(yellow,(s*.57,-1.452,z),(.033,.015,.033))
    box(edge,(s*.303,-.96,1.51),(.051,.467,.45),.021)
box(cream,(0,-1.44,1.512),(.193,.017,.163),.025)
for s in (-1,1):ell(green,(s*.064,-1.465,1.543),(.047,.014,.086),(0,s*.8,0))
curve(edge,.013,[(0,-1.47,1.404),(0,-1.47,1.527)])
for s in (-1,1):
    a=str(s);hip=(s*.31,0,1.06);knee=(s*.31,-.175,.666);ankle=(s*.31,0,.27)
    part('Thigh'+a,hip);rod(navy,hip,knee,.232)
    part('Shin'+a,knee);rod(blue,knee,ankle,.204);ell(blue,knee,(.208,.2,.189))
    part('Shoe'+a,ankle);box(ink,(s*.31,-.092,.091),(.25,.37,.086),.078);box(leather,(s*.31,-.099,.211),(.247,.358,.146),.138);ring(wood,(s*.31,0,.37),.209,.218,.048)
    for y in (-.252,-.144):box(rope,(s*.31,y,.35),(.153,.026,.026),.019)
    shoulder=(s*.51,0,1.962);elbow=(s*.84,-.369,1.421);hand=(s*.705,-.953,1.285)
    part('Sleeve'+a,shoulder);rod(cream,shoulder,elbow,.217);ell(orange,elbow,(.199,.192,.185))
    part('Arm'+a,elbow);rod(skin,elbow,hand,.152);ell(edge,(s*.741,-.797,1.326),(.187,.104,.183))
    part('Grip'+a,hand);ell(green,hand,(.164,.191,.171));ell(green,(s*.738,-1.016,1.437),(.083,.113,.139),(.33,0,0))
    for k in range(4):ell(green,(s*.639,-.811-.094*k,1.102),(.184,.057,.076))
# Rigid bone bindings keep hard props and boot soles intact. Two-link leg solve.
arm=b.data.armatures.new('Porter skeleton');rig=b.data.objects.new('Porter | carry',arm);scene.collection.objects.link(rig);b.context.view_layer.objects.active=rig;rig.select_set(True)
b.ops.object.mode_set(mode='EDIT');root=arm.edit_bones.new('Root');root.head=(0,0,0);root.tail=(0,0,.25)
for n,p in parts.items():
    bone=arm.edit_bones.new(n);bone.head=p;bone.tail=p+V((0,0,.24));bone.parent=root
b.ops.object.mode_set(mode='OBJECT');b.context.view_layer.update()
for n,p in parts.items():
    for ob in b.data.collections[n].objects:
        ob.parent=rig;ob.parent_type='BONE';ob.parent_bone=n
        ob.matrix_parent_inverse=(arm.bones[n].matrix_local@M.Translation((0,.24,0))).inverted()
def pose(n,q,rot=M.Identity(4)):
    pb=rig.pose.bones[n];base=arm.bones[n].matrix_local
    pb.matrix_basis=base.inverted()@M.Translation(q)@rot@M.Translation(-parts[n])@base
    for key in ('location','rotation_quaternion','scale'):pb.keyframe_insert(data_path=key)
def R(a,axis):return M.Rotation(a,4,axis)
def swing(n,m,a,d):
    old=parts[m]-parts[n];vec=d-a
    pose(n,a,old.rotation_difference(vec).to_matrix().to_4x4()@M.Scale(vec.length/old.length,4,old.normalized()))
scene.frame_start=1;scene.frame_end=72;scene.render.fps=30
for i in range(73):
    scene.frame_set(i+1);t=i/36;a=t*tau;shift=V((.064*sin(a),.015*cos(2*a),-.048*cos(2*a)-.016))
    pose('Chest',parts['Chest']+shift,R(.052*cos(a),'Z'))
    head=parts['Head']+shift+V((0,-.018,.012*sin(2*a)))
    turn=R(.17*sin(a*.5)+.055*sin(a),'Z')@R(.034*sin(2*a-.46),'X')
    pose('Head',head,turn);blink=1-.965*max(0,1-abs(i-24)/2)
    pose('Eyes',head+turn.to_3x3()@(parts['Eyes']-parts['Head']),turn@M.Scale(blink,4,(0,0,1)))
    load=shift+V((-.025*sin(a),0,-.024*sin(2*a-.23)))
    pose('Parcel',parts['Parcel']+load)
    for s in (-1,1):
        k=str(s);phase=(t+(0 if s==1 else .5))%1;u=max(0,phase*2-1)
        y=-.324+1.296*phase-1.296*(u*u*(3-2*u));lift=.18*sin(pi*u)**2
        foot=parts['Shoe'+k]+V((0,y,lift));hip=parts['Thigh'+k]+shift
        d=foot-hip;normal=V((0,d.z,-d.y)).normalized();knee=(foot+hip)*.5+normal*sqrt(max(.003,.445**2-d.length_squared*.25))
        swing('Thigh'+k,'Shin'+k,hip,knee);swing('Shin'+k,'Shoe'+k,knee,foot);pose('Shoe'+k,foot,R(.21*sin(tau*u)*sin(pi*u),'X'))
        shoulder=parts['Sleeve'+k]+shift;elbow=parts['Arm'+k]+shift+V((.018*s*sin(2*a),0,0));hand=parts['Grip'+k]+load
        swing('Sleeve'+k,'Arm'+k,shoulder,elbow);swing('Arm'+k,'Grip'+k,elbow,hand);pose('Grip'+k,hand)
scene.frame_set(1);camera.location=(-9,-12,5.7);v['aim'](camera,(0,-.33,2.19));cam.ortho_scale=5.36
scene.render.resolution_x=512;scene.render.resolution_y=576;scene.render.film_transparent=True;scene.render.image_settings.color_mode='RGBA';scene.cycles.samples=12
scene.render.filepath=str(raw/'');scene.render.filepath+='/';b.ops.wm.save_as_mainfile(filepath=str(out/'Porter.blend'),compress=True)
if 'render' in sys.argv:b.ops.render.render(animation=True)
else:
    scene.frame_set(10);scene.render.filepath=str(raw/'check.png');b.ops.render.render(write_still=True)
