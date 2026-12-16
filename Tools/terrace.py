"""Procedural upper terrace. First strip starts at map (128,330)."""
from PIL import Image,ImageDraw
from pathlib import Path
s=6
im=Image.new('RGBA',(224*s,128*s))
d=ImageDraw.Draw(im)
def pts(a):return [(round(x*s),round(y*s)) for x,y in zip(a[::2],a[1::2])]
def l(c,w,*a):d.line(pts(a),c,round(w*s),joint='curve')
def p(c,*a,b=0):
 d.polygon(pts(a),c)
 if b:l(ink,b,*a,*a[:2])
def r(c,x,y,w,h):d.rectangle(pts([x,y,x+w,y+h]),c)
ink='#121932';slate='#454e71';steel='#8587a1';rim='#c8b7af';hi='#fff0cf';gold='#ffb33f';cyan='#51edee'
# Retaining wall, with the old central staircase replaced by a separate side stair.
p('#676786',63,3,211,3,222,14,222,53,67,58,58,48)
p('#383f62',64,17,222,17,222,52,66,52)
p('#333956',64,52,222,52,222,59,64,59)
l('#202842',2,64,52,222,52)
r(rim,61,13,161,5);r('#55526b',64,18,158,2)
l(hi,1,62,13,221,13)
for x in [83,199]:
 l('#212946',1,x,13,x+2,19,x+6,52)
 l('#525a79',1,x+3,20,x+7,51)
for i in range(7):
 x=32-i*2;y=10+i*6
 p('#383f61',x,y,70,y,69,y+7,x-2,y+7,b=1)
 l(rim,2,x,y+1,69,y+1)
for x,k in [(25,-17),(66,-3)]:
 p(steel,x,6,x+11,6,x+12,13,x+k+10,55,x+k-3,55,x-3,12,b=1.4)
 p(rim,x,6,x+11,6,x+9,12,x-2,12)
 l(hi,1,x+8,12,x+k+7,52)
# Sunken motor pool, bevels, lintel and lane markers.
p(ink,93,56,100,15,111,3,173,3,184,15,191,56,b=2)
p('#090e20',109,52,109,21,118,11,166,11,175,21,175,52)
p('#252b46',110,56,121,38,163,38,174,56)
p('#414963',116,58,123,47,161,47,168,58)
for side in (1,-1):
 def a(*v):return [142+side*(x-142) if i%2==0 else x for i,x in enumerate(v)]
 p(slate,*a(94,54,101,16,113,5,126,6,114,22,114,55),b=2)
 p(steel,*a(95,52,102,17,110,18,105,52))
 p(rim,*a(102,18,113,6,120,6,109,18))
 l(ink,3,*a(110,24,108,47))
 for y in (26,34,42):l(gold,2,*a(102,y,106,y))
 l('#59617e',2,*a(116,52,122,40,122,23))
 r(ink,142+side*38-6,49,13,7)
 for y in [27,36]:l('#ffba4b',1.4,*a(116,y,119,y-2))
p('#525e81',106,14,114,4,170,4,178,14,173,21,111,21,b=1.8)
p(rim,109,12,115,5,169,5,175,12)
r(ink,113,12,58,7)
for x in range(114,167,8):p(gold,x,18,x+4,13,x+8,13,x+4,18)
r(ink,129,8,26,12)
for x in (134,142,150):l(cyan,1.8,x-3,12,x,15,x+3,12)
# Lower strip: ground emitter, suspension field and the moving anti-gravity keel.
def oval(c,x,y,w,h):d.ellipse(pts([x-w,y-h,x+w,y+h]),c)
for w,h,c in [(63,12,ink),(61,10,steel),(58,9,slate),(50,8,ink),(45,7,cyan),(42,6,'#21516b'),(28,4,cyan),(25,3,ink)]:
 oval(c,64,78,w,h)
for i in range(6):
 x=64-54+i*21.6
 r(ink,x-3,85 if i in (0,5) else 87,6,2)
for y in range(32*s):
 w=30+11*y/(32*s)
 d.line([(round((176-w)*s),64*s+y),(round((176+w)*s),64*s+y)],(53,241,255,int(90-60*y/(32*s))))
for x in (-27,-15,15,27):l((123,253,255,140),1,176+x,65,176+x*1.32,94)
p(ink,2,99,31,97,96,97,126,99,113,110,85,116,43,116,15,110,b=2)
p(slate,5,99,42,104,86,104,123,99,110,108,85,113,43,113,18,108)
p('#182339',25,100,103,100,88,114,40,114)
l(cyan,2,14,104,32,109,36,109);l(cyan,2,114,104,96,109,92,109)
r('#0f7692',43,106,42,6);r('#a8ffff',46,107,36,3)
im.resize((672,384),Image.Resampling.LANCZOS).save(Path('Assets/Resources/Outpost/Terrace.png'))
