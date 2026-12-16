"""Read saved rigs back from disk, including the inactive basic Action."""
from pathlib import Path
import bpy
rigs=sorted(Path('Docs/MiniatureGarden/Crew/Rigs').glob('*.blend'))
assert len(rigs)==7
for path in rigs:
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()),use_scripts=False)
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE' and o.animation_data and o.animation_data.action)
    poses=[]
    for label,n,release in [('Basic',18,9),('Special',26,13)]:
        a=bpy.data.actions[path.stem+'.'+label]
        assert list(a.frame_range)==[1,n],(a.name,a.frame_range)
        rig.animation_data.action=a
        bpy.context.scene.frame_set(release)
        poses.append([bone.matrix.copy() for bone in rig.pose.bones])
    diff=sum(any(abs(i-j)>1e-3 for x,y in zip(m,k) for i,j in zip(x,y)) for m,k in zip(*poses))
    print('CHECK',path.stem,len(poses[0]),'bones,',diff,'different release transforms')
    assert diff>=3
