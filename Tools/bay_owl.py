"""Pack the original Nightwatch rig for the mobile hangar. Run from project root."""
from pathlib import Path
import gzip,struct
src=Path('Tools/nightwatch_hero.py').read_text(encoding='utf8').split('def view(')[0]
src=src.replace('    a=np.arange(n)*pi*2/n','    n=min(n,8 if r<3 else 14 if r<10 else 28)\n    a=np.arange(n)*pi*2/n',1).replace('rounds=4','rounds=3')
exec(src)
print(groups)
v=np.concatenate(verts)
tris=np.concatenate(inds).reshape(-1,3)
with gzip.open('Assets/Resources/DefenseUI/NightBay.bytes','wb',compresslevel=6) as f:
 def put(x):f.write(np.asarray(x,dtype='<i4').tobytes())
 put([len(groups)-1,33])
 for j in range(len(groups)-1):
  sub=v[v[:,9]==j]
  ix=tris[v[tris[:,0],9]==j]-np.flatnonzero(v[:,9]==j)[0]
  a=sub[ix[:,0],:3];b=sub[ix[:,1],:3];c=sub[ix[:,2],:3]
  ix=ix[np.linalg.norm(np.cross(b-a,c-a),axis=1)>.001]
  use,order=np.unique(ix.flatten(),return_inverse=True)
  data=sub[use]
  put([len(data),len(order)])
  assert len(data)<65535
  f.write(np.round(data[:,:3]*128).astype('<i2').tobytes())
  f.write(np.round(data[:,3:6]*127).astype('i1').tobytes())
  f.write(np.round(data[:,6:9]*255).astype('u1').tobytes())
  f.write(order.astype('<u2').tobytes())
 for u in np.linspace(0,1,33):
  p=action(u*3,(-16+36*timing(u,.23,.58)-23*timing(u,.63,.91),.68*timing(u,.33,.68)-.44*timing(u,.73,1),.4*sin(u*15)) )[:-1]
  f.write(p.astype('<f4').tobytes())
