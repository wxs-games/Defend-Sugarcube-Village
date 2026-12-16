# blender -b --factory-startup -t 8 -P Tools/atelier_villagers.py -- [garden] [final]
"""Miniature garden / the forge and garden. Native mesh surfaces in metres, front = -Y."""
import bpy as b, math, sys, os
from math import pi, tau, sin, cos, exp, sqrt
from mathutils import Vector as V, Matrix, Euler
from pathlib import Path
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
base=Path.cwd()
final='final' in sys.argv
out=base/('Docs/MiniatureGarden/Atelier' if final else 'Library/Atelier')
smith='garden' not in sys.argv
role='Smith' if smith else 'Gardener'
out=out/role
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
def sheet(name,m,rows,thick):
    n=len(rows[0]);fs=[]
    for j in range(len(rows)-1):
        for i in range(n-1):
            a=j*n+i;fs.append((a,a+1,a+1+n,a+n))
    o=mesh(name,m,[p for row in rows for p in row],fs,2)
    mod=o.modifiers.new('Tailored thickness','SOLIDIFY');mod.thickness=thick;mod.offset=0
    mod=o.modifiers.new('Soft cut edge','BEVEL');mod.width=thick*.37;mod.segments=3
    return o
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
if smith:
    def dye(m,h):
        m.diffuse_color=col(h)
        m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=col(h)
    dye(skin,'ed9d65');dye(rose,'c76242');dye(hair,'5a281c');dye(root,'432220');dye(hair2,'693020')
    dye(jade,'984021');dye(deep,'412020');dye(mint,'d17a3a');dye(pants,'263647')
    dye(ivory,'33566a');dye(fold,'213344');dye(boot,'4e251e');dye(tan,'ae5629')
    glassblue=mat('Cobalt glass','1b525e',.18,.43)
    reflection=mat('Blue sky','8ad6d9',.23,.14)
    # Broader jaw, a wide rounded nose and a lower, squarer brow.
    profile=[(2.38,.1,.21,-.09),(2.432,.42,.514,-.103),(2.502,.565,.616,-.09),
             (2.609,.724,.701,-.063),(2.76,.816,.746,-.045),(2.95,.88,.784,-.028),
             (3.112,.89,.805,-.014),(3.322,.917,.795),(3.56,.916,.8),
             (3.79,.839,.734),(4.012,.641,.599),(4.13,.095,.082)]
    def shape(x,y,z,a):
        f=max(cos(a),0)**3
        def ga(cx,cz,dx,dz): return exp(-((abs(x)-cx)/dx)**2-((z-cz)/dz)**2)
        y+=f*(.05*ga(.365,3.09,.18,.152)-.19*ga(0,2.975,.148,.119)
              -.063*ga(.469,2.934,.205,.16)-.066*ga(.347,3.28,.34,.083))
        return (x,y,z)
    loft('Sculpted face',skin,[(z,*profile_at(z)) for z in [2.38+1.20*j/96 for j in range(97)]],shape,144,1)
    def mark(m,x,z,w,h,depth=.012,gap=.009):
        return ell(m,(x,front(x,z)-gap,z),(w,depth,h),(0,0,x*1.08))
    def brush(m,r,ps):
        return curve(m,r,[(x,front(x,z)-d,z,k) for x,z,d,k in ps])
    for s in [-1,1]:
        ell(skin,(s*.897,0,2.984),(.197,.153,.21),(0,s*.25,0))
        ell(rose,(s*.949,-.123,2.994),(.104,.053,.132),(0,s*.28,s*.24))
        ell(skin,(s*.907,-.172,2.944),(.066,.039,.063))
        x=s*.365
        mark(iris,x,3.079,.082,.117,.028,.016)
        mark(ink,x,3.092,.068,.083,.016,.036)
        mark(white,x-.022,3.135,.023,.025,.008,.051)
        brush(ink,.017,[(s*u,z,d,k) for u,z,d,k in [(.277,3.121,.028,.04),(.333,3.179,.035,1),(.402,3.181,.032,1),(.471,3.134,.013,.08)]])
        brush(root,.061,[(s*u,z,d,k) for u,z,d,k in [(.155,3.238,.019,.57),(.25,3.263,.038,1.06),(.45,3.325,.043,1.12),(.576,3.315,.03,.74),(.637,3.269,.016,.13)]])
        brush(freckle,.009,[(s*.492,3.055,.009,.1),(s*.562,3.076,.008,.74),(s*.603,3.085,.006,.08)])
        # Dark, tapering sideburns connect the temples to the clipped beard.
        sweep('Sideburn',hair,[(s*.812,-.326,3.655,.136,.094),(s*.844,-.349,3.387,.135,.11),
            (s*.82,-.349,3.068,.13,.107),(s*.777,-.319,2.865,.108,.109),(s*.7,-.36,2.716,.053,.022)])
    ell(skin,(0,-.955,2.969),(.149,.101,.092))
    # Wrap the beard around the jaw with a deliberate opening around the smile.
    def beard(x,y,z,a):
        k=max(0,1-(z-2.225)/.684)
        return (x,y-.116*cos(a)-.193*k-.214*max(0,-cos(a)),z-.294*max(0,cos(a))**7*(1-k)**4+.368*max(0,-cos(a))**2*(.3+.7*k))
    loft('Beard',root,[(2.225,.131,.149),(2.248,.336,.329),(2.339,.492,.505),
            (2.491,.669,.626),(2.665,.774,.7),(2.848,.809,.726),(2.927,.758,.663),(2.873,.586,.579)],beard,80)
    for i in range(-4,5):
        a=i*.281; h=2.196+.253*abs(sin(a))
        lock=sweep('Beard lock',root,[
            (0,-.743,2.666+.208*abs(sin(a)),.078,.06),
            (0,-.779,2.552+.172*abs(sin(a)),.18,.1),
            (-.034,-.758,h+.095,.144,.103),(.065,-.627,h,.004,.007)])
        lock.rotation_euler.z=a
    ell(root,(0,-.761,2.675),(.367,.119,.189))
    # Confident smile, framed by two sculpted moustache wings.
    for j,m in enumerate([ink,white]):
        rows=[]
        for z in range(5):
            row=[]
            for k in range(33):
                t=k/16-1
                zz=2.737+.058*t*t-.094*(1-t*t)*(z/4 if not j else .09+.442*z/4)
                row.append((t*.205,-.907+.083*t*t+.029*(z/4)**2*(1-t*t)-.006*j,zz))
            rows.append(row)
        sheet('Grin',m,rows,.008)
    for s in [-1,1]:
        sweep('Swept moustache',hair,[(s*.005,-.92,2.861,.066,.066),(s*.114,-.929,2.846,.11,.109),
            (s*.264,-.873,2.818,.114,.115),(s*.434,-.764,2.792,.075,.082),
            (s*.558,-.675,2.857,.007,.006)])
        curve(hair2,.016,[(s*.045,-1.01,2.86,.03),(s*.185,-1.007,2.874,.81),(s*.333,-.923,2.825,.1)])
    group('02 / Quiff and brass goggles')
    ell(hair,(0,.157,3.45),(.966,.848,.819))
    ell(root,(0,.334,2.943),(.792,.538,.404))
    for j in range(13):
        a=1.38+j*(tau-2.76)/12
        z=2.615+.43*abs(sin(a))**4+.059*sin(4*a)
        curl=sweep('Cropped hair',hair if j%3==1 else root,[(0,-.851,3.721,.106,.055),
            (0,-.919,3.365,.195,.123),(.05,-.876,z+.137,.185,.126),(.121,-.782,z,.009,.008)])
        curl.rotation_euler.z=a
    # The grooves follow a single swept silhouette from the hairline to the part.
    def crest(x,y,z,a):
        h=(z-3.51)/1.03
        r=(.016*sin(11*a+4*h)+.023*sin(6*a+3*h))*(.65+.32*h)
        return x*(1+r)-.164*h*h,y*(1+r),z-.144*x*h-.059*y
    loft('Short swept crown',hair,[(3.442,.868,.818),(3.555,.962,.901),(3.772,.99,.945),
            (4.006,.913,.889),(4.183,.784,.73),(4.339,.583,.571),(4.417,.253,.27),(4.436,.027,.051)],crest,104)
    for j,(x,y,tip,h,width,shade) in enumerate([(-.65,-.477,-.915,4.27,.201,hair),
        (-.318,-.724,-.859,4.496,.255,hair),(.136,-.788,-.593,4.643,.294,hair2),
        (.433,-.693,-.157,4.495,.234,hair),(.675,-.464,.45,4.232,.174,hair)]):
        sweep('Temple sweep',shade,[(x,y+.122,3.733,.106,.096),
            (x+.069,y,3.944,width,.206),(x+.052,y-.019,4.028+.39*(h-4.16),width*1.18,.225),
            ((x+tip)*.5+.114,y+.078,h-.065,width,.153),
            (tip+.127,y+.24,h-.012,width*.54,.108),(tip,y+.369,h-.045,.007,.009)])
    for s in [-1,1]:
        for j in range(3):
            a=s*(1.36+j*.591)
            curl=sweep('Comb ridge',hair,[(0,-.87,3.493,.085,.05),(0,-.969,3.752,.161,.083),
                (-.049,-.882,3.966,.164,.109),(-.158,-.765,4.126,.099,.075),(-.247,-.587,4.217,.003,.006)])
            curl.rotation_euler.z=a
    def band(a,z,r=0):
        return ((1.022+r)*sin(a),.032-(1.008+r)*cos(a),z+.115*cos(a)+.028*sin(2*a))
    rings('Forge red head wrap',red,[[band(i*tau/88,z,r) for i in range(88)] for z,r in [
        (3.369,-.151),(3.361,-.02),(3.402,.021),(3.515,.002),(3.613,.014),(3.708,-.038),(3.72,-.164)]],2,False)
    trim(coral,.014,lambda a:band(a,3.424,.015))
    trim(boot,.063,lambda a:band(a,3.575,.012))
    for s in [-1,1]:
        a=.351*s
        def glass(o):
            o.matrix_world=Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-.977,3.681))@Matrix.Rotation(-.142,4,'X')@o.matrix_basis
        for depth,rx,rz,m in [(0,.343,.295,sole),(-.046,.315,.272,gold),(-.104,.278,.243,boot),(-.131,.25,.223,brass),(-.145,.227,.197,deep),(-.155,.213,.183,glassblue)]:
            glass(ell(m,(0,depth,0),(rx,.063,rz)))
        for k in range(8):
            q=k*pi/4
            glass(ell(brass,(.293*sin(q),-.082,.248*cos(q)),(.017,.015,.017)))
        glass(curve(reflection,.022,[(-.171,-.196,.033,.08),(-.097,-.207,.116,1),(.01,-.2,.149,.12)]))
        glass(ell(white,(-.114,-.212,.059),(.02,.011,.021)))
        box(tan,(s*1.036,.021,3.577),(.049,.148,.123),.036)
        ell(gold,(s*1.089,.021,3.577),(.02,.072,.072))
    box(boot,(0,-1.052,3.659),(.086,.049,.071),.028)
    box(gold,(0,-1.104,3.667),(.074,.018,.031),.012)
    ell(red,(.135,1.083,3.431),(.183,.144,.157))
    for i in [-1,1]:
        sweep('Kerchief tail',red,[(.12,1.073,3.402,.06,.05),(.127+i*.153,1.137,3.31,.132,.062),(.18+i*.316,1.116,3.155,.091,.058),(.22+i*.353,1.082,3.002+.082*i,.015,.009)])


else:
    def shape(x,y,z,a):
        f=max(cos(a),0)**3
        def ga(cx,cz,dx,dz):return exp(-((abs(x)-cx)/dx)**2-((z-cz)/dz)**2)
        y+=f*(.037*ga(.34,3.103,.225,.159)-.106*ga(0,2.949,.091,.081)-.063*ga(.45,2.922,.26,.162))
        return (x,y,z)
    profile=[(2.439,.06,.10,-.145),(2.46,.222,.267,-.135),(2.52,.439,.458,-.122),(2.60,.621,.579,-.102),(2.70,.758,.674,-.084),(2.82,.851,.755,-.063),(2.95,.9,.795,-.046),(3.08,.918,.811,-.028),(3.23,.926,.816,-.012),(3.42,.91,.799),(3.60,.851,.763),(3.78,.731,.653),(3.99,.449,.411),(4.06,.061,.054)]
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
    # Saffron cotton with real radial darts, folded edge and a botanical pin.
    saffron=mat('Sunflower cotton','e28314',.75,grain=113)
    cuffgold=mat('Ochre facing','c96719',.68,grain=98)
    knotlight=mat('Butter thread','ffe79d',.61)
    def gather(x,y,z,a):
        # Tailor the cap down towards the knot at the nape.
        g=max(0,min(1,(4.333-z)/.84))
        fl=(.026*cos(9*a+z*1.4)+.017*sin(16*a-2*z))*(.79+.31*max(0,-cos(a)))
        for i in [-1,1]:
            for v,c in [(1.48,.71),(1.23,.53),(2.49,-.37)]:
                fl-=.083*exp(-(((a*i-v-c*(z-3.62)+pi)%tau-pi)/.064)**2-((z-3.7)/.32)**2)
        return (x*(1+fl),y*(1+fl)+.064,z+g*(.355*cos(a)-.067*sin(a))+.012*sin(a*5)*g)
    bonnet=loft('Gathered cotton crown',saffron,[(3.259,.966,.927),(3.365,1.033,1.026),(3.546,1.062,1.026),(3.738,1.036,.978),(3.938,.951,.892),(4.155,.722,.69),(4.296,.432,.411),(4.348,.155,.149),(4.35,.015,.016)],gather,96)
    # Follow the actual pleated surface. Keep the stitches clear of the ribbon.
    b.context.view_layer.update()
    shell=bonnet.evaluated_get(b.context.evaluated_depsgraph_get())
    for angle in (-1.84,-.82,.24,1.24,2.37):
        def dart(t,angle=angle):
            a=angle+.093*sin(t*pi)
            polar=.13+t*(1.35-.31*cos(a))
            radial=V((sin(polar)*sin(a),-sin(polar)*cos(a),cos(polar)))
            ok,p,n,_=shell.ray_cast(V((0,.04,3.45))+radial*1.6,-radial)
            assert ok
            return p+n*.004
        curve(cuffgold,.012,[(*dart(i/22),.32+.5*sin(pi*i/22)) for i in range(23)])
    def cuff(a,v,dr=0):
        r=1.055+.034*sin(pi*v)+dr
        return (r*sin(a),.026-r*cos(a),3.266+.364*cos(a)-.067*sin(a)+.183*v+.024*sin(2*a+1.3*v)+.013*sin(4*a))
    rings('Turned headband',cuffgold,[[cuff(tau*j/96,t,d) for j in range(96)] for t,d in [(0,-.074),(0,-.011),(.069,.002),(.26,.004),(.72,0),(.98,0),(1,-.018),(1,-.084)]],2,False)
    trim(knotlight,.015,lambda a:cuff(a,.06,.001))
    rings('Bound ribbon',jade,[[cuff(tau*j/96,v,r) for j in range(96)]
          for v,r in [(.29,0),(.32,.015),(.65,.016),(.72,.0)]],2,False)
    seam(knotlight,.007,lambda t:cuff(t*tau,.51,.019),66)
    trim(knotlight,.011,lambda a:cuff(a,.8,.004))
    # Gathered tails, visible in profile as well as from behind.
    for s in [-1,1]:
        sweep('Kerchief tail',saffron,[(.12,1.028,3.07,.039,.03),(.12+.238*s,1.126,3.05+.188*s,.193,.136),(.12+.456*s,1.208,3.015+.295*s,.174,.093),(.12+.724*s,1.152,3.084+.276*s,.005,.008)])
        curve(fold,.015,[(.12,1.14,3.06,.03),(.12+.282*s,1.244,3.035+.21*s,.84),(.12+.523*s,1.165,3.06+.261*s,.04)])
    ell(cuffgold,(.115,1.119,3.081),(.214,.19,.195),(0,-.356,0))
    curve(fold,.012,[(-.012,1.227,3.178,.2),(.124,1.311,3.085,1),(.268,1.217,3.038,.3)])
    pin=V(cuff(-1.15,.53,.047))
    axis=Matrix.Rotation(-1.15,3,'Z')
    def floral(x,y,z):return pin+axis@V((x,y,z))
    blade(pin,floral(-.296,.004,.224),.096,(-1,-.42,.33),moss,lime)
    blade(pin,floral(.052,.003,.331),.103,(-1,-.42,.3),leaf,lime)
    for k in range(8):
        a=tau*k/8
        ell(ivory,floral(.117*sin(a),-.021,.117*cos(a)),(.055,.052,.096),(0,a,-1.15))
    ell(gold,floral(0,-.065,0),(.09,.069,.091),(0,0,-1.15))
    ell(straw,floral(0,-.114,0),(.061,.027,.062),(0,0,-1.15))
    for j in range(2):
        sweep('Temple sweep',hair if j else hair2,[(-.671,-.574,3.54,.102,.113),
            (-.798,-.477,3.374,.141,.09),(-.877,-.351,3.126-.119*j,.091,.089),
            (-.889,-.226,3.027-.12*j,.052,.042),(-.909,-.165,3.108-.139*j,.004,.005)])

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
if smith:
    # Embossed brass anvil on the chest.
    box(boot,(0,-.438,1.831),(.224,.031,.147),.054)
    box(gold,(0,-.478,1.885),(.125,.01,.026),.008)
    sweep('Horn',gold,[(-.101,-.478,1.88,.025,.011),(-.148,-.478,1.886,.023,.011),(-.195,-.478,1.903,.002,.002)])
    box(gold,(0,-.478,1.826),(.043,.01,.042),.009)
    box(gold,(0,-.478,1.772),(.101,.01,.016),.007)
    for i in [-1,1]:
        ell(gold,(i*.184,-.467,1.739),(.013,.008,.014))

else:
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
if smith:
    # Rivets and two steel punches in the hip pocket.
    for j in range(2):
        a=-.21-.27*j
        box(metal,(-.574-.081*j,-.345,1.52),(.034,.036,.189),.011,(0,a,0))
        box(steel,(-.574-.081*j+.18*sin(a),-.345,1.52+.18*cos(a)),(.047,.044,.034),.009,(0,a,0))
    for j in [-1,1]:
        for k in range(3):
            u=j*(.46+.16*k)
            ell(gold,bib(u,.102,.02),(.021,.019,.021))

else:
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
    sweep('Forearm',skin,[(s*.832,0,1.809,.133),(s*.868,-.036,1.661,.229 if smith else .181),(s*.94,-.121,1.549,.187 if smith else .151),(s*.991,-.244,1.429,.119)],axis=(1,0,0))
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
if smith:
    group('07 / Mallet')
    def tool(o):
        o.matrix_world=Matrix.Translation((1.025,-.335,1.338))@Euler((-.432,-.247,.092)).to_matrix().to_4x4()@o.matrix_basis
    tool(loft('Hickory handle',wood,[(-.819,.103,.102),(-.731,.101,.096),(-.464,.066,.067),(.102,.071,.071),(.251,.085,.087),(.286,.082,.081)]))
    for j in range(10):
        tool(ell(boot if j%2==0 else tan,(0,0,.212-.048*j),(.082,.077,.035)))
    for z in [.253,-.274,-.553,-.621]:
        tool(ell(gold,(0,0,z),(.101,.101,.029)))
    tool(box(metal,(0,0,-.82),(.349,.203,.211),.064))
    for s in [-1,1]:
        tool(box(steel,(s*.347,0,-.82),(.071,.222,.226),.037))
        tool(box(gold,(s*.242,0,-.82),(.023,.211,.215),.016))
        tool(box(steel,(0,.202*s,-.82),(.114,.02,.109),.019,(0,pi/4,0)))
        tool(ell(gold,(0,.226*s,-.82),(.063,.016,.063)))


    # The two villagers have independent proportions. Leave hand and tool transforms matched.
    def fit(i,w,d,h,lift=0):
        collection=next(c for c in b.data.collections if c.name.startswith('%02d /'%i))
        change=Matrix.Translation((0,0,lift))@Matrix.Diagonal((w,d,h,1))
        for ob in collection.objects:ob.matrix_world=change@ob.matrix_basis
    fit(1,1.023,1,1,.392)
    fit(2,1.023,1,1,.392)
    fit(3,1.31,1.19,1.11)
    fit(4,1.32,1.26,1.145)
    fit(5,1.292,1.25,1.146)
    fit(6,1.266,1.248,1.15)
    fit(7,1.266,1.248,1.15)

else:
    group('07 / Garden watering can')
    # A rigid handle passing through the curled fingers.
    def can(o):
        o.matrix_world=Matrix.Translation((1.124,-.358,.794))@Matrix.Rotation(-.23,4,'Z')@o.matrix_basis
    can(curve(boot,.047,[(-.261,0,.311),(-.26,0,.464),(-.184,0,.54),(.196,0,.54),(.262,0,.464),(.262,0,.316)]))
    can(curve(tan,.059,[(-.18,0,.54),(.037,0,.54)]))
    enamel=mat('Deep blue enamel','15638c',.21,.32)
    can(loft('Enamel bucket',enamel,[(-.282,.28,.28),(-.281,.332,.332),(-.218,.344,.344),(.203,.291,.291),(.247,.292,.292),(.272,.259,.259),(.272,.244,.244),(.219,.239,.239)]))
    can(trim(brass,.013,lambda a:(.312*sin(a),.312*cos(a),.064)))
    can(trim(deep,.012,lambda a:(.341*sin(a),.341*cos(a),-.195)))
    can(ell(deep,(0,0,.235),(.251,.251,.014)))
    for z,r in [(-.247,.334),(.231,.284)]:
        can(trim(gold,.018,lambda a:(r*sin(a),r*cos(a),z)))
    for s in [-1,1]:
        can(box(tan,(s*.268,0,.299),(.026,.054,.104),.024))
        can(ell(gold,(s*.291,-.044,.306),(.032,.022,.029)))
    can(sweep('Spout',enamel,[(.217,0,-.151,.112),(.334,0,-.15,.101),(.523,0,.032,.063),(.739,0,.231,.052)]))
    can(ell(gold,(.733,0,.237),(.148,.151,.076),(0,.84,0)))
    can(ell(brass,(.773,0,.27),(.134,.135,.036),(0,.84,0)))
    for k in range(9):
        a=k*tau/9
        can(ell(boot,(.802+.058*cos(a),.086*sin(a),.285-.064*cos(a)),(.011,.011,.011)))
    can(ell(gold,(0,-.323,-.01),(.052,.018,.052)))
    for k in range(7):
        a=tau*k/7
        can(ell(ivory,(.084*sin(a),-.313,-.01+.084*cos(a)),(.031,.019,.06),(0,a,0)))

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
if not smith:
    # Offset the key from the lens to retain form when reduced to village scale.
    for name,p,power,size in [('Window',(3.6,-4.6,6.1),810,2.38),('Sky bounce',(-4.3,-2.5,3.2),119,3.4),
            ('Afternoon rim',(-1.2,3.55,5.5),530,2.17),('Rear bounce',(4,3,3.6),139,3)]:
        ob=b.data.objects[name];ob.location=p;aim(ob,(0,0,2.31));ob.data.energy=power;ob.data.size=size
    sky.inputs[1].default_value=.18
ground=mat('Sandstone','a2bcb2',.84)
cyc=sheet('Seamless sweep',ground,[[(x,y,z) for x in [-20,-12,12,20]] for y,z in [(-13.8,.006),(-12.9,.006),(-8,.006),(2,.006),(3,.006),(4,.006),(6,.4),(8,1.6),(9,3.4),(9,7),(9,14)]],.02)

cam=b.data.cameras.new('Orthographic');camera=b.data.objects.new('View',cam);layer.objects.link(camera);scene.camera=camera
cam.type='ORTHO'
def view(name,a,center,scale,width,height,tilt):
    cyc.rotation_euler.z=a
    camera.location=(14*sin(a),-14*cos(a),center+tilt)
    aim(camera,(0,0,center))
    cam.ortho_scale=scale
    if not smith and name=='Front':camera.location.x+=.157
    if not smith and name=='Back':camera.location.x+=.157
    if name=='Portrait': camera.location+=V((cos(a),sin(a),0))*.154
    scene.render.resolution_x=width;scene.render.resolution_y=height;scene.render.filepath=str(out/(name+'.png'))
    b.ops.render.render(write_still=True)
if __name__ == 'atelier_cast':
    # The motion driver reuses the unposed geometry and sets up its own camera.
    pass
elif 'heads' in sys.argv:
    for name,a in [('face',0),('profile',pi/2),('nape',pi)]:view(name,a,3.32,2.8,640,590,.32)
else:
    w,h=(1600,2000) if final else (600,750)
    for name,a in [('Front',0),('Side',pi/2),('Back',pi),('Portrait',-.47 if smith else -.56)]:
        view(name,a,2.51 if smith else 2.17,5.94 if smith else 5.06,w,h,.78 if name=='Portrait' else .526)
    if final:
        # Keep a self-contained master with the exact generating script.
        code=b.data.texts.new('atelier_villagers.py')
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
        b.ops.wm.save_as_mainfile(filepath=str(out/(role+'.blend')),compress=True)
