"""Bake two independent actions per defender, with two camera takes per action."""
import sys, bpy as b
from pathlib import Path
from mathutils import Vector as V,Matrix as M
from math import sin,pi
sys.path.insert(0,str(Path.cwd()/'Tools'))
from garden_muster import setup
T=M.Translation
def X(a):return M.Rotation(a,4,'X')
def Y(a):return M.Rotation(a,4,'Y')
def Z(a):return M.Rotation(a,4,'Z')
def at(p,r):return T(p)@r@T(-V(p))
def ease(t,a,d):
    u=min(1,max(0,(t-a)/(d-a)))
    return u*u*(3-2*u)
def joint(name,m):
    k=rig.data.bones[name].matrix_local
    rig.pose.bones[name].matrix_basis=k.inverted()@m@k@initial[name]
def bind():
    groups={int(c.name[:2]):list(c.objects) for c in b.data.collections if c.name[:2].isdigit()}
    arm=b.data.armatures.new(role+' Stage')
    ob=b.data.objects.new(role+' Performance',arm)
    scene.collection.objects.link(ob)
    b.context.view_layer.objects.active=ob
    b.ops.object.mode_set(mode='EDIT')
    def bone(n,p,parent=None):
        a=arm.edit_bones.new(n);a.head=p;a.tail=V(p)+V((0,.2,0));a.parent=parent
        return a
    body=bone('Spine',(0,0,1.34))
    bone('Neck',(0,0,2.5),body)
    pieces={'Spine':groups[4]+groups[5],'Neck':groups[1]+groups[2]}
    for s in [-1,1]:
        k=str(s);w,h=(1.266,1.15) if role=='Duke' else (1,1)
        a=bone('Arm'+k,(s*.53*w,0,2.21*h),body)
        f=bone('Elbow'+k,(s*.832*w,0,1.809*h),a)
        bone('Wrist'+k,(s*.99*w,-.244*w,1.43*h),f)
        g=groups[6][0:12] if s<0 else groups[6][12:24]
        pieces['Arm'+k]=g[:3];pieces['Elbow'+k]=g[3:6];pieces['Wrist'+k]=g[6:]+(groups[7] if s>0 and role=='Duke' else [])
    b.ops.object.mode_set(mode='OBJECT')
    for n,group in pieces.items():
        a=arm.bones[n]
        for o in group:
            o.parent=ob;o.parent_type='BONE';o.parent_bone=n
            o.matrix_parent_inverse=(a.matrix_local@T((0,a.length,0))).inverted()
    return ob

def perform(skill,j,N):
    # Stroke peaks at sample 8 or 12. The joints trail the torso during recovery.
    h=12 if skill else 8
    def pulse(a,c,d,e):return ease(j,a,c)-ease(j,d,e)
    w=pulse(0,.60*h,.61*h,h)
    r=pulse(.53*h,h,h+1,N-1)
    f=pulse(.64*h,h+1,h+2,N-1)
    q=pulse(h,h+4,h+4,N-1)
    drive=pulse(.41*h,h-1,h,N-2)
    if role=='Duke':
        if skill:
            yaw=.36*w-.25*drive;lean=-.23*w+.45*drive-.1*q;z=.09*w-.205*drive+.045*q
        else:
            yaw=.54*w-.66*drive+.09*q;lean=-.11*w+.19*drive;z=-.10*w+.04*drive-.05*q
    elif role=='Lily':
        yaw=(-.18*w+.21*drive) if skill else -.43*w+.64*drive-.1*q
        lean=.23*w-.17*drive if skill else .07*w+.13*drive
        z=-.18*w+.12*drive-.04*q if skill else -.08*w+.04*r
    else:
        return resident(skill,j,N,h,pulse,w,r,f,q,drive)
    joint('Spine',T((.18*yaw,-.09*drive,z))@at((0,0,1.34),Z(yaw)@X(lean)))
    joint('Neck',at((0,0,2.5),Z(-.74*yaw)@X(-.65*lean+.09*q)))
    for s in (-1,1):
        if role=='Duke' and s>0:
            if skill:
                lift=-2.44*w-.80*r+.12*q;spread=.77*w+.24*r;cross=-.34*r;curl=-.44*w+.11*f
            else:
                lift=-.28*w-1.18*r;spread=1.08*w+.45*r;cross=-.79*r;curl=-.24*w-.21*f
        elif role=='Duke':
            lift=-.74*w+.24*r;spread=.36*w+.84*r;cross=.26*w;curl=-.63*w-.34*f
        elif skill:
            lift=-.53*w-.17*r;spread=.23*w+1.22*(r if s>0 else f);cross=s*.45*w;curl=-.61*w-.22*r
        elif s<0:
            lift=.52*w-1.43*r;spread=.76*w+.41*r;cross=.56*f;curl=-.29*w-.42*f
        else:
            lift=-.31*w+.20*r;spread=.41*w+.86*r;cross=-.22*w;curl=-.41*w
        joint('Arm'+str(s),at(rig.data.bones['Arm'+str(s)].head_local,Z(cross)@(X(lift)@Y(-s*spread) if role=="Duke" else Y(-s*spread)@X(lift))))
        joint('Elbow'+str(s),at(rig.data.bones['Elbow'+str(s)].head_local,X(curl)))
        joint('Wrist'+str(s),at(rig.data.bones['Wrist'+str(s)].head_local,X(.28*w-.32*f+.12*q)@Z(s*.21*f)))

def resident(skill,j,N,h,pulse,w,r,f,q,d):
    if role=='Bram':
        yaw=.09*w-.09*d if skill else .52*w-.56*d
        body=T((yaw*.22,-.12*d,-.20*w+.075*d-.08*q))@at((0,0,1.24),Z(yaw)@X(.23*w-.21*d if skill else -.08*w+.22*d))
        for n in ('Jacket','Face','Eyes','Mouth','Whiskers'):
            joint(n,body if n=='Jacket' else body@at((0,0,2.42),Z(-yaw*.69)@X(-.14*w+.1*q)))
        for s in [-1,1]:
            k=str(s)
            sh=actor['parts']['Upper'+k]
            if skill:
                lift=.19*w-1.45*r;spread=.08*w+1.08*r;curl=-.66*w-.45*f
            elif s>0:
                lift=.66*w-1.57*r;spread=.52*w+.34*r;curl=-.18*w-.41*f
            else:
                lift=-.49*w+.33*r;spread=.29*w+.57*r;curl=-.44*w
            a=body@at(sh,X(lift)@Y(-s*spread))
            e=a@at((s*1.103,.054,1.612),X(curl)@Z(-s*.29*f))
            joint('Upper'+k,a);joint('Fore'+k,e);joint('Hand'+k,e@at((s*.724,-.418,1.39),X(.37*w-.19*f)))
        return
    if role=='Fern':
        # One hand signals, or a two-handed sight with a tracking sweep.
        if skill:
            t=20*ease(j,0,10)+42*ease(j,10,18)+28*ease(j,18,25)
            actor.animate('Search',t,90)
        else:
            # Keep left grip on the optic, release the leaf with the free hand.
            body=T((-.08*w+.1*r,-.10*r,-.09*w+.03*d))@at((0,0,1.36),Z(.47*w-.38*d)@X(.18*d))
            for n in actor.parts:
                if n.startswith(('Boot','Shin','Knee','Thigh','Hips')):continue
                joint(n,body@at((0,0,2.6),Z(-.32*w+.24*d)@X(-.1*d)) if n.startswith(('Head','Eye','Brow','Smile','Cap','Feather')) else body)
            sh=body@V((.536,-.052,2.35))
            hand=body@V((-.45,-1.24,1.49))
            hand=hand.lerp(body@V((1.22,-.29,2.54)),w)
            hand=hand.lerp(body@V((.81,-1.21,2.47)),r)
            actor.arm(1,sh,hand,X(-.21-.72*f)@Z(-.54+.59*r))
        return
    if role=='Pip':
        from tailor import standard_pose
        left=pulse(4,8,8.1,12) if not skill else 0
        right=pulse(9,13.46,13.6,17) if not skill else r
        drive=left+right
        yaw=.48*(left-right)+(.55*w if skill else .13*w)
        hip=T((.14*yaw,-.24*drive+.11*w,1.232-(.21 if skill else .075)*w-.043*q))
        coat=hip@Z(.044+yaw)@X(.065+(.32 if skill else .18)*drive-.16*w)
        standard_pose(actor,hip,coat,{-1:(-.385,-.45,.272),1:(.413,.429,.272)},{-1:Z(-.13),1:Z(.49)})
        head=T(coat@V((0,-.034,1.77)))@Z(.22-.65*yaw)@X(.021+.12*q-.12*drive)
        actor.face(head,0,.25-.67*drive,.32+q,-.008)
        actor.key('Quiff',head@at((0,0,.36),X(.05*q)))
        actor.key('Band tails',head@at((.339,.84,.286),X(-.14+.53*drive-.29*w)@Z(.18+.36*yaw)))
        for s in [-1,1]:
            ext=left if s<0 else right
            sh=coat@V((s*.525,0,.974))
            home=coat@V((s*(.54+.24*w),-.792+(.48*w if skill and s>0 else .12*w),1.052+.066*s+.052*sin(s)-(.43*w if skill and s>0 else 0)))
            goal=V((s*.38,-1.86-.09*s,2.74 if skill else 2.43))
            actor.arm(s,sh,home.lerp(goal,ext),X(.35+.88*ext)@Y(s*.19)@Z(-s*.23),(s*.63,.05,-1))
        return
    kit=role=='Kit'
    if kit:
        sweep=pulse(7,12,12,18)-pulse(12,16,16,20)+pulse(17,20,20,25) if skill else r
        yaw=-.55*w+.54*sweep
        z=-.13*w+.08*d-.04*q
    else:
        yaw=.17*w-.14*d if skill else .38*w-.48*d
        z=-.10*w+.11*d-.034*q
    body=T((.16*yaw,-.09*d,z))@at((0,0,1.3),Z(yaw)@X(-.1*w+.23*d if kit else .12*w-.12*d))
    head=body@at((0,0,2.49),Z(-.64*yaw)@X(.09*w-.1*r+.11*q))
    for n in actor.parts:
        if n.startswith(('Boot','Shin','Knee','Thigh','Hips','Hand','Shoulder','Cuff','Elbow','Sleeve')):continue
        joint(n,head if n.startswith(('Head','Eye','Brow','Smile','Cap','Crown')) else body)
    for s in [-1,1]:
        if kit:
            wrist=V((-.32,-.87,2.24)) if s<0 else V((.76,-.45,1.44))
            if skill:
                toss=pulse(6,12,12,16)+pulse(16,20,20,25) if s<0 else pulse(10,16,16,23)
                wrist+=V((s*(.56*w+.54*toss),.38*w-.38*toss,.39*w+(.48 if s<0 else 1.14)*toss))
            elif s<0:wrist+=V((-.87*w-.35*r,.65*w-.37*r,.58*w+.29*r))
            else:wrist+=V((.35*r,.39*r,.51*w+.47*r))
        else:
            wrist=V((.58,-.51,1.47)) if s>0 else V((-.76,-.45,1.34))
            if skill:
                arc=r if s<0 else f
                wrist+=V((s*(.47*arc+.45*q),-.38*w+.15*arc,.44*w+1.61*arc))
            elif s>0:wrist+=V((.67*w+.06*r,.22*w-.66*r,.47*w+1.02*r))
            else:wrist+=V((-.34*r,.09*r,.25*w+.23*r))
        actor.arm(s,body@V((s*.53,0,2.22 if kit else 2.12)),body@wrist,body.to_3x3().to_4x4()@X(-.34-.81*f+.25*q)@Z(s*.49*r))

for role in (sys.argv[sys.argv.index('--')+1:] or ['Duke','Lily','Pip','Fern','Bram','Hazel','Kit']):
    actor=setup(role)
    scene=b.context.scene
    rig=bind() if role in ('Duke','Lily') else actor['rig'] if role=='Bram' else actor.rig
    rig.animation_data_clear()
    initial={p.name:p.matrix_basis.copy() for p in rig.pose.bones}
    folder=Path('Library/Duet').resolve()/role;folder.mkdir(exist_ok=True,parents=True)
    scene.render.film_transparent=True
    scene.render.resolution_x=scene.render.resolution_y=288
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGBA'
    scene.render.use_persistent_data=True
    scene.render.use_simplify=True;scene.render.simplify_subdivision_render=1
    scene.cycles.samples=6;scene.cycles.max_bounces=3;scene.cycles.use_denoising=True
    cam=scene.camera;cam.data.type='ORTHO';cam.data.ortho_scale=6.92 if role=='Duke' else 6.18
    scene.render.fps=30
    for skill,N in enumerate([18,26]):
        rig.animation_data_clear()
        prev={}
        for j in range(N):
            scene.frame_set(j+1)
            for p in rig.pose.bones:p.matrix_basis=initial[p.name]
            perform(skill,j,N)
            for p in rig.pose.bones:
                p.rotation_mode='QUATERNION'
                if p.name in prev and p.rotation_quaternion.dot(prev[p.name])<0:p.rotation_quaternion.negate()
                prev[p.name]=p.rotation_quaternion.copy()
                for prop in ('location','rotation_quaternion','scale'):p.keyframe_insert(data_path=prop)
        action=rig.animation_data.action;action.name=role+('.Special' if skill else '.Basic');action.use_fake_user=True
        scene.frame_start=1;scene.frame_end=N
        scene.frame_set(1)
        if skill:b.ops.wm.save_as_mainfile(filepath=str(folder/(role+'.blend')),compress=True)
        for j in range(N):
            scene.frame_set(j+1)
            for view in (1,2):
                angle=pi+(-.53 if view==1 else .53)
                target=V((0,0,2.42))
                from math import cos
                cam.location=target+V((14*sin(angle),-14*cos(angle),5.8))
                cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
                scene.render.filepath=str(folder/f'{view}-{21+skill*18+j:02}.png')
                b.ops.render.render(write_still=True)
