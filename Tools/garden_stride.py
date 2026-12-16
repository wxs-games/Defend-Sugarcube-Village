"""Blender -b --factory-startup -P Tools/garden_stride.py -- [proof] [lady ant beetle wing].
Local forward is -Y. Camera looks from the front at 36 degrees. A planted
foot moves back by exactly stride * deltaPhase, matching the Unity odometer.
"""
import bpy as b, math, sys, json
from pathlib import Path
from math import sin,cos,pi,tau,sqrt
from mathutils import Vector as V,Matrix as M
root=Path.cwd()/'Library/GardenStride'
root.mkdir(exist_ok=True)
def mat(name,color,rough=.45,metal=.0):
    m=b.data.materials.new(name);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=tuple(((v/255+.055)/1.055)**2.4 for v in bytes.fromhex(color))+(1,)
    p.inputs['Roughness'].default_value=rough
    p.inputs['Metallic'].default_value=metal
    p.inputs['Specular IOR Level'].default_value=.24
    return m
def empty(label,parent=None):
    o=b.data.objects.new(label,None);scene.collection.objects.link(o);o.parent=parent;return o
def obj(name,data,parent,paint):
    o=b.data.objects.new(name,data);scene.collection.objects.link(o);o.parent=parent
    o.data.materials.append(paint)
    for face in data.polygons:face.use_smooth=True
    return o
def oval(parent,m,xyz,r,rot=(0,0,0)):
    o=obj(m.name,sphere.copy(),parent,m);o.location=xyz;o.scale=r;o.rotation_euler=rot;return o
def ball(parent,m,xyz,r):return oval(parent,m,xyz,(r,r,r))
def curve(parent,m,pts,r):
    data=b.data.curves.new('Stroke','CURVE');data.dimensions='3D';data.bevel_depth=r;data.bevel_resolution=3;data.resolution_u=8
    s=data.splines.new('BEZIER');s.bezier_points.add(len(pts)-1)
    for a,p in zip(s.bezier_points,pts):
        a.co=p[:3];a.handle_left_type=a.handle_right_type='AUTO'
        if len(p)>3:a.radius=p[3]
    o=b.data.objects.new(m.name,data);scene.collection.objects.link(o);o.parent=parent;data.materials.append(m)
    return o
# Calibrate from one full cycle, then solve fixed-length rigid links.
reach={}
fitting=False
def planted(key,hip,foot,pole):
    d=foot-hip
    if fitting:
        reach[key]=max(reach.get(key,0),d.length*.521)
        return hip.lerp(foot,.5)
    axis=d.normalized()
    bend=(pole-axis*pole.dot(axis)).normalized()
    half=reach[key]
    assert half*2>d.length and bend.length>.99
    knee=hip.lerp(foot,.5)+bend*sqrt(half*half-.25*d.length_squared)
    assert max(abs((knee-hip).length-half),abs((knee-foot).length-half))<.0001
    return knee
def calibrate(fn,n):
    global fitting
    reach.clear()
    fitting=True
    for i in range(n):fn(i/n)
    fitting=False
def link(o,p,q,r):
    d=q-p;o.location=(p+q)*.5;o.rotation_mode='QUATERNION';o.rotation_quaternion=d.to_track_quat('Z','Y')
    o.scale=(r,r*.95,d.length*.55+r*.35)
def make_shadow(power):
    # The radial alpha plane extends under the stance, never under a hovering toe.
    mesh=b.data.meshes.new('Soft contact');mesh.from_pydata([(-1,-1,0),(1,-1,0),(1,1,0),(-1,1,0)],[],[(0,1,2,3)])
    m=b.data.materials.new('Contact');m.use_nodes=True;nodes=m.node_tree.nodes;connect=m.node_tree.links.new
    tex=nodes.new('ShaderNodeTexCoord')
    dist=nodes.new('ShaderNodeVectorMath');dist.operation='DISTANCE';dist.inputs[1].default_value=(.5,.5,0)
    plane=nodes.new('ShaderNodeVectorMath');plane.operation='MULTIPLY';plane.inputs[1].default_value=(1,1,0)
    connect(tex.outputs['Generated'],plane.inputs[0]);connect(plane.outputs[0],dist.inputs[0])
    ramp=nodes.new('ShaderNodeMapRange');ramp.inputs[1].default_value=.23;ramp.inputs[2].default_value=.485;ramp.inputs[3].default_value=power;ramp.inputs[4].default_value=0
    connect(dist.outputs['Value'],ramp.inputs[0])
    mix=nodes.new('ShaderNodeMixShader');connect(ramp.outputs[0],mix.inputs[0])
    em=nodes.new('ShaderNodeEmission');em.inputs[0].default_value=(.075,.018,.009,1)
    connect(nodes.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1]);connect(em.outputs[0],mix.inputs[2])
    connect(mix.outputs[0],nodes['Material Output'].inputs[0]);o=obj('Contact',mesh,None,m);o.visible_shadow=False
    return o
def shellPoint(a,h,f=1):
    return V((1.34*cos(h)*sin(a),.21-1.5*cos(h)*cos(a),1.06+1.33*sin(h)))+V((sin(a)*cos(h),-cos(a)*cos(h),sin(h)))*(f-1)
def dome():
    for s in (-1,1):
        verts=[];faces=[]
        for k in range(33):
            for j in range(65):
                verts.append(shellPoint(s*(.012+(pi-.024)*j/64),k*pi/64))
                if k*j:
                    i=k*65+j
                    row=(i-66,i-65,i,i-1)
                    faces.append(row if s>0 else row[::-1])
        mesh=b.data.meshes.new('Carapace');mesh.from_pydata(verts,[],faces)
        part=obj('Shell',mesh,back,shell)
        thick=part.modifiers.new('Rolled edge','SOLIDIFY');thick.thickness=.054
        curve(back,rim,[shellPoint(s*j*pi/32,.033,1.008) for j in range(33)],.036)
        curve(back,ink,[shellPoint(s*j*pi/32,.004,1.001) for j in range(33)],.037)
        if lady:
            for a,h,w in [(.62,.34,.195),(1.42,.52,.19),(.97,1.04,.159),(2.22,.9,.18),(2.4,.32,.19)]:
                patch=[shellPoint(a*s,h,1.012)]
                for n in range(48):
                    u=n*tau/48
                    patch.append(shellPoint(s*(a+w*cos(u)/cos(h)),h+w*sin(u),1.012))
                me=b.data.meshes.new('Spot');me.from_pydata(patch,[],[(0,n+1,(n+1)%48+1) for n in range(48)])
                obj('Spot',me,back,ink)
        else:
            for alpha in (.63,1.52,2.41):
                curve(back,rim,[shellPoint(s*alpha,.08+i*.085,1.004) for i in range(15)],.018)
    curve(back,ink,[shellPoint(0,j*pi/48,1.003) for j in range(49)],.023)
def build(role):
    global scene,ink,rim,shell,back,head,sphere,legs,lady,ant,flight,torso,wings,feelers,cam,bodyShadow
    b.ops.wm.read_factory_settings(use_empty=True)
    scene=b.context.scene
    lady=role=='lady';flight=role=='wing';ant=role=='ant' or flight
    b.ops.mesh.primitive_uv_sphere_add(segments=36,ring_count=22)
    sphere=b.context.object.data;b.data.objects.remove(b.context.object,do_unlink=True)
    ink=mat('Blueberry ink','211b32',.53)
    leg=mat('Legs','34304d' if not role=='beetle' else '664026')
    jaw=mat('Honey','ffc475')
    ivory=mat('Ivory','fff8dc')
    shell=mat('Enamel','f53520' if lady else '9ac720',.28)
    rim=mat('Rim','ff7941' if lady else 'ffea51')
    skin=mat('Head','334077' if ant else '36511a' if not lady else '35304a')
    body=mat('Abdomen','352959' if ant else '62241e' if lady else '56562b')
    torso=empty('Thorax')
    back=empty('Shell hinge',torso)
    head=empty('Head',torso)
    oval(torso,body,(0,.03,.84),(.64,.77,.56) if ant else (1.23,1.4,.68))
    if ant:
        oval(back,skin,(0,1.24,1.24),(.91,1.07,.89))
        oval(back,body,(0,.64,1.1),(.78,.45,.67))
        for z in (1.392,1.603):
            oval(back,ink,(0,z,1.26),(.91,.13,.88) if z<1.5 else (.873,.1,.845))
    else:dome()
    sz=.92 if ant else .78 if lady else .67
    head.scale=(sz,sz,sz)
    oval(head,skin,(0,0,0),(1,.87,.85))
    oval(head,ink,(0,-.602,-.335),(.67,.237,.36))
    oval(head,jaw,(0,-.684,-.336),(.61,.204,.312))
    curve(head,ink,[(-.28,-.873,-.434,.28),(0,-.903,-.336),(.28,-.873,-.434,.28)],.038)
    feelers=[]
    for s in (-1,1):
        tilt=-s*.43
        oval(head,ink,(s*.472,-.681,.079),(.399,.183,.348),(0,tilt,0))
        oval(head,ivory,(s*.472,-.707,.073),(.342,.185,.298),(0,tilt,0))
        oval(head,ink,(s*.391,-.878,.054),(.154,.073,.206))
        ball(head,ivory,(s*.361,-.945,.14),.053)
        curve(head,ink,[(s*.128,-.905,.205,.81),(s*.445,-.877,.448,1.23),(s*.842,-.602,.5,.18)],.082)
        if not lady:
            curve(head,jaw,[(s*.631,-.59,-.215,1.32),(s*.693,-.8,-.47,.94),(s*.51,-.99,-.61,.04)],.113)
        antenna=empty('Antenna',head);feelers.append(antenna)
        antenna.location=(s*.48,-.08,.52)
        extent=1 if ant else .74
        curve(antenna,ink,[(0,0,0),(s*.44*extent,-.16,.59*extent),(s*.94*extent,-.5,.43*extent)],.054)
        ball(antenna,leg,(s*.94*extent,-.5,.43*extent),.104)
    legs=[];wings=[]
    for s in (-1,1):
        for j in range(3):
            chain=[ball(None,m,(0,0,0),.1) for m in (leg,ink,leg,ink,leg,jaw,skin)]
            shadow=None if flight else make_shadow(.62)
            legs.append((s,j,chain,shadow))
        if flight:
            hinge=empty('Wing hinge',torso);hinge.location=(s*.29,.32,1.35)
            glass=mat('Milk glass','9ce7ef',.23)
            for n in range(2):
                length=1.94-n*.42
                oval(hinge,glass,(s*length/2,.38+n*.55,0),(length*.54,.46,.071),(0,0,s*(.29+n*.52)))
                curve(hinge,ivory,[(0,0,.04),(s*length*.54,.16+n*.45,.08),(s*length,.48+n*.75,.035,.1)],.051)
            wings.append(hinge)
    if not flight:
        bodyShadow=make_shadow(.48);bodyShadow.location=(.04,0,-.02);bodyShadow.scale=(1.34 if ant else 1.88,2.23,1)
    sc=scene;sc.render.engine='CYCLES'
    pref=b.context.preferences.addons['cycles'].preferences;pref.compute_device_type='OPTIX';pref.get_devices()
    for d in pref.devices:d.use=d.type=='OPTIX'
    sc.cycles.device='GPU' if any(d.use for d in pref.devices) else 'CPU'
    sc.cycles.samples=24;sc.cycles.max_bounces=3;sc.cycles.use_denoising=True
    sc.render.use_persistent_data=True;sc.render.film_transparent=True
    sc.render.resolution_percentage=100;sc.render.resolution_x=sc.render.resolution_y=448 if lady else 336
    sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA'
    sc.world=b.data.worlds.new('Daylight');sc.world.use_nodes=True
    sc.world.node_tree.nodes['Background'].inputs[1].default_value=.44
    sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    def aim(o,pt):o.rotation_euler=(V(pt)-o.location).to_track_quat('-Z','Y').to_euler()
    for xyz,power,size,tint in [((-4,-4,7),755,3.2,(1,.81,.61)),((4,-3,4),294,4,(.69,.83,1)),((1,4,5),725,2.5,(1,.84,.59))]:
        lamp=b.data.lights.new('Sun patch','AREA');lamp.energy=power;lamp.size=size;lamp.color=tint
        ob=b.data.objects.new('Softbox',lamp);sc.collection.objects.link(ob);ob.location=xyz;aim(ob,(0,0,1))
    cam=b.data.objects.new('Garden',b.data.cameras.new('Ortho'));sc.collection.objects.link(cam);sc.camera=cam
    cam.data.type='ORTHO';cam.data.ortho_scale=5.65 if flight else 4.84
    centre=V((0,0,.94))
    cam.location=centre+V((0,-14*cos(pi/5),14*sin(pi/5)));aim(cam,centre)

def pose(t):
    phase=t*tau;stride=1.26 if lady else 1.72 if not ant else 2.10
    yaw=.09 if lady else .19 if not ant else .285
    orient=M.Rotation(yaw,3,'Z')
    torso.location=(.035*sin(phase),0,.032*cos(phase*2+.3))
    torso.rotation_euler=(.034*sin(2*phase),.036*sin(phase+.4),yaw+.028*sin(phase-.45))
    back.rotation_euler=(.033*sin(phase*2-.42),.029*sin(phase),0)
    head.location=(0,-1.03 if ant else -1.271,.925+.047*sin(phase*2-.65))
    head.rotation_euler=(-.23+.043*cos(phase*2),-.05*sin(phase),-.081*sin(phase)-yaw*.34)
    for k,o in enumerate(feelers):o.rotation_euler.x=.23*sin(phase*2+k*1.73)
    for k,o in enumerate(wings):o.rotation_euler.y=(1-2*k)*(.17+1.04*cos(phase))
    b.context.view_layer.update()
    for s,j,chain,shadow in legs:
        # Front/rear from one side share support with the opposite middle leg.
        u=(t+(.5 if (j%2==0)==(s>0) else 0)+j*.027)%1
        duty=.59
        a=max(0,(u-duty)/(1-duty))
        lift=sin(pi*a)**2
        y=stride*(u-duty*.5-a*a*(3-2*a))
        x=(1.24 if ant else 1.59)+(.20 if j==1 else -.10)
        hip=torso.matrix_world@V((s*(.385 if ant else .8),.57*(j-1),.82))
        foot=orient@V((s*(x+.055*lift),(j-1)*(1.39 if ant else 1.26),.085+.235*lift))
        foot.y+=y
        if flight:foot=orient@V((s*.76,.62*(j-1)+.24,.32+.07*sin(phase+j)))
        axis=foot-hip
        pole=orient@V((s, .25*(j-1),1.42))
        knee=planted((s,j),hip,foot,pole)
        r=.092 if ant else .133
        upper,joint,shin,toe,pad,claw,cuff=chain
        link(upper,hip,knee,r);joint.location=knee;joint.scale=(r*1.08,)*3
        link(shin,knee,foot,r*.84)
        toe.location=foot;toe.scale=(r*.94,r*1.3,r*.77)
        tip=foot+V((s*.085,-.185,.014+.09*lift))
        link(pad,foot,tip,r*.67)
        link(claw,tip,tip+V((s*.062,-.077,-.039)),r*.42)
        link(cuff,foot.lerp(knee,.62),foot.lerp(knee,.92),r*1.01)
        if shadow:
            shadow.location=(foot.x+s*.03,foot.y-.05,.005)
            shadow.scale=(.247*(1-.87*lift),.332*(1-.87*lift),1)
    return stride*sin(pi/5)/cam.data.ortho_scale
args=sys.argv[sys.argv.index('--')+1:]
for role in ([k for k in args if k in ('lady','beetle','ant','wing')] or ['lady','beetle','ant','wing']):
    build(role)
    folder=root/role;folder.mkdir(exist_ok=True)
    count=16 if flight else 32
    calibrate(pose,count)
    for i in ([0,5,10] if 'proof' in args else range(count)):
        step=pose(i/count)
        scene.render.filepath=str(folder/f'{i:02}.png')
        b.ops.render.render(write_still=True)
    print(role,step,flush=True)
