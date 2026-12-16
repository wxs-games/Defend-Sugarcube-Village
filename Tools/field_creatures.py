"""Build the three common enemies as a cel animation atlas. Python 3, aggdraw, Pillow."""
from pathlib import Path
from math import pi, sin, cos, tau, atan2, hypot
from PIL import Image
import aggdraw as ag
import sys

ROOT = Path(__file__).resolve().parents[1]
SIZE, SS = 100, 4
ink = '#12162c'
bone, ivory = '#f1cb8d', '#fff1c3'
symbols = {}

def origin(x, y, angle=0, sx=1, sy=1):
    c, s = cos(angle)*SS, sin(angle)*SS
    ctx.settransform((c*sx,-s*sy,x*SS,s*sx,c*sy,y*SS))

def path(shape, fill, width=0, stroke=ink):
    if shape not in symbols:
        symbols[shape]=ag.Symbol(shape)
    ctx.symbol((0,0),symbols[shape],ag.Pen(stroke,width) if width else None,ag.Brush(fill))

def oval(x,y,rx,ry,color,w=0):
    ctx.ellipse((x-rx,y-ry,x+rx,y+ry),ag.Pen(ink,w) if w else None,ag.Brush(color))

def leg(a,b,r,tone):
    dx,dy=b[0]-a[0],b[1]-a[1]
    origin(*a,atan2(dy,dx))
    length=hypot(dx,dy)
    oval(length*.5,0,length*.5+r*.58,r,tone,2.7)

def plant(q):
    # Loaded paw tracks the ground, then sweeps forward in a shorter airborne phase.
    q%=1
    if q<.46: return 1-2*q/.46,0
    v=(q-.46)/.54
    return -cos(pi*v),sin(pi*v)

def eyes(x,y,roll,scale=1,squint=1,c='#ffda64'):
    for side in (-1,1):
        origin(x,y,roll,side*scale,scale*squint)
        path('M 2 1 L 14 -5 C 16 4 10 8 4 5 Z',c,1.5)
        path('M 4 1 L 13 -3 L 12 0 L 5 3 Z',ivory)

def bug(q,m,brace,bite,rebound):
    # Alternate tripods; the pincers open in anticipation, closing on contact.
    s=q*tau
    rock=sin(s)*m
    x=50+1.8*rock
    y=48-2.3*cos(2*s)*m-6*brace+7*bite-2*rebound
    for side in (-1,1):
        for j in range(3):
            travel,lift=plant(q+.5*(side>0)+.5*j)
            # The middle pair plants farther out so the feet never merge at mid-stride.
            reach=30 if j!=1 else 36
            foot=(50+side*(reach+3*lift*m+2*brace),25+j*22+travel*m*10.5+4*bite*(j-1))
            knee=(x+side*(29+5*(j==1)+3*lift*m),y-28+j*20-4*lift*m)
            leg((x+side*13,y-15+j*14),knee,5.3,'#219362')
            leg(knee,foot,4.9,'#186054')
            origin(*foot,side*(.12+.32*lift*m),side,1)
            path('M -5 -5 L 1 -8 L 6 -4 L 5 3 L -2 7 L -5 1 Z','#278466',2.3)
            path('M -4 -4 L 1 -6 L 5 -3 L 1 -1 L -3 2 Z','#8ad994')
            if j==2:
                path('M -5 0 L 3 1 L -3 9 Z',bone,1.6)
    origin(x,y,.085*rock,.945+.08*brace,1-.12*brace)
    path('M 0 -35 C 20 -35 32 -18 30 4 L 25 17 Q 0 32 -25 17 L -30 4 C -32 -18 -20 -35 0 -35 Z','#124a49',3.6)
    path('M -28 0 C -28 -23 -13 -34 3 -33 Q 26 -30 28 -6 L 16 5 L 0 10 L -20 5 Z','#2baf71')
    path('M -26 -6 Q -22 -33 4 -32 L 14 -29 Q -6 -29 -13 -10 L -20 -4 Z','#8bdf80')
    path('M 2 -31 L 5 -10 L 1 3 L -1 -8 Z','#1a7655')
    head=y+10+1.55*m*sin(2*s-.7)-2*brace+3*bite
    for side in (-1,1):
        origin(x+side*17,head+6,side*(.14+.09*rock-.60*brace+.43*bite),side,1)
        path('M -6 -2 L 5 -6 Q 12 12 -5 21 L -2 10 Z','#cd8a49',2.6)
        path('M 4 -3 Q 8 10 -3 17 L 0 8 L -3 0 Z',ivory)
    origin(x,head,-.065*rock,.945+.05*brace,1)
    path('M -22 -8 Q 0 -17 22 -8 L 20 6 Q 0 22 -20 6 Z','#192339',3)
    path('M -28 1 L -30 -10 L -15 -18 L 0 -12 L 15 -18 L 30 -10 L 28 1 L 17 -3 L 0 4 L -17 -3 Z','#208c60',2.8)
    path('M -28 -10 L -15 -16 L 0 -10 L 15 -16 L 27 -10 L 13 -10 L 0 0 L -16 -8 L -27 -5 Z','#55c96c')
    path('M -7 -9 L 0 -29 L 7 -9 L 0 -2 Z',bone,2.4)
    path('M -5 -9 L 0 -25 L 0 -5 Z',ivory)
    eyes(x,head+3,-.065*rock,1.1,1-.26*brace)

def paws(q,m,brace,bite,body_x,body_y,cat):
    # Separate shoulder, elbow and foot anchors. Front claws swing past planted back paws.
    for rear in (True,False):
        for side in (-1,1):
            phase=q+(.5 if side>0 else 0)+(.53 if rear else 0)
            if cat: phase=q+(.21 if side>0 else 0)+(.5 if rear else 0)
            step,h=plant(phase)
            lift=h*m
            swing=step*m
            hip=(body_x+side*(12 if rear else 15),body_y+(-13 if rear else 5))
            fx=(24 if rear else (29 if cat else 30))
            fy=(34 if rear else 70)
            x=50+side*(fx+2*lift+(0 if rear else 3*brace-6*bite))
            y=fy+swing*(15 if cat else 13)-4*lift+(-3*brace if rear else -9*brace+15*bite)
            knee=(body_x+side*((23 if rear else 30)+4*lift),.47*hip[1]+.53*y-7-6*lift)
            rad=(5 if cat else 7)*( .77 if rear else 1)
            leg(hip,knee,rad+1,'#562e66' if cat else '#9a3f2b')
            leg(knee,(x,y),rad,'#552978' if cat else '#843a2f')
            sc=(1 if cat else 1.15)*(.78 if rear else 1)*(1+.12*lift)
            origin(x,y,-side*(.14+.31*lift),side*sc,sc)
            path('M -7 3 L -5 -7 L 3 -9 Q 11 -5 8 5 Q 0 10 -7 3 Z','#7442a5' if cat else '#d75827',2.7)
            path('M -4 -4 L 2 -8 L 6 -4 L 0 -1 Z','#bb79dc' if cat else '#ff9c38')
            for j in (-1,1):
                oval(j*3.8,5,2.5,3.4,'#f8d6be',1.4)

def ox(q,m,brace,bite,rebound):
    s=q*tau
    lean=sin(s-.48)*m
    x=50+lean*3
    y=42-3.3*cos(2*s-.65)*m-6*brace+6*bite-2*rebound
    # The tail and mane follow the shoulder beat.
    origin(x,y-9,.32*m*sin(s-.95))
    path('M -3 1 L -6 -14 L 0 -23 L 6 -14 L 3 1 Z','#81312c',2.7)
    paws(q,m,brace,bite,x,y,False)
    origin(x,y,.09*lean,1+.08*brace,1-.09*brace)
    path('M 0 -26 Q 22 -24 25 -7 L 31 5 L 20 4 L 22 14 L 0 24 L -24 15 L -21 5 L -31 7 L -26 -8 Q -21 -24 0 -26 Z','#7c302b',3)
    path('M -25 -3 Q -20 -25 0 -24 Q 19 -24 25 -4 L 19 4 L 0 7 L -21 4 Z','#d65c28')
    path('M -23 -7 Q -15 -24 3 -22 L -10 -15 L -10 -10 Z','#ff9b39')
    path('M 0 -23 L 10 -13 L 6 -7 L 11 7 L -11 7 L -7 -7 L -11 -13 Z','#412634')
    hx=50+3.2*m*sin(s-.9)
    hy=y+12-2.15*m*cos(2*s-1.45)-3*brace+6*bite
    roll=.055*m*sin(s-.4)
    for side in (-1,1):
        origin(hx+side*18,hy-5+side*roll*18,side*(.15*brace-.14*bite),side,1)
        path('M -6 -6 C 9 -4 15 -12 16 -24 C 25 -15 23 3 0 7 Z','#cb7844',3.3)
        path('M 2 -4 C 10 -5 15 -11 16 -19 Q 20 -4 6 1 L 0 2 Z',ivory)
    origin(hx,hy,roll,1-.04*bite,1+.07*bite)
    path('M -23 -6 L -16 -17 L -7 -15 L 0 -22 L 8 -15 L 18 -17 L 24 -4 L 20 3 L 24 10 L 14 12 Q 0 26 -14 12 L -24 10 L -20 3 Z','#a23624',3)
    path('M -21 -6 L -16 -15 L -7 -12 L 0 -20 L 8 -12 L 17 -15 L 21 -6 L 16 3 L 0 12 L -16 2 Z','#f76a20')
    path('M -15 -12 L -6 -10 L 0 -19 L 5 -12 L -3 -4 L -17 -6 Z','#ffa93d')
    path('M -18 -4 L 0 1 L 18 -4 L 14 10 L 0 15 L -14 10 Z','#411f30',1.8)
    eyes(hx,hy+2,roll,.94,.79-.23*brace,'#ffcb42')
    jaw=6*bite
    origin(hx,hy+12,roll,1,1)
    oval(0,3+jaw*.5,11,6+jaw*.5,'#502130',2.7)
    if jaw>1: oval(0,5+jaw*.55,6,3,'#e86153')
    for side in (-1,1):
        path('M -7 -1 L -12 -3 L -10 8 Z' if side<0 else 'M 7 -1 L 12 -3 L 10 8 Z',ivory,1.5)
    oval(0,-1,9,6,'#63303a',2)
    oval(-3,-2,1.8,2.1,ink)
    oval(3,-2,1.8,2.1,ink)
    path('M -5 -5 L 0 -7 L 6 -5 L 0 -4 Z','#ae6658')

def lynx(q,m,brace,bite,rebound):
    s=q*tau
    rise=(.5-.5*cos(s+.7))*m
    x=50+2.8*sin(s+.18)*m
    y=44-5*rise-6*brace+8*bite-2*rebound
    # A flexible, tapered tail trails behind the bounds.
    last=(x,y-12)
    for i in range(1,8):
        t=i/7
        joint=(x-9*t+16*t*sin(s-2.7*t)*m+7*t*brace,y-12-19*t+5*t*rise+4*brace*t)
        leg(last,joint,4-i*.27,'#8140ac')
        last=joint
    origin(*last,.45*sin(s-2.3)*m)
    path('M -3 3 L -5 -1 L 1 -6 L 4 1 L 1 5 Z','#d787ff',1.7)
    # Lead the head by a pose on the pounce, then take the weight back onto the rear legs.
    paws(q,m,brace,min(1,1.48*bite),x,y,True)
    origin(x,y,.1*sin(s-.4)*m,1+.13*brace,1+.08*rise)
    oval(0,1,19,24,'#4b2c74',3.5)
    path('M -16 -4 Q -10 -23 6 -20 L -2 -15 L 4 -10 L -12 -5 Z','#8848bd')
    hx=x+2*m*sin(s-.6)
    hy=y+13+1.8*cos(s-.66)*m-3*brace+2*bite
    roll=.115*m*sin(s-.4)
    for side in (-1,1):
        origin(hx+side*14,hy-8+side*roll*12,side*(.13*m*cos(s-1)+.46*brace-.32*bite),side,1)
        path('M -9 -3 L 11 -24 L 13 -8 L 17 -9 L 10 7 Z','#583384',3)
        path('M -4 -4 L 9 -19 L 7 2 Z','#e28cd7')
    origin(hx,hy,roll,1+.09*brace,1+.05*bite)
    path('M -23 -2 C -22 -23 22 -23 23 -2 L 29 3 L 19 7 L 20 12 L 0 21 L -20 12 L -19 7 L -29 3 Z','#6e38a2',3.4)
    path('M -20 -3 Q -12 -20 12 -12 L 21 -3 L 11 2 L -6 4 Z','#aa65d4')
    path('M -21 1 L -14 -6 L 0 2 L 15 -6 L 21 1 L 12 12 L 0 17 L -12 12 Z','#251e40',2)
    path('M -8 -10 L 0 -6 L 9 -11 L 0 1 Z','#ffe3d1')
    eyes(hx,hy+2,roll,1.08,.93-.2*brace,'#60ffeb')
    origin(hx,hy,roll)
    oval(0,12,6,2.7+4*bite,'#411937',1.5)
    if bite>.25: oval(0,12+3*bite,3.5,2*bite,'#dc6777')
    path('M -8 8 L -4 10 L -7 15 Z M 8 8 L 4 10 L 7 15 Z',ivory,1)

def ease(v):
    v=min(max(v,0),1)
    return v*v*(3-2*v)

def frame(kind,index):
    global ctx
    ctx=ag.Draw('RGBA',(SIZE*SS,SIZE*SS),(0,0,0,0))
    if index<16:
        phase,m,brace,bite,back=index/16,1,0,0,0
    else:
        a=index-16
        phase,m=0,0
        brace=ease(a/5)*(1-ease((a-5)/3))
        bite=ease((a-5)/3)*(1-ease((a-8)/4))
        back=ease((a-8)/4)*(1-ease((a-12)/3))
    [bug,ox,lynx][kind](phase,m,brace,bite,back)
    raw=Image.frombytes('RGBA',(400,400),ctx.tobytes())
    return raw.resize((SIZE,SIZE),Image.Resampling.LANCZOS)

if __name__=='__main__':
    atlas=Image.new('RGBA',(1024,1024))
    for k in range(3):
        for j in range(32):
            im=frame(k,j)
            bbox=im.getchannel('A').point(lambda a:255 if a>30 else 0).getbbox()
            if min(bbox[0],bbox[1],100-bbox[2],100-bbox[3])<2:
                raise ValueError(f'Pose {k}/{j} touches atlas cell edge: {bbox}')
            n=k*32+j
            atlas.paste(im,(2+102*(n%10),2+102*(n//10)))
    out=Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'Assets/Art/CreaturePrototypes/FieldCreatures.png'
    atlas.save(out,optimize=True)

