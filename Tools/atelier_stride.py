"""Redcap walk, world space in Blender units. Contacts drive posing, shadows and foley."""
from math import cos,sin,pi,sqrt,atan2
from struct import pack

frames=288
cam=.409
rise=.122
depth=cam+sqrt(1-cam**2)*rise
unit=28.3
# Long pauses belong to the planted feet. Short shuffles carry less weight.
# (heel strike, start of swing, strength). First contact is the right foot.
contacts=[(10,1,.36),(22,11,.57),(36,24,.81),(49,37,.90),(62,51,.99),
          (74,63,.92),(87,76,1.),(101,89,.84),(116,103,.72),(128,117,.46),
          (140,129,.36),(176,165,.52),(189,177,.82),(201,190,.96),
          (213,203,1.),(226,215,.91),(239,227,1.),(253,241,.85),
          (268,255,.66),(282,270,.36)]

def clamp(x):return max(0.,min(1.,x))
def ease(x):
    x=clamp(x)
    return x*x*(3-2*x)
def interp(t,keys):
    # Nonuniform cubic Hermite with level tangents at stops and reversals.
    t%=frames
    ext=[(keys[-2][0]-frames,keys[-2][1])]+keys+[(keys[1][0]+frames,keys[1][1])]
    def slope(a,b,c):
        l=(b[1]-a[1])/(b[0]-a[0]);r=(c[1]-b[1])/(c[0]-b[0])
        return 2*l*r/(l+r) if l*r>0 else 0
    for a,b,c,d in zip(ext,ext[1:],ext[2:],ext[3:]):
        if t<=c[0]:
            dt=c[0]-b[0];u=(t-b[0])/dt
            return b[1]+(c[1]-b[1])*ease(u)+dt*u*(1-u)*((1-u)*slope(a,b,c)-u*slope(b,c,d))

def centre(t):
    y=interp(t,[(0,0),(8,0),(22,.31),(36,1.12),(62,3.29),(87,5.51),(102,6.68),
                (120,7.58),(132,7.73),(165,7.73),(177,7.45),(190,6.53),
                (213,4.45),(239,2.08),(256,.77),(271,.12),(282,0),(288,0)])
    return .346*y-.26*sin(y*.92),y
def heading(t):
    return interp(t,[(0,.33),(9,1.06),(21,2.34),(34,2.86),(62,2.57),(89,2.92),
                     (104,2.97),(119,2.34),(135,1.29),(144,1.18),(158,1.23),
                     (166,.92),(178,.12),(187,-.20),(201,-.31),(225,-.56),
                     (253,-.28),(272,-.06),(280,.11),(288,.33)])

def support(i):
    # Aim for the midpoint of each support interval. An ankle stays in world
    # space until toe-off, including when the body turns over that ankle.
    s=1 if i%2==0 else -1
    f=contacts[i][0]
    end=contacts[(i+1)%len(contacts)][0]
    if end<f:end+=frames
    t=(f+end)*.5
    x,y=centre(t); a=heading(t)
    pad=.384 if i in (0,1,8,9,10,11,18,19) else .342
    if i==0:return -.38,.572,1.86
    if i==9:return 2.30,7.31,1.14
    if i==10:return 2.80,8.074,1.25
    return x+s*pad*cos(a), y+s*pad*sin(a), a+.095*s

def foot(t,s):
    k=0 if s>0 else 1
    for i in range(k,len(contacts),2):
        strike,off,impact=contacts[i]
        if t<=strike:break
    else:
        i=k
        strike,off,impact=contacts[i]
        t-=frames
    prev=(i-2)%len(contacts)
    last=contacts[prev][0]-(frames if prev>i else 0)
    x,y,a=support(prev);nx,ny,na=support(i)
    u=clamp((t-off)/(strike-off))
    v=ease((u-.018)/.971)
    height=(.08+.118*impact)*sin(pi*u)**1.85*(1+.45*cos(pi*u))
    # Trailing heel lifts around the toe, the incoming boot rocks over its heel.
    # The front boot rolls down with the force of its own strike, independent
    # of the next step. Both ends of the roll have zero angular velocity.
    def rocker(age):
        return sin(pi*clamp((age+3.7)/6.4))**2
    roll=.42*impact*sin(pi*clamp((t-off+3.6)/(strike-off+3.6)))**1.7*(1-ease((u-.22)/.57))
    roll-=.172*(impact*rocker(t-strike)+contacts[prev][2]*rocker(t-last))
    angle=a+(na-a)*ease((u-.09)/.88)
    out=s*(.226 if i==1 else .064)*sin(pi*u)**2
    return x+(nx-x)*v+out*cos(angle),y+(ny-y)*v+out*sin(angle),angle,height,roll

def gait(t):
    # One half phase per step. Walking amplitude decays while admiring the garden.
    t%=frames
    for i,(at,off,strength) in enumerate(contacts):
        if t<at:break
    else:
        i=0;at=contacts[0][0];t-=frames
    start=contacts[i-1][0]-(frames if i==0 else 0)
    u=(t-start)/(at-start)
    motion=interp(t,[(0,.05),(15,.46),(33,.84),(55,.94),(78,1),(102,.91),(116,.60),(137,.07),
                     (143,0),(158,0),(173,.42),(194,.94),(210,1),(238,.94),(268,.51),(283,.08),(288,.05)])
    return (i-1+u)*pi,motion

def track(t):
    x,y=centre(t)
    px=419+unit*x; py=1138-unit*y*depth
    data=[px,py]
    for s in (-1,1):
        a,b,yaw,h,roll=foot(t,s)
        data.extend([419+(a+.10*sin(yaw))*unit,1138-(b-.10*cos(yaw))*depth*unit,1-min(.8,h*2.8+abs(roll)*.45)])
    return pack('<8f',*data)

