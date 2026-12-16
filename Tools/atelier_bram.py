"""Bram, orchard porter. Blender 5, -P Tools/atelier_bram.py -- [final|ledger|freight|trail [test]]."""
from pathlib import Path
import sys,runpy,math,random,json
from math import sin,cos,pi,tau,sqrt
import bpy as b
from mathutils import Vector as V, Matrix as M
v=runpy.run_path('Tools/atelier_villagers.py',run_name='atelier_cast')
scene=v['scene'];cam=v['camera']
for o in list(scene.objects):
    if o.type not in ('LIGHT','CAMERA'):b.data.objects.remove(o,do_unlink=True)
for c in list(b.data.collections):
    if not c.objects:b.data.collections.remove(c)
b.ops.outliner.orphans_purge(do_recursive=True)
mat,ell,box,curve,group,loft,blade=[v[k] for k in 'mat ell box curve group loft blade'.split()]
final='final' in sys.argv
trail='trail' in sys.argv
freight='freight' in sys.argv or trail
ledger='ledger' in sys.argv
out=Path.cwd()/'Docs/MiniatureGarden/Atelier/Bram';raw=Path.cwd()/'Library/AtelierMotion/Bram'
if freight or ledger:raw=raw/('Ledger' if ledger else 'Trail' if trail else 'Freight')
depart='depart' in sys.argv
if depart:raw=raw/'Depart'
waiting='wait' in sys.argv
if waiting:
    assert freight and not ledger
    raw=raw/'Wait'
if trail and 'test' in sys.argv:raw=raw/'Test'
for p in (out,raw):p.mkdir(parents=True,exist_ok=True)
random.seed(16)
def R(a,axis='X'):return M.Rotation(a,4,axis)
def ball(m,p,r):return ell(m,p,(r,r,r))
def bar(m,p,q,r):
    p,q=V(p),V(q);d=q-p;o=ell(m,(p+q)*.5,(r,r,d.length*.5+r*.56));o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return o
def loop(m,x,y,z,r,cy=0):curve(m,r,[(x*sin(a*tau/48),cy-y*cos(a*tau/48),z) for a in range(48)],loop=True)
def ribbon(m,r,*points):return curve(m,r,list(points))
cloth=mat('Peacock wool','12726d',.87,grain=97);teal=mat('Rib knit','1c9286',.86,grain=105);navy=mat('Midnight','1d3545',.78,grain=102)
red=mat('Paprika waxed canvas','bb4021',.67,grain=83);seam=mat('Copper binding','e86d35');mustard=mat('Marigold','f0a62e',.75,grain=95);cream=mat('Oat','ffe0a0',.85,grain=102)
boot=mat('Chestnut','6d3323',.52,grain=60);sole=mat('Sole','33202a');brass=mat('Rivets','eeb556',.36,.64);glove=mat('Ochre hide','de8030',.6,grain=75)
skin=mat('Sun warmed','d88053');blush=mat('Warm nose','df6844');hair=mat('Cacao','462127');tip=mat('Salt','dcaa78');ink=mat('Coffee','281723');white=mat('Ivory','fff8df');wood=mat('Alder','bb6127',.65,grain=48);oak=mat('Slats','e69c4a',.62,grain=56);leaf=mat('Leaves','529539');lime=mat('Veins','bbd748');fruit=mat('Clementine','ff740a',.48,grain=118);apricot=mat('Apricot','ffa11b',.5,grain=98)
parts={}
def part(n,p):group(n);parts[n]=V(p)
part('Jacket',(0,0,1.24))
loft('Padded coat',red,[(1.05,.53,.39),(1.1,.79,.54),(1.26,.84,.59),(1.65,.876,.646),(2.03,.82,.59),(2.4,.855,.5),(2.47,.55,.41),(2.48,.24,.22)])
ell(navy,(0,0,1.18),(.775,.511,.354));loop(boot,.818,.576,1.32,.082)
box(brass,(0,-.599,1.32),(.17,.043,.107),.041);box(boot,(0,-.64,1.32),(.113,.01,.062),.018)
ribbon(seam,.032,(0,-.508,2.37),(0,-.624,1.92),(0,-.64,1.56),(0,-.59,1.38))
for z in (1.57,1.83,2.09):ell(brass,(.078,-.65 if z<2 else -.6,z),(.047,.029,.047))
for s in (-1,1):
    ribbon(boot,.092,(s*.52,.454,1.38),(s*.56,.344,2.316),(s*.55,0,2.468),(s*.52,-.434,2.25),(s*.433,-.563,1.709),(s*.398,-.517,1.31))
    box(brass,(s*.479,-.538,1.976),(.123,.044,.125),.03);box(boot,(s*.479,-.584,1.976),(.071,.015,.075),.012)
    box(boot,(s*.794,.06,1.386),(.13,.213,.193),.069);box(wood,(s*.817,.06,1.465),(.133,.226,.101),.057);ell(brass,(s*.96,.06,1.433),(.022,.044,.044))
loop(mustard,.575,.463,2.381,.127)
part('Face',(0,0,2.42))
loft('Squared jaw',skin,[(2.395,.336,.353),(2.452,.697,.573),(2.682,.896,.703),(2.932,.903,.762),(3.212,.853,.748),(3.528,.839,.716),(3.76,.58,.521),(3.83,.34,.312)],n=64)
ell(hair,(0,.237,3.156),(.91,.703,.742))
for s in (-1,1):
    ell(skin,(s*.87,-.04,2.964),(.215,.154,.226));ell(blush,(s*.926,-.169,2.978),(.103,.05,.132))
    for j in range(3):ell(hair,(s*(.798+j*.008),-.21+.224*j,3.235),(.139,.21,.34-j*.029),(0,-s*.154,0))
    for j in range(3):ribbon(tip,.017,(s*.91,-.322+.045*j,3.256,.2),(s*.922,-.285+.045*j,3.148),(s*.909,-.268+.045*j,3.064,.13))
    ell(blush,(s*.559,-.574,2.937),(.146,.057,.071),(0,0,s*.62))
    for k in range(3):ball(boot,(s*(.504+.056*k),-.651+.04*k,2.95+.031*(k%2)),.017)
    ribbon(hair,.063,(s*.17,-.739,3.285,.61),(s*.344,-.712,3.328),(s*.559,-.589,3.279,.43))
    for j in range(4):ell(hair,(s*(.09+j*.124),-.772+j*.051,2.512+.019*j),(.152,.082,.089),(0,-s*.33,0))
ell(blush,(0,-.77,2.956),(.217,.186,.15))
# Thick folded cap, a slanted crown, repair patch and pencil tucked over the left ear.
loft('Dock cap',cloth,[(3.386,.899,.768),(3.52,1.011,.892),(3.768,.976,.858),(4.021,.726,.708,.081,-.056),(4.147,.458,.527,.156,-.163),(4.161,.198,.208,.258,-.276)])
for i in range(16):
    a=tau*i/16;ribbon(teal,.019,(.984*sin(a),-.862*cos(a),3.67),(.886*sin(a)-.034,-.798*cos(a)+.032,3.89),(.64*sin(a)-.08,-.64*cos(a)+.102,4.04),(.27*sin(a)-.2,-.268*cos(a)+.226,4.145,.24))
loop(cloth,.944,.825,3.559,.146)
for i in range(74):
    a=tau*i/74;ribbon(teal,.042,(.988*sin(a),-.88*cos(a),3.429,.63),(1.059*sin(a),-.947*cos(a),3.509),(1.055*sin(a+.018),-.945*cos(a+.018),3.627),(.977*sin(a+.028),-.864*cos(a+.028),3.696,.61))
box(mustard,(-.437,-.885,3.562),(.147,.046,.131),.025,(0,0,-.4));ribbon(boot,.021,(-.522,-.886,3.575),(-.462,-.921,3.504),(-.374,-.977,3.613))
ribbon(mustard,.049,(-.988,-.38,3.096),(-.988,.536,3.383));ribbon(cream,.05,(-.988,-.378,3.097),(-.988,-.525,3.05,.21));ball(ink,(-.988,-.525,3.05),.018);ribbon(brass,.058,(-.988,.436,3.35),(-.988,.52,3.377));ribbon(red,.051,(-.988,.515,3.38),(-.988,.625,3.413))
part('Eyes',(0,-.704,3.115))
for s in (-1,1):
    ell(ink,(s*.348,-.697,3.111),(.079,.046,.105));ball(white,(s*.348-.021,-.743,3.146),.024)
part('Whiskers',(0,-.812,2.814))
for s in (-1,1):
    ribbon(hair,.128,(s*.012,-.822,2.841,.58),(s*.207,-.84,2.811,1.15),(s*.431,-.764,2.753,.94),(s*.596,-.668,2.763,.63),(s*.69,-.62,2.873,.045))
    ribbon(boot,.013,(s*.136,-.964,2.86,.2),(s*.316,-.923,2.796),(s*.532,-.795,2.763,.05))
part('Mouth',(0,-.725,2.644));ell(ink,(0,-.725,2.644),(.123,.048,.073));ell(blush,(0,-.759,2.627),(.071,.013,.033))
part('Crate',(0,0,0))
box(wood,(0,0,.127),(.823,.451,.094),.036)
for s in (-1,1):
    for t in (-1,1):
        box(boot,(s*.759,t*.372,.449),(.072,.069,.383),.022)
        for z in (.21,.666):ball(brass,(s*.752,t*.495,z),.03)
    for j in range(3):box(oak if j!=1 else wood,(0,s*.445,.219+.229*j),(.832,.045,.101),.021)
    for j in range(2):box(wood,(s*.797,0,.233+.22*j),(.045,.434,.094),.02)
    for t in (-1,1):box(wood,(s*.89,t*.271,.665),(.128,.056,.081),.028)
    ribbon(boot,.066,(s*.988,-.281,.685),(s*.988,.281,.685))
if freight:
    box(oak,(0,0,.818),(.86,.51,.065),.032)
    for s in (-1,1):
        box(cloth,(s*.515,0,.891),(.054,.51,.019),.012);box(cloth,(s*.515,-.501,.475),(.054,.025,.424),.012)
    box(cream,(0,-.507,.473),(.325,.028,.256),.026)
elif not ledger:
    box(cream,(0,-.5,.456),(.231,.02,.188),.024);ell(fruit,(0,-.529,.433),(.106,.023,.107));ell(leaf,(-.059,-.544,.551),(.078,.011,.036),(0,.416,0))
for j in range(0 if freight or ledger else 2):
    for i in range(4):
        x=(i-1.5)*.366;y=(j-.5)*.368;z=.739+.054*sin(i*3+j);ball(fruit if (i+j)%3 else apricot,(x,y,z),.207)
        ribbon(boot,.02,(x,y,z+.175),(x+.023,y,z+.239));blade((x,y,z+.198),(x+.164*(-1)**i,y+.084,z+.269),.064,(0,0,1),leaf,lime)
for s in (-1,1):
    k=str(s);hip=(s*.404,0,1.24);knee=(s*.404,-.217,.778);foot=(s*.404,0,.28)
    part('Thigh'+k,hip);bar(navy,hip,knee,.284)
    part('Leg'+k,knee);bar(navy,knee,foot,.25);ball(navy,knee,.252);ell(cloth,(s*.404,-.406,.762),(.177,.071,.155),(.21,0,0))
    part('Boot'+k,foot);box(sole,(s*.404,-.092,.097),(.274,.419,.096),.088);box(boot,(s*.404,-.111,.222),(.276,.413,.154),.133);ell(boot,(s*.404,0,.337),(.257,.267,.21))
    for j in range(3):ribbon(oak,.02,(s*.404-.136,-.321+j*.064,.356+j*.037),(s*.404,-.331+j*.064,.375+j*.037),(s*.404+.136,-.321+j*.064,.356+j*.037))
    shoulder=(s*.69,0,2.21);elbow=(s*1.067,-.382,1.63);hand=(s*.99,-1.031,1.52)
    part('Upper'+k,shoulder);bar(cream,shoulder,elbow,.252);ball(cream,shoulder,.251);ell(mustard,elbow,(.234,.233,.203))
    part('Fore'+k,elbow);bar(skin,elbow,hand,.187);bar(glove,V(hand).lerp(V(elbow),.28),V(hand).lerp(V(elbow),.12),.202)
    part('Hand'+k,hand);ell(glove,(s*1.092,-1.031,1.526),(.14,.224,.146));ell(mustard,(s*1.013,-1.142,1.634),(.124,.117,.075))
    for j in range(4):
        yy=-1.175+j*.095;ribbon(mustard,.056,(s*1.1,yy,1.528),(s*1.051,yy,1.437),(s*.963,yy,1.414),(s*.914,yy,1.49,.8))
if ledger:
    for obj in list(b.data.collections['Crate'].objects):b.data.objects.remove(obj,do_unlink=True)
    group('Crate') if 'Crate' not in b.data.collections else None
    part('Ledger',(0,-.91,1.83))
    box(boot,(0,-.91,1.83),(.695,.052,.46),.048);box(cream,(0,-.852,1.83),(.64,.015,.419),.011)
    box(brass,(0,-.91,2.258),(.206,.091,.072),.025)
    box(cloth,(0,-.969,1.83),(.507,.017,.29),.02)
    ribbon(cream,.042,(-.216,-1,1.82),(-.075,-1,1.706),(.201,-1,1.99))
arm=b.data.armatures.new('Bram controls');rig=b.data.objects.new('Bram | orchard delivery',arm);scene.collection.objects.link(rig);b.context.view_layer.objects.active=rig;rig.select_set(True)
b.ops.object.mode_set(mode='EDIT');root=arm.edit_bones.new('Root');root.head=(0,0,0);root.tail=(0,0,.28)
for n,p in parts.items():
    bone=arm.edit_bones.new(n);bone.head=p;bone.tail=p+V((0,0,.21));bone.parent=root
b.ops.object.mode_set(mode='OBJECT');b.context.view_layer.update()
for n,p in parts.items():
    for o in b.data.collections[n].objects:
        o.parent=rig;o.parent_type='BONE';o.parent_bone=n;o.matrix_parent_inverse=(arm.bones[n].matrix_local@M.Translation((0,.21,0))).inverted()
        for md in o.modifiers:
            if md.type=='SUBSURF':md.render_levels=2

def pose(n,q,r=M.Identity(4)):
    base=arm.bones[n].matrix_local;pb=rig.pose.bones[n];pb.matrix_basis=base.inverted()@M.Translation(q)@r@M.Translation(-parts[n])@base
    for key in ('location','rotation_quaternion','scale'):pb.keyframe_insert(data_path=key)
def link(n,m,p,q):
    d=parts[m]-parts[n];vec=q-p;pose(n,p,d.rotation_difference(vec).to_matrix().to_4x4()@M.Scale(vec.length/d.length,4,d.normalized()))
def ease(a,z,t):
    f=min(1,max(0,(t-a)/(z-a)));return f*f*(3-2*f)
def solve(p,q,pole,length):
    d=q-p;normal=V(pole);normal-=d*normal.dot(d)/d.length_squared;return (p+q)*.5+normal.normalized()*sqrt(max(.003,length**2-d.length_squared*.25))
scene.frame_start=1;scene.frame_end=180;scene.render.fps=30;track=[]
for i in range(45 if depart else 60 if waiting else 180):
    scene.frame_set(i+1)
    f=179 if waiting or depart else i
    if waiting:
        # Hold the exact delivery endpoints. Hips move over planted ankles.
        breath=sin(tau*i/60)
        glance=ease(3,13,i)-ease(22,34,i)
        look=ease(30,42,i)-ease(48,59,i)
        sway=.092*glance-.065*look
        blink=max(math.exp(-((i-j)/.94)**2) for j in (9,46))
    def E(a,z):return ease(a,z,f)
    def pulse(a,z):return math.exp(-((f-a)/z)**2)
    bend=E(6,25)-E(30,51)+E(120,142)-E(150,169);grip=E(8,24)-E(149,168);up=E(33,53)-E(121,142)
    walk=E(51,62)-E(108,122);stride=(f-56)/15;theta=pi*stride
    dist=sum(delta*E(a-6,a+19) for a,delta in zip((56,71,86,101,116),(.353,.706,.706,.706,.353)));rock=sin(theta+.21)*walk
    shift=V((.097*rock,-dist+.131*bend,-.465*bend-.047*walk*cos(2*theta)-.046*pulse(29,3)+.041*pulse(53,3)-.041*pulse(58,3)+.013*sin(f*.175)))
    if depart:
        # First 24 frames pivot, then a 20-frame seamless empty-handed gait.
        t=i if i<44 else 0
        yaw=(-1.75 if trail else -2.93)
        twist=yaw*ease(4,22,t)
        phase=(t-24)*tau/20
        strideWeight=ease(17,24,t)
        pivot=V((0,-dist,0))
        rig.rotation_euler.z=twist
        rig.location=pivot-R(twist,'Z').to_3x3()@pivot
        for prop in ('rotation_euler','location'):rig.keyframe_insert(data_path=prop)
        shift+=V((.085*sin(phase)*strideWeight+.09*sin(pi*min(t,21)/7)*ease(0,4,t),0,-.044*cos(2*phase)*strideWeight-.07*sin(pi*min(t,22)/22)))
    if waiting:shift+=V((sway,.052*glance,.038*breath-.049*glance))
    if ledger:
        bend=up=walk=rock=0;shift=V((0,0,.012*sin(f*.16)))
        check=E(0,14)-E(16,29)
        pose('Ledger',parts['Ledger']+shift+V((0,0,.072*check)),R(.36+.14*check))
    body=R(.505*bend-.062*up+.024*walk*cos(2*theta-.41))@R(.058*walk*cos(theta),'Z')@R(.041*rock,'Y')
    if depart:body=R(.09*strideWeight)@R(-.1*cos(phase)*strideWeight,'Z')
    if waiting:body=R(.105*glance-.044*look)@R(-.125*look,'Z')@R(.046*breath,'Y')
    pose('Jacket',parts['Jacket']+shift,body)
    def chest(p):return parts['Jacket']+shift+body.to_3x3()@(V(p)-parts['Jacket'])
    head=chest(parts['Face']);turn=R(.338*(E(1,14)-E(34,49)+E(112,131)-E(154,172))+.032*walk*sin(2*theta-.78)-.09*pulse(172,4))@R(-.177*pulse(48,10)+.053*walk*cos(theta-.6)-.31*E(160,179),'Z')
    if depart:turn=R(.19*(ease(0,4,t)-ease(5,12,t))+.033*sin(2*phase)*strideWeight)@R(-.31*(1-ease(0,9,t))+.45*(yaw*ease(1,17,t)-twist),'Z')
    if waiting:turn=R(.33*glance-.13*look+.025*breath)@R(-.31+.39*glance-.62*look,'Z')
    if ledger:turn=R(.08+.282*check)@R(-.34+.27*check,'Z')
    def face(n,r=M.Identity(4)):pose(n,head+turn.to_3x3()@(parts[n]-parts['Face']),turn@r)
    face('Face');face('Eyes',M.Scale(1-.97*(blink if waiting else max(pulse(i,1.25) for i in (10,34,93,145,168))),4,(0,0,1)));face('Whiskers',R(.061*sin(f*.34)+.12*pulse(146,3)));face('Mouth',M.Scale(.26+.86*pulse(34,7)+.5*walk+.94*pulse(169,5),4,(0,0,1)))
    crate=V((.057*rock,-dist-1.32+.19*up,-.032+.952*up-.035*walk*cos(2*theta-.62)+.036*pulse(54,3)-.018*pulse(59,3)))
    cr=R(-.064*up+.015*walk*sin(2*theta))@R(.031*rock,'Y');pose('Crate',crate,cr)
    feet=[]
    for s in (-1,1):
        k=str(s);ankle=parts['Boot'+k].copy();angle=0
        for j,a in enumerate((56,71,86,101,116)):
            if s!=(-1)**j:continue
            u=max(0,min(1,(f-a)/13));ankle.y-=(.706 if j in (0,4) else 1.412)*E(a,a+13);ankle.z+=.191*sin(pi*u)**2;angle+=.279*sin(tau*u)*sin(pi*u)
        bootTurn=0
        if depart:
            # Two staggered pivot steps per shoe; the supporting shoe holds its world point.
            a=4 if s<0 else 9
            first=ease(a,a+5,t);second=ease(a+10,a+15,t)
            bootTurn=.5*yaw*(first+second)-twist
            ankle=pivot+R(bootTurn,'Z').to_3x3()@(ankle-pivot)
            ankle.z+=.155*(sin(pi*first)+sin(pi*second))
            u=((t-24)/10+(1 if s<0 else 0))%2
            ankle.y+=strideWeight*((u-.5)*.9 if u<1 else .45-.9*ease(1,2,u))
            if u>=1:
                ankle.z+=.22*sin(pi*u)**2*strideWeight
                angle=.22*sin(tau*u)*strideWeight
        hip=parts['Thigh'+k]+shift;knee=solve(hip,ankle,(s*(.186+.73*bend),-1,0),.543)
        link('Thigh'+k,'Leg'+k,hip,knee);link('Leg'+k,'Boot'+k,knee,ankle);pose('Boot'+k,ankle,R(bootTurn,'Z')@R(angle));feet.append(list(ankle))
        shoulder=chest(parts['Upper'+k]);hand=shoulder+V((s*.345,-.252,-1.163+.032*sin(f*.17)))
        target=crate+cr.to_3x3()@V((s*.988,0,.685));hand=hand.lerp(target,grip);hand.x+=s*.29*sin(grip*pi);hand.z+=.178*sin(grip*pi)
        if ledger:hand=V((s*.692,-.873,1.73+.072*check))+shift;grip=1;cr=R(.36+.14*check)
        if depart:
            hand+=V((.075*s*abs(sin(twist)),s*.49*cos(phase)*strideWeight,.118*cos(phase)**2*strideWeight))
        if waiting:hand+=V((s*.075*glance,-.21*glance+.084*s*look,.075*glance+.037*breath))
        elbow=solve(shoulder,hand,(s*.75,1,-.84),.754)
        link('Upper'+k,'Fore'+k,shoulder,elbow);link('Fore'+k,'Hand'+k,elbow,hand);pose('Hand'+k,hand,cr@R(s*.276*(1-grip),'Y'))
    track.append([feet,list(crate)])
(raw/'track.json').write_text(json.dumps(track));scene.frame_set(78)
cam.location=(8.2,10.16,8.335) if trail else (-12,-10.3,6.039);v['aim'](cam,(0,-1.94,2.035));cam.data.ortho_scale=10.36
scene.render.resolution_x=1920;scene.render.resolution_y=1080;scene.render.resolution_percentage=100 if final else 40
scene.render.film_transparent=True;scene.render.image_settings.color_mode='RGBA';scene.cycles.samples=24 if final else 5;scene.cycles.adaptive_threshold=.043;scene.cycles.max_bounces=4
scene.view_settings.exposure=-.16;scene.render.filepath=str(raw/'take')
if freight or ledger:
    scene.render.resolution_percentage=100 if ledger else 50;scene.cycles.samples=18 if ledger else 12
    scene.frame_end=30 if ledger else 60 if waiting else 180
    if depart:
        scene.cycles.samples=9
        for obj in b.data.collections['Crate'].objects:obj.hide_render=True
        scene.frame_end=44
        b.ops.render.render(animation=True)
        for name in parts:
            for obj in b.data.collections[name].objects:obj.hide_render=name!='Crate'
        scene.frame_set(45);scene.render.filepath=str(raw/'take0045.png');b.ops.render.render(write_still=True)
    elif trail and 'test' in sys.argv:
        for i in (1,180):
            scene.frame_set(i);scene.render.filepath=str(raw/f'take{i:04}.png');b.ops.render.render(write_still=True)
    else:
        b.ops.render.render(animation=True)
elif final:
    b.ops.wm.save_as_mainfile(filepath=str(out/'Bram.blend'),compress=True);b.ops.render.render(animation=True)
else:
    for f in (2,26,50,77,106,143,176):
        scene.frame_set(f);scene.render.filepath=str(raw/f'p{f}.png');b.ops.render.render(write_still=True)
