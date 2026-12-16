"""Service yard paving. y=0 is the join between the valley and its foreground."""
from PIL import Image, ImageDraw
from pathlib import Path
S=4
im=Image.new('RGBA',(540*S,244*S))
d=ImageDraw.Draw(im)
ink='#171e38'
def pts(a): return [(round(x*S),round((90+y)*S)) for x,y in zip(a[::2],a[1::2])]
def line(c,w,*a): d.line(pts(a),c,round(w*S),joint='curve')
def poly(c,*a): d.polygon(pts(a),c)
def box(c,x,y,w,h):poly(c,x,y,x+w,y,x+w,y+h,x,y+h,x,y+h)
def paving(a,edges):
 poly(ink,*a)
 poly('#303952',*[v-6 if i%2 else v for i,v in enumerate(a)])
 for e in edges:
  line(ink,8,*e);line('#8d8a98',5,*e);line('#bab2ab',1,*e)
def seam(*a):
 line('#656981',1,*[v+1 if i%2 else v for i,v in enumerate(a)])
 line('#272e48',1,*a)
def drain(x,y,w):
 box('#9994a0',x,y,w,6);box(ink,x,y,w,5)
 for j in range(2,w-1,4):line('#535771',1,x+j,y+1,x+j-1,y+4)
def studs(x,y,n):
 for i in range(n):box('#e3ad58',x+i*15,y,8,2)
# Continuous turning apron, with curb breaks at both road junctions.
paving([-6,-66,19,-78,169,-78,202,-44,282,-44,306,-35,308,0,283,14,274,74,304,87,300,124,263,147,32,147,-6,124],
 [[-6,-72,19,-84,169,-84,202,-50,282,-50,302,-40],[304,-6,281,7,271,74,300,85],[295,119,261,139,32,139,-6,116]])
poly('#4c526e',-4,-69,20,-81,168,-81,201,-47,282,-47,304,-36,307,-9,278,5,268,76,305,89,299,114,260,136,33,136,-4,113)
for y,w in [(-49,197),(-18,284),(14,274),(49,270),(86,286),(116,282)]:seam(0,y,w,y)
for x in range(32,270,45):seam(x+14,-78 if x<164 else -46,x-8,135 if x>32 else 128)
poly('#363e57',95,-45,169,-45,188,-36,304,-36,307,-10,141,-10,113,-20)
line('#aba59f',1.6,91,-39,105,-21,136,-9,287,-9)
line('#aba59f',1.5,172,-38,186,-35,287,-35)
studs(175,-23,5)
for x in (245,257):line('#e2b15b',2,x,-29,x+6,-23,x,-17)
drain(94,-27,60); drain(191,125,48)
poly('#252b43',28,-57,161,-59,177,-38,163,-31,78,-29,29,-41)
poly('#1b2038',36,-52,161,-54,166,-34,81,-31,37,-40)
poly('#2d344e',39,89,237,80,253,105,224,121,83,131,44,118)
poly('#181e35',49,95,240,83,242,108,92,125,51,111)
for x,y in [(55,112),(86,121),(114,117),(165,113),(216,109),(235,105)]:
 box(ink,x-7,y-10,15,12);box('#656578',x-6,y-10,12,9);box('#36394e',x,y-10,6,9)
studs(249,94,4);studs(249,111,3)
paving([365,81,376,74,382,48,400,36,535,36,549,48,549,131,531,148,387,148,361,126],
 [[367,74,373,68,381,42,400,30,537,30,545,37],[361,119,388,140,531,140,545,127]])
poly('#515772',365,78,377,70,385,45,401,34,535,34,545,42,545,124,530,136,389,136,360,114)
for x in (403,447,491,535):seam(x,48,x-6,135)
for y in (84,108,128):seam(380,y,540,y)
poly('#292f48',376,98,528,91,540,105,527,126,393,128,377,117)
poly(ink,380,101,530,99,530,120,516,124,393,124,380,118)
drain(431,129,50);studs(386,130,3);studs(488,130,3)
im.resize((1620,732),Image.Resampling.LANCZOS).save(Path('Assets/Resources/Outpost/ServiceGround.png'))
