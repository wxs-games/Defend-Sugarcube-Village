"""Draw 3 animated briar silhouettes and an independent leg bind. No runtime mesh allocation."""
from PIL import Image,ImageDraw
import math as m,cmath as cm
from atelier_sheets import dest,import_settings
S=4
W,H=160,184
ink='#392e23'
def clamp(t):return min(1,max(0,t))
def ease(t):
    t=clamp(t)
    return t*t*(3-2*t)
def xy(p):return round(p.real*S),round(p.imag*S)
def poly(points,c):d.polygon([xy(p) for p in points],fill=c)
def dot(p,r,c,ry=None):
    if r<.15:return
    v=r+1j*(r if ry is None else ry)
    d.ellipse([xy(p-v),xy(p+v)],fill=c)
def line(points,c,w):
    if w>.18:d.line([xy(p) for p in points],fill=c,width=max(1,round(S*w)),joint='curve')
def leaf(p,v,bend=1,petal=False):
    if abs(v)<1:return
    a,b=(('#ef4a41','#ff9674') if petal else ('#4c9b43','#a3d53d'))
    mid=p+v*(.53+.105j*bend)
    def shape(k):
        return [p,mid-v*(.27+.205j*k),mid-v*.29j*k,p+v,mid+v*(.14+.19j*k),mid+v*(-.1+.25j*k)]
    poly(shape(1),a)
    poly([p,mid-v*(.27+.205j),mid-v*.29j,p+v,mid],b)
    line(shape(1)+[p],ink,min(2.1,.09*abs(v)))
    line([p,mid,p+v*.86],('#ffd77c' if petal else '#f0ed7c'),1.2)
def bloom(p,r,f):
    if r<1:return
    for i in range(5):
        q=p+cm.rect(.61*r,i*1.2566+f)
        dot(q,.51*r,ink)
        dot(q,.51*r-1.45,'#fb6353')
        dot(q-1j*r*.16,.25*r,'#ffa576')
    dot(p,r*.45,ink);dot(p,r*.33,'#ffce3c');dot(p-r*(.09+.12j),r*.15,'#fff6c3')
def vine(curve,g,wide,seed,flower):
    if g<.015:return
    n=max(4,round(g*68))
    q=[curve(g*i/n) for i in range(n+1)]
    def unit(i):
        v=q[min(n,i+1)]-q[max(0,i-1)]
        return v/max(abs(v),.001)
    def r(i):return wide*min(1,4*g)*(.22+.78*(1-(i/n)**2))
    def strip(a,b,c):
        side=lambda k:[p+unit(i)*1j*r(i)*k for i,p in enumerate(q)]
        poly(side(a)+side(b)[::-1],c)
    strip(-1.25,1.25,ink);strip(-.98,.98,'#19634b');strip(-.93,.46,'#58ad36');strip(-.8,-.36,'#c7e44a')
    for j in range(9):
        u=.088+j*.102
        if u>=g:break
        i=round(u/g*n)
        k=ease((g-u)/.139)
        w=unit(i)
        v=w*(1j if (j+seed)%2==0 else -1j)
        p=q[i]+v*r(i)*.64
        if j in (1,4,7) and wide>3.1:
            leaf(p,(v+w*(.26+.72*k))*wide*2.45*k,1-j%2*2)
        else:
            tip=p+(v*1.95-w*.66)*wide*k
            a=p-w*wide*.84*k;b=p+w*wide*.81*k
            poly([a,tip,b],ink);poly([a+(p-a)*.29,p+(tip-p)*.76,b+(p-b)*.31],'#ffad36')
            poly([a+(p-a)*.29,p+(tip-p)*.76,p],'#fff1a0')
    tip=q[-1]
    f=ease((g-.8)/.2)
    if flower:bloom(tip,wide*1.48*f,seed+f*.83)
    else:leaf(tip-unit(n)*4,unit(n)*wide*1.64,petal=True)
def shoot(j,variant):
    t=j/35
    g=clamp(t/.31)
    h=(1-(1-g)**2)*ease((1-t)/.225)
    side=[1,1,1][variant]
    wag=m.sin(t*14+variant)*.115+.24*m.sin(g*m.pi)
    root=80+147j
    for i in range(6):
        dot(root+(i-2.5)*9+1j*(i%2)*3,8*h,'#573729',4.1*h)
        dot(root+(i-2.5)*9+1j*(i%2)*3-2j,5*h,'#c18441',2*h)
    for i in range(10):
        u=clamp((t-.012*(i%3))/.39)
        p=root+(-1)**i*(8+(30+i%4*9)*u)-1j*(24+i%3*12)*4*u*(1-u)
        dot(p,(1-u)*(3+i%3),'#693823')
        dot(p-1j,(1-u)*2,'#e3b462')
    def main(u):
        theta=u*3.98+variant*.88
        x=(m.sin(theta)*u*37+u*wag*69)*side
        return root+x-1j*(u*(116-variant*7)+8*m.sin(u*m.pi))
    def hook(u):
        # Uncurl beside the main shoot, then draw the hooked tip back in.
        a=u*(4.8+.24*m.sin(t*13))
        return root+side*((40 if variant!=2 else -40)*m.sin(u*2.21)+(16 if variant!=2 else -16)*m.sin(a))-1j*(55*u+19*(1-m.cos(a))+3*u*m.cos(t*15))
    spread=ease(t/.18)*ease((1-t)/.17)
    for k in (-1,1):
        def runner(u):
            return root+k*68*u+1j*(8*m.sin(u*5+k+variant)-13*u*u-6*u*m.sin(t*10))
        vine(runner,spread,3.45,variant+1,False)
    vine(hook,h*ease((t-.015)/.23),5.7,variant+1,False)
    vine(main,h,8.2,variant,variant!=1)
    for i in (-1,1):
        leaf(root+i*4,(i*32-17j)*h*(1+.13*m.sin(t*17+i)),i)
    for i in range(4):
        u=clamp((t-.69-.027*i)/.23)
        p=main(.98-.15*i)+(-1)**i*u*26+1j*(52*u*u-13*u)
        leaf(p,cm.rect(16*m.sin(u*m.pi),u*6+i),petal=i%2==0)
def bind(j):
    g=ease((j+1)/10)
    for side in (-1,1):
        def curve(u):
            return 80+side*(63*(1-u)**1.15-17*u)+1j*(92+17*m.sin(m.pi*u)-24*u)
        vine(curve,g,4.6,side,False)
page=Image.new('RGBA',(12*W,10*H))
for i in range(120):
    im=Image.new('RGBA',(W*S,H*S))
    d=ImageDraw.Draw(im)
    if i<108:shoot(i%36,i//36)
    else:bind(i-108)
    page.paste(im.resize((W,H),Image.Resampling.LANCZOS),(i%12*W,i//12*H))
target=dest/'WildBriar.png'
import_settings(target,dest/'BloomArt.png.meta')
import sys
sys.path.insert(0,'Library/WatchEncoder')
import imagequant
imagequant.quantize_pil_image(page,dithering_level=.08).save(target,optimize=True)
print(target,target.stat().st_size)
