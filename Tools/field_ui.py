"""Cel-shaded field terminal and workshop sorting console. Coordinates in layout points."""
from PIL import Image,ImageDraw,ImageColor
from pathlib import Path
from math import pi,sin,cos
out=Path('Assets/Resources/DefenseUI/Field')
out.mkdir(exist_ok=True,parents=True)
S=4
ink='#0b1023';navy='#151f37';blue='#293856';steel='#495c7e';light='#8195b0';ice='#c7e3ed'
gold='#ffb23b';orange='#d86628';cyan='#5addf4';blk='#10172a'
def canvas(w,h):
 global im,d
 im=Image.new('RGBA',(w*S,h*S));d=ImageDraw.Draw(im)
def save(name,scale=2):
 im.resize(tuple(int(v*scale/S) for v in im.size),Image.Resampling.LANCZOS).save(out/(name+'.png'))
def pts(a):return [(round(x*S),round(y*S)) for x,y in zip(a[::2],a[1::2])]
def poly(c,*a):d.polygon(pts(a),c)
def line(c,w,*a):d.line(pts(a),c,round(w*S),joint='curve')
def box(c,x,y,w,h):poly(c,x,y,x+w,y,x+w,y+h,x,y+h)
def plate(c,x,y,w,h,k):
 poly(c,x+k,y,x+w-k,y,x+w,y+k,x+w,y+h-k,x+w-k,y+h,x+k,y+h,x,y+h-k,x,y+k)
def dot(c,x,y,r):d.ellipse(pts([x-r,y-r,x+r,y+r]),c)
def bolt(x,y):
 dot(ink,x,y,3.3);dot(light,x,y-.3,2.2);dot(steel,x,y,1.7);line(ink,.85,x-1,y+1,x+1,y-1)
def slashes(x,y,n,c):
 for i in range(n):
  a=x+9*i
  poly(c,a,y+6,a+4,y,a+9,y,a+5,y+6)
# Nine-slice styles. Each border occupies at most 15 points.
for i,(body,top,base,trim) in enumerate([
 ('#2a3957','#536883','#19253e','#94abc2'),('#1d2b45','#425779','#111b30','#687f9d'),
 ('#1267a0','#42b3da','#0b375f','#a0f5ff'),('#1c2a44','#465c80','#111a31','#9bb3cc'),
 ('#394e70','#7087a4','#20304e','#b0c6d6'),('#232c43','#37435b','#141e32','#4b5870'),
 ('#ffb331','#ffdf79','#b85517','#fff2af'),('#ac4e22','#eb8d39','#662d1e','#ffcb72')]):
 canvas(72,56)
 plate(ink,0,1,72,55,9);plate(base,1.5,1.5,69,52,8)
 plate(top,2,1.5,68,48,7);plate(body,3,4,66,46,6)
 line(trim,1.1,3,10,10,3,62,3,69,10)
 line(base,1,3,44,9,50,63,50,69,44)
 if i in (2,4,6,7):
  poly(top,4,11,10,5,62,5,68,11,68,14,4,14)
  box(body,4,11,64,4)
  for x in [5,64]:line(trim,1,x,11,x,15)
  poly(base,56,49,65,40,68,40,68,43,62,49)
 if i==3:
  for x in [9,63]:
   for y in [10,43]:bolt(x,y)
 save('Skin'+str(i),1)
canvas(540,880)
box('#162039',0,0,540,880)
for y in range(0,882,28):
 line('#1c2740',.8,0,y,540,y)
for x in range(0,541,28):line('#1c2740',.8,x,0,x,880)
for flip in range(2):
 for y in range(0,880,184):
  poly(ink,0,y,19,y,19,y+44,10,y+55,10,y+130,19,y+139,19,y+183,0,y+183)
  line(steel,2,0,y+1,17,y+1,17,y+44,8,y+54,8,y+130,17,y+140,17,y+180)
  line(blue,3,3,y+28,3,y+152)
  for yy in [y+13,y+169]:bolt(9,yy)
 im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT);d=ImageDraw.Draw(im)
save('Lining',1)
canvas(476,218)
for j,c in enumerate([ink,light,steel,blue,ink]):
 a=[0,2,4,8,12][j];plate(c,a,a,476-2*a,218-2*a,18-a*.55)
plate('#18243b',15,16,446,186,9)
for x in range(22,456,18):line('#213554',.8,x,21,x,166)
for y in range(27,166,18):line('#213554',.8,19,y,456,y)
# Belt bed and articulated side rails
for y in [45,140]:
 box(ink,19,y-4,438,12);box(steel,19,y-3,438,4);box(light,19,y-3,438,1)
 for x in range(30,454,22):box(blue,x,y+2,14,2)
for x in range(23,451,19):
 plate(ink,x,51,18,85,3);plate('#354764',x+1,52,15,80,2)
 box('#263550',x+4,52,12,79);box('#1d2b44',x+4,61,11,62)
for x in (28,391):
 for j in range(2):
  a=x+j*25
  line('#61799c',6,a,74,a+15,93,a,112)
  line('#9eb6c8',1,a,73,a+16,93)
for flip in range(2):
 poly(ink,10,34,54,34,66,51,66,137,54,154,10,154)
 poly(steel,12,36,52,36,62,52,62,135,51,151,12,151)
 poly('#364864',12,42,47,42,53,53,53,135,45,145,12,145)
 plate(ink,17,50,26,87,6);plate(blue,20,53,20,80,4)
 for y in range(63,128,11):box(ink,22,y,16,6);box(light,22,y,16,1)
 box(ink,56,59,6,68);box(cyan,57,62,3,62);box(ice,57,63,1,60)
 for y in [15,202]:bolt(15,y)
 im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT);d=ImageDraw.Draw(im)
plate(ink,96,18,284,152,16);plate('#405774',98,20,280,148,15);plate('#0e1b30',101,23,274,142,13)
for x in range(120,369,16):line('#162c44',1,x,27,x,160)
for y in range(38,163,16):line('#162c44',1,108,y,368,y)
for a,b in [(1,1),(1,-1),(-1,1),(-1,-1)]:
 x=238+121*a;y=94+54*b
 line(cyan,3,x-14*a,y,x,y,x,y-13*b)
for r,c in [(53,ink),(51,'#31536e'),(48,'#142943'),(43,'#1b3650')]:dot(c,184,94,r)
for j in range(36):
 a=j*pi/18
 line('#5791ad',1.4,184+46*cos(a),94+46*sin(a),184+50*cos(a),94+50*sin(a))
plate(ink,64,175,348,27,6)
for x in [25,414]:slashes(x,184,4,gold)
save('Sorter')
for i,(t,mid,low) in enumerate([(cyan,'#307c9a','#21516d'),('#ffc056','#c56a2d','#8f4529'),('#bda6ff','#7561b3','#514381')]):
 canvas(150,154)
 plate(ink,0,9,150,144,12);plate(low,3,8,144,139,10);plate(mid,4,7,142,132,9)
 plate(ink,6,3,138,105,10);plate(steel,9,5,132,99,8);plate(navy,12,11,126,90,7)
 poly(blk,13,19,137,19,126,33,24,33)
 for x in (17,124):
  box(blue,x,28,8,61);box(mid,x,29,6,27);box(t,x,29,2,27)
 plate(t,46,2,58,6,3)
 poly(ink,2,90,31,90,40,98,110,98,119,90,148,90,148,109,2,109)
 poly(mid,4,93,30,93,39,101,111,101,120,93,146,93,146,110,4,110)
 line(t,2,5,94,29,94,38,102,112,102,121,94,145,94)
 plate(ink,12,106,126,33,6);plate('#23314b',14,108,122,29,4)
 for x in [13,137]:bolt(x,101)
 for x in [24,113]:box(t,x,120,12,3)
 save('Bin'+str(i))
canvas(48,48)
plate(ink,17,0,14,9,2);plate(gold,19,1,10,6,1)
for r,c in [(21,ink),(19,gold),(16,'#583523'),(14,navy)]:dot(c,24,27,r)
line(ice,3,24,16,24,27,33,30);dot(gold,24,27,3)
save('Timer')
