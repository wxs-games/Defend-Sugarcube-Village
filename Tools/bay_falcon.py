"""Export the battle crawler's rigid geometry. Belts are animated in Unity."""
from pathlib import Path
from math import pi,sin,cos
import gzip,struct,numpy as np
root=Path(__file__).resolve().parents[1]
source=(root/'Tools/crawler_pivot.py').read_text(encoding='utf8')
# Only the geometry section is needed, without the OpenGL sprite baker.
geometry=source[source.index("ink='171527'"):source.index('atlas=Image.new')]
exec(geometry)
with gzip.GzipFile(root/'Assets/Resources/DefenseUI/FalconBay.bytes','wb',mtime=0) as out:
 for upper in [False,True]:
  verts=[]
  if upper:turret(128,12)
  else:model(0,0,include_belt=False)
  entries=[]
  for tri in np.array(verts).reshape(-1,3,6):
   xyz=tri[:,[0,2,1]]
   rgb=np.rint(tri[0,3:]*255).astype('u1')
   entries.append(np.rint(xyz*64).astype('<i2').tobytes()+rgb.tobytes())
  out.write(struct.pack('<i',len(entries)))
  out.writelines(entries)

