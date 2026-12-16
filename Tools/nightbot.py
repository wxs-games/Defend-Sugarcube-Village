"""Original layered Nightwatch sprite and card loop. Run from the project root."""
from PIL import Image, ImageDraw
from math import sin, cos, pi
from pathlib import Path
root=Path('Assets/Resources/DefenseArena')
out=root/'NightBot'
out.mkdir(exist_ok=True)
proof=Path('Build/nightbot')
proof.mkdir(exist_ok=True,parents=True)
S=6
ink='#101329'
dark='#20243e'
slate='#414965'
steel='#8896b9'
white='#fef4da'
ice='#bbcce0'
purple='#7447bc'
lit='#b78bff'
deep='#422b77'
gold='#ffac28'
cyan='#42f5fb'
def blank():
    global im,d
    im=Image.new('RGBA',(256*S,256*S))
    d=ImageDraw.Draw(im)
def pts(v):
    return [((128+side*x)*S,y*S) for x,y in zip(v[::2],v[1::2])]
def poly(c,*v,w=2):
    p=pts(v)
    d.polygon(p,c)
    if w:d.line(p+[p[0]],ink,width=round(w*S),joint='curve')
def line(c,w,*v):
    d.line(pts(v),c,width=round(w*S),joint='curve')
def dot(x,y,r,c,w=2):
    a,b=pts([x,y])[0]
    d.ellipse((a-r*S,b-r*S,a+r*S,b+r*S),c,outline=ink,width=w*S)
def save(n,box):
    z=im.crop(tuple(i*S for i in box))
    z.resize((z.width//2,z.height//2),Image.Resampling.LANCZOS).save(out/(n+'.png'))
    return im
# Hand authored armour profiles with inset bevels and one fixed upper-left key.
ink='#0d1024'
deep='#362568'
purple='#6841b1'
lit='#a574ed'
snow='#fff9e9'
amber='#b75918'
pale='#ffe589'
def face(c,*v):poly(c,*v,w=0)
def rim(*v):line('#fff8ec' if side<0 else '#cdc6ee',1.15,*v)
def bolt(x,y,r=2):
    dot(x,y,r,ink,0);dot(x,y,r*.61,steel,0);dot(x-.25*side,y-.45,r*.32,white,0)
def joint(x,y,r):
    dot(x,y,r,slate,2)
    dot(x,y,r*.73,dark,1)
    dot(x,y,r*.47,gold,1)
    dot(x,y,r*.24,amber,0)
    line(pale,1,x-r*.27,y-r*.17,x,y-r*.33,x+r*.2,y-r*.26)
def enamel(*v):
    poly(purple if side<0 else '#533798',*v,w=1.65)
def curve(c,w,*v):
    p=pts(v);q=[]
    for j in range(0,len(p)-2,2):
        a,b,h=p[j:j+3]
        for i in range(17):
            u=i/16
            q.append(tuple((1-u)**2*a[k]+2*u*(1-u)*b[k]+u*u*h[k] for k in (0,1)))
    d.line(q,c,width=round(w*S),joint='curve')
blank()
for side in (-1,1):
    poly(dark,7,173,32,171,44,183,43,195,37,207,38,221,12,220,9,201)
    joint(35,190,10)
    for x in [17,26]:
        line(ink,7,x,187,x+1,216)
        line(steel,4,x,187,x+1,216)
        line(ice,1,x-1,189,x,213)
    enamel(9,188,14,183,31,184,38,192,34,207,22,214,12,208)
    face(lit,11,189,15,185,30,185,35,191,25,193)
    face(deep,26,194,36,192,32,206,23,211)
    rim(11,189,15,185,28,185)
    poly(ice,12,194,24,197,33,195,29,202,22,206,15,202,w=1)
    face(snow,14,195,23,198,22,203,16,201)
    poly(dark,10,211,34,207,45,213,52,225,52,231,45,235,10,235,6,230,6,220)
    face(slate,9,220,13,213,34,209,43,214,49,225,10,225)
    poly(purple,10,219,15,209,30,208,42,214,45,221,31,225,10,224,w=1.5)
    face(lit,13,216,17,210,29,210,39,214,24,215)
    line(ink,2,11,222,26,222,42,218)
    for x in [11,23,35]:
        y=224 if x<35 else 222
        poly(ice,x,y,x+8,y-1,x+11,230,x+1,231,w=1.2)
        line(snow,1.4,x+1,y+1,x+7,y)
    line(cyan,1.8,13,219,24,219)
    bolt(39,215)
feet=im
blank()
side=1
poly(dark,-10,143,-10,59,-7,48,-7,13,-4,8,4,8,7,13,7,48,10,59,10,143)
for side in [-1,1]:
    poly(steel,3,47,3,11,7,9,10,15,10,38,7,47,w=1.3)
    face(snow if side<0 else ice,5,13,7,11,8,16,8,35,5,39)
    line(dark,1.5,5,22,9,20)
    line(dark,1.5,5,27,9,25)
    enamel(4,55,10,46,14,56,14,94,10,101,4,104)
    face(lit,6,57,10,50,12,56,8,62,8,87,6,87)
    bolt(10,58)
    for y in [69,75,81]:line(ink,2,9,y,13,y-2)
line(cyan,2,0,15,0,40)
for y in (42,46):line(gold,2,-7,y,7,y)
for y in range(57,98,6):line(cyan,3,-2,y,2,y)
rail=save('Spine',(112,4,144,146))
blank()
wings={}
for side in (-1,1):
    blank()
    # overlapping flight feathers
    for i in (2,1,0):
        x=99-i*2;y=82+i*22
        enamel(37,y+27,58,y+19,x,y,x-5,y+30,x-12,y+41,45,y+57)
        face(deep,47,y+42,x-3,y+9,x-6,y+29,x-13,y+39,46,y+55)
        face(lit,44,y+30,61,y+18,x-2,y+4,64,y+27)
        rim(55,y+22,63,y+17,x-3,y+5)
        poly(gold,73,y+21,x-1,y+2,x-3,y+16,73,y+28,w=1)
        line(pale,1.4,76,y+20,x-3,y+7)
        line(ink,1.2,59,y+32,83,y+23)
        line(ice,1.2,72,y+33,85,y+26)
        bolt(78,y+34,1.7)
    wings[side]=im
def spread(f):
    z=Image.new("RGBA",im.size)
    for sign,wing in wings.items():
        z.alpha_composite(wing.rotate(sign*f,Image.Resampling.BICUBIC,center=((128+sign*47)*S,140*S)))
    return z
blank()
poly(dark,-34,121,34,121,39,159,24,185,-24,185,-39,159)
for side in [-1,1]:
    joint(51,154,13)
    poly(slate,39,149,57,148,64,171,54,186,39,178)
    for y in (154,159,164):line(ink,2,44,y,59,y-2)
    poly(dark,40,168,58,173,60,187,53,192,41,191,36,183)
    for x in (40,46,52):
        poly(steel,x,181,x+5,182,x+4,190,x,189,w=1.2)
        line(ice,1,x+1,183,x+3,183)
    enamel(35,164,44,156,60,158,68,168,61,183,45,180,37,175)
    face(deep,47,168,65,167,60,181,46,178)
    face(lit,38,164,45,158,58,160,62,164,48,166)
    rim(38,164,45,158,55,159)
    poly(ice,50,168,65,166,60,176,50,174,w=1)
    line(gold,2,41,169,46,172)
    # pauldrons
    enamel(28,124,52,117,67,124,77,139,72,151,51,157,30,144)
    face(lit,31,126,52,119,66,125,73,136,49,133)
    face(deep,51,146,74,139,71,150,52,155)
    poly(ice,48,130,65,125,75,138,71,144,55,148,w=1.3)
    face(snow if side<0 else '#e4e4e8',51,131,64,127,71,136,56,140)
    line(ink,2,57,141,72,137)
    line(gold,2,57,136,66,133)
    bolt(68,142,1.6)
    # layered chest and waist
    enamel(0,142,32,132,40,145,31,169,0,182)
    face(lit,1,148,35,139,37,145,5,160)
    poly(ice,0,151,36,138,30,153,0,170,w=1.5)
    face(snow,1,152,34,140,27,148,1,161)
    line(steel,1,19,151,29,146)
    poly(deep,5,170,29,158,37,172,33,184,15,188,6,180,w=1.5)
    face(purple,12,173,28,160,34,170,19,179)
    line(lit,1.5,14,172,28,162)
    for k in range(3):line(ink,2,21,175+3*k,30,170+3*k)
    bolt(14,180)
poly(gold,0,178,-14,158,0,149,14,158)
face(pale,-12,158,0,151,11,158,0,156)
poly(dark,0,173,-9,159,0,154,9,159,w=1)
poly(cyan,0,168,-6,159,6,159,w=0)
line(white,1.5,-4,160,3,160)
body=im
blank()
poly(deep,-48,120,-46,94,-34,81,-19,74,0,71,19,74,34,81,46,94,48,120,27,140,0,151,-27,140)
curve(lit,3,-41,91,-31,74,0,74,31,74,41,91)
poly(ink,-44,102,-28,91,0,104,28,91,44,102,39,127,27,140,0,149,-27,140,-39,127)
for side in [-1,1]:
    enamel(4,78,18,75,33,82,43,94,27,96,9,93)
    face(lit,7,78,18,77,32,83,36,88,22,83)
    line(deep,2,20,81,28,91)
    # ear fins
    enamel(31,94,44,83,57,60,58,88,50,111,40,121)
    face(lit,34,95,45,84,55,68,49,91,39,104)
    poly(gold,43,85,57,61,56,77,48,93,w=1.4)
    line(pale,2,46,84,55,68)
    line(ink,2,49,97,54,88)
    joint(45,113,10)
    # recessed concentric optics
    dot(21,116,21,slate,2)
    dot(21,116,18,dark,1)
    dot(21,116,15,'#145781',1)
    dot(21,116,12,cyan,0)
    dot(21,116,8,'#076798',0)
    dot(21,116,5,ink,0)
    dot(21-4*side,113,3,snow,0)
    dot(21+5*side,122,1.6,white,0)
    curve('#90fcff',1.5,10,120,21,135,32,120)
    # cheek armour
    poly(ice,41,109,49,104,47,126,35,140,14,146,11,137,25,137,36,129,w=1.6)
    face(snow,42,113,47,108,44,124,35,135,27,137,38,127)
    line(slate,1.4,36,137,43,126)
    line(deep,1.4,20,141,30,139)
    bolt(43,121,1.8)
    # stepped brow
    poly(steel,0,98,20,87,40,89,51,84,46,101,38,108,13,115,4,124,0,114,w=1.8)
    face(ice,3,102,19,90,41,91,49,87,42,102,10,113)
    face(snow if side<0 else '#eeeae4',3,100,20,89,41,90,49,86,40,97,10,108)
    rim(8,98,20,89,41,90)
    line(slate,1,32,90,29,97,15,103)
    line(ink,1.4,13,113,38,106)
    line(gold,1.4,18,110,34,106)
for side in (-1,1):
    face(slate,2,144,9,132,18,137,11,144,4,148)
    line(steel,1.4,6,144,11,137)
    line(ink,1,9,142,13,138)
poly(gold,0,144,-9,126,-6,118,0,114,6,118,9,126)
face(amber,0,142,0,120,7,125)
face(pale,-7,124,0,116,5,120,0,119)
poly(deep,0,115,-13,95,-9,81,0,74,9,81,13,95,w=1.6)
face(lit,-11,94,-8,82,0,76,7,82,0,80)
poly(gold,0,108,-9,94,0,84,9,94,w=1.4)
dot(0,94,6,dark,0);dot(0,94,4,cyan,0);dot(-1.5,92.5,1.7,snow,0)
head=im
# Combat is viewed from the rear. The same front artwork remains on cards.
im=feet.copy()
d=ImageDraw.Draw(im)
for side in (-1,1):
    poly(dark,8,211,33,207,44,214,48,227,43,232,10,232,7,225)
    enamel(9,213,33,209,40,216,38,224,11,225)
    face(lit,11,214,32,211,37,215,15,217)
    line(ink,3,12,222,36,220)
    line(cyan,1.6,16,222,30,221)
    bolt(42,226)
save('Boots',(68,166,188,238))
# Separate shoulder and forearm, both authored on the same joint grid.
blank()
side=1
def shoulder():
    joint(51,154,13)
    poly(slate,39,149,57,148,64,171,54,186,39,178)
    for y in (154,159,164):line(ink,2,44,y,59,y-2)
    # pauldrons
    enamel(28,124,52,117,67,124,77,139,72,151,51,157,30,144)
    face(lit,31,126,52,119,66,125,73,136,49,133)
    face(deep,51,146,74,139,71,150,52,155)
    poly(ice,48,130,65,125,75,138,71,144,55,148,w=1.3)
    face(snow if side<0 else '#e4e4e8',51,131,64,127,71,136,56,140)
    line(ink,2,57,141,72,137)
    line(gold,2,57,136,66,133)
    bolt(68,142,1.6)

shoulder()
save('Pauldron',(152,112,208,176))
blank()
def gauntlet():
    joint(51,158,11)
    poly(dark,40,168,58,173,60,187,53,192,41,191,36,183)
    for x in (40,46,52):
        poly(steel,x,181,x+5,182,x+4,190,x,189,w=1.2)
        line(ice,1,x+1,183,x+3,183)
    enamel(35,164,44,156,60,158,68,168,61,183,45,180,37,175)
    face(deep,47,168,65,167,60,181,46,178)
    face(lit,38,164,45,158,58,160,62,164,48,166)
    rim(38,164,45,158,55,159)
    poly(ice,50,168,65,166,60,176,50,174,w=1)
    line(gold,2,41,169,46,172)

gauntlet()
save('Gauntlet',(160,144,200,196))
blank()
# Continuous pelvic bridge behind the waist plate.
poly(dark,-29,159,29,159,27,184,17,193,-17,193,-27,184)
for side in (-1,1):
    enamel(2,169,28,165,33,182,18,189,3,185)
    line(lit,2,5,175,27,170)
    joint(23,181,6)
poly(dark,-40,132,-29,122,29,122,40,132,32,172,17,185,-17,185,-32,172)
for side in (-1,1):
    enamel(15,137,34,130,41,146,31,175,18,181)
    face(lit,31,135,37,144,31,159,24,159)
    poly(ice,24,139,35,145,31,157,22,161)
    joint(32,151,7)
    for y in (163,168,173):line(ink,2,22,y,30,y-4)
poly(slate,-22,137,22,137,18,176,10,181,-10,181,-18,176)
poly(ink,-15,143,15,143,12,171,6,175,-6,175,-12,171)
for y in range(148,173,6):
    line(steel,2,-10,y,10,y)
    line(cyan,1.5,-7,y+2,7,y+2)
line(gold,2,-8,179,8,179)
save('Body',(44,87,212,194))

# Separate feather, pivoted 8 units from the root, mirrored at runtime.
blank()
side=1
poly(deep,0,130,6,118,30,114,75,108,66,128,51,139,10,140)
face(purple,2,130,9,119,72,110,55,129,13,136)
face(lit,8,120,72,110,47,119,10,125)
rim(9,120,40,115,71,110)
poly(gold,42,123,73,110,65,125,43,131,w=1.5)
line(pale,2,45,124,67,115)
line(ink,2,16,132,36,126,50,116)
line(ice,1.4,13,129,33,123)
bolt(19,135);bolt(56,132)
joint(10,130,9)
save('Feather',(126,106,206,146))

# Bake a continuous ellipsoid in camera space. U is the signed longitude
# from the back seam. Keeping both sides preserves the offset ID paint.
import numpy as np
from PIL import ImageColor
def rgb(c):return ImageColor.getrgb(c)
atlas=Image.new('RGBA',(9*192,9*150))
sample=Image.new('RGB',(192*5,150),'#384668')
yy,xx=np.mgrid[0:400,0:512].astype(np.float32)
x=(xx-256)/194
y=(yy-212)/149
z=np.sqrt(np.maximum(0,1-x*x-y*y))
light=-.44*x-.76*y+.48*z
pitch=.39
v=y*cos(pitch)-z*sin(pitch)
longitude=np.arctan2(x,z*cos(pitch)+y*sin(pitch))*180/pi
for frame in range(81):
    yaw=(frame-40)*pi/90
    u=(longitude+2*(frame-40)+180)%360-180
    a=abs(u)
    pixels=np.zeros((400,512,4),dtype='uint8')
    def paint(mask,c):pixels[mask,:3]=rgb(c)
    pixels[:,:,:3]=rgb(deep)
    paint(light>.07,'#573594')
    paint(light>.42,'#7751c0')
    paint(light>.78,'#9466dc')
    paint(light>.963,'#b188f4')
    # One continuous cap with an offset ivory racing stripe and three ID tabs.
    paint((u>-35)&(u<-17),ice)
    paint((u>-35)&(u<-17)&(light>.44),snow)
    paint((u>-41)&(u<-38),gold)
    for u0,v0 in ((-53,-.05),(44,-.09),(-52,-.54)):
        rr=((u-u0)/3.6)**2+((v-v0)/.064)**2
        paint(rr<1,ink)
        paint(rr<.36,steel)
    paint((u>30)&(u<33),deep)
    paint((u>33)&(u<35)&(light>.3),lit)
    for h in (-.43,-.32,-.21):
        paint((u>4)&(u<21)&(v>h)&(v<h+.06),pale)
    seam=.09-.12*(a>58)
    paint(v>seam-.075,lit)
    paint(v>seam,ink)
    paint(v>seam+.07,deep)
    paint(v>seam+.23,dark)
    # Narrow ridges at the nape going into the neck connection.
    paint((v>.43)&(a<31),ink)
    for i in range(-24,25,8):
        paint((v>.46)&(abs(u-i)<2.1),slate)
    paint((a>78)&(a<99)&(v<.33)&(v>-.65),slate)
    paint((a>82)&(a<96)&(v<.13)&(v>-.52),ice)
    # Only the forward sector has a visor.
    paint((a>103)&(v>-.59)&(v<.54),ink)
    paint((a>108)&(v>-.55)&(v<-.36),snow)
    paint((a>117)&(v>-.3)&(v<.06),'#057d9f')
    paint((a>119)&(v>-.26)&(v<-.04),cyan)
    paint(z<.29,ink)
    pixels[:,:,3]=255*(z>0)
    blank()
    side=1
    def ear(sign):
        near=-sign*sin(yaw)
        ex=sign*44*cos(yaw)-6*sin(yaw)
        ey=103+near*15
        dx=sign*13*cos(yaw)+4*sin(yaw)
        poly(deep,ex-9,ey+8,ex+dx,ey-37,ex+9,ey+4,ex,ey+12)
        poly(purple,ex-6,ey+1,ex+dx,ey-31,ex+6,ey-1,ex,ey+7,w=1)
        line(lit,1.6,ex-4,ey-3,ex+dx,ey-30)
        line(gold,3,ex+dx*.63,ey-22,ex+dx*.91,ey-31)
        if near>-.23:
            r=4+9*near
            dot(ex,ey+6,r+2,dark)
            dot(ex,ey+6,r,steel,1)
            dot(ex,ey+6,.73*r,slate,1)
            line(gold,2,ex-.48*r,ey+6,ex+.48*r,ey+6)
    ear(-1)
    ear(1)
    im.alpha_composite(Image.fromarray(pixels).resize((128*S,100*S),Image.Resampling.BICUBIC),(64*S,50*S))
    for sign in (-1,1):
        opacity=min(1,max(0,(-sign*sin(yaw)+.22)/.44))
        if not opacity:continue
        base=im
        blank()
        ear(sign)
        im=Image.blend(base,Image.alpha_composite(base,im),opacity)
    cell=im.crop((64*S,50*S,192*S,150*S)).resize((192,150),Image.Resampling.LANCZOS)
    atlas.paste(cell,(frame%9*192,frame//9*150))
    if frame%20==0:sample.paste(cell,(frame//20*192,0),cell)
atlas.save(out/'Mask.png')
sample.save(proof/'helmet.png')
def pose(t):
    a=sin(t)*.84+.12
    b=sin(t*2)*3
    z=Image.new('RGBA',im.size)
    z.alpha_composite(rail.rotate(-a*30,Image.Resampling.BICUBIC,center=(128*S,148*S)))
    z.alpha_composite(feet)
    z.alpha_composite(spread(22*sin(t*2+.3)-3))
    z.alpha_composite(body,(round(a*4*S),round(b*S)))
    z.alpha_composite(head.rotate(-a*5,Image.Resampling.BICUBIC,center=(128*S,125*S)),(round(a*12*S),round((b+cos(t)*3)*S)))
    if t==0: z.resize((768,768),Image.Resampling.LANCZOS).save(proof/"portrait.png")
    return z.resize((256,256),Image.Resampling.LANCZOS)
sheet=Image.new('RGB',(768,256),'#303e61')
for i in range(24):
    frame=pose(i*pi/12)
    frame.save(root/'CardIdleSniper'/f'Idle_{i:02}.png')
    if i in (18,0,6):sheet.paste(frame,((18,0,6).index(i)*256,0),frame)
sheet.save(proof/'show.png')
