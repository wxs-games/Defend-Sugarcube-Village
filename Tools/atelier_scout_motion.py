"""Render the redcap patrol to transparent frames, using the approved Blender master.
blender -b --factory-startup --disable-autoexec Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend -P Tools/atelier_scout_motion.py
Pass -- check for selected poses only.
"""
import bpy as b
from pathlib import Path
from mathutils import Matrix,Vector as V
from math import sin,cos,pi,tau,exp,sqrt
import sys
scene=b.context.scene
dest=Path.cwd()/'Library'/'AtelierMotion'/'Scout'
dest.mkdir(parents=True,exist_ok=True)
def parts(i):
    return list(next(c for c in scene.collection.children if c.name.startswith(f'{i:02} /')).objects)
def T(*p):return Matrix.Translation(V(p[0] if len(p)==1 else p))
def rot(a,r):return Matrix.Rotation(r,4,a)
def X(a):return rot('X',a)
def Y(a):return rot('Y',a)
def Z(a):return rot('Z',a)
def pivot(p,r):return T(p)@r@T(-V(p))
def smooth(x):
    u=max(0.,min(1.,x))
    return u*u*(3-2*u)
def scale(x,y,z):return Matrix.Diagonal((x,y,z,1))
def segment(a,b,c,d):
    # Map a bind segment onto the animated endpoints, without scaling its girth.
    v=V(b)-V(a);w=V(d)-V(c)
    u=v.normalized()
    length=w.length/v.length-1
    stretch=Matrix.Identity(4)
    for i in range(3):
        for j in range(3):stretch[i][j]+=length*u[i]*u[j]
    return T(c)@v.rotation_difference(w).to_matrix().to_4x4()@stretch@T(-V(a))
def pt(m,p):return m@V(p)
head=parts(1)+parts(2)+parts(3)
legs,vest,scarf,bag=map(parts,[4,5,6,7])
assert len(legs)==53 and len(vest)==40 and bag[8].name=='Acorn'
assert legs[1].name=='Sun shorts' and vest[5].name=='Puffed linen'
bind={o:o.matrix_world.copy() for o in head+legs+vest+scarf+bag}
def move(objects,m):
    for o in objects:o.matrix_world=m@bind[o]
eyes=[o for o in parts(1) if o.name.startswith(('Iris inlay','Eye white')) or
      (o.type=='CURVE' and o.data.materials[0].name=='Ink')]
# The skin runs past both joints. Blend in bind space, so it cannot protrude
# through the cuff at peak flexion. Curve seams stay rigid on the rolled hems.
skin={ob:[v.co.copy() for v in ob.data.vertices] for ob in (legs[1],legs[2],legs[27],legs[28])}
def skin_leg(o,lo,hi,z0,z1,root):
    o.matrix_world=root
    for p,v in zip(skin[o],o.data.vertices):
        v.co=(lo@p).lerp(hi@p,smooth((p.z-z0)/(z1-z0)))
    o.data.update()
sys.path.insert(0,str(Path.cwd()/'Tools'))
import atelier_stride as path
if 'finger_bind' not in globals():
    finger_bind={o:[v.co.copy() for v in o.data.vertices] for o in vest[15:19]}

# The original mesh includes a fixed one-sided grin. Fit the moving lip line,
# mouth interior and a thin crescent of teeth to the actual cheek surface.
if 'cheeks' not in globals():
    from mathutils.bvhtree import BVHTree
    portrait=parts(1)
    skinface=next(ob for ob in portrait if ob.name.startswith('Peach /'))
    cheeks=BVHTree.FromPolygons([v.co for v in skinface.data.vertices],
                                 [p.vertices[:] for p in skinface.data.polygons])
    lips=[ob for ob in portrait if ob.name.startswith('Grin')]
    lipline=portrait[portrait.index(lips[-1])+1]
    assert len(lips)==2 and lipline.type=='CURVE'
    browparts=[ob for ob in portrait if ob.name.startswith('Straight brow')]

def expression(f,neck,greet,inspect):
    # The jaw opens on the greeting, eases shut, then settles to a soft smile.
    warm=path.interp(f,[(0,.17),(30,.098),(107,.09),(129,.32),(145,.78),
        (157,.86),(177,.63),(196,.29),(219,.10),(244,.32),(271,.12),(288,.17)])
    warm=warm*(1-.87*inspect)
    call=greet*(.90*exp(-((f-143)/4.9)**2)+.57*exp(-((f-153)/4.6)**2))
    width=.18+.089*warm-.023*call
    opening=.014+.032*warm+.127*call
    def line(x):return 2.748+.011*warm+.042*call+(.023+.047*warm)*x*x
    def surface(x,z,d):
        p=cheeks.ray_cast(V((x,-1.6,z)),V((0,1,0)))[0]
        return (x,p.y-d,z)
    for i,o in enumerate(lips):
        o.hide_render=i==1 and opening<.061
        if o.hide_render:continue
        for k,v in enumerate(o.data.vertices):
            u,row=divmod(k,7)
            x=(u/16-1)*(.78 if i else 1)
            z=line(x)
            if i:
                z-=.011+min(.04,(opening-.047)*.41)*(1-(x/.78)**2)*row/6
            else:z-=opening*(1-x*x)*row/6
            v.co=surface(width*x,z,.018 if i else .011)
        o.data.update()
    for bp,u in zip(lipline.data.splines[0].bezier_points,(-1,-.60,0,.60,1)):
        bp.co=surface(width*u,line(u),.015)
    lipline.data.bevel_depth=.013
    lift=.027*warm+.031*call
    move(browparts,neck@T(0,-.46*lift,lift))

# Sample a closed timeline. The head damps the impact, while the loose ends
# of the silk respond to the last few frames of the turn.
def posture(f):
    f%=path.frames
    a,w=path.gait(f)
    transfer=sin(a+.21)+.083*sin(3*a-.48)
    shift=.153*w*transfer+path.interp(f,[(0,-.112),(7,-.141),(15,.072),(29,0),(106,0),
        (119,.094),(135,-.118),(145,-.069),(154,-.084),(165,.163),(180,0),
        (250,0),(271,.093),(283,-.041),(288,-.112)])
    # Compress briefly after heel strike. The longer recovery is almost flat at the top.
    phase=(a/pi)%1
    pulse=path.interp(phase*288,[(0,-.094),(47,-.153),(112,-.075),(187,.004),(231,-.018),(288,-.094)])
    rebound=path.interp(f,[(0,-.048),(8,-.073),(16,.017),(33,0),(115,0),(130,-.041),
        (141,.025),(149,-.008),(157,.018),(166,-.058),(182,.013),(192,0),(253,0),
        (271,-.051),(279,.018),(288,-.048)])
    fore=.032*w*sin(2*a+.42)+path.interp(f,[(0,.018),(14,-.087),(32,-.03),(99,-.03),
        (127,.035),(145,-.016),(158,.024),(173,-.081),(200,-.038),(252,-.025),(270,.033),(288,.018)])
    return V((shift,fore,pulse*w+rebound-.042))
def softened(f):
    return sum((posture(f+k)*c for k,c in ((-2,1),(-1,4),(0,6),(1,4),(2,1))),V((0,0,0)))/16

def pose(f,quiet=False):
    t,power=path.gait(f)
    x,y=path.centre(f)
    yaw=path.heading(f)
    root=Z(yaw)
    pos=softened(f)
    stride=cos(t-.12)
    lean=path.interp(f,[(0,.046),(14,.156),(28,.128),(84,.114),(112,.061),(129,-.041),
        (140,.01),(148,.054),(159,-.022),(177,.119),(194,.05),(250,.018),(266,-.064),
        (280,.007),(288,.046)])
    hip=T(pos)@pivot((0,0,1.48),Z(-.14*stride*power)@Y(-pos.x*.42))
    move(legs[:1],root@hip)
    lead=path.heading(f+3)-yaw
    greet=path.ease((f-128)/14)*(1-path.ease((f-153)/15))
    nod=exp(-((f-149)/4.3)**2)-.44*exp(-((f-141)/4.9)**2)
    # Match the walking take on both sides of the quiet insert, including the
    # planted boots. The scout checks the path instead of waving at an empty lot.
    inspect=greet if quiet else 0
    nod*=1-inspect
    if quiet:greet=0
    chest=Z(.136*power*cos(t-.39)+.56*lead+.14*greet)@X(lean+.023*power*sin(2*t-1.32))@Y(-.31*pos.x-.25*lead)
    chestpos=pos*.76+softened(f-2)*.24
    body=root@T(chestpos)@pivot((0,0,1.57),chest)
    # Head leads the turn, then holds a fixed gaze as the feet catch up.
    focus=path.interp(f,[(0,.89),(11,2.02),(25,2.77),(42,2.70),(55,2.43),(74,2.59),
        (89,2.91),(100,2.82),(109,2.34),(122,1.63),(135,1.17),(154,1.22),
        (162,1.29),(178,-.30),(194,-.21),(211,-.37),(222,-.76),(234,-.70),
        (248,-.26),(267,.044),(275,.14),(288,.89)])
    glance=path.interp(f,[(0,-.075),(18,.076),(45,.032),(69,-.095),(96,-.03),(114,-.063),
        (130,.044),(158,.022),(175,.086),(207,-.044),(225,-.097),(253,.032),(274,-.065),(288,-.075)])
    # Keep part of the shoulder motion out of the head, particularly the heel strike.
    damp=(softened(f-2)-pos)*.45
    damp.z-=.34*power*(pos.z+.099)
    focus-=inspect*.44+.098*greet
    glance-=.112*greet
    glance+=inspect*(.11+.064*cos((f-146)*.25))
    tilt=.035*sin(t-.75)*power+.091*greet+.046*lead-.06*inspect
    neck=root@T(chestpos+damp)@pivot((0,0,1.57),chest)@pivot((0,0,2.64),
        chest.inverted()@Z(focus-yaw)@X(glance+.18*nod+.019*power*cos(2*t-1.4))@Y(tilt))
    move(head,neck)
    expression(f,neck,greet,inspect)
    blink=sum(exp(-((f-k)/1.18)**2) for k in (11,115,149,169,242))
    move(eyes,neck@pivot((0,-.81,3.093),scale(1,1,1-.94*blink)))
    move(vest[:5]+vest[20:25]+bag[:8]+scarf[:3],body)
    swing=path.gait(f-3)[0]
    move(bag[8:],body@T(-.054,.037,.019+.32*(softened(f-3).z-pos.z))@pivot((-.62,-.23,1.601),
            X(-.241*sin(swing-.48)*power-.15*lead)@Y(.071*cos(2*swing-.83)*power)))
    for j in range(2):
        lag=f-4-2*j
        p,u=path.gait(lag)
        flap=.13*sin(2*p-.6*j-1.19)*u+.071*sin(tau*f/48-j)-.18*(1-u)
        move(scarf[3+2*j:5+2*j],body@pivot((-.501,.178,2.484),
            Z(-.46-.44*u+.39*(path.heading(lag)-yaw))@Y(flap)))
    for j,s in enumerate((-1,1)):
        side=legs[1+26*j:27+26*j]
        fx,fy,angle,h,roll=path.foot(f,s)
        shoe=V((.556*s,.096*s,.017))
        shift=V((fx-x,fy-y,(fy-y)*path.rise+h))
        # Independent heel/toe pivots leave the support point fixed.
        sole=T(shift)@Z(angle)@pivot((0,-.48 if roll>=0 else .26,0),X(roll))
        boot=sole@Z(-s*.305+.095)@T(-shoe)
        ankle=V((s*.533,s*.096-.027,.674))
        knee=V((s*.514,s*.07-.02,.935))
        hip0=V((s*.289,0,1.503))
        hip1=pt(hip,hip0)
        ankle1=pt(root.inverted()@boot,ankle)
        axis=ankle1-hip1
        pole=V((s*.14,-1,0))
        forward=(pole-axis*axis.dot(pole)/axis.length_squared).normalized()
        # Smooth extension through the nearly straight supporting leg.
        delta=.493**2-(axis.length*.5)**2
        bend=.72*sqrt(.003+.5*(delta+sqrt(delta*delta+.0018)))
        knee1=hip1.lerp(ankle1,.621)+forward*bend
        thigh=segment(hip0,knee,hip1,knee1)
        shin=segment(knee,ankle,knee1,ankle1)
        move(side[2:4],root@thigh)
        skin_leg(side[0],thigh,root.inverted()@body,1.15,1.405,root)
        skin_leg(side[1],shin,thigh,.857,1.018,root)
        move(side[4:],boot)
        arm=vest[5+20*j:20+20*j]
        shoulder=V((s*.562,0,2.29))
        elbow=V((s*1.05,-.068,1.925))
        wrist=V((s*.737,-.382,1.731))
        # Keep the near hand on the leather strap as the elbow absorbs each
        # step. To wave, release the strap and reach out past the cheek.
        hello=greet if s<0 else 0
        late=s*cos(t-.67)*power
        turn=(yaw-path.heading(f-4))
        reach=s*cos(t-.31)*power
        pitch=.67*reach-.046+s*.22*turn
        abduction=.49+.093*late-(.13 if s<0 else .026)
        if s<0:
            pitch=-.44+.123*reach-.09*turn
            abduction=.43+.048*late
        upper=body@pivot(shoulder,X(pitch*(1-hello)-1.655*hello)@Y(s*(abduction*(1-hello)+.88*hello)))
        e=pt(upper,elbow)
        wave=sin((f-138)*.493)*(.83+.17*cos((f-139)*.25))
        fore=V((-.045*s,-.266+.219*late,-.295-.121*late))
        if s<0:
            grip=V((-.465,-.581,1.974+.016*late))
            reach=V((-.28+.12*wave,-1.36+.075*wave,2.80+.045*wave))
            w=pt(body,grip.lerp(reach,hello)+V((-.105,-.144,.042))*sin(pi*hello))
        else:
            w=e+pt(body.to_3x3(),fore.normalized()*.478)
        # Blender object transforms cannot store a sheared segment. Use a
        # rigid forearm and solve its hand position from the elbow instead.
        forearm=T(e)@(wrist-elbow).rotation_difference(w-e).to_matrix().to_4x4()@T(-elbow)
        w=pt(forearm,wrist)
        move(arm[:4],upper)
        move(arm[4:9],forearm)
        arm[8].hide_render=True
        palm=path.ease((f-132)/10)*(1-path.ease((f-152)/12)) if s<0 and not quiet else 0.
        rot=Z(-s*.56)@X(-.32+.45*late)
        if s<0:
            rot=Z(.57*(1-palm)-.86*palm)@Y(palm*(-.23+.54*wave))@X(-1.53*(1-palm)-2.9*palm)@Y(-.552*palm)
        move(arm[9:],T(w)@body.to_3x3().to_4x4()@rot@T(-wrist))
        if s<0:
            for digit,ob in enumerate(arm[10:14]):
                for k,(pt0,v) in enumerate(zip(finger_bind[ob],ob.data.vertices)):
                    row,col=divmod(k,16)
                    ext=[.23,.283,.275,.21][digit]
                    u=row/5.
                    radius=[.046,.05,.049,.045,.041,.012][row]
                    phi=tau*col/16
                    straight=V(((digit-1.5)*(.074+.037*u)+radius*cos(phi),
                              -.017-.047*(1-u)**2-radius*sin(phi),-.065-ext*u))
                    v.co=pt0.lerp(straight,palm)
                ob.data.update()
    b.context.view_layer.update()

scene.render.film_transparent=True
scene.render.resolution_percentage=100
scene.render.resolution_x=448
scene.render.resolution_y=512
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGBA'
scene.render.image_settings.color_depth='8'
scene.render.image_settings.compression=9
scene.render.use_persistent_data=True
scene.render.use_simplify=True
scene.render.simplify_subdivision_render=1
scene.cycles.use_animated_seed=False
scene.cycles.samples=9
scene.cycles.max_bounces=3
scene.cycles.adaptive_threshold=.062
scene.cycles.use_denoising=True
prefs=b.context.preferences.addons['cycles'].preferences
prefs.compute_device_type='OPTIX'
prefs.get_devices()
for d in prefs.devices:d.use=d.type=='OPTIX'
if any(d.use for d in prefs.devices):
    scene.cycles.device='GPU'
    scene.cycles.denoiser='OPTIX'
else:scene.cycles.device='CPU'
scene.camera.location=(0,-14,8.43)
scene.camera.rotation_euler=(V((0,0,2.16))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.ortho_scale=5.80
floor=b.data.objects['Seamless sweep']
floor.hide_render=True
floor.rotation_euler.z=0
print('Patrol',scene.cycles.device,dest,flush=True)
review=[0,10,16,31,56,87,116,130,138,143,149,155,162,177,196,207,213,228,245,261,280]
if 'quiet' not in sys.argv:
    for i in review+([] if 'check' in sys.argv else [n for n in range(path.frames) if n not in review]):
        pose(i)
        scene.render.filepath=str(dest/f'{i:03d}.png')
        b.ops.render.render(write_still=True)
if 'check' not in sys.argv:
    for i in range(128,168):
        pose(i,quiet=True)
        scene.render.filepath=str(dest/f'quiet{i:03d}.png')
        b.ops.render.render(write_still=True)
