# blender -b --factory-startup -t 8 -P Tools/atelier_carpenter.py -- [final]
"""Miniature garden / the acorn joiner. Native mesh surfaces in metres, front = -Y."""
import bpy as b, math, sys, os
from math import pi, tau, sin, cos, exp, sqrt
from mathutils import Vector as V, Matrix, Euler
from pathlib import Path
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
base=Path.cwd()
final='final' in sys.argv
out=base/('Docs/MiniatureGarden/Atelier' if final else 'Library/Atelier')
out.mkdir(parents=True,exist_ok=True)
def col(h):
    return tuple(((c/255+.055)/1.055)**2.4 if c>10 else c/3294.6 for c in bytes.fromhex(h))+(1,)
def mat(name,h,rough=.61,metal=0,grain=0):
    m=b.data.materials.new(name); m.use_nodes=True
    n=m.node_tree.nodes; wire=m.node_tree.links.new
    p=n['Principled BSDF']; p.inputs['Base Color'].default_value=col(h)
    m.diffuse_color=col(h)
    p.inputs['Roughness'].default_value=rough
    p.inputs['Metallic'].default_value=metal
    p.inputs['Specular IOR Level'].default_value=.29
    if grain:
        co=n.new('ShaderNodeTexCoord'); co.location=(-810,0)
        noise=n.new('ShaderNodeTexNoise'); noise.location=(-595,0)
        noise.inputs['Scale'].default_value=grain;noise.inputs['Detail'].default_value=1.7
        wire(co.outputs['Object'],noise.inputs['Vector'])
        bump=n.new('ShaderNodeBump'); bump.location=(-280,-120)
        bump.inputs['Distance'].default_value=.008;bump.inputs['Strength'].default_value=.35
        wire(noise.outputs[0],bump.inputs['Height']);wire(bump.outputs['Normal'],p.inputs['Normal'])
    return m
ivory=mat('Vanilla linen','ffedca',.79,grain=142)
fold=mat('Flax binding','e8b783',.72,grain=110)
thread=mat('Ochre seam','b56934')
straw=mat('Waxed thread','ffce76')
white=mat('Porcelain','fffbed',.37)
skin=mat('Honey peach','ffbb86')
rose=mat('Inner ears','e37d59')
freckle=mat('Cinnamon','b6512f')
face=mat('Painted cheeks','ffbb86')
nt=face.node_tree
paint=nt.nodes.new('ShaderNodeVertexColor');paint.layer_name='Blush';paint.location=(-300,150)
nt.links.new(paint.outputs[0],nt.nodes['Principled BSDF'].inputs[0])
hair=mat('Chestnut','753015',.49)
hair2=mat('Burnished curls','98401a',.48)
glint=mat('Auburn glint','c56123',.49)
root=mat('Deep brown','451c18')
ink=mat('Ink','2a1118')
iris=mat('Molasses','57211b',.34)

eyegraph=iris.node_tree
uv=eyegraph.nodes.new('ShaderNodeTexCoord');uv.location=(-900,0)
sep=eyegraph.nodes.new('ShaderNodeSeparateXYZ');sep.location=(-670,0)
grad=eyegraph.nodes.new('ShaderNodeValToRGB');grad.location=(-402,0)
grad.color_ramp.elements[0].color=col('d76b27')
grad.color_ramp.elements[1].color=col('36131a')
grad.color_ramp.elements[1].position=.58
eyegraph.links.new(uv.outputs['Generated'],sep.inputs[0])
eyegraph.links.new(sep.outputs[2],grad.inputs[0])
eyegraph.links.new(grad.outputs[0],eyegraph.nodes['Principled BSDF'].inputs[0])
tongue=mat('Tongue','fa6a60')
leaf=mat('New leaf','95cb28',.48)
lime=mat('Lime pith','e2f466')
moss=mat('Garden green','319347')
jade=mat('Lagoon canvas','138477',.74,grain=128)
deep=mat('Petrol','095358',.74,grain=120)
mint=mat('Aqua edge','52c5a1')
red=mat('Vermilion','dd3321',.72,grain=110)
coral=mat('Red piping','ff7336')
pants=mat('Cocoa twill','834025',.77,grain=111)
boot=mat('Oiled oxhide','71301d',.51,grain=74)
tan=mat('Saddle leather','bb5b24',.51,grain=70)
sole=mat('Sole','381b1c')
gold=mat('Antique gold','f1a12e',.35,.64)
brass=mat('Champagne bevel','ffda73',.29,.61)
metal=mat('Forged iron','474b62',.41,.55)
steel=mat('Brushed steel','b7c3d0',.32,.59)
wood=mat('Boxwood','d2873e',.5,grain=46)
def group(name):
    global layer
    layer=b.data.collections.new(name); scene.collection.children.link(layer)
def obj(name,me,m):
    ob=b.data.objects.new(name,me);layer.objects.link(ob)
    me.materials.append(m)
    return ob
def mesh(name,m,verts,faces,sub=1):
    me=b.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
    ob=obj(name,me,m)
    for poly in me.polygons:poly.use_smooth=True
    if sub:
        mod=ob.modifiers.new('Silk surface','SUBSURF');mod.levels=1;mod.render_levels=sub
    return ob
def rings(name,m,rows,sub=1,closed=True):
    k=len(rows[0]); n=len(rows)
    fs=[(j*k+i,j*k+(i+1)%k,(j+1)*k+(i+1)%k,(j+1)*k+i) for j in range(n-1) for i in range(k)]
    if closed:fs+=[tuple(reversed(range(k))),tuple(range((n-1)*k,n*k))]
    return mesh(name,m,[p for row in rows for p in row],fs,sub)
def loft(name,m,data,fn=None,n=48,sub=2):
    rows=[]
    for z,w,d,*center in data:
        row=[]
        for j in range(n):
            a=tau*j/n
            x=w*sin(a)+(center[1] if len(center)>1 else 0)
            y=-d*cos(a)+(center[0] if center else 0)
            row.append(fn(x,y,z,a) if fn else (x,y,z))
        rows.append(row)
    return rings(name,m,rows,sub)
def ell(m,p,r,rot=(0,0,0),name=None):
    ob=loft(name or m.name,m,[(sin(a)*r[2],cos(a)*r[0],cos(a)*r[1]) for a in [pi*(i/16-.5) for i in range(1,16)]],n=28,sub=1)
    ob.location=p;ob.rotation_euler=rot
    return ob
def box(m,p,size,bevel=.02,rot=(0,0,0),name=None):
    x,y,z=size
    v=[(i*x,j*y,k*z) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    ob=rings(name or m.name,m,[v[:4],v[4:]],0)
    ob.location=p;ob.rotation_euler=rot
    mod=ob.modifiers.new('Rounded corners','BEVEL');mod.width=bevel;mod.segments=5;mod.harden_normals=True
    ob.modifiers.new('Planar faces','WEIGHTED_NORMAL')
    return ob
def curve(m,r,pts,name=None,loop=False):
    cu=b.data.curves.new(name or m.name,'CURVE');cu.dimensions='3D';cu.resolution_u=6;cu.bevel_depth=r;cu.bevel_resolution=3;cu.use_fill_caps=True
    sp=cu.splines.new('BEZIER');sp.bezier_points.add(len(pts)-1);sp.use_cyclic_u=loop
    for t,p in zip(sp.bezier_points,pts):
        t.co=p[:3];t.handle_left_type=t.handle_right_type='AUTO'
        if len(p)==4:t.radius=p[3]
    return obj(name or m.name,cu,m)
def trim(m,r,fn,n=48):
    return curve(m,r,[fn(j*tau/n) for j in range(n)],loop=True)
def seam(m,r,fn,n=16):
    cu=b.data.curves.new('Hand sewing','CURVE');cu.dimensions='3D';cu.resolution_u=2;cu.bevel_depth=r;cu.bevel_resolution=2
    for j in range(n):
        sp=cu.splines.new('POLY');sp.points.add(2)
        for i in range(3):sp.points[i].co=(*fn((j+.17+.33*i)/n),1)
    return obj('Backstitch',cu,m)
def sweep(name,m,points,axis=(0,-1,0),sub=2,n=16):
    rows=[]
    for j,q in enumerate(points):
        p=V(q[:3]); v=(V(points[min(j+1,len(points)-1)][:3])-V(points[max(j-1,0)][:3])).normalized()
        u=V(axis).cross(v).normalized(); w=v.cross(u)
        rows.append([p+q[3]*cos(tau*i/n)*u+(q[4] if len(q)>4 else q[3])*sin(tau*i/n)*w for i in range(n)])
    return rings(name,m,rows,sub)
def blade(p,tip,width,normal,m,vein):
    v=V(tip)-V(p);u=V(normal).cross(v).normalized(); w=v.cross(u).normalized()
    rows=[]
    for t in [0,.14,.33,.53,.76,.92,1]:
        rows.append([V(p)+t*v+width*max(.002,sin(pi*t)**.86)*(u*cos(a)+w*(.176*sin(a)+.26*(1-abs(cos(a)))))+w*(t*t*.054) for a in [tau*i/16 for i in range(16)]])
    rings('Folded leaf',m,rows,2)
    curve(vein,width*.055,[(*V(p),.65),(*(V(p)+.43*v+w*width*.426),1),(*(V(p)+.91*v+w*(.044+.142*width)),.08)])
def turn(o,origin,angle):
    o.matrix_world=Matrix.Translation(origin)@Matrix.Rotation(angle,4,'Z')@Matrix.Translation(-V(origin))@o.matrix_basis
group('01 / Portrait')
# A dense continuous face with sculpted cheeks, sockets and a very shallow nose.
def shape(x,y,z,a):
    f=max(cos(a),0)**3
    def ga(cx,cz,dx,dz):return exp(-((abs(x)-cx)/dx)**2-((z-cz)/dz)**2)
    y+=f*(.037*ga(.34,3.103,.225,.159)-.106*ga(0,2.949,.091,.081)-.063*ga(.45,2.922,.26,.162))
    return (x,y,z)
profile=[(2.439,.06,.10,-.145),(2.46,.222,.267,-.135),(2.52,.439,.458,-.122),(2.60,.621,.579,-.102),(2.70,.758,.674,-.084),(2.82,.851,.755,-.063),(2.95,.9,.795,-.046),(3.08,.918,.811,-.028),(3.23,.926,.816,-.012),(3.42,.91,.799),(3.60,.851,.763),(3.78,.731,.653),(3.99,.449,.411),(4.06,.061,.054)]
def profile_at(z):
    for j in range(len(profile)-1):
        if profile[j][0]<=z<=profile[j+1][0]:
            t=(z-profile[j][0])/(profile[j+1][0]-profile[j][0])
            def cubic(i):
                def v(k):return (profile[k]+(0,))[i]
                def slope(k):
                    l=max(k-1,0);r=min(k+1,len(profile)-1)
                    return (v(r)-v(l))/(profile[r][0]-profile[l][0])
                h=profile[j+1][0]-profile[j][0]
                return v(j)*(1-3*t*t+2*t**3)+v(j+1)*t*t*(3-2*t)+h*t*(1-t)*((1-t)*slope(j)-t*slope(j+1))
            return tuple(cubic(i) for i in range(1,4))
def front(x,z):
    w,d,cy=profile_at(z);a=math.asin(min(1,max(-1,x/w)))
    return shape(x,cy-d*cos(a),z,a)[1]
head=loft('Peach / continuous cheek surface',face,[(z,*profile_at(z)) for z in [2.439+(4.06-2.439)*j/85 for j in range(86)]],shape,128,1)
att=head.data.color_attributes.new(name='Blush',type='FLOAT_COLOR',domain='POINT')
for v in head.data.vertices:
    x,y,z=v.co
    mix=.86*exp(-((abs(x)-.528)/.188)**2-((z-2.887)/.105)**2) if y<0 else 0
    mix+=.49*exp(-(x/.091)**2-((z-2.948)/.062)**2) if y<0 else 0
    att.data[v.index].color=[a*(1-mix)+c*mix for a,c in zip(col('ffbf8e'),col('ff7655'))]
def mark(m,x,z,w,h,depth=.012,gap=.009):
    return ell(m,(x,front(x,z)-gap,z),(w,depth,h),(0,0,x*1.02))
for s in [-1,1]:
    ell(skin,(s*.899,-.028,2.953),(.20,.145,.228),(0,s*.32,0))
    ell(rose,(s*.946,-.149,2.967),(.111,.044,.139),(0,s*.36,s*.24))
    ell(skin,(s*.907,-.19,2.91),(.063,.029,.067))
    x=s*.358
    eye=mark(iris,x,3.085,.107,.166,.042,.016)

    mark(ink,x,3.108,.079,.12,.012,.049)
    mark(white,x-.028,3.163,.032,.04,.009,.065)
    mark(white,x+.035,3.016,.013,.014,.007,.051)
    def brow(m,r,pts):
        curve(m,r,[(s*xx,front(s*xx,z)-g,z,k) for xx,z,g,k in pts])
    brow(ink,.019,[(.253,3.104,.028,.1),(.28,3.202,.041,.8),(.357,3.252,.042,1),(.436,3.223,.039,.92),(.494,3.163,.009,.06)])
    brow(root,.033,[(.21,3.346,.017,.18),(.308,3.405,.015,1),(.425,3.406,.02,.76),(.497,3.373,.012,.09)])
    for xx,zz,rr in [(.481,2.903,.016),(.563,2.926,.013),(.614,2.887,.011)]:
        mark(freckle,s*xx,zz,rr,rr,.006,.003)
def smile(m,top,bottom,width,offset):
    verts=[];fs=[]
    for i in range(33):
        t=i/16-1;x=t*width
        for j in range(7):
            z=top(t)+(bottom(t)-top(t))*j/6
            verts.append((x,front(x,z)-offset,z))
            if i and j:
                q=len(verts)-1;fs.append((q-8,q-1,q,q-7))
    mesh('Grin',m,verts,fs,1)
smile(ink,lambda t:2.773+.039*t*t,lambda t:2.639+.172*t*t,.196,.012)
smile(white,lambda t:2.767+.028*t*t,lambda t:2.727+.068*t*t,.166,.018)
smile(tongue,lambda t:2.699-.013*t*t,lambda t:2.65+.036*t*t,.099,.019)
curve(root,.013,[(x,front(x,z)-.015,z,k) for x,z,k in [(-.212,2.818,.1),(-.13,2.785,.9),(0,2.774,1),(.13,2.785,.9),(.212,2.818,.1)]])

group('02 / Locks and kerchief')
ell(root,(0,.194,3.236),(.948,.743,.78))
for j in range(12):
    a=1.29+j*(tau-2.58)/11
    lo=2.575+.052*sin(6*a)+.292*max(0,cos(a)*3)
    ob=sweep('Nape locks',hair if j%3 else hair2,[(0,-.731,3.477,.104,.061),(0,-.869,3.303,.226,.124),(.016,-.892,3.017,.227,.147),(-.052,-.821,lo+.063,.155,.102),(-.157,-.764,lo,.006,.009)])
    ob.rotation_euler.z=a
for s in [-1,1]:
    sweep('Temple curl',hair,[(.641*s,-.445,3.575,.12,.13),(.805*s,-.426,3.408,.165,.151),(.819*s,-.392,3.109,.111,.119),(.792*s,-.378,2.978,.01,.015)])
# Unequal locks grouped along one sweep rather than a repeated fringe.
for j,(x,ex,z,w) in enumerate([(-.66,-.835,3.22,.157),(-.42,-.748,3.325,.20),(-.063,-.618,3.451,.207),(.19,-.169,3.389,.214),(.33,.09,3.48,.197),(.38,.707,3.368,.193),(.63,.829,3.223,.163)]):
    pts=[]
    for t,k in [(0,.22),(.22,.93),(.53,1),(.84,.69),(1,.015)]:
        xx=x+(ex-x)*t**1.38;zz=3.739+(z-3.739)*t
        yy=-.86*sqrt(max(.12,1-(xx/.99)**2))+.154*(1-t)**2+.061*abs(xx)
        pts.append((xx,yy,zz,w*k,.129*k))
    sweep('Crescent bangs',hair2 if j in (1,3,5) else hair,pts)
    if j in (1,3,5):
        curve(glint,.014,[(xx-.028,yy-d+.007,zz,k) for (xx,yy,zz,_,d),k in zip(pts[1:4],[.09,1,.07])])
def gather(x,y,z,a):
    # Tailor the cap down towards the knot at the nape.
    g=max(0,min(1,(4.333-z)/.84))
    fl=(.026*cos(9*a+z*1.4)+.017*sin(16*a-2*z))*(.14+max(0,-cos(a)))
    for i in [-1,1]:
        for v,c in [(1.48,.71),(1.23,.53),(2.49,-.37)]:
            fl-=.054*exp(-(((a*i-v-c*(z-3.62)+pi)%tau-pi)/.064)**2-((z-3.7)/.32)**2)
    return (x*(1+fl),y*(1+fl)+.064,z+g*(.355*cos(a)-.067*sin(a))+.012*sin(a*5)*g)
loft('Gathered cotton crown',ivory,[(3.259,.966,.927),(3.365,1.033,1.026),(3.546,1.062,1.026),(3.738,1.036,.978),(3.938,.951,.892),(4.155,.722,.69),(4.296,.432,.411),(4.348,.155,.149),(4.35,.015,.016)],gather,96)
def cuff(a,v,dr=0):
    r=1.055+.034*sin(pi*v)+dr
    return (r*sin(a),.026-r*cos(a),3.232+.364*cos(a)-.067*sin(a)+.217*v+.024*sin(2*a+1.3*v)+.013*sin(4*a))
rings('Turned headband',ivory,[[cuff(tau*j/96,t,d) for j in range(96)] for t,d in [(0,-.074),(0,-.011),(.069,.002),(.26,.004),(.72,0),(.98,0),(1,-.018),(1,-.084)]],2,False)
trim(fold,.012,lambda a:cuff(a,.06,.001))
seam(thread,.006,lambda t:cuff(t*tau,.196,.006),98)
trim(fold,.009,lambda a:cuff(a,.77,.004))
# Gathered tails, visible in profile as well as from behind.
for s in [-1,1]:
    sweep('Kerchief tail',ivory,[(.12,1.028,3.07,.039,.03),(.12+.238*s,1.126,3.05+.188*s,.193,.136),(.12+.456*s,1.208,3.015+.295*s,.174,.093),(.12+.724*s,1.152,3.084+.276*s,.005,.008)])
    curve(fold,.015,[(.12,1.14,3.06,.03),(.12+.282*s,1.244,3.035+.21*s,.84),(.12+.523*s,1.165,3.06+.261*s,.04)])
ell(ivory,(.115,1.119,3.081),(.214,.19,.195),(0,-.356,0))
curve(fold,.012,[(-.012,1.227,3.178,.2),(.124,1.311,3.085,1),(.268,1.217,3.038,.3)])
pin=(.721,-.831,3.634)
blade(pin,(.655,-.798,4.016),.111,(.6,-1,0),leaf,lime)
blade(pin,(1.032,-.658,3.861),.108,(.54,-1,0),moss,lime)
ell(gold,pin,(.091,.063,.091),(0,0,.61))
ell(brass,(.752,-.878,3.648),(.047,.017,.047),(0,0,.61))

group('03 / Quilted trousers and boots')
ell(pants,(0,0,1.169),(.551,.366,.28))
for s in [-1,1]:
    def jog(x,y,z,a):
        q=.037*sin(4*a+z*9)+.018*sin(8*a-z*6)
        return x*(1+q)+s*(.406-.127*z),y*(1+q),z+.034*cos(2*a+z*9)
    loft('Gathered breeches',pants,[(.462,.177,.181),(.609,.185,.185),(.658,.23,.234),(.698,.244,.242),(.72,.207,.226),(.78,.26,.251),(.898,.249,.261),(.96,.278,.286),(1.085,.292,.328),(1.26,.266,.313),(1.346,.219,.202)],jog)
    origin=V((.366*s,0,0))
    start=len(layer.objects)
    def shoe(x,y,z,a):return x+origin.x,y,z
    for m,z,h,w in [(sole,.017,.105,.298),(tan,.103,.052,.301)]:
        loft('Double welt',m,[(z+k*h,w*r,.431*r,-.121) for k,r in [(0,.91),(.06,.994),(.3,1),(.87,1),(1,.956)]],shoe)
    toe=loft('Round toe',boot,[(.133,.284,.409,-.128),(.171,.298,.422,-.123),(.26,.29,.403,-.131),(.334,.26,.337,-.083),(.386,.239,.266,-.033),(.447,.218,.224,0),(.61,.233,.235),(.632,.216,.211)],shoe)
    trim(tan,.01,lambda a:(origin.x+.287*sin(a),-.12-.413*cos(a),.221-.029*cos(a)))
    seam(straw,.006,lambda t:(origin.x+.301*sin(t*tau),-.121-.432*cos(t*tau),.13),36)
    loft('Boot cuff',tan,[(.48,.221,.216),(.496,.246,.248),(.532,.258,.259),(.632,.258,.261),(.66,.239,.237),(.639,.195,.209)],shoe)
    trim(boot,.011,lambda a:(origin.x+.252*sin(a),-.254*cos(a),.529))
    box(gold,(origin.x+s*.244,-.066,.573),(.019,.068,.051),.012)
    box(boot,(origin.x+s*.265,-.066,.573),(.01,.036,.026),.007)
    b.context.view_layer.update()
    upper=toe.evaluated_get(b.context.evaluated_depsgraph_get())
    def eyelet(x,z,d):
        ok,p,n,_=upper.ray_cast((x+origin.x,-1,z),(0,1,0))
        assert ok
        return p+n*d
    for k in range(3):
        z=.313+.065*k
        for i in [-1,1]:
            ell(gold,eyelet(.102*i,z,.005),(.032,.023,.031))
            if k<2:
                curve(straw,.014,[eyelet(.102*i*(1-2*t),z+.065*t,.019+.011*(i+1)*sin(pi*t)) for t in [0,.24,.5,.76,1]])
    for ob in list(layer.objects)[start:]:turn(ob,origin,s*.213)
group('04 / Shirt and red neckerchief')
def fabric(x,y,z,a):
    q=.024*cos(7*a+4*z)+.019*sin(5*a+6*z)
    return x*(1+q),y*(1+q),z+.015*cos(4*a+z*12)
loft('Woven overshirt',ivory,[(1.176,.431,.314),(1.244,.552,.38),(1.39,.511,.355),(1.468,.483,.352),(1.526,.573,.382),(1.573,.565,.379),(1.598,.527,.36),(1.672,.596,.387),(1.837,.567,.39),(2.06,.56,.367),(2.208,.587,.342),(2.319,.446,.294),(2.369,.241,.204)],fabric,72)
ell(skin,(0,0,2.434),(.302,.271,.277))
loft('Neckerchief',red,[(2.276,.34,.317),(2.317,.406,.38),(2.37,.435,.416),(2.415,.402,.358),(2.463,.382,.367),(2.499,.349,.309)],lambda x,y,z,a:(x,y,z-.079*cos(a)+.022*sin(2*a)))
trim(coral,.011,lambda a:(.42*sin(a),-.394*cos(a),2.366-.079*cos(a)+.024*sin(2*a)))
ell(red,(-.203,-.357,2.285),(.126,.097,.108))
for k in [-1,1]:
    sweep('Silk tie',red,[(-.195,-.36,2.283,.039,.02),(-.198+k*.075,-.433,2.223,.081,.04),(-.207+k*.103,-.464,2.133,.075,.033),(-.243+k*.108,-.46,2.011-.048*k,.003,.003)])
group('05 / Carpenters apron')
# Open-backed apron, cut to a continuous curved hem.
def bib(a,t,extra=0):
    w=.695-.097*min(t*2,1)
    d=.51-.066*min(t*2.2,1)-.033*t**7
    end=1.964-1.119*smoothstep(.386,.652,t)
    v=a*end
    rr=.021*sin(6*v+.55*t)*(1-t)**3+extra
    return ((w+rr)*sin(v),-(d+rr)*cos(v),.873+1.31*t+.074*a*a-.081*(1-a*a)*t+.029*cos(4*v)*(1-t))
def smoothstep(lo,hi,x):
    t=max(0,min(1,(x-lo)/(hi-lo)));return t*t*(3-2*t)
def sheet(name,m,rows,thick):
    n=len(rows[0]);fs=[]
    for j in range(len(rows)-1):
        for i in range(n-1):
            a=j*n+i;fs.append((a,a+1,a+1+n,a+n))
    o=mesh(name,m,[p for row in rows for p in row],fs,2)
    mod=o.modifiers.new('Tailored thickness','SOLIDIFY');mod.thickness=thick;mod.offset=0
    mod=o.modifiers.new('Soft cut edge','BEVEL');mod.width=thick*.37;mod.segments=3
    return o
sheet('Teal canvas apron',jade,[[bib(i/32-1,j/32) for i in range(65)] for j in range(33)],.027)
for t in [.007,.995]:
    curve(deep,.018,[bib(j/30-1,t,.004) for j in range(61)])
    seam(straw,.006,lambda a:bib(a*2-1,.045 if t<.2 else .962,.017),46 if t<.2 else 21)
for s in [-1,1]:
    curve(deep,.014,[bib(s,j/30) for j in range(31)])
    # Back braces cross over a diamond-shaped leather keeper.
    straps=[(.339,-.374,2.042),(.357,-.323,2.281),(.379,-.151,2.369),(.375,.112,2.368),(.326,.297,2.261),(.135,.405,2.054),(0,.425,1.951),(-.266,.372,1.656),(-.436,.302,1.432)]
    ob=sheet('Cross brace',tan,[[((x+dx)*s,y+(.034 if s==1 and 4<j<8 else 0),z) for dx in [-.067,-.057,.057,.067]] for j,(x,y,z) in enumerate(straps)],.038)
    for dx in [-.045,.045]:
        curve(boot,.006,[((x+dx)*s,y+(.053 if s==1 and 4<j<8 else .019) if j>3 else y-.019,z) for j,(x,y,z) in enumerate(straps)])
    ell(gold,(s*.35,-.382,2.078),(.062,.032,.062),(0,0,.33*s))
    ell(brass,(s*.351,-.407,2.081),(.027,.017,.028))
box(boot,(0,.479,1.945),(.119,.025,.119),.022,(0,pi/4,0))
ell(gold,(0,.51,1.945),(.042,.017,.042))
box(deep,(0,-.442,1.831),(.212,.032,.142),.03)
box(mint,(0,-.476,1.94),(.206,.009,.014),.009)
for s in [-1,1]:
    blade((0,-.478,1.745),(.124*s,-.453,1.878),.048,(0,-1,0),straw,brass)
loft('Waist belt',boot,[(1.38,.595,.416),(1.381,.638,.486),(1.398,.645,.491),(1.538,.641,.483),(1.552,.622,.47),(1.553,.57,.401)])
for z in [1.413,1.516]:
    seam(tan,.006,lambda a:(.644*sin(tau*a),-.489*cos(tau*a),z),60)
box(gold,(0,-.495,1.466),(.159,.039,.105),.031)
box(boot,(0,-.534,1.466),(.114,.011,.069),.011)
box(brass,(.092,-.552,1.466),(.08,.009,.014),.009)
for i in [-1,1]:
    for j in range(3):ell(sole,(i*(.225+.069*j),-.461+j*.035,1.46),(.019,.009,.019))
    box(tan,(i*.371,.392,1.463),(.053,.023,.111),.013,(0,0,-i*.447))
box(tan,(-.531,-.339,1.273),(.206,.103,.199),.061,(0,0,-.571))
box(boot,(-.586,-.432,1.339),(.215,.043,.106),.039,(0,0,-.571))
ell(gold,(-.61,-.47,1.294),(.037,.019,.037))
for j in range(2):
    a=-.238-.267*j
    ob=box(wood if j==0 else red,(-.568-.079*j,-.353,1.547),(.027,.027,.19),.006,(0,a,0))
    for k in [0,1]:
        ob=box(gold if not k else ivory,(-.568-.079*j+(.176+.027*k)*sin(a),-.353,1.547+(.176+.027*k)*cos(a)),(.03,.03,.014),.005,(0,a,0))
# Rear pocket, patch and a wood rule.
box(deep,(.292,.32,1.187),(.213,.092,.162),.044,(0,0,-.36))
box(mint,(.286,.401,1.312),(.204,.021,.016),.008,(0,0,-.36))
box(boot,(.21,.469,1.337),(.102,.067,.045),.019,(0,0,-.22))
box(boot,(.21,.43,1.308),(.079,.046,.065),.01,(0,0,-.22))
box(wood,(.167,.484,1.467),(.068,.022,.159),.014,(0,-.19,-.18))
for k in range(7):box(boot,(.15-.007*k,.516,1.42+.037*k),(.031 if k%2==0 else .014,.004,.005),.002,(0,-.19,-.18))

group('06 / Rolled sleeves and hands')
for s in [-1,1]:
    sweep('Linen sleeve',ivory,[(s*.404,0,2.244,.099),(s*.553,.01,2.207,.187),(s*.655,.023,2.101,.228),(s*.738,.014,1.968,.204),(s*.788,.014,1.886,.216),(s*.806,.002,1.828,.171),(s*.832,-.012,1.747,.194)])
    for j in range(2):
        ell(fold if j==0 else ivory,(s*(.808+.019*j),-.014,1.82-.072*j),(.225,.218,.112),(.105,-s*.296,0))
    sweep('Forearm',skin,[(s*.832,0,1.809,.133),(s*.868,-.036,1.661,.181),(s*.94,-.121,1.549,.151),(s*.991,-.244,1.429,.119)],axis=(1,0,0))
    ell(boot,(s*.971,-.201,1.478),(.159,.173,.097),(-.79,-s*.433,0))
    ell(gold,(s*.98,-.226,1.453),(.161,.171,.022),(-.79,-s*.433,0))
    if s<0:
        # The free hand hangs open with staggered fingertips.
        ell(skin,(-1.044,-.303,1.335),(.117,.158,.171),(-.33,.263,0))
        for j in range(4):
            y=-.417+j*.069
            h=[1.152,1.11,1.134,1.18][j]
            x=-1.067+.012*j
            sweep('Resting finger',skin,[(x,y+.03,1.354,.044),(x-.044,y,1.269,.049),(x-.041,y-.027,h+.034,.045),(x-.013,y-.023,h,.041),(x+.019,y-.015,h-.01,.017)],axis=(1,0,0))
        sweep('Resting thumb',skin,[(-.994,-.34,1.389,.066),(-.978,-.434,1.363,.078),(-.989,-.488,1.287,.064),(-.992,-.494,1.251,.034),(-.989,-.488,1.24,.008)],axis=(1,0,0))
        continue
    ell(skin,(s*1.019,-.314,1.356),(.159,.164,.184),(.15,s*.12,0))
    for j in range(4):
        z=1.438-j*.066
        x=s*(1.032+.023*sin(j*pi/3))
        sweep('Curled finger',skin,[(s*1.119,-.319,z,.045),(s*1.154,-.391,z,.054),(x,-.488,z-.017,.051),(s*.971,-.487,z-.036,.045),(s*.952,-.459,z-.051,.017)],axis=(0,0,1))
    sweep('Thumb',skin,[(s*.951,-.28,1.393,.061),(s*.911,-.372,1.448,.084),(s*.918,-.449,1.411,.077),(s*.981,-.475,1.367,.061),(s*1.003,-.47,1.35,.012)],axis=(0,0,1))
group('07 / Mallet')
def tool(o):
    o.matrix_world=Matrix.Translation((1.025,-.335,1.338))@Euler((-.42,-.238,.092)).to_matrix().to_4x4()@o.matrix_basis
tool(loft('Hickory handle',wood,[(-.819,.103,.102),(-.731,.101,.096),(-.464,.066,.067),(.102,.071,.071),(.251,.085,.087),(.286,.082,.081)]))
for j in range(10):
    tool(ell(boot if j%2==0 else tan,(0,0,.212-.048*j),(.082,.077,.035)))
for z in [.253,-.274,-.553,-.621]:
    tool(ell(gold,(0,0,z),(.101,.101,.029)))
tool(box(metal,(0,0,-.82),(.364,.182,.178),.064))
for s in [-1,1]:
    tool(box(steel,(s*.347,0,-.82),(.078,.204,.199),.037))
    tool(box(gold,(s*.242,0,-.82),(.019,.185,.179),.016))
    tool(box(steel,(0,.166*s,-.82),(.114,.02,.109),.019,(0,pi/4,0)))
    tool(ell(gold,(0,.191*s,-.82),(.063,.016,.063)))

group('09 / Photography')
b.context.preferences.filepaths.save_version=0
scene.render.engine='CYCLES'
pref=b.context.preferences.addons['cycles'].preferences
pref.compute_device_type='OPTIX';pref.get_devices()
for d in pref.devices:d.use=d.type=='OPTIX'
scene.cycles.device='GPU' if any(d.use for d in pref.devices) else 'CPU'
scene.cycles.samples=64 if final else 8
scene.cycles.use_denoising=True;scene.cycles.max_bounces=5;scene.cycles.use_adaptive_sampling=True
scene.cycles.adaptive_threshold=.022 if final else .07
scene.render.resolution_percentage=100;scene.render.use_persistent_data=True
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=.1
world=b.data.worlds.new('Apricot daylight');scene.world=world;world.use_nodes=True
sky=world.node_tree.nodes['Background'];sky.inputs[0].default_value=col('fff4ee');sky.inputs[1].default_value=.43
def aim(ob,point):
    ob.rotation_euler=(V(point)-ob.location).to_track_quat('-Z','Y').to_euler()
def light(name,p,power,size,h):
    li=b.data.lights.new(name,'AREA');li.energy=power;li.shape='DISK';li.size=size;li.color=col(h)[:3]
    ob=b.data.objects.new(name,li);layer.objects.link(ob);ob.location=p;aim(ob,(0,0,2.5))
light('Window',(-4,-5,7.3),812,3.7,'ffebce')
light('Sky bounce',(4,-3,4.5),275,4,'dbf3ff')
light('Afternoon rim',(2,3.5,5.8),815,3.2,'ffdfad')
light('Rear bounce',(-4,3,3),296,4,'fff1db')
ground=mat('Sandstone','a2bcb2',.84)
cyc=sheet('Seamless sweep',ground,[[(x,y,z) for x in [-20,-12,12,20]] for y,z in [(-13.8,.006),(-12.9,.006),(-8,.006),(2,.006),(3,.006),(4,.006),(6,.4),(8,1.6),(9,3.4),(9,7),(9,14)]],.02)

cam=b.data.cameras.new('Orthographic');camera=b.data.objects.new('View',cam);layer.objects.link(camera);scene.camera=camera
cam.type='ORTHO'
def view(name,a,center,scale,width,height,tilt):
    cyc.rotation_euler.z=a
    camera.location=(14*sin(a),-14*cos(a),center+tilt)
    aim(camera,(0,0,center))
    cam.ortho_scale=scale
    scene.render.resolution_x=width;scene.render.resolution_y=height;scene.render.filepath=str(out/(name+'.png'))
    b.ops.render.render(write_still=True)
if 'heads' in sys.argv:
    for name,a in [('face',0),('profile',pi/2),('nape',pi)]:view(name,a,3.32,2.8,640,590,.32)
else:
    w,h=(1600,2000) if final else (600,750)
    for name,a in [('Front',0),('Side',pi/2),('Back',pi),('Portrait',-.56)]:
        view(name,a,2.17,5.06,w,h,.78 if name=='Portrait' else .526)
    if final:
        # Keep a self-contained master with the exact generating script.
        code=b.data.texts.new('atelier_carpenter.py')
        code.write(Path(__file__).read_text(encoding='utf-8'))
        dep=b.context.evaluated_depsgraph_get()
        counts=[o.evaluated_get(dep).data for o in scene.objects if o.type=='MESH' and o!=cyc]
        print('Evaluated meshes:',len(counts),'polygons:',sum(len(m.polygons) for m in counts))
        for screen in b.data.screens:
            for area in screen.areas:
                if area.type=='VIEW_3D':
                    area.spaces.active.region_3d.view_location=(0,0,2.2)
                    area.spaces.active.region_3d.view_distance=7.6
                    area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
                    area.spaces.active.shading.color_type='MATERIAL'
        scene.render.filepath='//Portrait.png'
        b.ops.wm.save_as_mainfile(filepath=str(out/'Carpenter.blend'),compress=True)
