"""Procedural isometric miniature drawer. Local coordinates across, out, up."""
from PIL import Image,ImageDraw
from atelier_sheets import dest,import_settings
from math import cos,sin,tau
import random
S=6
ink='#4d260f'
sun='#ffe7a3'
def frame(n):
    rng=random.Random(77)
    art=Image.new('RGBA',(176*S,160*S))
    d=ImageDraw.Draw(art)
    def pt(u,v,h):
        return (round((54+u+v)*S),round((66-.263*u+.87*v-h)*S))
    def line(c,w,*p):
        d.line([pt(*q) for q in p],fill=c,width=round(w*S),joint='curve')
    def poly(c,*p,edge=0):
        d.polygon([pt(*q) for q in p],fill=c)
        if edge:line(ink,edge,*p,p[0])
    def front(a,b,v,h,H,c,e=0):
        poly(c,(a,v,h),(b,v,h),(b,v,H),(a,v,H),edge=e)
    def plank(a,b,v,w,h,c,e=0):
        poly(c,(a,v,h),(b,v,h),(b,w,h),(a,w,h),edge=e)
    def rivet(x,v,h,r):
        for z,rad,c in [(0,r,ink),(.16,.73*r,'#ba661c'),(.54,.47*r,sun)]:
            poly(c,*[(x+rad*cos(i*tau/18),v,h+z+rad*sin(i*tau/18)) for i in range(18)])
    f=min(1,n/7)
    length=max(0,n-7)*3
    # Inset under the rim, with an oak end-grain reveal.
    front(-38,38,0,0,41,'#a3541c',1.4)
    front(-35,35,0,1,39,'#391f12')
    front(-33,33,0,1,34,'#27130e')
    for x in [-38,34]:
        front(x,x+4,1,0,41,'#dc882f',.72)
        line(sun,.85,(x+.7,1,1),(x+.7,1,40))
        rivet(x+2,1,37,1.35)
    if length:
        for j in range(4):
            plank(-33+j,34+3-j,0,length+4-j,-.6,(79,36,10,38))
        plank(-31,31,0,length,4,'#783611',1)
        for k in range(7):
            x=-28+k*8
            plank(x,x+7.5,0,length,4.5,['#da873c','#efaa52','#e59a48'][k%3])
            line('#ffcf79',.76,(x+.5,0,4.6),(x+.5,length,4.6))
            for j in range(4):
                a=rng.uniform(1,7);v=rng.uniform(1,70)
                if v<length:line('#be6f2f',.45,(x+a,v,4.6),(x+a-.35,min(length,v+7),4.6))
        for x in [-31,28]:
            poly('#9d4617',(x,0,1),(x,length,1),(x,length,7),(x,0,7),edge=1)
            plank(x,x+3,0,length,7,'#ffce6b',.65)
        front(-31,31,length,0,6,'#ad551e',1)
        front(-31,31,length,4,6,'#f9b550')
        for x in [-26,26]:rivet(x,length,2.8,1.7)
    # Short sliding hatch made from honey-coloured wood with a brass finger pull.
    base=1+37*f
    if base<38:
        front(-34,34,1,base,39,'#f4b663',.8)
        for k in range(4):
            z=base+k*10
            if z>=38:break
            front(-33,33,1,z,min(z+8.9,39),['#ec9942','#f6b15e'][k%2])
            line('#ffdf8e',.9,(-33,1,z+1),(33,1,z+1))
            if z+9<39:line('#ae561c',.7,(-33,1,z+9),(33,1,z+9))
        if base+12<39:
            front(-12,12,2,base+3,base+12,'#9e491c',.85)
            front(-9,9,3,base+6,base+10,'#60351c')
            front(-9,9,4,base+8,base+10,'#f8c147',.65)
            line(sun,.7,(-9,4,base+10),(9,4,base+10))
    front(-39,39,2,39,42,'#bd6421',.88)
    plank(-39,39,-1,2,42,'#ffdf8f',.6)
    return art.resize((264,240),Image.Resampling.LANCZOS)
atlas=Image.new('RGBA',(264*6,240*6))
for n in range(32):
    atlas.paste(frame(n),(n%6*264,n//6*240))
path=dest/'BramDrawer.png'
import_settings(path,dest/'Smith.png.meta')
atlas.save(path,optimize=True)
print(path,path.stat().st_size)
