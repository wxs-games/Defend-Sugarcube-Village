"""Render the 36 degree field variant. blender -b -P Tools/garden_depth.py -- Duke ..."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path.cwd()/'Tools'))
roles36=sys.argv[sys.argv.index('--')+1:]
if 'pack' in roles36:
    from garden_watch_pack import Image,pack,cast
    for role in roles36[1:]:
        tiles=[]
        for v in (1,2):
            for j in range(65):
                with Image.open('Library/Depth/'+role+f'/{v}-{j:02}.png') as im:
                    bb=im.getchannel('A').point(lambda a:255 if a>45 else 0).getbbox()
                    assert min(bb[:2])>0 and max(bb[2:])<im.width,(role,v,j,bb)
                    tiles.append(im.resize((208,208),Image.Resampling.LANCZOS))
        pack('DepthWatch'+str(cast.index(role)),tiles)
else:
    import bpy as b
    from math import tan
    from garden_watch import motion,prepare_watch
    def shoot(i):
        for view in (1,2):
            angle=pi+(-.53 if view==1 else .53)
            target=V((0,0,2.42))
            cam.location=target+V((14*sin(angle),-14*cos(angle),14*tan(pi/5)))
            cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
            path=folder/f'{view}-{i:02}.png'
            if path.exists():continue
            scene.render.filepath=str(path)
            b.ops.render.render(write_still=True)
    from math import pi,sin,cos
    from mathutils import Vector as V
    for role in roles36:
        folder=Path('Library/Depth').resolve()/role
        folder.mkdir(parents=True,exist_ok=True)
        prepare_watch(role)
        scene=b.context.scene;cam=scene.camera
        scene.render.resolution_x=scene.render.resolution_y=288
        scene.cycles.samples=6
        for j in range(21):
            motion(j)
            shoot(j)
        b.ops.wm.open_mainfile(filepath=str(Path('Docs/MiniatureGarden/Crew/Rigs',role+'.blend').resolve()),use_scripts=False)
        scene=b.context.scene;cam=scene.camera
        rig=next(o for o in scene.objects if o.type=='ARMATURE' and o.animation_data and o.animation_data.action)
        for label,start,n in [('Basic',21,18),('Special',39,26)]:
            rig.animation_data.action=b.data.actions[role+'.'+label]
            for j in range(n):
                scene.frame_set(j+1)
                shoot(start+j)
