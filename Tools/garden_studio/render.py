"""blender -b --factory-startup -t 8 -P Tools/garden_studio/render.py -- Pip proof|master|render"""
import sys,importlib
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from atelier import *
role,mode,*params=sys.argv[sys.argv.index('--')+1:]
actor=getattr(importlib.import_module(role.lower()),role)()
base=cache/role;base.mkdir(exist_ok=True,parents=True)
meta=actor.perform()
(base/'track.json').write_text(json.dumps(meta,indent=1))
view=out/role;view.mkdir(exist_ok=True,parents=True)
if mode in ('master','render'):
    for script in ('atelier','tailor',role.lower(),'render'):
        txt=b.data.texts.new(script+'.py');txt.write(Path(__file__).with_name(script+'.py').read_text(encoding='utf8'))
    for screen in b.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                s=area.spaces.active;s.shading.color_type='MATERIAL'
                s.region_3d.view_distance=7.1;s.region_3d.view_location=(0,0,2.16)
                s.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
    scene.render.filepath='//Renders/'+role
    b.ops.wm.save_as_mainfile(filepath=str(view/(role+'.blend')),compress=True)
if mode in ('proof','master'):
    scene.render.resolution_percentage=60 if mode=='proof' else 130
    scene.cycles.samples=9 if mode=='proof' else 32
    for j in (list(map(int,params)) or actor.keys):
        scene.frame_set(j+1);scene.render.filepath=str((base if mode=='proof' else view)/('p%03d.png'%j))
        b.ops.render.render(write_still=True)
elif mode=='render':
    scene.render.filepath=str(base/'take')
    if params:scene.frame_start=int(params[0])+1
    b.ops.render.render(animation=True)
