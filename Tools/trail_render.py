"""Blender -b --factory-startup -P Tools/trail_render.py -- [keys...]"""
import sys
from pathlib import Path
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
exec((here/'garden_stride.py').read_text().split('args=sys.argv')[0])
from trail_cast import roles,root
if 'finales' in sys.argv:
    from garden_finales import roles,root
def create():
    global tails,arms,paws,base,accent,face,hips,shade,ear,plates,wing
    build('ant')
    for o in list(back.children)+[o for o in torso.children if o not in [back,head]]+list(feelers)+[x for _,_,chain,sh in legs for x in chain+[sh]]:
        for c in list(o.children):b.data.objects.remove(c,do_unlink=True)
        b.data.objects.remove(o,do_unlink=True)
    scene.render.resolution_x=scene.render.resolution_y=384 if size>=200 else 208
    scene.cycles.samples=15 if size>=200 else 9
    cam.data.ortho_scale=5.6
    base=mat('Lacquer',color,.34);accent=mat('Edge',trim,.3)
    shade=mat('Underside','342039' if rig in ('hound','ram') else '1d293b')
    bronze=mat('Leather','64343a')
    for o in head.children:
        if o.active_material and o.active_material.name=='Head':o.data.materials[0]=base
    face={'giant':.95,'hound':.88,'crab':.73,'ram':1.03,'stilt':.71,'shield':.75,'moth':.71}[rig]
    head.scale=(face,)*3
    hips={'giant':1.53,'stilt':1.31,'moth':.94,'ram':1.09}.get(rig,.92)
    oval(torso,shade,(0,.19,0),(1.09 if rig!='moth' else .53,1.25 if rig!='giant' else .74,.7))
    tails=[];plates=[];arms=[];paws=[];wing=[];ear=[]
    bodyShadow.scale=(2.03,1.95,1)
    if rig=='moth':
        bodyShadow.hide_render=True
        for j in range(4):oval(back,base if j%2==0 else accent,(0,.47+j*.32,.08),(.56-j*.09,.46,.51-j*.08))
    elif rig=='hound':
        for j in range(3):
            part=empty('Flexible spine',back);plates.append(part)
            part.location=(0,.61*j-.28,.09)
            w=(.96,.69,.79)[j]
            oval(part,base,(0,0,0),(w,.78,.73))
        for side in (-1,1):
            for j in range(3):
                curve(plates[0],accent if j==1 else base,[(side*.49,.0,.28),(side*.86,.28,.33-j*.22),(side*1.18,.74,.42-j*.28,.02)],.24)
        tail=empty('Tail pivot',plates[-1]);tails.append(tail)
        curve(tail,base,[(0,.21,.14),(0,.84,.44),(0,1.12,.91,.3)],.25)
        curve(tail,accent,[(0,.86,.51),(0,1.08,.86),(0,1.14,1.11,.03)],.165)
    elif rig=='giant':
        oval(back,base,(0,0,.16),(1.24,.77,.88))
        oval(back,accent,(0,-.39,.37),(1.27,.54,.51))
    else:
        for j in range(3):
            w=(1.43 if rig in ('shield','crab') else 1.04)-.095*j
            z=(.41 if rig!='hound' else .13)-.075*j
            part=empty('Sliding plate',back);plates.append(part);part.location=(0,j*.59-.12,z)
            oval(part,shade,(0,0,-.11),(w,.74,.65))
            oval(part,base,(0,0,0),(w,.72,.62))
            oval(part,accent,(0,.12,.075),(w*.99,.64,.566))
            oval(part,base,(0,.06,.09),(w*.98,.625,.57))
    if mark=='parcel':
        for m,sz in [(bronze,(1.07,.8,.58)),(accent,(.17,.84,.62)),(accent,(1.1,.13,.61))]:
            b.ops.mesh.primitive_cube_add(size=2)
            o=b.context.object;o.parent=back;o.location=(0,.62,1.1);o.scale=sz;o.data.materials.append(m)
            mod=o.modifiers.new('Soft corners','BEVEL');mod.width=.14;mod.segments=3
    if mark in ('tree','sprout','reed'):
        for k in range(-1,2):
            z=1.43-.38*abs(k)
            curve(back,bronze,[(0,.36,.35),(k*.58,.52,z)],.144)
            oval(back,accent if k!=1 else base,(k*.57,.53,z),(.5,.56,.55 if mark=='tree' else .28),(0,k*.56,0))
    if mark in ('flame','fin','spike','salt','acid','tower','rock','crown','tusk','skull','iron'):
        for k in range(-2,3):
            o=back if rig!='giant' else head
            z=.6 if o==head else .77
            tip=1.1+.38*(1-abs(k)*.5) if o==head else 1.88-.31*abs(k)
            x=k*.35
            if mark in ('rock','iron','skull'):
                b.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=.43)
                p=b.context.object;p.parent=o;p.location=(x,.35,z+.15);p.data.materials.append(accent if k%2==0 else base)
            else:curve(o,accent,[(x,.22,z,1.25),(x*1.27,.57,tip*.86,.7),(x*1.42,1.04,tip,.02)],.216)
    if name=='DewQueen':
        for s in (-1,1):
            curve(head,bronze,[(s*.48,0,.52),(s*.85,-.23,1.14),(s*1.23,-.31,1.22)],.072)
            ball(head,accent,(s*1.23,-.31,1.22),.221)
            oval(back,accent,(s*.73,.52,.81),(.26,.81,.23),(.3,s*.51,-s*.43))
    if name=='CrumbKing':
        cream=mat('Vanilla','fff2c8')
        for s in (-1,1):
            for j in range(4):
                ball(head,cream,(s*(.18+.201*j),-.59+.05*j,.61-.084*j),.136)
            oval(back,base,(s*.74,.84,.53),(.59,.85,.38))
    if name=='CandyCrown':
        for s in (-1,1):
            for j in range(5):
                ball(head,base if j%2 else accent,(s*(.71+j*.11),0,.55+.24*j-.034*j*j),.20)
    for s in (-1,1):
        pin=empty('Crest',head);ear.append(pin);pin.location=(s*.61,.05,.44)
        if mark=='tree':
            for j in range(3):
                ball(back,base if j==1 else accent,(s*(.78+j*.16),.2,.95-.28*j),.41)
            curve(pin,bronze,[(0,0,0),(s*.62,0,.18),(s*1.03,.26,.87,.04)],.196)
        if mark=='mask':
            curve(head,accent,[(s*.91,-.58,.17),(s*.51,-.76,.46),(0,-.91,.26,.2)],.128)
        if mark=='saw' and rig=='crab':
            for j in range(3):ball(back,accent,(s*(.33+.24*j),.62,1.03-j*.07),.155)
        if rig=='ram':
            if mark=='tower':
                for j in range(3):
                    curve(back,base,[(s*.52,.09+j*.47,.42),(s*1.11,.17+j*.47,.32),(s*1.46,.43+j*.47,.19,.12)],.28)
                curve(head,accent,[(0,-.75,.56),(s*.58,-.66,.46),(s*1.03,-.22,.28,.06)],.125)
            if mark=='sprout':
                for j in range(4):
                    oval(back,accent if j%2 else base,(s*(.63+j*.09),.24+j*.23,1.04-j*.12),(.33,.52,.16),(0,s*.49,-s*.68))
            if mark=='flame':
                for j in range(3):
                    curve(back,base if j%2 else accent,[(s*.61,.25+j*.33,.53),(s*1.02,.51+j*.33,.79),(s*1.25,1.12+j*.33,.88,.02)],.24)
            if mark=='fork':
                curve(pin,accent,[(0,0,0,1.42),(s*.64,.14,.41),(s*.81,.68,1.22,.03)],.274)
                curve(pin,accent,[(s*.53,.11,.31),(s*1.04,.19,.54),(s*1.34,.22,.87,.02)],.173)
                curve(head,accent,[(0,-.83,.29),(0,-.68,.91),(0,-.22,1.46,.05)],.23)
            elif mark in ('tower','sprout'):
                curve(pin,accent,[(0,0,0,1.5),(s*.5,.08,.24),(s*.89,.41,1.16,.06)],.197)
                curve(pin,accent,[(s*.53,.1,.31),(s*.96,.19,.54),(s*1.09,.22,.87,.02)],.126)
            else:
                curve(pin,accent,[(0,0,0,1.56),(s*.67,.04,.26,1.28),(s*.93,-.33,-.17),(s*.63,-.59,-.38,.62),(s*.48,-.62,-.14,.04)],.229)
            oval(head,bronze,(0,-.856,-.285),(.52,.23,.31))
            oval(head,ink,(s*.214,-1.045,-.25),(.085,.064,.11))
        elif rig=='hound':
            curve(pin,base,[(0,0,-.23,1.24),(s*.29,.39,.34),(s*.53,.78,.93,.04)],.33)
            curve(pin,accent,[(0,-.27,0),(s*.28,.1,.41),(s*.46,.59,.85,.02)],.145)
            oval(head,shade,(0,-.95,-.24),(.23,.131,.145))
            for k in range(4 if mark=='stitch' else 1):
                oval(head,accent,(s*(.1+.15*k),-.515,.651-.046*k),(.06 if mark=='stitch' else .25,.12,.135),(0,-s*.5,0))
            if mark=='stitch':
                oval(pin,bronze,(s*.19,.03,.21),(.32,.27,.33))
                for j in range(3):curve(pin,accent,[(s*(.04+j*.12),-.21,.19),(s*(.11+j*.12),-.22,.32)],.032)
            if mark=='mask':
                curve(head,accent,[(s*.72,-.55,.21),(s*.94,-.28,-.03),(s*1.23,.29,-.24,.02)],.197)
        elif rig=='giant':
            curve(head,accent,[(s*.57,-.62,-.48),(s*.79,-.87,-.29),(s*.91,-.96,.12,.04)],.15)
        else:
            curve(pin,shade,[(0,0,0),(s*.36,.03,.52),(s*.62,-.23,.72)],.066)
            ball(pin,accent,(s*.62,-.23,.72),.151)
        if rig=='moth':
            w=empty('Wing',torso);w.location=(s*.21,.02,.29);wing.append(w)
            for k in range(2):
                l=1.16-.32*k
                if mark=='fork' and k: 
                    curve(w,accent,[(0,0,0),(s*.74,.75,0),(s*1.64,1.83,0,.02)],.266)
                    continue
                if mark=='pearl':
                    l-=.19
                    ball(w,accent,(s*l*1.53,.32+k*.96,.06),.294)
                if mark=='saw':
                    curve(w,accent,[(s*.37,0,0),(s*1.74,.41,0),(s*2.28,-.69,0,.03)],.248)
                    if k:continue
                for m,d,z in [(shade,1.04,0),(accent,.94,.04),(base,.73,.09)]:
                    oval(w,m,(s*l,k*.98,z),(l*d,.69*d,.108),(0,0,s*(k*.76-.19)))
                oval(w,accent,(s*l*1.42,k*1.29-.08,.195),(.219,.24,.057))
            for j in range(3):
                curve(torso,shade,[(s*.27,j*.38,0),(s*.69,j*.38,-.32),(s*.56,j*.38+.34,-.86,.25)],.077)
        if rig=='giant':
            make_arm(s)
        elif rig in ('crab','stilt'):
            a=empty('Arm',torso);arms.append((s,a));a.location=(s*1.04,-.24,.20)
            oval(a,shade,(s*.31,-.39,-.11),(.29,.69,.3),(0,0,s*.61))
            ball(a,base,(s*.12,0,.11),.462)
            oval(a,base,(s*.51,-.82,-.12),(.53,.61,.41))
            for k in (-1,1):
                curve(a,accent,[(s*(.51+k*.18),-.98,-.1),(s*(.51+k*.318),-1.45,.02),(s*(.48+k*.098),-1.83,.22,.02)],.187)
        n=dict(giant=1,crab=4,shield=3,moth=0).get(rig,2)
        for j in range(n):
            y=(j-(n-1)/2)*(1.73/max(1,n-1))
            offset=(.5 if s==1 else 0)+j*(.25 if n==4 else .5)
            if rig in ('hound','ram') and duty<.5:offset=.134*(s==1)+.51*j
            chain=[ball(None,m,(0,0,0),.1) for m in (shade,base,shade,base,accent)]
            paws.append((s,y,offset,chain,make_shadow(.61)))
def make_arm(s):
    shoulder=empty('Shoulder',torso)
    upper=ball(torso,shade,(0,0,0),.32)
    elbow=ball(torso,base,(0,0,0),.337)
    lower=ball(torso,base,(0,0,0),.318)
    joint=empty('Wrist',torso)
    arms.append((s,shoulder,upper,elbow,lower,joint))
    ball(shoulder,base,(0,0,0),.425)
    if mark=='crown':
        oval(shoulder,accent,(0,.02,.16),(.54,.53,.27))
        for j in range(4):
            curve(shoulder,accent,[(s*.43,-.28+j*.18,.15),(s*.49,-.2+j*.18,-.26,.5)],.058)
        cloth=mat('Plum velvet','9b2548')
        oval(back,cloth,(s*.74,.91,.08),(.928,1.29,.45),(-.21,0,-s*.33))
        curve(back,accent,[(s*1.41,.4,.3),(s*1.65,1.19,.18),(s*1.25,1.98,.02)],.06)
        curve(back,accent,[(s*1.23,.4,.24),(s*1.38,1.27,-.05),(s*.92,1.76,-.45)],.064)
    if mark in ('skull','tusk'):
        for k in range(3):
            curve(shoulder,accent,[(s*.13,k*.16,0),(s*.44,k*.16,.27),(s*(.92-.18*k),.25+k*.17,.58+.19*k,.02)],.175)
    if mark=='fin':
        for k in range(3):
            curve(shoulder,accent,[(0,.1,0),(s*.41,.31,.12),(s*(.85-.21*k),.8+k*.17,.66-.31*k,.04)],.169)
        for j in range(3):
            curve(joint,accent if j!=1 else base,[(0,0,.14),(s*.22,.38,.24-j*.21),(s*(.24+.18*j),1.13-j*.14,.61-j*.4,.03)],.175)
    if mark=='tree':
        for j in range(3):
            oval(shoulder,accent if j==0 else base,(s*.17,j*.18,.32-j*.17),(.5,.4,.24),(0,s*.53,0))
            curve(joint,shade,[(0,0,.25),(s*.27,.08*j,.57),(s*(.41-j*.21),.18*j,.83,.06)],.108)
            oval(joint,accent,(s*(.41-j*.21),.18*j,.83),(.21,.12,.095),(0,s*.41,0))
    if mark=='iron':
        for j in range(3):
            oval(shoulder,base,(s*.08,0,.29-.18*j),(.55,.56,.21))
            ball(shoulder,accent,(s*.44,-.36,.29-.18*j),.074)
        if s<0:
            for m,y,r in [(shade,-.23,.81),(accent,-.28,.74),(base,-.33,.65)]:
                oval(joint,m,(0,y,.15),(r*.86,.175,r*1.13),(-.32,0,0))
            for j in range(2):
                curve(joint,accent,[(-.36,-.59,.39-.31*j),(0,-.49,.16-.31*j),(.36,-.59,.39-.31*j)],.065)
    if mark=='rock':
        for j in range(3):
            b.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=.376)
            o=b.context.object;o.parent=joint;o.location=(s*.077,-.16+j*.18,-.23+j*.24)
            o.data.materials.append(accent if j==2 else base)
    r=dict(crown=.25,skull=.38,tusk=.305,tree=.39,iron=.34,fin=.26,rock=.43)[mark]
    oval(joint,accent if mark=='iron' else shade,(0,0,.18),(r*.95,r*.93,.15))
    oval(joint,base,(0,0,-.08),(r,r*.97,r*1.14))
    for k in range(-1,2):
        long=mark in ('tree','fin')
        curve(joint,shade,[(s*.06+k*r*.45,-.14,-.12),(s*.11+k*r*.57,-.18,-r),(s*(-.05)+k*r*.62,-.19,-r*(1.97 if long else 1.2),.4 if long else .85)],r*.318)
    ball(joint,base,(-s*r*.64,-r*.61,-.1),r*.445)

def pose_arm(p,s,shoulder,upper,elbow,lower,joint):
    # Shoulder, elbow and hand goals in torso coordinates, Y points backwards.
    beat=s*cos(p-.39)
    lag=s*cos(p-.82)
    shoulder.location=(s*1.018,0,.19)
    if mark=='crown':
        elbow.location=(s*1.36,.46,-.34)
        joint.location=(s*.62,.96,-.52+.043*sin(2*p))
        joint.rotation_euler=(.93,s*.45,0)
        torso.rotation_euler.x=-.087+.024*sin(2*p)
        back.rotation_euler.z=.19*sin(p-.95)
        head.rotation_euler.x=-.35+.035*cos(2*p)
    elif mark=='skull':
        if s==1:
            elbow.location=(1.65,-.25,-.31+.11*beat)
            joint.location=(1.61,-.7,.44+.21*lag)
            joint.rotation_euler=(2.47+.21*sin(p),.49,.32*sin(p))
        else:
            elbow.location=(-1.37,.28-.31*beat,-.54)
            joint.location=(-1.53,.18-.61*lag,-.81+.09*sin(p))
            joint.rotation_euler=(-.28,.12,0)
        torso.rotation_euler.y=-.12+.081*sin(p)
    elif mark=='rock':
        elbow.location=(s*1.36,.22-.19*beat,-.44)
        joint.location=(s*1.48,-.13-.42*lag,-.935+.09*sin(2*p))
        joint.rotation_euler=(-.16-.29*lag,-s*.13,0)
        torso.location.x=-.21*sin(p-.32)
    elif mark=='iron':
        if s<0:
            elbow.location=(-1.55,-.29,-.33)
            joint.location=(-1.23,-.94,-.14+.06*sin(2*p))
            joint.rotation_euler=(.08,-.08,.21)
        else:
            elbow.location=(1.39,.35-.39*beat,-.38)
            joint.location=(1.46,.18-.74*lag,-.86+.13*beat*beat)
            joint.rotation_euler=(-.63*lag,0,.07)
        torso.rotation_euler.z=.18-.068*cos(p)
    elif mark=='tusk':
        elbow.location=(s*1.29,.22-.65*beat,-.2+.14*beat)
        joint.location=(s*1.28,-.41-.78*lag,-.14+.43*lag)
        joint.rotation_euler=(-1.37-.76*lag,0,s*.31)
        torso.rotation_euler.x=.26+.062*sin(2*p)
        torso.rotation_euler.z=-.24*cos(p-.41)
    elif mark=='fin':
        elbow.location=(s*1.53,.35-.23*beat,-.02+.18*lag)
        joint.location=(s*1.79,.65-.38*lag,-.43+.28*s*cos(p-1.24))
        joint.rotation_euler=(.45,-s*.27,s*.21)
        torso.rotation_euler.y=.14*sin(p-.54)
    elif mark=='tree':
        elbow.location=(s*1.47,.14-.23*beat,-.39)
        joint.location=(s*1.73,-.18-.34*lag,-.57+.17*s*sin(p-.5))
        joint.rotation_euler=(-.09-.18*lag,-s*.21,s*.28)
        torso.location.x=-.21*sin(p-.61)
        torso.rotation_euler.y=.094*sin(p-.46)
    # Keep the designed gesture but rotate both segments at their joints.
    root=shoulder.location.copy()
    a=elbow.location-root
    d=joint.location-elbow.location
    if fitting:
        reach['arm',s]=reach.get(('arm',s),0)+a.length/(24 if size>=200 else 16)
        reach['hand',s]=reach.get(('hand',s),0)+d.length/(24 if size>=200 else 16)
    else:
        elbow.location=root+a.normalized()*reach['arm',s]
        joint.location=elbow.location+d.normalized()*reach['hand',s]
    link(upper,shoulder.location,elbow.location,.314)
    link(lower,elbow.location,joint.location,.296 if mark!='tree' else .361)

def motion(t):
    p=t*tau
    run=duty<.5 and rig!='crab'
    bob=.14 if run else .093 if rig=='giant' else .059
    freq=1 if run else 2
    torso.location=(.13*sin(p) if rig=='giant' else .043*sin(p),0,hips+bob*cos(freq*p-.37))
    torso.rotation_euler=(bob*sin(freq*p),(.098 if rig=='giant' else .048)*sin(p),.087*sin(p+.28))
    back.rotation_euler=(.072*sin(p+.5),.046*cos(p),.058*sin(p-.85))
    head.location=(0,-.59 if rig=='giant' else -1.14,.67 if rig=='giant' else .16+.051*sin(p*freq-.53))
    head.rotation_euler=(-.23+.08*cos(p*freq-.8),-.055*sin(p),-.11*sin(p-.34))
    if rig=='hound':
        for tail in tails:
            tail.rotation_euler=(.19*sin(p-.82),.15*cos(p),.61*sin(p-.97))
        torso.rotation_euler.x=.21*sin(p-.12)
        head.rotation_euler.x-=.135*sin(p-.41)
        head.location.z+=.235+.106*sin(p)+.044*cos(p+.7)
    if rig=='ram':
        head.rotation_euler.x+=.122*cos(p*freq-.84)
        head.location.z+=.16+.062*cos(p*freq-.27)+.085*sin(p*freq)
        head.location.y+=.105*sin(p*freq-.45)
    if rig=='giant':
        torso.location.x=-.163*sin(p-.36)
        torso.rotation_euler.z=-.129*cos(p-.41)
        head.rotation_euler.z=.115*cos(p-.68)
    for k,o in enumerate(ear):o.rotation_euler.x=.14*sin(p*freq+k-.9)
    for k,o in enumerate(plates):o.rotation_euler.x=.086*sin(freq*p-.62*k)
    for k,w in enumerate(wing):
        w.rotation_euler.y=(1-k*2)*(.28+lift*cos(p+.22*sin(p)))
        w.rotation_euler.z=(1-k*2)*.21*sin(p)
    if rig=='giant':
        for chain in arms:pose_arm(p,*chain)
    else:
        for s,a in arms:
            a.rotation_euler=(s*.26*sin(p-.6)+(.19*cos(2*p) if mark=='saw' else 0),s*.18*cos(p),s*.19*sin(p*2-.61))
    b.context.view_layer.update()
    for s,y,off,chain,shadow in paws:
        u=(t+off)%1
        swing=max(0,(u-duty)/(1-duty))
        h=sin(pi*swing)**2
        x={'giant':.77,'crab':1.76,'shield':1.52,'stilt':1.59}.get(rig,1.05)
        hip=torso.matrix_world@V((s*min(.78,x*.68),y*.79,-.19))
        if rig in ('ram','hound'):x=1.18 if y<0 else 1.07
        foot=V((s*(x+.054*h),y+rate*(u-.5*duty-swing*swing*(3-2*swing)),.14+h*lift*.68))
        if rig=="giant":foot.z+=.11
        d=foot-hip
        pole=V((s*.31,-1,.34)) if rig=='giant' else V((s,.48*y,1.42)) if x>1.4 else V((s*.48,-1 if y<0 else 1,.42))
        knee=planted((s,y),hip,foot,pole)
        top,joint,shin,shoe,toe=chain
        r=.282 if rig=='giant' else .114 if x>1.4 else .192
        link(top,hip,knee,r);joint.location=knee;joint.scale=(r*1.17,)*3
        link(shin,knee,foot,r*.92)
        if rig=='giant' and mark=='iron':
            r=.36
            shoe.rotation_euler.x=.39*sin(tau*swing)*h
        shoe.location=foot;shoe.scale=(r*1.26,r*1.58,r*.92)
        toe.location=foot+V((0,-r*1.18,0));toe.scale=(r*1.13,r*.74,r*.69)
        shadow.location=(foot.x,foot.y,.004);shadow.scale=(r*2.2*(1-.84*h),r*2.74*(1-.84*h),1)
args=sys.argv[sys.argv.index('--')+1:]
for name in [a for a in args if a in roles] or roles:
    rig,color,trim,mark,rate,lift,duty,size=roles[name]
    folder=root/name;folder.mkdir(exist_ok=True,parents=True)
    create()
    calibrate(motion,24 if size>=200 else 16)
    for i in ([3] if 'proof' in args else range(24 if size>=200 else 16)):
        motion(i/(24 if size>=200 else 16))
        scene.render.filepath=str(folder/f'{i:02}.png')
        b.ops.render.render(write_still=True)
    print('Finished',name,flush=True)
