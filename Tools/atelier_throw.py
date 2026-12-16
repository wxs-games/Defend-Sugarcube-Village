"""Run with the original Scout.blend open, -- proof for contact sheets."""
from pathlib import Path
import json, sys
base=Path.cwd()
lib=(base/'Tools/atelier_scout_motion.py').read_text(encoding='utf8')
# Share the master's bind coordinates, lens, materials and Cycles settings.
exec(lib[:lib.index('review=[')])
out=base/'Docs/MiniatureGarden/Atelier/Scout-Ranger'
turns='turns' in sys.argv
idle='idle' in sys.argv
depth='depth' in sys.argv
cache=(base/'Library/Depth/Milo' if depth else Path('D:/GardenStride-DOUYIN/Milo'))/('Idle' if idle else 'Turns' if turns else 'Throw')
cache.mkdir(parents=True,exist_ok=True)
scene.render.resolution_x=scene.render.resolution_y=768
scene.render.fps=12 if idle else 60
scene.camera.data.ortho_scale=6.05
scene.cycles.samples=20
scene.cycles.denoiser="OPENIMAGEDENOISE"
scene.render.use_persistent_data=True
scene.render.simplify_subdivision_render=2
if depth:
    from math import tan,radians
    scene.camera.location=(0,-14,2.16+14*tan(radians(36)))
    scene.camera.rotation_euler=(V((0,0,2.16))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.resolution_x=scene.render.resolution_y=448
    scene.cycles.samples=9
    scene.render.simplify_subdivision_render=1
scene.frame_start=1;scene.frame_end=48 if idle else 60 if turns else 30
scene.render.filepath='//Throw/'
b.context.view_layer.update()
def project(p):
    v=scene.camera.matrix_world.inverted()@p
    return [.5+v.x/6.05,.5-v.y/6.05]
# Duplicate the bag's carved acorn geometry for the palm prop.
prop=[]
for ob in bag[8:]:
    obj=ob.copy();scene.collection.objects.link(obj)
    bind[obj]=(T(-.672,-.216,1.351)@Z(-.392)@Y(.328)).inverted()@bind[ob]
    prop.append(obj)
groups={'Hip':(legs[:1],(0,0,1.5)),'Coat':(vest[:5]+vest[20:25]+bag[:8]+scarf[:3],(0,0,1.57)),
    'Head':(head,(0,0,2.64)),'Satchel':(bag[8:],(-.62,-.23,1.601)),
    'Nut':(prop,(0,0,0))}
for j in range(2):
    s=2*j-1
    arm=vest[5+20*j:20+20*j]
    arm[8].hide_render=True
    side=legs[1+26*j:27+26*j]
    groups.update({'Silk'+str(j):(scarf[3+2*j:5+2*j],(-.501,.178,2.484)),
        'Upper'+str(j):(arm[:4],(s*.562,0,2.29)),'Fore'+str(j):(arm[4:9],(s*1.05,-.068,1.925)),
        'Palm'+str(j):(arm[9:],(s*.737,-.382,1.731)),
        'Cuff'+str(j):(side[2:4],(s*.289,0,1.503)),'Boot'+str(j):(side[4:],(s*.533,s*.096-.027,.674))})
arm=b.data.armatures.new('Redcap throwing rig')
rig=b.data.objects.new('Redcap | throw',arm)
scene.collection.objects.link(rig);b.context.view_layer.objects.active=rig
b.ops.object.mode_set(mode='EDIT')
root=arm.edit_bones.new('Stage');root.head=(0,0,0);root.tail=(0,.15,0)
for name,(_,ctr) in groups.items():
    bone=arm.edit_bones.new(name);bone.head=ctr;bone.tail=V(ctr)+V((0,.14,0));bone.parent=root
b.ops.object.mode_set(mode='OBJECT')
b.context.view_layer.update()
prev={}
for name,(objects,ctr) in groups.items():
    bone=arm.bones[name]
    for ob in objects:
        ob.parent=rig;ob.parent_type='BONE';ob.parent_bone=name
        ob.matrix_parent_inverse=(bone.matrix_local@T(0,bone.length,0)).inverted()
        ob.matrix_basis=bind[ob]
def key(name,m):
    bone=rig.pose.bones[name];rest=arm.bones[name].matrix_local
    loc,q,sc=(rest.inverted()@m@rest).decompose()
    if name in prev and q.dot(prev[name])<0:q.negate()
    prev[name]=q.copy()
    bone.rotation_mode='QUATERNION';bone.location=loc;bone.rotation_quaternion=q;bone.scale=sc
    for attr in ['rotation_quaternion','location','scale']:bone.keyframe_insert(data_path=attr)
def span(a,c,d,e):
    return T(d)@(c-a).rotation_difference(e-d).to_matrix().to_4x4()@T(-a)
yaw=Z(2.37)
for obj in skin:
    obj.matrix_world=yaw
    obj.shape_key_add(name='Basis')
for j,ob in enumerate(vest[15:19]):
    ob.shape_key_add(name='Grip')
    opened=ob.shape_key_add(name='Spread')
    for k,v in enumerate(opened.data):
        row,col=divmod(k,16)
        u=row/5;phi=tau*col/16
        radius=[.046,.05,.049,.045,.041,.012][row]
        v.co=((j-1.5)*(.074+.047*u)+radius*cos(phi),-.017-.047*(1-u)**2-radius*sin(phi),-.065-[.23,.283,.275,.21][j]*u)
    if idle:continue
    for t,val in [(1,0),(12,0),(14,1),(18,.89),(25,0),(30,0)]:
        opened.value=val;opened.keyframe_insert(data_path='value',frame=t)
        if turns and t<=14:
            for start in (30,45):opened.keyframe_insert(data_path='value',frame=start+t)
    if turns:
        for t,val in [(45,.98),(60,.98)]:
            opened.value=val;opened.keyframe_insert(data_path='value',frame=t)
soles=[]
def poseThrow(index):
    f=0 if idle else index if index<30 else (index-30)%15
    phase=tau*(index%24)/24 if idle else 0
    breath=.5-.5*cos(phase)
    sway=sin(phase)*breath
    # First bake the left-handed view of the same throwing arm. Both pivots
    # overlap preparation, rejoining the matching take before ball release.
    direction=(1 if index<45 else -1) if not idle and index>=30 else 0
    startAngle=2.37 if not turns or direction==1 else 4.175
    if idle:startAngle=2.37 if index<24 else 4.175
    delta=direction*(4.175-2.37)
    hips=smooth((f-2)/11)
    shoulders=smooth((f-1)/10)
    gaze=smooth(f/9)
    dip=sin(pi*min(1,f/13))*abs(direction)
    yaw=Z(startAngle+delta*hips)
    stance=[]
    first=-direction
    weight=direction*.118*sin(tau*min(1,f/13))

    def window(a,b,c,d):return smooth((f-a)/(b-a))*(1-smooth((f-c)/(d-c)))
    back=window(0,7,7,13)
    drive=window(6,13,14,25)
    follow=window(11,16,17,27)
    load=window(0,7,8,14)
    push=window(7,14,17,28)
    settle=window(17,22,22,30)
    # Hips stay over the support polygon; the chest and head follow later.
    shift=V((-.046-.117*load+.193*push-.032*settle+.092*sway,
             -.024+.102*back-.148*drive-.057*follow,
             -.156-.094*load+.099*drive-.063*follow-.039*settle+.052*breath))
    shift+=V((weight,0,-.063*dip))
    # Open the far shoulder for a visible cross-body release in the left view.
    across=drive if (turns and index<45) or (idle and index>=24) else 0
    shift.x+=.10*across
    hip=T(shift)@pivot((0,0,1.48),Z(.06*sway-.26*window(0,5,5,11)+.29*window(5,11,12,24)+.17*across))
    key('Hip',yaw@hip)
    chest=Z(delta*(shoulders-hips)-.56*back+.54*drive+.17*follow+.48*across)@X(.119-.18*back+.245*follow-.04*breath)@Y(.031-.09*back+.08*drive-.038*sway)
    body=yaw@T(shift)@pivot((0,0,1.57),chest)
    key('Coat',body)
    neck=body@pivot((0,0,2.64),chest.inverted()@Z((.19 if startAngle>3 else -.19)+.38*direction*gaze+delta*(gaze-hips)-.12*back+.09*drive+.11*sway)@X(-.16+.14*follow+.039*breath))
    key('Head',neck)
    key('Satchel',body@pivot((-.62,-.23,1.601),Y(.21*back-.26*follow-.075*sway)))
    for j,s in enumerate((-1,1)):
        k=str(j)
        key('Silk'+k,body@pivot((-.501,.178,2.484),Z(-.56+.28*back-.32*follow-.55*direction*dip+.19*sin(phase))@Y(.2*sin(tau*(f-j*2)/30)-.31*follow-.21*direction*dip+.18*breath-.11*sway)))
        side=legs[1+26*j:27+26*j]
        boot=pivot((s*.556,s*.096,.017),Z(-s*.12))@T(s*.056,-s*.299,0)
        # Swing each boot round its own arc. The supporting boot stays
        # fixed in world space while the other clears the floor.
        step=smooth((f-(1 if s==first else 7))/6)
        lift=.152*sin(pi*step)*abs(direction)
        heel=window(8,14,16,26)*.29 if s<0 else .065*load
        if direction:heel=heel*smooth((f-12)/1) if s<0 else 0
        # Rock about the ball of the boot, keeping the front tread in contact.
        boot=Z(delta*(step-hips))@T(0,0,lift)@boot@pivot((s*.556,s*.096-.375,.017),X(heel))

        sole=yaw@boot@V((s*.556,s*.096-.064-.21*heel/.29,.017))
        stance.extend(project(V((sole.x,sole.y,.017)))+[1-.82*lift/.152-.32*heel/.29])
        key('Boot'+k,yaw@boot)
        if f==0:soles.append(project(yaw@boot@V((s*.556,s*.096-.064-.21*heel/.29,.017))))
        h=V((s*.289,0,1.503));knee=V((s*.514,s*.07-.02,.935));ankle=V((s*.533,s*.096-.027,.674))
        h1=hip@h;a1=boot@ankle;axis=a1-h1;pole=V((s*.18,-1,0))
        bend=.76*sqrt(max(.001,.56**2-axis.length_squared*.25))
        mid=h1.lerp(a1,.621)+(pole-axis*axis.dot(pole)/axis.length_squared).normalized()*bend
        thigh=segment(h,knee,h1,mid);shin=segment(knee,ankle,mid,a1)
        key('Cuff'+k,yaw@thigh)
        for ob,lo,hi,z0,z1 in [(side[0],thigh,yaw.inverted()@body,1.15,1.405),(side[1],shin,thigh,.857,1.018)]:
            shape=ob.shape_key_add(name='stance %02d'%index,from_mix=False)
            for v,p in zip(shape.data,skin[ob]):v.co=Z(-2.37)@yaw@((lo@p).lerp(hi@p,smooth((p.z-z0)/(z1-z0))))
            for t,value in [(index,0),(index+1,1),(index+2,0)]:
                shape.value=value;shape.keyframe_insert(data_path='value',frame=t)
        sh=V((s*.562,0,2.29));el=V((s*1.05,-.068,1.925));wr=V((s*.737,-.382,1.731))
        a=body@sh
        if s<0:
            # The elbow leads the wrist. Release at sample 13, then follow through.
            def curve(keys):
                for (t,x),(u,y) in zip(keys,keys[1:]):
                    if f<=u:return V(x).lerp(V(y),smooth((f-t)/(u-t))).normalized()
            upper=curve([(0,(-.76,.18,-.62)),(7,(-.79,.58,.12)),(12,(-.36,-.84,.40)),(16,(-.16,-.98,-.08)),(23,(-.61,-.25,-.78)),(30,(-.76,.18,-.62))])
            fore=curve([(0,(-.21,-.86,.4)),(8,(-.36,.31,.87)),(10,(-.45,-.21,.88)),(13,(-.21,-.78,.61)),(17,(.18,-.95,-.36)),(22,(-.22,-.77,-.55)),(30,(-.21,-.86,.4))])
        else:
            upper=V((.51,-.35-.59*back+.99*drive,-.71+.2*drive)).normalized()
            fore=V((-.35,-.79+.68*drive,.21+.24*back-.72*drive)).normalized()
        if idle:
            upper=(X(.104*breath)@upper).normalized()
            fore=(X(-.126*breath)@fore).normalized()
        aimYaw=Z(delta*(shoulders-hips)+(.87 if s<0 else .36)*across)@yaw
        if s<0 and across:
            upper.z-=.19*across
            fore.z-=.13*across
            upper.normalize()
            fore.normalize()
        e=a+aimYaw.to_3x3()@upper*(el-sh).length
        w=e+aimYaw.to_3x3()@fore*(wr-el).length
        key('Upper'+k,span(sh,el,a,e))
        lower=span(el,wr,e,w)
        key('Fore'+k,lower)
        hand=lower
        if s<0:
            centre=V((-.643,-.428,1.706))
            aim=lower.to_3x3()@bind[vest[14]].to_3x3()@V((0,0,-1))
            swing=aim.rotation_difference(w-e)
            swing=Matrix.Identity(3).to_quaternion().slerp(swing,window(11,14,17,24))
            hand=pivot(lower@centre,swing.to_matrix().to_4x4())@lower
        key('Palm'+k,hand)
        if s<0:
            palm=lower@V((-.643,-.428,1.706))
            nut=palm+aimYaw.to_3x3()@V((-.12,-.114,.174))
            factor=.82 if f<13 else .0001 if f<26 else .82*smooth((f-26)/4)
            key('Nut',T(nut)@Z(.86)@Y(.35)@scale(factor,factor,factor))
    contacts.append(stance)
    return project(nut)
samples=[];contacts=[]
for f in range(scene.frame_end):
    scene.frame_set(f+1)
    samples.append(poseThrow(f))
for frame,label in [(1,'Ready'),(8,'Coil'),(14,'Release'),(18,'Follow through'),(27,'Reload')]:
    scene.timeline_markers.new(label,frame=frame)
if turns:
    scene.timeline_markers.new('Turn left',frame=31)
    scene.timeline_markers.new('Turn right',frame=46)
track={'contacts':contacts,'soles':soles,'foot':project(V((0,0,0))),'nut':samples,'release':13}
(cache/'track.json').write_text(json.dumps(track,indent=2))
scene.frame_set(1);b.context.view_layer.update()
print('Release',track['foot'],samples[13],flush=True)
if 'cpucheck' in sys.argv:
    scene.cycles.device='CPU'
    scene.cycles.denoiser='OPENIMAGEDENOISE'
    scene.cycles.samples=4
    scene.render.simplify_subdivision_render=1
if 'proof' not in sys.argv and 'cpucheck' not in sys.argv:
    b.context.preferences.filepaths.save_version=0
    b.ops.wm.save_as_mainfile(filepath=str(cache/'Milo.blend'),compress=True)
    scene.render.filepath=str(cache/'f')
    b.ops.render.render(animation=True)
else:
    scene.render.resolution_percentage=55
    for f in ((0,6,12,18,24,36) if idle else (0,7,12,13,17,23)):
        scene.frame_set(f+1)
        scene.render.filepath=str(cache/('cpu%d.png'%f if 'cpucheck' in sys.argv else f'p{f}.png'))
        b.ops.render.render(write_still=True)
