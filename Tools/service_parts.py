"""Cel-shaded sorting parts for the service workbench."""
from PIL import Image,ImageDraw
from math import sin,cos,pi
from pathlib import Path
img=Image.new('RGBA',(1536,512));d=ImageDraw.Draw(img)
def disk(x,y,r,c,b=0):
 d.ellipse(((x-r)*4,(y-r)*4,(x+r)*4,(y+r)*4),c,ink,b*4)
def poly(c,pts):d.polygon([(4*x,4*y) for x,y in pts],c)
ink='#151931'
for y,c,r in [(70,ink,55),(65,'#53708e',53),(60,ink,54),(60,'#aad2df',50),(63,'#6c9cb5',48)]:
 points=[]
 for i in range(40):
  a=(i+.5)*pi/20;rad=r if i%4 in (1,2) else r*.79
  points.append((64+rad*cos(a),y+rad*sin(a)))
 poly(c,points)
disk(64,62,31,'#35435f',3);disk(64,64,25,'#a8c7cf');disk(64,64,17,ink);disk(64,68,13,'#344660')
for i in range(3):
 y=38+25*i
 d.rounded_rectangle((580,(y-17)*4,956,(y+20)*4),32,'#4f5269',ink,12)
 d.rounded_rectangle((608,(y-15)*4,928,(y+16)*4),26,'#af492b',ink,10)
 for j in range(6):
  x=155+j*12
  d.rounded_rectangle((x*4,(y-15)*4,(x+13)*4,(y+13)*4),18,'#ff8b22','#823321',7)
  d.rectangle(((x+3)*4,(y-8)*4,(x+9)*4,(y-4)*4),'#ffe587')
for y,r,c in [(69,52,ink),(67,48,'#545b7e'),(59,51,ink),(59,47,'#d3d7ef'),(60,40,'#343852'),(60,26,'#949dbf'),(60,18,ink)]:
 disk(320,y,r,c)
for i in range(10):
 a=i*pi/5;x=320+33*cos(a);y=60+33*sin(a)
 disk(x,y,8,'#7b86ab',1);disk(x-2,y-2,5,'#dde5fa')
img.resize((384,128),Image.Resampling.LANCZOS).save(Path('Assets/Resources/Outpost/ServiceParts.png'))
