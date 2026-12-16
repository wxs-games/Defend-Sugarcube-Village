"""Shared garment construction, sculpted faces and hands. All meshes use centimetre-scale trim."""
from atelier import *

def facebase(a,kind):
    # Width, depth and profile have a different silhouette for every villager.
    specs={
      'Pip':('d98b5c','b65841','412633','6e3c34','f0ae76',.82,.739,.325,.036,.113,.096),
      'Fern':('f4b584','df7253','80371e','b85222','fbcb8e',.883,.796,.378,.018,.134,.103),
      'Hazel':('eeb488','d57a57','827985','ddd9db','f4cc9c',.908,.818,.356,.014,.092,.071),
      'Kit':('ec9d6b','c96041','38202b','60342b','f4b279',.86,.76,.349,.029,.11,.096)}
    sk,cheek,brow,lock,hi,w,d,a.eyeX,a.eyeZ,eh,ew=specs[kind]
    a.skin=mat('Sunlit complexion',sk,.59)
    a.rose=mat('Blush',cheek,.68)
    a.hair=mat('Roots',brow,.5,grain=68)
    a.hair2=mat('Locks',lock,.48,grain=93)
    a.glow=mat('Cheek highlight',hi,.61)
    a.eye=mat('Brown iris','54221d',.29)
    a.glint=mat('Iris caramel','b86324',.31)
    a.freckle=mat('Freckles','974329',.64)
    senior=kind=='Hazel';teen=kind=='Fern';sport=kind=='Pip'
    z0=-.679 if teen else -.708 if sport else -.743
    chin=.437 if sport else .366 if teen else .464
    # The cheeks, eye sockets and muzzle are modelled in one surface.
    profile=[(z0,.09,.11,-.09),(z0+.045,chin,.439,-.094),
             (-.526,.691 if sport else .667,.635,-.054),(-.364,.842,.764,-.036),
             (-.208,.95,.89,-.025),(.061,1,.99,0),(.252,.998,.988,.012),
             (.472,.93,.929,.04),(.717,.742,.731,.044),(.878,.452,.441,.05),(.939,.064,.069,.048)]
    def rad(z):
        z=min(profile[-1][0],max(profile[0][0],z))
        for idx,(_v,_,_,_) in enumerate(profile[:-1]):
            z1=profile[idx+1][0]
            if z>z1:continue
            z0=profile[idx][0];t=(z-z0)/(z1-z0)
            def interp(j):
                def slope(k):
                    lo=max(k-1,0);hi=min(k+1,len(profile)-1)
                    return (profile[hi][j]-profile[lo][j])/(profile[hi][0]-profile[lo][0])
                return (1-t)**2*(1+2*t)*profile[idx][j]+t*t*(3-2*t)*profile[idx+1][j]+(z1-z0)*t*(1-t)*((1-t)*slope(idx)-t*slope(idx+1))
            return interp(1)*w,interp(2)*d,interp(3)
    def sculpt(x,y,z,ang):
        def spot(xx,zz,sx,sz):return exp(-((abs(x)-xx)/sx)**2-((z-zz)/sz)**2)
        y+=max(0,cos(ang))**2*(.048*spot(a.eyeX,a.eyeZ,.17,.14)-.068*spot(.45,-.148,.21,.143)
            -.147*spot(0,-.122,.145,.111)-.06*spot(.032,-.338,.33,.213)-.036*spot(.359,.213,.26,.077))
        return x,y,z
    def front(x,z):
        ww,dd,cy=rad(z);u=asin(max(-1,min(1,x/ww)))
        return sculpt(x,cy-dd*cos(u),z,u)[1]
    a.front=front
    def spot(m,x,z,rx,rz,ry,gap):
        return ell(m,(x,front(x,z)-gap,z),(rx,ry,rz),(0,0,x*1.135))
    def stroke(m,r,points):
        return curve(m,r,[(x,front(x,z)-g,z,f) for x,z,g,f in points])
    a.part('Head')
    surface=mat('Faces | soft painted blush',sk)
    attr=surface.node_tree.nodes.new('ShaderNodeVertexColor');attr.layer_name='Flush'
    surface.node_tree.links.new(attr.outputs[0],surface.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    ob=loft('Single cheek and brow surface',surface,[(z,*rad(z)) for z in [z0+(.938-z0)*j/72 for j in range(73)]],sculpt,108,1)
    tint=ob.data.color_attributes.new(name='Flush',type='FLOAT_COLOR',domain='POINT')
    base,tip=col(sk),col(cheek)
    for vert in ob.data.vertices:
        x,y,z=vert.co
        wt=.64*exp(-((abs(x)-.49)/.207)**2-((z+.164)/.146)**2)*u01(-y*3)
        tint.data[vert.index].color=tuple(l+(r-l)*wt for l,r in zip(base,tip))
    for s in (-1,1):
        ell(a.skin,(s*w*.97,.006,-.082),(.168,.133,.219),(0,-s*.24,0))
        ell(a.rose,(s*(w+.041),-.094,-.078),(.096,.05,.128),(0,-s*.18,s*.24))
        ell(a.skin,(s*(w+.008),-.138,-.13),(.054,.033,.061))
        if not senior:
            for j,(dx,dz) in enumerate([(.402,-.153),(.472,-.126),(.532,-.172),(.571,-.128)]):
                spot(a.freckle,dx*s,dz,.014+.003*(j%2),.016,.008,.009)
        if senior or teen:
            ball(gold,((w+.043)*s,-.091,-.277),.065)
            ball(edge,((w+.044)*s,-.134,-.259),.021)
    spot(a.skin,0,-.126,.122 if sport else .105,.074,.072,-.013)
    if senior:
        for s in (-1,1):
            stroke(a.rose,.013,[(s*.51,-.072,.015,.1),(s*.58,-.061,.016,1),(s*.644,-.043,.013,.06)])
    for s in (-1,1):
        k=side(s);x=s*a.eyeX;z=a.eyeZ
        a.part('Eye'+k)
        spot(a.eye,x,z,ew,eh,.039,.019)
        spot(ink,x,z+.019,.84*ew,.807*eh,.037,.035)
        spot(a.glint,x+.009*s,z-eh*.59,.51*ew,.176*eh,.015,.045)
        spot(white,x-.023,z+.047,.025,.028,.012,.07)
        spot(white,x+.019,z-.023,.01,.01,.008,.067)
        stroke(ink,.019,[(x-s*ew*.92,z+.055,.038,.03),(x-s*ew*.36,z+eh*.94,.04,.88),
            (x+s*ew*.53,z+eh*.86,.04,1),(x+s*ew*1.22,z+.066,.018,.1)])
        if teen:stroke(ink,.024,[(x+s*.041,z+.096,.045,.67),(x+s*.109,z+.089,.032,1),(x+s*.169,z+.146,.021,.02)])
        a.part('Brow'+k)
        q=-.043 if sport else .023 if senior else -.004
        stroke(a.hair,.053 if sport else .037,[(x-.169*s,z+.193+q,.026,.42),(x-.059*s,z+.232+q*.53,.034,1.16),
            (x+.076*s,z+.236,.03,1),(x+s*.194,z+.187-q*.3,.026,.11)])
    a.lipZ=-.343
    a.part('Smile')
    # A shallow smile is the resting expression. The cheeks remain still as the jaw opens.
    width=.201 if sport else .153 if senior else .167
    for m,low,high,f in [(ink,.035,-.013,1),(a.rose,.028,.012,.72)]:
        rows=[]
        for i in range(5):
            row=[]
            for j in range(21):
                u=j/10-1;x=width*u*f
                z=a.lipZ+(.053 if not senior else .034)*u*u-((1-i/4)*low+i/4*high)*(1-u*u)
                row.append((x,front(x,z)-(.021 if m==ink else .026),z))
            rows.append(row)
        sheet('Upturned mouth',m,rows,.006)
    for s in (-1,1):
        stroke(a.freckle,.009,[(s*(width-.008),a.lipZ+.034,.015,.15),
                    (s*(width+.026),a.lipZ+.063,.011,1),(s*(width+.048),a.lipZ+.068,.009,.02)])

def shoes(a,s,color,tip,solemat=sole,sport=False):
    a.part('Boot'+side(s))
    # Rings taper at both ends of the last, with a swept upward toe.
    def last(x,y,z,u):return x*(1-.09*cos(u)),y,z+.056*max(0,cos(u))**7
    loft('Stacked outsole',solemat,[(-.272,.166,.286,-.11),(-.272,.238,.396,-.11),
        (-.249,.249,.421,-.11),(-.191,.247,.419,-.11),(-.174,.214,.374,-.113)],last,n=40,sub=2)
    loft('Last | rounded toe and heel',color,[(-.212,.215,.364,-.118),(-.188,.253,.414,-.112),
        (-.099,.251,.41,-.109),(-.013,.238,.368,-.086),(.046,.202,.239,-.026),(.131,.212,.214,.004),
        (.179,.207,.209,.003),(.181,.136,.126)],last,n=44,sub=2)
    roll(tip,.136,.202,.202,.026)
    trim(tip,.014,lambda u:(.25*(1-.09*cos(u))*sin(u),-.111-.411*cos(u),-.158+.056*max(0,cos(u))**7))
    for j in range(3):
        yy=-.335+j*.055;z=.026+j*.035
        for sign in (-1,1):
            ball(gold,(.126*sign,yy+.064,z-.003),.028)
        line(vanilla,.016,(-.13,yy+.06,z),(-.058,yy,z+.024),(.095,yy+.034,z+.013),(.13,yy+.06,z))
    if sport:
        ell(vanilla,(0,-.358,-.073),(.223,.158,.099))
        for j in range(3):
            line(tip,.018,(s*.219,-.147+.054*j,-.123),(s*.245,-.195+.057*j,-.007),(s*.21,-.184+.057*j,.035))

def legs(a,cloth,sock,shoe,trimcol,sport=False):
    for s in (-1,1):
        k=side(s);a.part('Thigh'+k)
        seg(cloth,'Trouser leg',[(-.13,.156),(-.04,.227),(.17,.249),(.39,.227),(.69,.201),
            (.745,.212),(.89,.214),(.955,.187),(1.036,.154)])
        if sport:
            seg(trimcol,'Boxing shorts welt',[(.727,.197),(.746,.224),(.812,.226),(.849,.202)])
        a.part('Knee'+k);ball(a.skin if sport else cloth,(0,0,0),.166 if sport else .192)
        a.part('Shin'+k)
        seg(a.skin if sport else cloth,'Calf',[(-.04,.146),(.12,.18),(.28,.192),(.64,.155),(.91,.142),(1.02,.148)])
        seg(sock,'Ridged stocking',[(.28,.166),(.314,.201),(.39,.206),(.435,.193),(.71,.19),(.82,.184),(.94,.153)])
        for z in (.346,.423):
            seg(trimcol,'Sock band',[(z,.199),(z+.013,.211),(z+.049,.209),(z+.06,.197)])
        shoes(a,s,shoe,trimcol,solemat=vanilla if sport else sole,sport=sport)

def sleeves(a,cloth,trimcol,fore=vanilla,short=False,gloved=False):
    for s in (-1,1):
        k=side(s)
        a.part('Shoulder'+k);ell(cloth,(0,0,0),(.203,.192,.199))
        a.part('Sleeve'+k)
        seg(cloth,'Inset sleeve',[(-.018,.201),(.081,.209),(.23,.223),(.448,.218),(.64,.197),(.724,.209),(.83,.193),(.935,.169),(1,.15)])
        seg(trimcol,'Sleeve binding',[(.704,.197),(.735,.222),(.792,.221),(.835,.192)])
        a.part('Elbow'+k);ball(a.skin if short else cloth,(0,0,0),.149 if short else .167)
        a.part('Cuff'+k)
        seg(a.skin if short else fore,'Tapered forearm',[(-.035,.133),(.063,.154),(.182,.169),
            (.367,.158),(.612,.135),(.804,.116),(.941,.12),(1.067,.099)])
        if not short or gloved:
            seg(trimcol if not gloved else fore,'Pressed cuff',[(.609,.131),(.62,.158),(.668,.182),(.891,.164),(.936,.158),(.957,.107)])
            for z in (.675,.777,.86):roll(fold if gloved else edge,z,.172-(z-.67)*.085,.172-(z-.67)*.085,.01)

def grip(a,s,tone=None,open_hand=False):
    # Wrist is the origin. Fingers wrap toward the camera around a local X grip.
    k=side(s);a.part('Hand'+k)
    m=tone or a.skin
    ell(m,(0,-.078,.006),(.155,.173,.131))
    for j in range(4):
        x=(j-1.5)*.071
        if open_hand:
            y=-.308+.036*abs(j-1.4)
            line(m,.048,(x,-.117,.014),(x*1.32,-.207,.021),(x*1.53,y,.024,.92))
            ball(m,(x*1.53,y,.024),.043)
        else:
            line(m,.049,(x,-.159,.069),(x,-.218,.026),(x,-.203,-.053),(x,-.134,-.101,.91))
    ell(m,(-s*.14,-.156,.064),(.074,.137,.071),(.13,0,-s*.44))

def standard_pose(a,base,torso,ankles,feet):
    a.key('Coat',torso)
    a.key('Hips',base)
    for s in (-1,1):
        a.leg(s,p(base,s*.312,0,0),ankles[s],feet[s],(s*.28,-1,.053))

def lapel(m,x,y,z,s):
    rows=[[(x+s*(.27*(1-v)-.04*u),y-.047*v-.011*sin(u*pi),z-u*.42-.17*v+.21*v*u) for v in (0,.1,.5,.9,1)] for u in (0,.1,.5,.9,1)]
    sheet('Lapel',m,rows,.029)
