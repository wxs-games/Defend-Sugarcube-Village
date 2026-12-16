"""Bake the miniature villagers. Run from project root with Python, ModernGL, numpy, scipy and Pillow."""
import sys
from pathlib import Path
from math import pi, sin, cos, sqrt
import numpy as np
import moderngl as gl
from PIL import Image
from scipy.ndimage import minimum_filter

ctx=gl.create_standalone_context()
import os
N=int(os.getenv('GARDEN_SIZE',576))
depth=ctx.depth_texture((N,N))
fb=ctx.framebuffer(ctx.texture((N,N),4),depth)
fb.use()
ctx.enable(gl.DEPTH_TEST)
prog=ctx.program(vertex_shader="""#version 330
in vec3 p;
in vec3 n;
uniform mat4 m;
out vec3 normal;
void main(){
 vec3 v=(m*vec4(p,1)).xyz;
 gl_Position=vec4((v.x-.14)/1.50,(v.y-1.08)/1.50,-v.z*.25,1.);
 normal=transpose(inverse(mat3(m)))*n;
}""",fragment_shader="""#version 330
in vec3 normal;
uniform vec3 tint;
out vec4 color;
void main(){
 vec3 n=normalize(normal);
 float d=dot(n,normalize(vec3(-.32,.82,.66)));
 float skin=smoothstep(.8,1.,tint.r)*(1.-smoothstep(.58,.76,tint.b));
 vec3 shade=mix(vec3(.65,.55,.61),vec3(.99,.74,.72),skin);
 vec3 c=tint*mix(shade,vec3(1.,.99,.96),smoothstep(-.15,.01,d));
 c*=.89+.11*smoothstep(-.1,.83,d);
 c+=vec3(.085,.075,.046)*smoothstep(.76,.80,d);
 c+=vec3(.158,.121,.065)*smoothstep(.945,.96,dot(n,normalize(vec3(-.35,.54,.78))));
 c+=vec3(.21,.145,.068)*smoothstep(.76,.88,dot(n,normalize(vec3(.85,.4,-.32))));
 color=vec4(c,1.);
}""")
def mesh(e):
    u,v=np.mgrid[-pi/2:pi/2:29j,0:2*pi:49j]
    a=np.stack([np.cos(u)*np.sin(v),np.sin(u),np.cos(u)*np.cos(v)],-1)
    data=np.concatenate([np.sign(a)*abs(a)**k for k in (e,2-e)],-1)
    ix=np.arange(29*49).reshape(29,49)[:-1,:-1,None]+[0,1,49,49,50,1]
    return ctx.vertex_array(prog,[(ctx.buffer(data.astype('f4')),'3f 3f','p','n')],ctx.buffer(ix.astype('i4')))
shapes=[mesh(e) for e in [1,.34,.62]]
V=np.array
def T(x,y,z):
    m=np.eye(4)
    m[:3,3]=x,y,z
    return m
def R(axis,a):
    i,j=(axis+1)%3,(axis+2)%3
    m=np.eye(4)
    m[i,i]=m[j,j]=cos(a)
    m[i,j]=-sin(a)
    m[j,i]=sin(a)
    return m
def X(a):return R(0,a)
def Y(a):return R(1,a)
def Z(a):return R(2,a)
def part(m,size,c,k=0):
    prog['m'].write((m@np.diag([*size,1])).T.astype('f4').tobytes())
    prog['tint'].value=tuple(i/255 for i in bytes.fromhex(c))
    shapes[k].render()
def ball(m,p,s,c,k=0):part(m@T(*p),s,c,k)
def link(m,a,b,r,c,k=2):
    d=V(b)-a
    l=np.linalg.norm(d)
    f=d/l
    u=np.cross(f,[0,0,1] if abs(f[2])<.96 else [1,0,0])
    u/=np.linalg.norm(u)
    q=T(*((V(a)+b)*.5))
    q[:3,:3]=np.stack([u,f,np.cross(u,f)],1)
    part(m@q,(r,l*.5+r*.26,r),c,k)
def smooth(a,b,t):
    u=min(1,max(0,(t-a)/(b-a)))
    return u*u*(3-2*u)
ink='342031'; hair='673321'; skin='ffbc80'; cream='fff1ce'; teal='148f81'; gold='ffb530'; red='ea4830'; blue='3382b2'; boot='924426'
def head(h,hat,t,girl,hero):
    ball(h,(0,0,.02),(.474,.428,.462),skin)
    ball(h,(0,.105,-.065),(.508,.436,.475),hair)
    blink=1-.93*max(0,1-abs(t-.81)*20)
    for i in (-1,1):
        ball(h,(i*.457,-.06,.045),(.092,.113,.091),skin)
        ball(h,(i*.494,-.066,.095),(.046,.063,.041),'dc724a')
        cheek=h@Y(i*.397)
        ball(cheek,(0,-.033,.481),(.044,.085*blink,.021),ink)
        if blink>.55:ball(cheek,(-.009,.002,.502),(.015,.018,.009),'ffffff')
        part(cheek@T(0,.091,.468)@Z(i*.19),(.072,.018,.016),hair)
        ball(h@Y(i*.615),(0,-.13,.449),(.079,.037,.014),'fc8664')
        ball(h,(i*.385,.136,.25),(.104,.207,.116),hair)
        if girl:
            ball(h,(i*.386,-.119,-.292),(.157,.182,.147),red)
            ball(h,(i*.41,-.246,-.34),(.19,.215,.173),hair)
        link(h,(0,-.202,.425),(.064*i,-.177,.433),.014,ink)
    ball(h,(0,-.121,.469),(.037,.031,.033),'ffa068')
    for j in range(-2,3):
        part(h@Y(j*.34)@T(0,.236,.404)@Z(-.44),(.128,.137+.032*cos(j*4),.086),hair)
    cap=h@T(0,.245,-.028)@Z(.075)
    ball(cap,(0,.097,0),(.549,.357,.551),hat)
    ball(cap,(0,.017,0),(.554,.097,.566),hat,2)
    ball(cap,(0,-.043,0),(.547,.029,.553),cream if hat!=cream else 'e4ae68')
    if hero:
        ball(cap,(0,.003,.373),(.51,.047,.354),red)
        for i in (-1,1):
            lens=cap@Y(i*.38)
            for z,r,c in [(.49,.195,boot),(.518,.169,gold),(.54,.14,'215477'),(.555,.11,'67cee3')]:
                ball(lens,(0,.168,z),(r,r,.047),c)
    else:
        ball(cap,(0,.057,-.542),(.136,.129,.125),hat)
        for i in (-1,1):
            part(cap@T(.076*i,.08+i*.114,-.677)@X(.58*i),(.097,.082,.195),hat)
        for a in [-1.54,-.77,0,.77,1.54]:
            for b in [.38,.53,.68]:
                ball(cap@Y(a),(0,.097+.358*sin(b),.55*cos(b)),(.012,.011,.013),cream if hat!=cream else 'ce945b')
def actor(role,t):
    smith=role=='Smith'; gym=role=='Boxer'; hero=role=='Scout'
    girl=role in ('Guide','Grower')
    hat=dict(Smith=cream,Boxer=blue,Scout=red,Guide='f89c2c',Grower=gold,Porter=teal,Watch=blue,Mail=red)[role]
    cloth=teal if smith or girl or hero else '285786'
    a=2*pi*t
    strike=smooth(.35,.55,t)-smooth(.61,.95,t)
    wind=smooth(.04,.35,t)-smooth(.35,.55,t)
    bend=.43*strike-.18*wind if smith else .04*sin(a)
    reach=smooth(.16,.34,t)-smooth(.39,.68,t)
    pour=smooth(.13,.38,t)-smooth(.68,.91,t)
    if gym:bend=.36*reach-.08*sin(a)
    if role=='Grower':bend=.24*pour
    if role=='Porter':bend=.14
    if role=='Mail':bend=.15*pour
    run=role in ('Scout','Porter')
    swing=sin(a) if run else 0
    offset=.05*abs(swing) if run else .019*cos(a)
    hip=.55+offset
    root=X(.137)@T(-.39 if role=='Porter' else 0,0,0)@Y(1.13 if not hero else .79)
    body=T(0,hip,0)@X(bend)
    torso=root@body
    for i in (-1,1):
        foot=V([i*.188,.116+.17*max(0,i*cos(a)) if run else .116,i*(.315*swing if run else .123)])
        knee=foot*.46+V([i*.09,hip*.5,.078])
        link(root,(i*.139,hip,0),knee,.128,cloth)
        link(root,knee,foot,.114,boot)
        ball(root,foot+[0,.105,0],(.143,.069,.15),'b96832',2)
        ball(root,foot+[0,0,.047],(.148,.119,.204),boot,2)
        ball(root,foot+[0,-.079,.047],(.149,.044,.209),'482736',2)
    ball(torso,(0,.248,0),(.31,.34,.24),cream)
    ball(torso,(0,.056,0),(.318,.236,.247),cloth,2)
    for i in (-1,1):
        link(torso,(i*.168,.483,.091),(i*.168,.143,.231),.052,cloth)
        ball(torso,(i*.168,.239,.225),(.04,.04,.025),gold)
    ball(torso,(0,.118,.236),(.129,.078,.025),boot,1)
    ball(torso,(0,.509,0),(.312,.095,.256),teal if hero else red)
    h=body@T(0,.946,.039)@X(.12+.13*strike if smith else .04)@Y(-.22)
    if role=='Watch':h=body@T(0,.946,.039)@Y(-.16+.45*sin(a))@X(-.12*cos(a))
    if role=='Guide':h=h@Z(.15*sin(a))@Y(.19*cos(a))
    if role=='Porter':
        cart=root@T(0,.41,1.03)
        for j in (-1,1):
            link(cart,(j*.286,.307,-.66),(j*.286,-.066,.41),.047,boot)
            wheel=cart@T(.331*j,-.175,.19)@X(a)
            ball(wheel,(0,0,0),(.078,.224,.224),ink)
            ball(wheel,(.045*j,0,0),(.068,.173,.173),gold)
            for ang in (0,pi/3,2*pi/3):
                part(wheel@X(ang)@T(.115*j,0,0),(.019,.163,.026),boot,1)
            ball(wheel,(.135*j,0,0),(.045,.068,.068),cream)
        ball(cart,(0,.1,0),(.358,.165,.429),'ce5b26',1)
        ball(cart,(0,.247,0),(.39,.04,.451),gold,1)
        for j in (-1,1):
            for k in (-1,1):
                part(cart@T(j*.166,.384,k*.18)@X(.14*k),(.163,.154,.173),cream,1)
        part(cart@T(0,.586,0)@Z(.19),(.162,.151,.158),'fff8e2',1)
    head(root@h,hat,t,girl,hero)
    for i in (-1,1):
        shoulder=(body@V([i*.279,.396,0,1]))[:3]
        if smith:
            tool=T(0,.842+.435*wind-.28*strike,.603+.115*wind+.087*strike)@X(.72-.71*wind+1.39*strike)
            hand=(tool@V([i*.087,i*.092,0,1]))[:3]
            if i==1:
                link(root@tool,(0,-.23,0),(0,.41,0),.054,boot)
                ball(root@tool,(0,.402,0),(.151,.114,.184),'536481',1)
                for j in (-1,1):ball(root@tool,(0,.402,j*.178),(.152,.115,.045),'c5d3db',1)
        elif gym:
            hand=V([i*.24,1.052+.075*i+.045*sin(a),.504+(.605*reach if i==-1 else -.17*reach)])
            ball(root,hand,(.195,.19,.195),red,2)
            ball(root,hand+[0,0,-.135],(.151,.139,.082),gold,2)
            ball(root,hand+[i*.115,-.064,-.019],(.111,.117,.124),'b32a25')
        elif role=='Watch':
            scope=h@T(-.171,-.035,.531)
            hand=(scope@V([.16*i,-.125,.23+.126*i,1]))[:3]
            if i==1:
                for z,r,l,c in [(.03,.103,.092,boot),(.282,.122,.207,'245379'),(.507,.151,.161,'b56427'),(.663,.177,.057,gold),(.701,.137,.034,'183656'),(.734,.088,.012,'58ddf7')]:
                    ball(root@scope,(0,0,z),(r,r,l),c,2)
        elif role=='Porter':hand=V([i*.286,.717,.37])
        elif role=='Grower':
            can=T(0,.596+.211*pour,.614+.069*pour)@X(.99*pour)
            hand=(can@V([.205*i,.199,-.114,1]))[:3]
            if i==1:
                ball(root@can,(0,0,0),(.247,.217,.243),'3ea8b3',2)
                ball(root@can,(0,.179,0),(.26,.047,.253),teal)
                ball(root@can,(0,.211,0),(.212,.018,.211),'13546a')
                link(root@can,(0,-.074,.14),(0,.196,.608),.065,teal)
                ball(root@can,(0,.2,.609),(.119,.12,.085),gold)
                for j in (-1,1):
                    link(root@can,(j*.201,.11,-.098),(j*.201,.329,-.098),.031,gold)
                link(root@can,(-.201,.329,-.098),(.201,.329,-.098),.033,gold)
                ball(root@can,(-.244,0,0),(.022,.085,.085),cream)
                if .33<t<.74:
                    for j in range(5):
                        u=(4*t+j*.2)%1
                        pos=(can@V([0,.2,.609,1]))[:3]
                        ball(root,pos+[sin(23*j)*.052,-.072-.506*u*u,.08+.18*u],(.031,.055,.038),'6ce4ff')
        elif role=='Guide':
            hand=V([-.49-.18*pour-.13*sin(3*a)*pour,.73+.631*pour,.29+.119*pour]) if i<0 else V([.246,.688,.196])
        elif role=='Mail':
            letter=T(0,.771+.239*pour,.418+.278*pour)@X(-.24+.542*pour)@Y(-.46)
            hand=(letter@V([.252*i,-.061,0,1]))[:3]
            if i==1:
                ball(root@letter,(0,0,0),(.273,.166,.027),cream,1)
                for j in (-1,1):
                    link(root@letter,(0,-.036,.031),(.25*j,.142,.031),.012,'c38142')
                ball(root@letter,(0,-.026,.036),(.064,.064,.023),red)
        else:hand=V([i*.349,.624+.1*abs(swing),.08-i*.352*swing])
        v=hand-shoulder
        elbow=(shoulder+hand)/2+V([i*.11,-.19,-.07])*sqrt(max(0,1-(np.linalg.norm(v)/.71)**2))
        link(root,shoulder,elbow,.115,cream)
        link(root,elbow,hand,.087,skin)
        ball(root,elbow,(.123,.102,.114),cloth)
        if gym:continue
        ball(root,hand,(.114,.118,.119),skin)
        ball(root,hand+[0,.078,.062],(.055,.063,.057),skin)
def render(role,t):
    fb.clear()
    actor(role,t)
    rgba=np.frombuffer(fb.read(components=4),np.uint8).reshape(N,N,4).copy()
    z=np.frombuffer(depth.read(),np.float32).reshape(N,N)
    edge=(z-minimum_filter(z,7)>.028)
    rgba[edge]=[58,32,37,255]
    return Image.fromarray(rgba[::-1])
roles=['Smith','Grower','Boxer','Mail','Guide','Watch','Scout','Porter']
if __name__=='__main__':
    if '--bake' in sys.argv:
        dest=Path('Library/CastBake')
        dest.mkdir(exist_ok=True)
        for role in roles:
            sheet=Image.new('RGBA',(1536,768))
            for i in range(32):
                frame=render(role,i/32)
                x,y,r,b=frame.getbbox()
                if min(x,y,N-r,N-b)<6:raise ValueError((role,i,frame.getbbox()))
                sheet.paste(frame.resize((192,192),Image.Resampling.LANCZOS),(192*(i%8),192*(i//8)))
            sheet.save(dest/(role+'.png'))
            print(role,flush=True)
    else:
        sheet=Image.new('RGBA',(960,1536),'#ffce7b')
        for j,role in enumerate(roles):
            for i,t in enumerate([0,.195,.35,.55,.8]):
                sheet.alpha_composite(render(role,t).resize((192,192)),(192*i,192*j))
        sheet.save('Library/cast.png')
