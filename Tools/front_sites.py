"""Draw original front-elevation sprites on a 208 x 135 design grid."""
from PIL import Image,ImageDraw
from math import sin,cos,pi
from pathlib import Path
S=6
atlas=Image.new("RGBA",(416*S,270*S))
d=ImageDraw.Draw(atlas)
ink='#151830'; dark='#262944'; blue='#43557d'; slate='#697da0'; light='#b2b8cc'
cream='#e4daca'; snow='#fff1dc'; shade='#89889d'; orange='#ef8226'; rust='#ae4727'; yellow='#ffc45a'
def pt(x,y):return (round(S*(X+x)),round(S*(Y+y)))
def points(a):return [pt(x,y) for x,y in zip(a[::2],a[1::2])]
def line(c,w,*a):d.line(points(a),c,round(S*w),joint='curve')
def poly(c,*a,b=0):
 d.polygon(points(a),c)
 if b:line(ink,b,*a,*a[:2])
def rect(x,y,w,h,c,b=0):d.rectangle([pt(x,y),pt(x+w,y+h)],c,ink,round(b*S))
def disk(x,y,r,c,b=0):d.ellipse([pt(x-r,y-r),pt(x+r,y+r)],c,ink,round(b*S))
def panel(x,y,w,h,c=blue,t=slate,z=dark,k=4):
 a=[x+k,y,x+w-k,y,x+w,y+k,x+w,y+h-k,x+w-k,y+h,x+k,y+h,x,y+h-k,x,y+k]
 poly(c,*a)
 poly(z,x,y+h-k,x+w-k,y+h-k,x+w,y+k,x+w,y+h-k,x+w-k,y+h,x+k,y+h)
 line(t,2,x+1,y+h-k,x+1,y+k,x+k,y+1,x+w-k,y+1)
 line(ink,2,*a,*a[:2])
def slab(x,y,w,h,depth=13,c=cream):
 poly(light,x,y,x+8,y-depth,x+w-8,y-depth,x+w,y,b=2)
 line(snow,1.4,x+3,y-1,x+9,y-depth+2,x+w-10,y-depth+2)
 for i in range(1,int(w/34)):line(shade,1,x+34*i,y-1,x+34*i+2,y-depth)
 panel(x,y,w,h,c,snow,shade,3)
def glass(x,y,w,h):
 rect(x,y,w,h,orange,2);rect(x+2,y+3,w-4,h-5,yellow)
 poly(snow,x+3,y+h-2,x+8,y+3,x+12,y+3,x+7,y+h-2)
 for i in range(1,int(w/9)):rect(x+i*10,y,1.6,h,ink)
def stair(x,y,w):
 for i in range(4):
  rect(x-i*2,y+i*4,w+i*4,5,shade,1)
  rect(x-i*2+1,y+i*4+1,w+i*4-2,1.3,cream)
def case(x,y,w,h,c):
 rect(x,y,w,h,c,1.6);rect(x+2,y+2,w-4,2,yellow)
 line(dark,1,x+w*.68,y+1,x+w*.68,y+h-1)
def base():
 d.ellipse([pt(7,96),pt(202,126)],(12,15,35,107))
 panel(13,69,182,49,dark,slate,ink)
 panel(10,108,188,11,slate,light,dark,3)
def wing(x):
 panel(x,52,47,62)
 glass(x+6,70,35,17)
 rect(x+4,91,39,13,dark)
 for j in range(3):rect(x+8,93+j*3,31,1,slate)
 slab(x-3,51,53,12)
def bush(x,y):
 for a,b,r in [(0,0,9),(12,-4,11),(23,1,8),(8,2,8)]:
  disk(x+a,y+b,r,'#21364a',1.4);disk(x+a-2,y+b-3,r*.55,'#37556b')
def pipe(*a):
 for w,c in [(12,ink),(9,'#873934'),(6,'#d36a31'),(2,'#ffd38a')]:
  line(c,w,*[v-(1 if w==6 else 2 if w==2 else 0) for v in a])
def bolts(x,y):
 disk(x,y,2,ink);disk(x-.3,y-.4,1.2,light)
def teeth(x,y,n):
 for i in range(n):
  u=x+i*10
  poly(yellow,u,y,u+5,y,u+1,y+6,u-4,y+6)
X=Y=0
base()
panel(41,34,128,77)
for x in (19,154):
 panel(x,53,35,56,blue,light,ink)
 slab(x-2,52,39,8,10,slate)
 glass(x+4,65,27,15)
 for i in range(4):rect(x+5,84+i*4,25,2,slate)
 for j in (0,29):bolts(x+3+j,56)
pipe(39,42,39,33,49,23,161,23,170,32,170,43)
for x in (49,155):
 panel(x-5,16,10,14,slate,cream,dark,2)
panel(56,20,96,96,dark,slate,ink,9)
slab(53,20,102,10,12,slate)
for j in range(5):rect(84,10+j*1.9,40,1.3,dark)
for x in (55,138):
 panel(x,27,15,83,orange,yellow,rust,4)
 for y in (36,65,98):
  panel(x-2,y,19,9,slate,light,dark,2)
  for i in (2,13):bolts(x+i,y+4)
panel(68,24,72,48,cream,snow,shade,8)
panel(73,28,62,39,'#234353','#70a5a8',dark,6)
for i in range(3):
 a=pi+2*pi*i/3
 poly('#9ef4cf',*[v for x,y in [(-12,-11),(4,-11),(4,-15),(13,-8),(4,-1),(4,-5),(-15,-5)] for v in (104+x*cos(a)-y*sin(a),48+x*sin(a)+y*cos(a))])
rect(73,74,62,32,ink)
rect(78,81,52,20,rust)
rect(81,85,46,16,orange)
rect(86,93,36,7,yellow)
teeth(80,74,6)
for x in (10,162):
 panel(x,92,36,25,blue,light,dark)
 for r,c in [(14,ink),(12,slate),(10,dark),(5,orange),(3,rust)]:disk(x+18,104,r,c)
 for j in range(6):
  a=j*pi/3
  line(slate,2,x+18+5*cos(a),104+5*sin(a),x+18+9*cos(a),104+9*sin(a))
poly(ink,74,98,134,98,151,123,57,123)
for j in range(5):
 w=28+j*2
 panel(104-w,99+j*4,w*2,5,slate,light,dark,1)
for s in (-1,1):
 for w,c in [(10,ink),(6,orange),(2,yellow)]:line(c,w,104+s*30,99,104+s*42,121)
X=208
d.ellipse([pt(5,85),pt(203,125)],(10,12,34,140))
red='#bb3933'
for s in [-1,1]:
 def wingface(c,*a,b=1.7):poly(c,*[104+s*v if i%2==0 else v for i,v in enumerate(a)],b=b)
 wingface(blue,22,30,68,37,88,49,98,83,94,107,37,119,22,98)
 wingface(light,22,26,66,30,86,40,97,61,75,70,23,78)
 for u in (41,57,73):line(slate,1,104+s*u,36,104+s*(u+9),65)
 wingface(red,30,31,64,35,82,44,89,55,70,49,30,45)
 wingface(ink,30,69,94,56,94,84,30,99)
 for i in range(5):
  u=36+i*11;y=71-i*2.4
  for c,h in [(orange,0),(yellow,4)]:
   wingface(c,u,y+h,u+8,y+h-2,u+8,y+13,u,y+15,b=0)
 for y in (62,94):
  wingface(cream if y==62 else slate,32,y+7,74,y,96,y-9,97,y+1,75,y+10,32,y+19)
  line(snow if y==62 else light,1.6,104+s*34,y+8,104+s*74,y+1,104+s*94,y-7)
 wingface(blue,58,58,69,55,79,106,76,115,60,117)
 wingface(cream,59,57,65,56,71,106,68,115,59,115)
 wingface(red,40,64,55,62,55,99,48,106,40,101)
 for y in (76,83):line(yellow,2,104+s*42,y,104+s*48,y-4,104+s*53,y-1)
 bolts(104+s*64,64)
panel(64,41,80,74,dark,light,ink,8)
for x in (65,129):
 panel(x,55,14,58,cream,snow,shade)
 rect(x+4,70,6,27,blue)
 rect(x+5,72,4,19,'#68e6ed')
glass(81,68,46,11)
for x in (83,105):
 panel(x,81,20,28,blue,slate,ink,2)
 rect(x+4,85,12,12,dark)
 rect(x+4,85,12,3,orange)
stair(79,106,50)
for r,c in [(32,ink),(30,shade),(28,cream),(25,dark),(22,red),(17,snow),(12,red),(7,snow),(4,red)]:disk(104,35,r,c)
for j in range(8):
 a=j*pi/4
 bolts(104+27*cos(a),35+27*sin(a))
# Vault
X=0;Y=135
base()
panel(19,57,170,57)
def arch(y,w,h,c):
 a=[]
 for j in range(17):
  t=pi*j/16
  a.extend([104-w*cos(t),y-h*sin(t)])
 poly(c,*a,b=2)
arch(61,91,55,blue)
for j in range(1,5):
 u=j/5
 arch(61+8*u,91+3*u,55-17*u,blue if j%2 else '#384972')
for x in [40,68,104,140,168]:
 line(slate,1.7,x,61-55*(1-((104-x)/91)**2)**.5,x-4,69-37*(1-((108-x)/96)**2)**.5)
arch(70,96,37,cream)
arch(70,83,27,dark)
arch(70,78,24,blue)
for x in [12,181]:panel(x,68,15,47,cream,snow,shade,3)
for x in [29,149]:glass(x,76,30,17)
rect(59,68,90,51,ink)
rect(64,78,80,38,dark)
for x,y in [(68,96),(89,96),(75,77),(119,96)]:case(x,y,21,20,'#99623d')
slab(52,68,104,10,7)
poly(cream,92,46,104,42,116,46,114,58,104,65,94,58,b=2)
poly(blue,102,46,110,46,105,52,109,52,99,61,102,54,98,54)
# Equipment gallery. The center plinth receives the selected unit in Unity.
X=208
cyan='#69ece9'; teal='#22718c'; navy='#222f52'
base()
panel(12,41,184,75,navy,slate,ink,7)
panel(54,37,100,80,ink,blue,dark)
for x in range(63,149,14):rect(x,49,2,55,dark)
for x in (8,148):
 panel(x,40,52,74,blue,light,dark,5)
 panel(x+5,48,42,59,ink,slate,dark,3)
 for y in (58,84):
  panel(x+10,y,32,17,teal if y==58 else blue,slate,dark,2)
  rect(x+14,y+3,24,2,cyan if y==58 else yellow)
  rect(x+22,y+6,8,6,cream,1)
  rect(x+6,y+17,40,4,slate,1)
 for u in (x+1,x+45):rect(u,55,5,41,cyan,1)
for x in (58,143):
 panel(x,42,8,67,slate,light,blue,2)
 rect(x+2,54,4,35,cyan)
slab(7,32,194,14,16,blue)
for x in (16,143):
 panel(x,30,49,11,teal,cyan,navy,3)
 for u in range(3):rect(x+6+u*13,33,9,3,cyan)
for x in (11,151):
 panel(x,105,46,13,cream,snow,shade,3)
 for u in range(4):line(blue,3,x+9+u*9,108,x+6+u*9,114)
poly(cream,77,6,104,1,131,6,131,28,122,41,104,51,86,41,77,28,b=2)
poly(teal,82,10,104,6,126,10,126,26,118,37,104,45,90,37,82,26,b=2)
for y in (13,24):
 poly(snow,90,y+9,104,y,118,y+9,118,y+15,104,y+7,90,y+15)
panel(56,104,96,20,blue,light,dark,7)
poly(slate,57,109,72,99,136,99,151,109,136,116,72,116,b=2)
d.ellipse([pt(69,101),pt(139,114)],fill=navy,outline=cyan,width=2*S)
rect(82,118,44,3,cyan)
atlas.resize((1248,810),Image.Resampling.LANCZOS).save(Path('Assets/Resources/Outpost/Front.png'))

# Administration hall in front of the dock, with an enamel clipboard crest.
X=Y=0
atlas=Image.new("RGBA",(186*S,192*S))
d=ImageDraw.Draw(atlas)
d.ellipse([pt(4,159),pt(183,190)],(10,14,35,160))
panel(9,77,168,100,dark,slate,ink,9)
for x in (9,131):
 panel(x,72,46,97,blue,slate,dark)
 glass(x+6,101,34,35)
 rect(x+6,113,34,3,ink)
 panel(x-2,139,49,28,slate,light,blue)
 for j in range(3):rect(x+6,146+j*5,29,3,dark)
slab(5,74,176,19,26,blue)
rect(11,83,164,5,yellow)
panel(45,65,96,111,blue,light,ink,10)
for x in (46,121):
 panel(x,86,19,86,cream,snow,shade,4)
 panel(x-3,150,25,23,slate,light,blue)
 rect(x+6,100,6,37,orange)
glass(68,99,50,15)
for x in (68,94):
 panel(x,116,24,48,'#275171',slate,dark,2)
 poly('#5ba7b7',x+3,120,x+20,120,x+3,140)
 rect(x+9,135,5,11,yellow)
stair(61,162,64)
panel(37,9,112,91,cream,snow,shade,14)
panel(42,14,102,80,'#164157','#448997',dark,12)
for x in (51,135):
 for y in (32,76):bolts(x,y)
panel(62,22,62,63,snow,cream,light,5)
panel(78,16,30,14,orange,yellow,rust,3)
for y in (45,66):
 line('#167465',6,68,y,74,y+6,85,y-6)
 line(blue,5,91,y,117,y)
atlas.resize((372,384),Image.Resampling.LANCZOS).save('Assets/Resources/Outpost/Administration.png')
