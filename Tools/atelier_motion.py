# blender -b --factory-startup -t 8 -P Tools/atelier_motion.py -- [garden] [movie]
"""Independent off-line action previews. Units are those of atelier_villagers.py."""
import runpy, random, sys
from pathlib import Path
cast=runpy.run_path(str(Path(__file__).with_name('atelier_villagers.py')),run_name='atelier_cast')
globals().update({k:v for k,v in cast.items() if not k.startswith('_')})
from mathutils import Quaternion
from math import radians
rng=random.Random(55)
movie='movie' in sys.argv
folder=base/'Library'/'AtelierMotion'/role/('take' if movie else 'study')
folder.mkdir(parents=True,exist_ok=True)
def T(*p):return Matrix.Translation(V(p[0] if len(p)==1 else p))
def R(axis,a):return Matrix.Rotation(a,4,axis)
def X(a):return R('X',a)
def Y(a):return R('Y',a)
def Z(a):return R('Z',a)
def S(x,y=None,z=None):return Matrix.Diagonal((x,x if y is None else y,x if z is None else z,1))
def pivot(p,r):return T(p)@r@T(-V(p))
def axis_matrix(a,bp,ref=(0,0,1)):
    u=(V(bp)-V(a)).normalized();v=V(ref).cross(u).normalized()
    return Matrix((u,v,u.cross(v))).transposed().to_4x4()
def lerp(a,c,u):return a+(c-a)*u
def unit(x):return min(1,max(0,x))
def ease(x):
    x=unit(x);return x*x*(3-2*x)
def window(t,l,r):return ease((t-l)/(r-l))
def pulse(t,c,w):return exp(-((t-c)/w)**2)
def emission(name,h,power):
    m=mat(name,h)
    bs=m.node_tree.nodes['Principled BSDF']
    bs.inputs['Emission Color'].default_value=col(h);bs.inputs['Emission Strength'].default_value=power
    return m
def C(i):return next(c for c in b.data.collections if c.name.startswith('%02d /'%i))
def objs(i):return list(C(i).objects)
def store_pose(obs):return [(o,o.matrix_basis.copy()) for o in obs]
def move(obs,m):
    for o,bind in obs:o.matrix_world=m@bind
def section(n):
    group(n);return obj.__globals__['layer']
def rod(m,r,p,q):
    return curve(m,r,[p,q])
def qc(m,p):return m@V(p)
# Face parts and attached props share rigid transforms. Eyelids move independently.
eyes=[];face_parts=[];silk=[];locks=[]
for o,bind in store_pose(objs(1)+objs(2)):
    material=o.data.materials[0]
    if o.name.startswith(('Kerchief tail','Silk tie')):silk.append((o,bind))
    elif o.name.startswith('Temple sweep'):locks.append((o,bind))
    elif o in list(C(1).objects) and material in (iris,white,ink) and not o.name.startswith('Grin'):
        eyes.append((o,bind))
    else:face_parts.append((o,bind))
gear=store_pose(objs(7))
# The garment, straps, belt, trousers and legs are skinned to a shared spine.
section('08 / Motion bones')
arm=b.data.armatures.new('Artisan skeleton')
rig=b.data.objects.new('Artisan rig',arm)
C(8).objects.link(rig);b.context.view_layer.objects.active=rig
b.ops.object.mode_set(mode='EDIT')
for name,z0,z1 in [('Ground',0,.62),('Pelvis',.62,1.52),('Ribcage',1.52,2.45),('Neck',2.45,3.28)]:
    bone=arm.edit_bones.new(name);bone.head=(0,0,z0);bone.tail=(0,0,z1)
for side in ('L','R'):
    for j in range(2):
        bone=arm.edit_bones.new(side+str(j));bone.head=(0,0,j+1);bone.tail=(0,0,j+2)
b.ops.object.mode_set(mode='OBJECT')
bones={bone.name:bone.matrix_local.copy() for bone in arm.bones}
def pose(name,m):rig.pose.bones[name].matrix=m@bones[name]
# Freeze bevel and subdivision before binding. The master files remain unchanged.
deps=b.context.evaluated_depsgraph_get()
for idx in [3,4,5]:
    for src in objs(idx):
        ev=src.evaluated_get(deps)
        data=b.data.meshes.new_from_object(ev)
        data.transform(src.matrix_world)
        ob=b.data.objects.new('Bound '+src.name,data)
        C(idx).objects.link(ob);src.hide_render=True
        pair=['Ground','Pelvis'] if idx==3 else ['Pelvis','Ribcage']
        weights=[ob.vertex_groups.new(name=k) for k in pair]
        bins={}
        for v in data.vertices:
            u=window(v.co.z,.61,1.32) if idx==3 else window(v.co.z,1.47 if smith else 1.26,2.48 if smith else 2.16)
            bins.setdefault(round(48*u),[]).append(v.index)
        for k,ids in bins.items():
            if k<48:weights[0].add(ids,1-k/48,'REPLACE')
            if k>0:weights[1].add(ids,k/48,'REPLACE')
        mod=ob.modifiers.new('Skin','ARMATURE');mod.object=rig;mod.use_deform_preserve_volume=True
for o in objs(6):o.hide_render=True
# Loft the sleeves along the solved arm chains. Shoulders and cuffs overlap the joints.
section('10 / Sleeves and hands')
def segment(m,spec,name):
    return loft(name,m,[(z,r,r) for z,r in spec],n=24,sub=1)
arms={}
for side in [-1,1]:
    k=1.22 if smith else 1
    upper=segment(ivory,[(0,.10),(.045,.17),(.2,.223),(.49,.22),(.68,.19),(.76,.22),(.81,.174),(.87,.19),(.975,.161),(1.106,.119)],'Shirt sleeve')
    fore=segment(skin,[(0,.131),(.15,.174),(.38,.17),(.71,.122),(.98,.112),(1,.088)],'Forearm')
    cuff=segment(fold,[(.71,.18),(.74,.218),(.83,.22),(.85,.214),(.89,.226),(.986,.223),(1.032,.199),(1.078,.155)],'Roll')
    strip=segment(ivory,[(.79,.214),(.81,.228),(.84,.228),(.86,.216)],'Sleeve edge')
    wrist=segment(boot,[(.63,.13),(.648,.153),(.838,.149),(.879,.129)],'Wrist guard')
    buckle=segment(gold,[(.695,.148),(.705,.155),(.745,.155),(.755,.148)],'Wrist trim')
    shoulder_cap=ell(ivory,(0,0,0),(.201*k,.208*k,.207*k))
    elbow_cap=ell(skin,(0,0,0),(.154*k,.154*k,.154*k))
    arms[side]=(upper,cuff,strip,fore,wrist,buckle,shoulder_cap,elbow_cap)
def linepose(p,q,radius):
    d=q-p
    return T(p)@d.to_track_quat('Z','Y').to_matrix().to_4x4()@S(radius,radius,d.length)
def solve(side,torso,wrist,pole):
    sh=torso@V((side*(.717 if smith else .539),0,2.474 if smith else 2.15))
    d=wrist-sh;L=d.length;f=d.normalized()
    pv=V(pole);pv=(pv-f*pv.dot(f)).normalized()
    length=.704 if smith else .593
    # Soft extension keeps the elbow from snapping through full extension.
    h2=length**2-(L*.5)**2
    h=sqrt(.5*(sqrt(h2*h2+.003)+h2)+.004)
    el=(sh+wrist)*.5+pv*h
    k=1.24 if smith else 1
    A=linepose(sh,el,k);B=linepose(el,wrist,k)
    a,c,d,f,w,t,cap1,cap2=arms[side]
    for ob in (a,c,d):ob.matrix_world=A
    for ob in (f,w,t):ob.matrix_world=B
    cap1.location=sh;cap2.location=el
    prefix='L' if side<0 else 'R'
    pose(prefix+'0',A@T(0,0,-1));pose(prefix+'1',B@T(0,0,-2))
# Power grip around the handle's local X axis.
def grip(s):
    start=len(C(10).objects)
    leather=tan if smith else skin
    ell(leather,(0,.042,.032),(.165,.126,.153))
    for j in range(4):
        x=(j-1.5)*.073*s
        sweep('Finger',leather,[(x,.011,.115,.046),(x,-.076,.116,.049),(x,-.124,.047,.046),
            (x,-.121,-.036,.046),(x,-.06,-.073,.039),(x,-.022,-.071,.022)],axis=(1,0,0))
    sweep('Thumb',leather,[(-.122*s,.041,.056,.071),(-.159*s,-.042,.069,.074),(-.127*s,-.12,.036,.056),(-.064*s,-.15,.02,.027)],axis=(1,0,0))
    return store_pose(list(C(10).objects)[start:])
fists={s:grip(s) for s in [-1,1]}
def hand(s,m,chest,pole):
    move(fists[s],m@S(1.23 if smith else 1))
    solve(s,chest,m@V((0,.101,.03)),pole)
section('11 / Workbench')
if smith:
    # Heavy iron anvil, oak block, hammered straps and a heated blank.
    centre=(.488,-1.788,0)
    ax,ay,_=centre
    def bench(o):o.matrix_world=T(centre)@o.matrix_basis
    bench(loft('End grain',wood,[(.004,.649,.503),(.03,.654,.502),(.704,.63,.487),(.73,.604,.478)],n=18))
    for i in range(16):
        a=i*tau/16
        bench(curve(boot,.009,[(.651*sin(a),-.503*cos(a),.014,.4),(.641*sin(a+.025),-.498*cos(a+.025),.431,1),(.624*sin(a),-.488*cos(a),.715,.1)]))
    for z in [.109,.606]:
        bench(loft('Band',metal,[(z-.063,.642,.493),(z-.059,.671,.524),(z+.058,.669,.526),(z+.062,.632,.482)]))
        for i in range(12):
            a=i*tau/12
            bench(ell(gold,(.67*sin(a),-.52*cos(a),z),(.026,.025,.025)))
    bench(box(metal,(0,0,.79),(.595,.423,.082),.05))
    bench(loft('Anvil waist',metal,[(.817,.558,.373),(.881,.568,.365),(.929,.405,.305),(1.086,.334,.24),(1.215,.509,.324),(1.252,.659,.356)]))
    bench(box(metal,(0,0,1.299),(.722,.358,.115),.044))
    bench(box(steel,(0,0,1.403),(.726,.365,.04),.025))
    bench(sweep('Horn',metal,[(.578,0,1.27,.143,.248),(.802,0,1.277,.148,.229),(1.042,0,1.344,.081,.11),(1.319,0,1.404,.019,.016)]))
    hot=emission('Orange heat','ff5609',1.9);core=emission('Strike','ffb323',3)
    box(hot,(.318,ay,1.497),(.725,.112,.054),.026)
    box(core,(.584,ay,1.539),(.436,.092,.016),.014)
    box(boot,(-.424,ay,1.499),(.18,.11,.054),.018)
    iron=b.data.lights.new('Warm metal','POINT');iron.color=(1,.181,.019);iron.shadow_soft_size=.35
    lamp=b.data.objects.new('Impact light',iron);C(11).objects.link(lamp);lamp.location=(.49,ay,1.72)
    # Pivoting tongs on the far end of the blank.
    n=len(C(11).objects)
    for i in [-1,1]:
        curve(metal,.036,[(0,0,.076*i),(.318,0,.064*i),(.65,0,-.018*i),(.92,0,-.092*i),(1.036,0,-.064*i)])
    ell(gold,(.578,0,0),(.07,.069,.067))
    tongs=store_pose(list(C(11).objects)[n:])
    sparks=[]
    for i in range(34):
        a=tau*i/34+rng.uniform(-.12,.12);speed=rng.uniform(1.6,5.1)
        vel=V((cos(a)*speed,sin(a)*speed,rng.uniform(.72,4.34)))
        sparks.append((ell(core if i%3 else hot,(0,0,0),(1,1,1)),vel,rng.uniform(.17,.414),rng.uniform(.007,.021)))

else:
    canbind=T(1.124,-.358,.794)@Z(-.23)
    # Side handle provides the second grip while the top bail carries the weight.
    handle=curve(boot,.04,[(-.236,0,.174),(-.412,0,.21),(-.51,0,.124),(-.513,0,-.078),(-.43,0,-.14),(-.281,0,-.142)])
    gear.append((handle,canbind))
    for z in [-.138,.173]:
        gear.append((ell(gold,(-.31,0,z),(.059,.066,.053)),canbind@T(-.31,0,z)))
    # A trough with scalloped seedlings in three planting positions.
    pot=T(1.026,-1.674,0)@Z(-.647)
    clay=mat('Fired clay','d45f34',.82,grain=135)
    earth=mat('Potting mix','613728',.91,grain=52)
    glaze=mat('Warm glaze','fa9b43',.41)
    petal=mat('Coral petals','ff604c')
    def place(o):o.matrix_world=pot@o.matrix_basis
    place(box(clay,(0,0,.183),(.819,.41,.174),.094))
    place(box(glaze,(0,0,.337),(.862,.452,.076),.053))
    place(box(earth,(0,0,.39),(.811,.393,.064),.059))
    place(box(fold,(0,0,.255),(.824,.418,.022),.018))
    for j in range(30):
        x=rng.uniform(-.74,.74);y=rng.uniform(-.326,.326)
        place(ell(rng.choice([pants,tan,boot]),(x,y,.452),(.029,.021,.016)))
    plants=[]
    for i,(px,py,h) in enumerate([(-.55,.042,.321),(0,.113,.432),(.54,.019,.349)]):
        start=len(C(11).objects)
        curve(moss,.022,[(0,0,0),(.036,.015,h*.58),(0,0,h)])
        for k in range(6):
            a=tau*k/6+.4+i*.8
            tip=(.235*cos(a),.208*sin(a),.157+.104*(k%2))
            blade((0,0,.022),tip,.077,(-.32,-.5,1),[leaf,moss][k%2],lime)
        headstart=len(C(11).objects)
        for j in range(7):
            a=j*tau/7
            ell([white,petal,straw][i],(.093*sin(a),0,h+.093*cos(a)),(.051,.042,.093),(0,a,0))
        ell(gold,(0,-.04,h),(.073,.058,.073))
        obs=list(C(11).objects)
        plants.append((pot@T(px,py,.437),h,store_pose(obs[start:headstart]),store_pose(obs[headstart:])))
    for j in range(11):
        x=rng.uniform(-.982,.984);y=rng.uniform(-.634,-.452)
        r=rng.uniform(.021,.074)
        place(ell(rng.choice([fold,thread,clay]),(x,y,r*.515),(r,r*.8,r*.571)))
    water=mat('Sky water','48c5ef',.18,.14)
    foam=emission('Glints','b2f8ff',.47)
    drops=[(ell(foam if j%5==1 else water,(0,0,-1),(1,1,1)),j//10,j%10) for j in range(90)]
    spray=[(ell(foam if j%2 else water,(0,0,-1),(1,1,1)),rng.random(),rng.random()*tau) for j in range(18)]
    def tilt_can(f):
        raiseup=window(f,4,39)-window(f,110,146)
        pour=window(f,22,49)-window(f,103,125)
        sweep_phase=window(f,38,97)
        yaw=-.7+.114*sin(tau*f/150)
        reach=.061+.151*raiseup+.87*(sweep_phase-.5)*pour
        lift=1.132+.551*raiseup+.033*sin(f*tau/50)
        return T(reach*.79,-1.017-.61*reach+.067*pour,lift)@Z(yaw)@Y(.046+1.015*pour+.034*sin(f*.173)*pour)
    def jet(f,i,dt):
        matx=tilt_can(f)
        a=tau*i/9
        p=matx@V((.81+.063*cos(a),.086*sin(a),.293-.066*cos(a)))
        vel=matx.to_3x3()@V((.756+.13*cos(a),.196*sin(a),.636-.106*cos(a)))
        vel*=1.49+.115*sin(.95*f+i)
        return p+dt*vel+V((0,0,-4.905*dt*dt)),vel-V((0,0,9.81*dt))
    def flow(f):
        return window(f,39,46)-window(f,101,112)
    def garden(f):
        t=f/150
        tilt=window(f,19,53)-window(f,99,133)
        shift=.04*sin(tau*t)+.21*tilt*window(f,50,96)
        tr=stance(t,.084+.106*tilt,.139+.134*tilt,.086-.065*tilt+.019*sin(tau*t*2),
            shift,.135+.091*tilt+.04*sin(tau*t*3),.088+.114*tilt,
            max(pulse(f,k,1.8) for k in [14,88,134]),.079*sin(tau*t*3))
        m=tilt_can(f)
        move(gear,m@canbind.inverted())
        hand(1,m@T(-.057,0,.539)@X(.36),tr,(1,0,-.44))
        hand(-1,m@T(-.505,0,.015)@Y(-pi*.5)@X(.25),tr,(-1,.06,-.76))
        for o,j,k in drops:
            dt=((f/30+.013*j+.041*k)%.41)
            emit=f-30*dt
            flux=flow(emit)
            p,v=jet(emit,j,dt)
            if p.z<.469 or flux<.02:
                o.matrix_world=T(0,0,-2)@S(.001)
            else:
                r=(.012+.004*sin(j*1.67+emit*.71))*sqrt(flux)
                o.matrix_world=T(p)@v.to_track_quat('Z','Y').to_matrix().to_4x4()@S(r,r,(.019+.012*v.length)*flux)
        for o,delay,angle in spray:
            u=(f/5.1+delay)%1;emit=f-u*5.1-9
            p,v=jet(emit,0,.293)
            r=.014*flow(emit)*(1-u)**.5
            o.matrix_world=T(p.x+cos(angle)*(.083+.142*u),p.y+sin(angle)*(.088+.137*u),.474+.42*u*(1-u))@S(max(r,.0001),max(r,.0001),max(.0001,r*1.57))
        for i,(rootmat,height,stems,buds) in enumerate(plants):
            hit=pulse(f,[52,77,101][i],12)
            bend=.049*sin(2*tau*t+i*2)+hit*(.146*sin(f*1.48)+.22)
            move(stems,rootmat@Y(bend)@X(-hit*.26))
            move(buds,rootmat@Y(bend)@X(-hit*.26)@pivot((0,0,height),X(.331+.064*sin(tau*t*3)+.119*hit)@Z(.423)@Y(bend*.3)))

def stance(t,lean,twist,dip,shift,nod,yaw,blink,follow):
    h=1.53 if smith else 1.34
    hips=T(shift,-.024*sin(t*tau),-dip)@pivot((0,0,h),Z(.35*twist))
    trunk=hips@pivot((0,0,h),Z(.65*twist)@X(lean)@Y(.052*sin(t*tau)))
    neck=(0,0,2.83 if smith else 2.446)
    skull=trunk@pivot(neck,Z(yaw)@X(nod)@Y(.037*sin(t*tau+.3)))
    pose('Pelvis',hips);pose('Ribcage',trunk);pose('Neck',skull)
    move(face_parts,skull)
    move(silk,skull@pivot((0,1,neck[2]+.85),X(follow)))
    move(locks,skull@pivot((0,-.55,4.2),X(-follow*.38)))
    eye_z=3.475 if smith else 3.085
    move(eyes,skull@pivot((0,0,eye_z),S(1,1,max(.055,1-.97*blink))))
    for eye,_ in eyes:
        if eye.data.materials[0]==white and blink>.52:eye.matrix_world=T(0,0,-3)
    return trunk
def forge(frame):
    t=frame/120
    starts=[-15,32,62,105,152]
    a,bp=next((a,bp) for a,bp in zip(starts,starts[1:]) if a<=frame<bp)
    age=(frame-a)/30
    span=(bp-a)/30
    power={32:1,62:.64,105:1.07,152:1}[bp]
    prev={-15:1.07,32:1,62:.64,105:1.07}[a]
    down=.236+.096*power
    pull=age/(span-down)
    # Acceleration to contact, a short elastic bounce, and a slower recovery.
    u=unit((age-span+down)/down)
    recoil=prev*.222*abs(sin(age*15.9))*exp(-age*5.66)
    wind=window(pull,.09,.93)
    pitch=(.59+.856*power)*window(pull,.17,1)*(1-u**2.23)+recoil
    rise=wind*(1-u**1.57)
    drive=window(pull,.046,.829)*(1-window(u,0,.98))
    settle=pulse(age,.077,.087)
    load=power*drive
    torso=stance(t,.221-.32*load+.05*settle,-.126+.402*load,.087*(1-drive)+.039*settle,
        -.027+.141*load,.07+.183*load+.034*sin(4*tau*t),.106-.19*load,
        max(pulse(frame,k,1.18) for k in [32,105]),.158*settle-.061*drive)
    grip_pos=V((.638+.904*rise,-.845+.009*rise,2.036+.86*rise*power+.12*recoil))
    direction=Z(.102*rise)@X(-pitch)
    # At contact the normal of the hammer face points straight down.
    orient=direction@Matrix(((0,-1,0),(0,0,1),(-1,0,0))).to_4x4()
    toolbind=S(1.266,1.248,1.15)@T(1.025,-.335,1.338)@Euler((-.432,-.247,.092)).to_matrix().to_4x4()
    move(gear,T(grip_pos)@orient@S(1.15)@toolbind.inverted())
    hand(1,T(grip_pos)@direction@Z(pi/2)@X(.39),torso,(1,.16,-.71))
    tip=V((-.45,-1.788,1.495))
    handle=V((-.903-.086*drive,-.926+.041*drive,1.794+.067*drive))
    tm=T(handle)@axis_matrix(handle,tip)
    move(tongs,tm@S((tip-handle).length,1,1))
    hand(-1,tm@X(-.3),torso,(-1,.26,-.67))
    iron.energy=19+151*exp(-age*17)
    for ob,v,life,r in sparks:
        if age>=life:ob.matrix_world=T(0,0,-2)@S(.001);continue

        loc=V((.649,ay,1.561))+v*(.036+age)+V((0,0,-6.04*age*age))
        ob.matrix_world=T(loc)@(v+V((0,0,-12*age))).to_track_quat('Z','Y').to_matrix().to_4x4()@S(r,r,r*5.7*(1-age/life)+.006)
def reply(i):
    """30 Hz garden insert. Hand off to the normal pour at phases 102 and 36."""
    # Preserve previously emitted drops, splashes and plant recoil while the
    # can rotates upright. The outgoing and incoming poses use the original rig.
    f=(102+i+12*window(i,20,58))%150
    garden(f)
    t=f/150
    tilt=window(f,19,53)-window(f,99,133)
    notice=window(i,6,23)*(1-window(i,38,55))
    bodyturn=window(i,10,27)*(1-window(i,39,59))
    rest=window(i,16,30)*(1-window(i,44,61))
    free=window(i,17,29)*(1-window(i,38,52))
    wave=window(i,24,30)*(1-window(i,38,45))*sin((i-27)*.54)
    nod=.181*pulse(i,33,3.1)-.087*pulse(i,26,3.5)
    shift=.04*sin(tau*t)+.21*tilt*window(f,50,96)
    tr=stance(t,lerp(.084+.106*tilt,-.034,bodyturn),
              lerp(.139+.134*tilt,-.51,bodyturn),
              lerp(.086-.065*tilt+.019*sin(tau*t*2),.002,bodyturn)+.024*pulse(i,35,4),
              lerp(shift,-.048,bodyturn)+.055*pulse(i,19,5),
              lerp(.135+.091*tilt+.04*sin(tau*t*3),-.068,notice)+nod,
              lerp(.088+.114*tilt,-1.00,notice),
              max(pulse(i,k,w) for k,w in [(11,1.3),(33,1.54),(49,1.34)]),
              .079*sin(tau*t*3)+.14*(pulse(i,20,5)-pulse(i,48,6)))
    # Carry the can by its top bail in the right hand. Let its weight settle
    # before the second hand opens, then find the side grip before lifting.
    a=tilt_can(f)
    cradle=T(.428,-.67,1.014+.039*pulse(i,25,4)-.031*pulse(i,37,4))@Z(-.46)@Y(.019+.032*sin((i-22)*.31))
    m=a.lerp(cradle,rest)
    move(gear,m@canbind.inverted())
    hand(1,m@T(-.057,0,.539)@X(.36),tr,(1,0,-.44))
    handle=m@T(-.505,0,.015)@Y(-pi*.5)@X(.25)
    salute=T(-1.35+.117*wave,-.515-.052*wave,2.402+.065*wave+.046*pulse(i,28,5))@Z(-.79)@Y(.34*wave-.27)@X(-.24)
    palm=T(-.292*sin(pi*free),-.28*sin(pi*free),.028*sin(pi*free))@handle.lerp(salute,free)
    opened=window(i,20,29)*(1-window(i,38,49))
    hand(-1,palm,tr,(-1,.06,-.76))
    # Uncurl the original fingers, retaining the same palm and wrist.
    global hand_bind
    if 'hand_bind' not in globals():
        hand_bind={ob:[v.co.copy() for v in ob.data.vertices] for ob,_ in fists[-1][1:5]}
    for j,(ob,_) in enumerate(fists[-1][1:5]):
        for k,(v,p) in enumerate(zip(ob.data.vertices,hand_bind[ob])):
            row,col=divmod(k,16)
            u=row/5
            ang=tau*col/16
            r=(.041,.046,.044,.041,.038,.014)[row]
            target=V(((1.5-j)*(.071+u*.035)+r*cos(ang),.023-.039*u+r*sin(ang),.101+u*(.213,.249,.232,.17)[j]))
            v.co=p.lerp(target,opened)
        ob.data.update()
    b.context.view_layer.update()

# Render directly to straight-alpha PNGs for the village sprite sheets.
atlas='atlas' in sys.argv
if atlas:
    folder=base/'Library'/'AtelierMotion'/role/'alphaHD'
    folder.mkdir(parents=True,exist_ok=True)
    cyc.visible_camera=False
    scene.render.film_transparent=True
scene.render.resolution_x=scene.render.resolution_y=768 if atlas else 960 if movie else 540
scene.cycles.samples=12 if atlas else 10 if movie else 4
scene.cycles.adaptive_threshold=.054 if atlas else .067 if movie else .14
scene.cycles.max_bounces=3
scene.cycles.denoiser='OPTIX'
scene.cycles.use_adaptive_sampling=True
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGBA' if atlas else 'RGB'
scene.render.image_settings.color_depth='8'
scene.render.image_settings.compression=7
scene.render.fps=60
scene.render.use_persistent_data=True
scene.cycles.use_animated_seed=False
scene.render.use_simplify=True
scene.render.simplify_subdivision_render=1
a=-.672 if smith else -.482
cyc.rotation_euler.z=a
centre=V((.298,-.674,2.39) if smith else (.481,-.661,2.036))
camera.location=centre+V((sin(a)*14,-cos(a)*14,3.35))
aim(camera,centre)
cam.ortho_scale=6.07 if smith else 5.23
ground.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=col('bb9883' if smith else '94c6a0')
import time
start=time.perf_counter()
frames=120 if smith else 150
tests=[11,21,29,33,37] if smith else [0,46,77,101,120]
queue=tests+[j for j in range(frames) if j not in tests]
reply_take='reply' in sys.argv
if reply_take:
    assert atlas and not smith
    folder=base/'Library'/'AtelierMotion'/role/'Reply'
    folder.mkdir(exist_ok=True)
for f in (range(72) if reply_take else queue if atlas else range(2*frames) if movie else tests):
    if 'start=' in ' '.join(sys.argv) and f<int(next(k.split('=')[1] for k in sys.argv if k.startswith('start='))):continue
    (reply if reply_take else forge if smith else garden)(f*.5 if movie else f)
    scene.render.filepath=str(folder/f'{f:03d}.png')
    b.ops.render.render(write_still=True)
    print('Rendered',role,f,round(time.perf_counter()-start,2),flush=True)
