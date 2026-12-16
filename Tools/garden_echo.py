"""Blender -b Scout.blend -P Tools/garden_echo.py -- [proof] or -b -P ... -- atlas smith [proof]."""
from pathlib import Path
import sys
root=Path.cwd()
duke='smith' in sys.argv
folder2=root/'Library/Echo' / ('Duke' if duke else 'Milo')
folder2.mkdir(parents=True,exist_ok=True)
master=root/'Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend'
if not duke:
    exec((root/'Tools/atelier_scout_motion.py').read_text(encoding='utf8').split('review=[')[0])
    crown=parts(3)
    # Complete the hidden crown of the head when the helmet comes off.
    hairbase=parts(2)[-1]
    bind[hairbase]=T(0,0,.058)@pivot((0,0,3.7),scale(1,1,1.28))@bind[hairbase]
    locks=[o for o in parts(2) if o.name.startswith('Crescent bangs')]
    for j,(x,y,z,w,l,slant) in enumerate([(-.53,-.23,3.91,.39,.59,-.46),(-.19,-.32,3.99,.45,.63,-.45),(.27,-.27,4.02,.42,.57,-.25),(.55,-.15,3.98,.32,.48,.28),(-.15,.24,4.06,.49,.44,-.21)]):
        ob=hairbase.copy();scene.collection.objects.link(ob)
        ob.data=hairbase.data.copy();ob.data.materials[0]=locks[j].data.materials[0]
        bind[ob]=T(x,y,z)@Y(slant)@scale(w*1.15,l*1.17,.39)@T(0,0,-3.7)@bind[hairbase]
        head.append(ob)
    verts={o:[bind[o]@v.co for v in o.data.vertices] for o in vest if o.type=='MESH'}
    def sleeve(obs,m):
        for ob in obs:
            if ob in verts:
                ob.matrix_world=Matrix.Identity(4)
                for v,p in zip(ob.data.vertices,verts[ob]):v.co=m@p
                ob.data.update()
            else:ob.matrix_world=m@bind[ob]

    for o in bag[8:]:bind[o]=(T(-.672,-.216,1.351)@Z(-.392)@Y(.328)).inverted()@bind[o]
    def animate(i):
        fit=i>=48
        for ob in head[-5:]:ob.hide_render=fit
        if not hasattr(animate,'base'):animate.base=bind[hairbase].copy()
        bind[hairbase]=T(0,0,-.17 if fit else 0)@animate.base
        f=i-48 if fit else i
        def W(a,z):return smooth((f-a)/(z-a))
        def B(k,w):return exp(-((f-k)/w)**2)
        tap=sum(B(k,1.13) for k in (17,22,27)) if not fit else 0
        listen=(W(29,39)+.6*(W(0,6)-W(8,14))) if not fit else 0
        down=(W(7,15)-W(28,35)) if not fit else W(0,9)-W(10,17)
        lean=.055*sin(f*.18)+.08*down
        body=Z(.24)@pivot((0,0,1.57),X(lean)@Y(.065*listen))
        move(legs,Z(.24))
        move(vest[:5]+vest[20:25]+scarf[:3]+bag[:8],body)
        move(scarf[3:],body@pivot((-.5,.17,2.48),Y(.15*sin(f*.26))))
        neck=body@pivot((0,0,2.64),Z(.42*listen-.19*down)@X(.24*down-.18*listen)@Y(-.18*listen))
        move(head,neck)
        expression(143 if fit else 106,neck,0,.26 if not fit else 0)
        move(eyes,neck@pivot((0,-.81,3.093),scale(1,1,1-.96*B(10 if fit else 30,1.1))))
        hat=T(0,-.044,2.646)@Z(.064)@scale(.934,.953,.974)@T(0,0,-2.439)@T(0,.068,3.497)@X(-.187)@Y(.083)
        if fit:
            move(crown,neck@T(0,0,.33*(1-W(0,7))+.045*B(9,1.4))@pivot((0,0,3.65),Y(-.16*(1-W(0,8)))))
        else:
            hold=body@T(.23,-1.14,1.79-.038*tap)@Z(.12)@X(.13)
            move(crown,hold@hat.inverted())
        for j,s in enumerate((-1,1)):
            arm=vest[5+20*j:20+20*j]
            shoulder=V((s*.562,0,2.29));elbow=V((s*1.05,-.068,1.925));wrist=V((s*.737,-.382,1.731))
            a=body@shoulder
            if fit:
                u=W(11,22)
                w=(neck@V((s*1.04,-.29,3.56+.29*(1-W(0,7))))).lerp(body@V((s*.81,-.45,1.76)),u)
                w+=V((s*.31,0,0))*sin(pi*u)
                palm=Y(-s*(1-u)*2.67)
                move(bag[8:],T(0,0,-8))
            elif s<0:
                lift=W(9,15)-W(28,35)
                nut=hold@V((-1.69+.41*tap,-.29,.54+.21*lift-.39*tap))
                move(bag[8:],T(nut)@Y(1.1)@scale(.81,.81,.81))
                w=nut+V((-.12,.222,.015))
                palm=X(-1.58)
            else:
                w=hold@V((.89,.34,-.04))
                palm=Y(1.1)
            axis=w-a
            pole=V((s,.6,-.68))
            bend=(pole-axis.normalized()*pole.dot(axis.normalized())).normalized()
            e=a.lerp(w,.54)+bend*sqrt(max(.02,.72**2-.25*axis.length_squared))
            sleeve(arm[:4],segment(shoulder,elbow,a,e))
            sleeve(arm[4:9],segment(elbow,wrist,e,w))
            arm[8].hide_render=True
            move(arm[9:],T(w)@palm@T(-wrist))
    cam=scene.camera.data
    cam.ortho_scale=5.61
    scene.camera.location=(-3,-14,6.7)
    scene.camera.rotation_euler=(V((0,-.36,2.32))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
else:
    code=(root/'Tools/atelier_motion.py').read_text(encoding='utf8').split('for f in (range(72)')[0]
    exec(code)
    with b.data.libraries.load(str(master),link=False) as (src,dst):
        dst.collections=[n for n in src.collections if n.startswith('03 / Salvaged')]
    collection=dst.collections[0];scene.collection.children.link(collection)
    hat=T(0,-.044,2.646)@Z(.064)@S(.934,.953,.974)@T(0,0,-2.439)@T(0,.068,3.497)@X(-.187)@Y(.083)
    b.context.view_layer.update()
    m=T(-1.62,-1.75,1.36)@Z(-.32)@S(.85)@hat.inverted()
    for ob in collection.objects:ob.matrix_world=m@ob.matrix_basis
    box(wood,(-1.62,-1.75,.62),(.93,.94,.62),.08)
    box(tan,(-1.62,-1.75,1.25),(.99,.98,.054),.04)
    for j in range(5):
        box(tan if j%2 else wood,(-2.36+.37*j,-2.69,.62),(.179,.022,.596),.017)
    for z in (.18,1.076):
        box(boot,(-1.62,-1.75,z),(.957,.986,.081),.019)
        for x in (-2.39,-.85):ell(gold,(x,-2.75,z),(.045,.024,.045))
    for ob in list(C(11).objects):
        if ob.type=='MESH' and ob.data.materials[0] in (hot,core) and ob.location.z>1.4:ob.hide_render=True
    box(boot,(.1,ay,1.469),(.7,.112,.026),.022)
    for side in (-1,1):
        box(gold,(.625,ay+side*.162,1.517),(.248,.036,.04),.023)
        box(gold,(.625+side*.22,ay,1.517),(.033,.169,.04),.02)
    box(gold,(.585,ay,1.519),(.153,.034,.033),.012)
    cam.ortho_scale=6.81
    centre=V((-.41,-.7,2.29))
    camera.location=centre+V((-5,-14,5));aim(camera,centre)
    def animate(i):
        forge(7+i*1.25 if i<20 else 32+(i-20)*1.5)
        iron.energy*=.13
        for ob,*_ in sparks[7:]:ob.hide_render=True
scene.render.resolution_x=scene.render.resolution_y=576
scene.render.resolution_percentage=100
scene.cycles.samples=10
for i in (([3,20,40] if duke else [0,17,40,48,57,71]) if 'proof' in sys.argv else range(48 if duke else 72)):
    animate(i)
    scene.render.filepath=str(folder2/f'{i:03}.png')
    b.ops.render.render(write_still=True)
