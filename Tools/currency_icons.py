"""Build three cel-shaded HUD sprites in a single power-of-two texture."""
from PIL import Image, ImageDraw
from pathlib import Path
S=4
a=Image.new('RGBA',(512*S,128*S))
d=ImageDraw.Draw(a)
ink='101329'
def poly(c,*p,w=0):
 pts=[((u+x)*S,(v+y)*S) for u,v in zip(p[::2],p[1::2])]
 d.polygon(pts,'#'+c)
 if w:d.line(pts+[pts[0]],'#'+ink,w*S,joint='curve')
def bar(x0,y0):
 global x,y
 x,y=x0,y0
 poly('415276',0,20,6,4,49,-9,80,-4,86,13,39,31,w=6)
 poly('91a4ca',0,20,6,4,34,10,39,31)
 poly('f1faff',6,4,49,-9,80,-4,34,11)
 poly('bed8eb',14,4,50,-7,70,-4,34,7)
 poly('6d80a2',38,13,80,-4,82,2,39,20)
 poly('28304b',4,18,8,9,30,14,33,25)
 poly('ff962b',9,17,11,13,27,16,28,21)
 poly('ffae39',29,-3,39,-6,68,1,71,19,61,23,58,5)
 poly('ffed9b',29,-3,39,-6,68,1,58,5)
 poly('c46216',60,14,69,10,71,19,61,23)
bar(32,59);bar(9,77);bar(19,38)
x,y=128,0
def box(c,l,r,k,w=0):
 poly(c,l+k,l,r-k,l,r,l+k,r,r-k,r-k,r,l+k,r,l,r-k,l,l+k,w=w)
box('152440',11,117,16,5)
for i in (25,42,59,76,93):
 for j in (7,106):
  poly('ffc05c',i,j,i+10,j,i+10,j+15,i,j+15,w=3)
  poly('ffe99e',i+2,j+2,i+7,j+2,i+7,j+6,i+2,j+6)
  poly('ffac37',j,i,j+15,i,j+15,i+10,j,i+10,w=3)
box('71faff',19,109,11,4);box('236895',23,107,10)
box('16294e',30,98,8,3);box('2274ae',37,91,7)
poly('44d9eb',37,44,44,37,85,37,37,81)
for i in (0,19):
 poly('f2ffff',41,56+i,64,40+i,87,56+i,87,68+i,64,53+i,41,68+i,w=2)
x=256
def gem(cx,cy,b,h):
 def f(col,*pts,w=0):
  poly(col,*[round(v) for u,vv in zip(pts[::2],pts[1::2]) for v in (cx+u*b,cy+vv*h)],w=w)
 f('6628ba',0,0,1,.26,.80,.80,0,1,-.83,.8,-1,.26,w=6)
 f('faeaff',0,0,.32,.3,-.42,.38,-1,.26)
 f('bd84ff',0,0,1,.26,.32,.3)
 f('9657ec',-.42,.38,.32,.3,0,1)
 f('5420a1',.32,.3,1,.26,.80,.80,0,1)
 f('d099ff',-1,.26,-.42,.38,0,1,-.83,.8)
 f('fbceff',-.83,.8,-.3,.69,.8,.8,0,1)
 f('982bd5',-.3,.69,.8,.8,0,1)
gem(26,49,21,57);gem(99,34,23,72);gem(62,7,34,113)
poly('ffffff',82,31,85,45,98,49,85,52,82,68,78,52,66,49,78,45)
a=a.resize((512,128),Image.Resampling.LANCZOS)
a.save(Path('Assets/Resources/Outpost/Currencies.png'),optimize=True)
