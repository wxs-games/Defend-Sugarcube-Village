# blender -b --factory-startup -t 8 -P Tools/atelier_scout.py -- [final]
"""Miniature garden / redcap scout / ranger study. Native mesh surfaces in metres, front = -Y."""
import bpy as b, math, sys, os
from math import pi, tau, sin, cos, exp, sqrt
from mathutils import Vector as V, Matrix, Euler
from pathlib import Path
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
base=Path.cwd()
final='final' in sys.argv
out=base/('Docs/MiniatureGarden/Atelier' if final else 'Library/Atelier')/'Scout-Ranger'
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
skin=mat('Honey peach','eea566')
rose=mat('Inner ears','e37d59')
freckle=mat('Cinnamon','b6512f')
face=mat('Painted cheeks','eea566')
nt=face.node_tree
paint=nt.nodes.new('ShaderNodeVertexColor');paint.layer_name='Blush';paint.location=(-300,150)
nt.links.new(paint.outputs[0],nt.nodes['Principled BSDF'].inputs[0])
hair=mat('Chestnut','512219',.49)
hair2=mat('Burnished curls','722c12',.48)
glint=mat('Auburn glint','a44a1b',.49)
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
    y+=f*(.048*ga(.34,3.103,.23,.144)-.092*ga(0,2.962,.108,.089)-.026*ga(.48,2.955,.258,.162)-.034*ga(.354,3.262,.201,.078)-.032*ga(0,2.575,.322,.09))
    return (x,y,z)
profile=[(2.439,.06,.10,-.145),(2.46,.298,.347,-.171),(2.52,.514,.506,-.169),(2.60,.657,.596,-.136),(2.70,.759,.68,-.091),(2.82,.813,.722,-.073),(2.95,.872,.784,-.049),(3.08,.918,.811,-.028),(3.23,.926,.816,-.012),(3.42,.91,.799),(3.60,.851,.763),(3.78,.731,.653),(3.99,.449,.411),(4.06,.061,.054)]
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
    mix=.24*exp(-((abs(x)-.528)/.188)**2-((z-2.887)/.105)**2) if y<0 else 0
    mix+=.29*exp(-(x/.091)**2-((z-2.948)/.062)**2) if y<0 else 0
    att.data[v.index].color=[a*(1-mix)+c*mix for a,c in zip(col('f3ad72'),col('ff8057'))]
def mark(m,x,z,w,h,depth=.012,gap=.009):
    return ell(m,(x,front(x,z)-gap,z),(w,depth,h),(0,0,x*1.02))
for s in [-1,1]:
    ell(skin,(s*.899,-.028,2.953),(.20,.145,.228),(0,s*.32,0))
    ell(rose,(s*.957,-.147,2.967),(.111,.044,.139),(0,s*.36,s*.24))
    ell(skin,(s*.927,-.168,2.917),(.051,.031,.052))
def sheet(name,m,rows,thick):
    n=len(rows[0]);fs=[]
    for j in range(len(rows)-1):
        for i in range(n-1):
            a=j*n+i;fs.append((a,a+1,a+1+n,a+n))
    o=mesh(name,m,[p for row in rows for p in row],fs,2)
    mod=o.modifiers.new('Tailored thickness','SOLIDIFY');mod.thickness=thick;mod.offset=0
    mod=o.modifiers.new('Soft cut edge','BEVEL');mod.width=thick*.37;mod.segments=3
    return o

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

# Curved eyes sit inside the cheek sculpt. Lids and brows follow the sockets.
spark=mat('Catchlights','fffefa',.25)
pr=spark.node_tree.nodes['Principled BSDF']
pr.inputs['Emission Color'].default_value=col('fffbe4')
pr.inputs['Emission Strength'].default_value=.57
for s in [-1,1]:
    # Fit the lids to the skull and taper the outer canthus. The iris is
    # drawn in the same local coordinates, clipped by both eyelids.
    def lid(t):
        arch=max(0,1-t*t)**.59
        return (3.085+.05*t+.118*arch,3.085+.05*t-.151*arch)
    def sclera(t,f):
        hi,lo=lid(t)
        x=s*(.379+t*.186)
        z=lo+(hi-lo)*f
        relief=.009+.053*(1-t*t)*4*f*(1-f)
        return x,front(x,z)-relief,z
    sheet('Eye white',white,[[sclera(t/22,f/14) for f in range(15)] for t in range(-22,23)],.005)
    def pupil(m,rad,height,dx,dz,gap):
        rows=[]
        for j in range(33):
            u=-1+2*j/32
            t=(dx+u*rad)/.186
            hi,lo=lid(t)
            z0=3.095+dz
            h=height*sqrt(max(0,1-u*u))
            z1=max(lo+.002,min(hi-.002,z0-h))
            z2=max(z1,min(hi-.002,z0+h))
            row=[]
            for i in range(11):
                x,y,z=sclera(t,((z1+(z2-z1)*i/10)-lo)/(hi-lo))
                row.append((x,y-gap,z))
            rows.append(row)
        sheet('Iris inlay',m,rows,.002)
    pupil(iris,.099,.134,-.029,-.019,.006)
    pupil(ink,.066,.098,-.029,.008,.011)
    pupil(spark,.021,.023,-.029-.033*s,.025,.016)
    curve(ink,.017,[(*sclera(t,1),k) for t,k in [(-1,.09),(-.78,.74),(-.35,1),(.05,1),(.49,.94),(.86,.72),(1,.07)]])
    brow=[]
    for x,z,w in [(.147,3.239,.008),(.18,3.234,.044),(.26,3.253,.056),(.405,3.301,.056),(.492,3.32,.038),(.594,3.288,.002)]:
        z+=.029*(s==1)
        brow.append((s*x,front(s*x,z)-.024,z,w,.026))
    sweep('Straight brow',root,brow,n=12)
for x,z,r in [(.494,2.923,.011),(.573,2.945,.016),(.623,2.904,.011)]:
    mark(freckle,x,z,r,r,.007,.004)
for i in [-1,1]:
    rows=[]
    for t in [-1,-.96,-.85,-.53,0,.53,.85,.96,1]:
        row=[]
        for u in [-1,-.78,0,.78,1]:
            x=-.557+t*.054*i+u*.035; z=2.876+t*.09-u*.021*i
            row.append((x,front(x,z)-.018-.007*i,z))
        rows.append(row)
    sheet('Linen patch',ivory if i==1 else fold,rows,.009)
def grin(t):return 2.784+.046*t*t+.047*t
smile(ink,grin,lambda t:grin(t)-.112*(1-t*t),.302,.007)
smile(white,lambda t:grin(t*.873)-.013,lambda t:grin(t*.873)-.013-.072*(1-t*t),.263,.012)
curve(root,.011,[(.302*t,front(.302*t,grin(t))-.011,grin(t),k) for t,k in [(-1,.05),(-.65,.89),(0,1),(.5,.94),(1,.05)]])
group('02 / Wind-swept locks')
ell(root,(0,.194,3.236),(.936,.732,.641))
for j in range(12):
    a=1.895+j*(tau-3.79)/11
    lo=2.794+.073*sin(6*a)+.292*max(0,cos(a)*3)
    ob=sweep('Nape locks',hair if j%3 else hair2,[(0,-.731,3.477,.104,.061),(0,-.869,3.303,.226,.124),(.016,-.892,3.017,.227,.147),(-.054,-.887,lo+.057,.121,.088),(-.203,-.974,lo+.117,.004,.005)])
    ob.rotation_euler.z=a
for s in [-1,1]:
    sweep('Temple curl',hair,[(.641*s,-.445,3.575,.12,.13),(.805*s,-.426,3.408,.165,.151),(.819*s,-.392,3.109,.111,.119),(.863*s,-.353,3.016,.01,.015)])
# Unequal locks grouped along one sweep rather than a repeated fringe.
for j,(x,ex,z,w) in enumerate([(-.63,-.853,3.272,.128),(-.42,-.778,3.385,.18),(-.033,-.524,3.41,.174),(.25,-.16,3.31,.197),(.433,.069,3.438,.164),(.414,.753,3.39,.176),(.636,.866,3.299,.133)]):
    pts=[]
    for t,k in [(0,.22),(.22,.93),(.53,1),(.77,.53),(1,.015)]:
        xx=x+(ex-x)*t**1.38;zz=3.739+(z-3.739)*t
        yy=-.86*sqrt(max(.12,1-(xx/.99)**2))+.154*(1-t)**2+.061*abs(xx)
        pts.append((xx,yy,zz,w*k,.129*k))
    sweep('Crescent bangs',hair2 if j in (1,3,5) else hair,pts)
    if j in (1,3,5):
        curve(glint,.014,[(xx-.028,yy-d+.007,zz,k) for (xx,yy,zz,_,d),k in zip(pts[1:4],[.09,1,.07])])

for s in [-1,1]:
    for j in range(2):
        sweep('Flyaway',hair if not j else hair2,[(s*.531,-.537,3.58,.177,.116),(s*.718,-.492,3.455,.198,.165),
            (s*.889,-.361,3.254+.15*j,.151,.127),(s*(1.04+.045*j),-.21,3.241+.093*j,.067,.059),
            (s*(1.124+.041*j),-.164,3.302+.146*j,.002,.003)])

ell(hair,(0,.026,3.549),(.997,.937,.439))
group('03 / Salvaged crown')
paintred=mat('Poppy enamel','e82b16',.315,.14)
rim=mat('Rolled rim','ae1913',.283,.27)
lemon=mat('Sprout badge','ffdb77',.42,.07)
glass=mat('Sun amber','db7218',.171,.24)
shader=glass.node_tree.nodes['Principled BSDF']
shader.inputs['Coat Weight'].default_value=.69
shader.inputs['Coat Roughness'].default_value=.149
nt=glass.node_tree
gradient=nt.nodes.new('ShaderNodeValToRGB'); gradient.location=(-239,328)
gradient.color_ramp.elements[0].color=col('ffcc58')
gradient.color_ramp.elements[1].color=col('543519')
coord=nt.nodes.new('ShaderNodeTexCoord');coord.location=(-663,230)
split=nt.nodes.new('ShaderNodeSeparateXYZ');split.location=(-430,228)
nt.links.new(coord.outputs['Generated'],split.inputs[0])
nt.links.new(split.outputs['Z'],gradient.inputs[0]);nt.links.new(gradient.outputs[0],shader.inputs[0])
def flute(a,z):return 1+(.041*cos(24*a)+.006*sin(48*a))*max(0,min(1,(.245-z)/.208))
def edge(a,z,r):return (r*flute(a,z)*sin(a),-r*flute(a,z)*cos(a),z+.007*cos(24*a))
loft('Pressed tin cap',paintred,[(-.082,.843,.843),(-.081,1.105,1.105),(-.049,1.12,1.12),
       (.032,1.114,1.114),(.135,1.082,1.082),(.248,1.057,1.057),(.412,.996,.996),(.581,.889,.889),
       (.767,.701,.701),(.899,.448,.448),(.953,.223,.223),(.967,.076,.076),(.967,.005,.005)],
       lambda x,y,z,a:(x*flute(a,z),y*flute(a,z),z+.007*cos(24*a)*max(0,1-4*z)),288,2)
trim(rim,.021,lambda a:edge(a,-.056,1.111),288)
trim(coral,.007,lambda a:edge(a,-.023,1.121),288)
loft('Pilot strap',boot,[(.088,1.037,1.037),(.093,1.141,1.141),(.131,1.145,1.145),(.252,1.103,1.103),(.285,1.093,1.093),(.293,.978,.978)],n=112)
for z,r in [(.128,1.144),(.248,1.112)]:
    seam(thread,.006,lambda t:(r*sin(tau*t),-r*cos(tau*t),z),79)
for s in [-1,1]:
    for a in [.876,1.532,2.231,2.965]:
        turn(ell(gold,(0,-1.123,.182),(.043,.026,.045)),(0,0,0),s*a)
    for m,y,w,h in [(gold,-1.124,.142,.122),(boot,-1.153,.093,.071)]:
        turn(box(m,(0,y,.19),(w,.033,h),.029),(0,0,0),s*1.162)
    turn(box(brass,(.049,-1.188,.193),(.067,.013,.021),.011),(0,0,0),s*1.162)
    first=len(layer.objects)
    for m,r,depth,y in [(sole,.345,.086,.0),(tan,.322,.081,.062),(gold,.303,.063,.123),(brass,.27,.041,.173),(root,.234,.022,.201)]:
        ob=loft('Goggle bezel',m,[(-depth,r*.89,r*.89),(-depth,r,r),(-depth*.63,r,r),(depth*.68,r,r),(depth,r*.96,r*.96),(depth,r*.01,r*.01)],n=72)
        ob.rotation_euler.x=pi/2;ob.location.y=-y
    for m,r,y,d in [(thread,.336,.039,.012),(brass,.301,.149,.009),(gold,.215,.227,.012)]:
        trim(m,d,lambda a:(r*sin(a),-y,r*cos(a)))
    ell(glass,(0,-.209,0),(.219,.084,.219))
    ell(spark,(-.094,-.278,.087),(.032,.009,.046),(-.24,0,-.23))
    ell(spark,(-.052,-.276,.132),(.015,.009,.014))
    for j in range(8):
        a=tau*j/8
        ell(brass,(.28*cos(a),-.19,.28*sin(a)),(.012,.012,.012))
    for ob in list(layer.objects)[first:]:
        ob.matrix_world=Matrix.Rotation(s*.322,4,'Z')@Matrix.Translation((0,-1.104,.205))@Matrix.Rotation(-.178,4,'X')@ob.matrix_basis
box(boot,(0,-1.181,.204),(.149,.059,.066),.041)
box(gold,(0,-1.219,.211),(.092,.029,.042),.02)
for s in [-1,1]:
    sweep('Sprout enamel',lemon,[(0,-.861,.616,.002,.004),(.041*s,-.838,.649,.047,.011),
        (.103*s,-.771,.708,.069,.014),(.167*s,-.693,.753,.048,.013),(.231*s,-.612,.795,.001,.002)],(0,-.7,.7))
curve(lemon,.018,[(0,-.914,.524,.81),(0,-.883,.581,1),(0,-.845,.639,.73)])
for ob in layer.objects:
    ob.matrix_world=Matrix.Translation((0,.068,3.497))@Matrix.Rotation(-.187,4,'X')@Matrix.Rotation(.083,4,'Y')@ob.matrix_basis
for c in list(scene.collection.children):
    for ob in c.objects:
        ob.matrix_world=Matrix.Translation((0,-.044,2.646))@Matrix.Rotation(.064,4,'Z')@Matrix.Diagonal((.934,.953,.974,1))@Matrix.Translation((0,0,-2.439))@ob.matrix_basis


group('04 / Breeches and trekking boots')
ell(pants,(0,.02,1.441),(.55,.349,.295))
for s in [-1,1]:
    def jog(x,y,z,a):
        q=.044*sin(5*a+z*9)+.017*sin(8*a-z*6)
        return x*(1+q)+s*(.455-.37*(z-1.12)),y*(1+q),z+.024*cos(2*a+z*9)
    loft('Sun shorts',pants,[(1.03,.231,.219),(1.129,.283,.267),(1.206,.312,.299),(1.274,.296,.31),(1.356,.348,.326),(1.411,.323,.311),(1.488,.316,.311),(1.62,.236,.297)],jog)
    # Keep the ankle and its rolled sock on the same axis through the cuff.
    loft('Summer legs',skin,[(.509,.18,.177,.096*s-.023,s*.538),(.745,.187,.17,.096*s-.027,s*.533),(.814,.19,.177,.096*s-.027,s*.533),(.886,.229,.218,-.023+.072*s,s*.516),(1.11,.209,.199,0,s*.458),(1.223,.204,.187,0,s*.446)])
    loft('Turn up',tan,[(1.012,.211,.206),(1.015,.307,.301),(1.045,.34,.325),(1.144,.332,.318),(1.208,.34,.325),(1.223,.289,.279)],lambda x,y,z,a:(x+.455*s,y,z+.05*sin(a)*s))
    seam(fold,.005,lambda t:(.337*sin(t*tau)+.455*s,-.325*cos(t*tau),1.073+.05*sin(t*tau)*s),27)
    origin=V((.556*s,0,0))
    foot_start=len(layer.objects)
    loft('Ribbed sock',ivory,[(.577,.212,.201),(.656,.244,.232),(.721,.233,.225),(.793,.254,.236),(.816,.247,.23),(.821,.196,.181)],lambda x,y,z,a:(x+origin.x-.023*s,y-.027,z))
    for z in [.684,.751]:
        trim(fold,.011,lambda a:(.239*sin(a)+origin.x-.023*s,-.232*cos(a)-.027,z+.008*cos(3*a)))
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
                curve(gold,.02,[eyelet(.102*i*(1-2*t),z+.065*t,.019+.011*(i+1)*sin(pi*t)) for t in [0,.24,.5,.76,1]])
    for ob in list(layer.objects)[start:]:turn(ob,origin,s*.305-.095)

    for ob in list(layer.objects)[foot_start:]:ob.location.y+=s*.096
group('05 / Field vest and linen')
lagoon=mat('Sea green wool','104e50',.68,grain=135)
edging=mat('Seafoam seam','1f9487',.62)
def fabric(x,y,z,a):
    q=.028*cos(7*a+4*z)+.019*sin(5*a+6*z)
    return x*(1+q),y*(1+q),z+.021*cos(4*a+z*12)
loft('Field jacket',lagoon,[(1.446,.511,.329),(1.456,.642,.442),(1.518,.641,.439),(1.708,.559,.414),
    (1.819,.553,.415),(1.899,.579,.412),(1.967,.571,.401),(2.188,.649,.388),(2.312,.691,.347),(2.432,.518,.314),(2.48,.25,.221)],fabric,72)
trim(deep,.014,lambda a:fabric(.637*sin(a),-.442*cos(a),1.491,a))
ell(skin,(0,0,2.481),(.31,.292,.299))
for s in [-1,1]:
    curve(deep,.014,[(.12*s,-.44,1.483),(.035*s,-.434,1.637),(.03*s,-.416,1.964),(.026*s,-.396,2.218)])
    sweep('Shawl lapel',deep,[(0,-.394,1.947,.001,.002),(.123*s,-.423,2.134,.087,.023),
        (.211*s,-.371,2.262,.127,.032),(.32*s,-.269,2.387,.085,.04),(.378*s,-.132,2.429,.019,.024)])
    if s>0:
        for j in range(3):ell(gold,(.008,-.436+j*.011,1.621+j*.177),(.039,.021,.04))
    upper_start=len(layer.objects)
    sweep('Puffed linen',ivory,[(.367*s,0,2.296,.098),(.519*s,.014,2.285,.232),(.611*s,-.009,2.239,.243),
        (.732*s,-.008,2.116,.24),(.759*s,-.022,2.091,.195),(.824*s,-.031,2.041,.222),(.902*s,-.035,1.988,.187)])
    for j in range(2):
        ell(fold if not j else ivory,((.798+j*.044)*s,-.024,2.056-.045*j),(.245,.244,.103),(0,-s*.846,0))
    ell(skin,(s*.96,-.068,1.925),(.181,.181,.181))
    sweep('Bent forearm',skin,[(s*.893,-.024,1.998,.161),(s*1.001,-.076,1.921,.217),
        (s*.938,-.179,1.843,.196),(s*.815,-.29,1.784,.156),(s*.646,-.41,1.733,.144)],axis=(0,0,1))
    def cuff(t,r):
        return (s*(.922-.232*t),-.193-.2*t,1.844-.108*t,r)
    sweep('Leather wrist guard',boot,[cuff(.146,.165),cuff(.176,.193),cuff(.24,.193),cuff(.736,.188),cuff(.817,.151)],axis=(0,0,1))
    for t in [.201,.697]:
        sweep('Binding',tan,[cuff(t,.183),cuff(t+.03,.198),cuff(t+.079,.184)],axis=(0,0,1))
    ell(gold,(s*.911,-.437,1.816),(.038,.036,.038))
    hand=len(layer.objects)
    ell(skin,(.017*s,.009,0),(.203,.152,.166))
    for j in range(4):
        x=(j-1.5)*.075
        h=[.089,.117,.108,.078][j]
        sweep('Fingers',skin,[(x,-.04,.059,.041),(x,-.114,.066,.056),(x,-.149,-.029,.052),
            (x,-.131,-h,.049),(x,-.062,-h-.032,.033),(x,-.039,-h-.007,.016)],axis=(1,0,0))
    sweep('Thumb',skin,[(-.149*s,0,.007,.066),(-.171*s,-.066,.063,.079),(-.099*s,-.142,.102,.069),
                       (-.043*s,-.149,.084,.039),(-.019*s,-.147,.078,.009)],axis=(0,0,1))
    for ob in list(layer.objects)[hand:]:
        ob.matrix_world=Matrix.Translation((.586*s,-.428,1.706))@Matrix.Rotation(-s*.552,4,'Y')@ob.matrix_basis
    for ob in list(layer.objects)[upper_start:]:
        ob.matrix_world=Matrix.Diagonal((1.095,1,1,1))@ob.matrix_basis
group('06 / Silk scarf')
silk=mat('Spearmint silk','009e89',.52,grain=210)
loft('Wrap',jade,[(2.297,.334,.351),(2.357,.543,.461),(2.407,.59,.5),(2.464,.511,.465),
     (2.49,.574,.475),(2.551,.588,.462),(2.64,.532,.45),(2.718,.419,.381)],lambda x,y,z,a:(x,y,z-.075*cos(a)+.051*sin(2*a)),80)
trim(silk,.017,lambda a:(.561*sin(a),-.475*cos(a),2.511-.074*cos(a)+.051*sin(2*a)))
ell(jade,(-.499,.178,2.481),(.186,.165,.163))
for j in range(2):
    rows=[]
    for x,y,z,width in [(-.493,.186,2.492,.014),(-.744,.312,2.548-.122*j,.103),(-1.126,.341,2.606-.276*j,.199),
                (-1.395,.214,2.55-.306*j,.166),(-1.682+.12*j,.123,2.591-.502*j,.084),(-1.851+.137*j,.102,2.702-.649*j,.001)]:
        rows.append([(x+u*.021,y+width*(.229*cos(u*3.52)+u*.31),z+width*u) for u in [-1,-.83,-.51,-.14,.193,.562,.844,1]])
    sheet('Windblown silk',silk if j else jade,rows,.029)
    curve(mint,.009,[(*r[1],.1 if k in (0,5) else 1) for k,r in enumerate(rows)])


group('07 / Nut carrier')
bag=mat('Acorn russet','c37023',.47,grain=95)
piping=mat('Honey leather','db8d3a',.55,grain=94)
strap=[(-.61,-.318,1.541),(-.417,-.408,1.716),(-.041,-.474,1.975),(.259,-.427,2.24),
       (.371,-.38,2.347),(.398,-.29,2.427),(.4,.037,2.419),(.37,.264,2.391),(.331,.377,2.32),(.254,.403,2.236),(.053,.448,2.031),
       (-.339,.422,1.778),(-.553,.384,1.629),(-.65,.25,1.55),(-.703,.034,1.529),(-.637,-.247,1.55)]
sweep('Crossbody',tan,[(*p,.105,.036) for p in strap])
for i in [-1,1]:
    curve(piping,.006,[(x+.053*i,y-.034,z-.064*i) for x,y,z in strap[:4]])
    curve(piping,.006,[(x+.053*i,y+.033,z-.061*i) for x,y,z in strap[8:13]])
box(gold,(.158,-.479,2.138),(.148,.033,.152),.027,(0,-.752,0))
box(boot,(.158,-.512,2.138),(.099,.022,.094),.018,(0,-.752,0))
box(brass,(.206,-.551,2.178),(.086,.008,.016),.007,(0,-.752,0))
start=len(layer.objects)
loft('Acorn',bag,[(-.383,.001,.001),(-.312,.099,.096),(-.244,.223,.222),(-.078,.291,.287),
      (.084,.3,.287),(.177,.203,.178),(.217,.032,.036)])
ell(boot,(0,0,.122),(.341,.333,.197))
for j in range(3):
    rad=[.324,.309,.25][j]
    for k in range(16):
        a=(k+.5*(j%2))*tau/16
        ob=box(boot if k%2 else pants,(0,-rad,.083+.075*j),(.055,.021,.055),.019,(0,.759,0))
        ob.matrix_world=Matrix.Rotation(a,4,'Z')@ob.matrix_basis
trim(piping,.018,lambda a:(.328*sin(a),-.322*cos(a),.049))
for i in [-1,1]:
    blade((0,-.279,-.154),(.151*i,-.204,-.02),.043,(0,-1,0),lemon,straw)
for ob in list(layer.objects)[start:]:
    ob.matrix_world=Matrix.Translation((-.672,-.216,1.351))@Matrix.Rotation(-.392,4,'Z')@Matrix.Rotation(.328,4,'Y')@ob.matrix_basis

group('09 / Photography')
b.context.preferences.filepaths.save_version=0
scene.render.engine='CYCLES'
pref=b.context.preferences.addons['cycles'].preferences
if final:pref.compute_device_type='OPTIX';pref.get_devices()
for d in pref.devices:d.use=d.type=='OPTIX'
scene.cycles.device='GPU' if final and any(d.use for d in pref.devices) else 'CPU'
print('Cycles:',scene.cycles.device,[(d.name,d.use) for d in pref.devices])
scene.cycles.samples=48 if final else 5
scene.cycles.use_denoising=True;scene.cycles.max_bounces=5;scene.cycles.use_adaptive_sampling=True
scene.cycles.adaptive_threshold=.022 if final else .07
scene.render.resolution_percentage=100;scene.render.use_persistent_data=True
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=-.045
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
    for name,a in [('face',0),('profile',pi/2),('nape',pi)]:view(name,a,3.61,3.1,720,650,.63)
else:
    w,h=(1600,2000) if final else (600,750)
    angles=[('Front',0),('Portrait',-.56)]
    if final:angles=[angles[0],('Side',pi/2),('Back',pi),angles[1]]
    for name,a in angles:
        view(name,a,2.34,5.32,w,h,.78 if name=='Portrait' else .526)
    if final:
        # Keep a self-contained master with the exact generating script.
        code=b.data.texts.new('atelier_scout.py')
        code.write(Path(__file__).read_text(encoding='utf-8'))
        dep=b.context.evaluated_depsgraph_get()
        counts=[o.evaluated_get(dep).data for o in scene.objects if o.type=='MESH' and o!=cyc]
        print('Evaluated meshes:',len(counts),'polygons:',sum(len(m.polygons) for m in counts))
        for screen in b.data.screens:
            for area in screen.areas:
                if area.type=='VIEW_3D':
                    area.spaces.active.region_3d.view_location=(0,0,2.34)
                    area.spaces.active.region_3d.view_distance=7.6
                    area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
                    area.spaces.active.shading.color_type='MATERIAL'
        scene.render.filepath='//Portrait.png'
        b.ops.wm.save_as_mainfile(filepath=str(out/'Scout.blend'),compress=True)
