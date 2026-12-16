"""Blender -b -P Tools/garden_muster.py -- [role ...]. Staged cast, no workshop scenery."""
import bpy as b, math, sys, runpy, importlib
from pathlib import Path
from mathutils import Vector as V, Matrix as M
root=Path.cwd()
out=root/'Library/Muster'
out.mkdir(exist_ok=True)
sys.path.insert(0,str(root/'Tools/garden_studio'))
def partial(name,end):
    path=root/'Tools'/name
    ctx={'__file__':str(path)}
    exec(path.read_text('utf8').split(end)[0],ctx)
    return ctx
def setup(role):
    if role=='Milo':
        b.ops.wm.open_mainfile(filepath=str(root/'Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend'),use_scripts=False)
        v=partial('atelier_scout_motion.py','review=[')
        v['expression'](0,M.Identity(4),.45,0)
    elif role in ('Duke','Lily'):
        if role=='Lily':sys.argv.append('garden')
        v=runpy.run_path('Tools/atelier_villagers.py',run_name='atelier_cast')
        v['cyc'].hide_render=True
        if role=='Lily':
            sys.argv.pop()
            next(c for c in b.data.collections if c.name.startswith('07 /')).hide_render=True
    elif role=='Bram':
        v=partial('atelier_bram.py','for i in range(45 if depart')
        b.data.collections['Crate'].hide_render=True
        for s in (-1,1):
            k=str(s)
            shoulder=v['parts']['Upper'+k]
            el=V((s*1.103,.054,1.612))
            hand=V((s*.724,-.418,1.39))
            v['link']('Upper'+k,'Fore'+k,shoulder,el)
            v['link']('Fore'+k,'Hand'+k,el,hand)
            v['pose']('Hand'+k,hand)
        v['pose']('Mouth',v['parts']['Mouth'],M.Scale(.28,4,(0,0,1)))
    else:
        for mod in ('atelier','tailor',role.lower()):sys.modules.pop(mod,None)
        a=getattr(importlib.import_module(role.lower()),role)()
        a.setup();a.bind();a.written=set()
        a.animate(a.take[0][0],0,a.take[0][1])
        if role in ('Kit','Hazel'):
            for key in (['Stamp','Letter'] if role=='Kit' else ['Plan']):a.parts[key].hide_render=True
            h=1.24 if role=='Kit' else 1.14
            for s in (-1,1):
                arm=V((s*.53,0,h+.98))
                point=V((s*.76,-.45,h+.2))
                if role=='Kit' and s<0:point=V((-.32,-.87,h+1))
                if role=='Hazel' and s>0:point=V((.58,-.51,h+.33))
                a.arm(s,arm,point,M.Rotation(-.34,4,'X'))
            # Raise the gaze from the old desk or map.
            m=M.Translation((0,-.04,h+(1.79 if role=='Kit' else 1.92)))@M.Rotation(-.08,4,'X')
            a.face(m,0,.18,.28,0)
            a.key('Cap' if role=='Kit' else 'Crown',m)
    b.context.view_layer.update()
    return locals().get('a',locals().get('v'))
roles=['Milo','Duke','Lily','Bram','Pip','Fern','Kit','Hazel']
if __name__=='__main__':
    onlyLeft='leftOnly' in sys.argv
    for role in (roles[1:] if onlyLeft else (sys.argv[sys.argv.index('--')+1:] or roles)):
        setup(role)
        scene=b.context.scene
        scene.render.film_transparent=True
        scene.render.resolution_x=scene.render.resolution_y=560
        scene.render.resolution_percentage=100
        scene.render.image_settings.file_format='PNG'
        scene.render.image_settings.color_mode='RGBA'
        scene.cycles.samples=16
    
        scene.cycles.use_denoising=True
        cam=scene.camera
        cam.data.type='ORTHO';cam.data.ortho_scale=6.18
        for view in (['left'] if onlyLeft else ['line','field','left'] if role!='Milo' else ['line']):
            angle=(.29 if role in ('Duke','Fern','Hazel') else -.27) if view=='line' else math.pi+(.53 if view=="left" else -.53)
            target=V((0,0,2.42))
            cam.location=target+V((14*math.sin(angle),-14*math.cos(angle),2.65 if view=='line' else 5.8))
            cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
            scene.render.filepath=str(out/(role+'-'+view+'.png'))
            b.ops.render.render(write_still=True)
