"""High-detail procedural animation study. Coordinates in character space, Y up, Z forward."""
import os
os.environ.setdefault('GARDEN_SIZE','1200')
from garden_cast import (ctx,fb,N,depth,prog,shapes,T,X,Y,Z,ball,link,part,V,render as draft,
                         smooth,pi,sin,cos,sqrt,np,Image,minimum_filter)
from scipy.interpolate import CubicSpline
from functools import lru_cache
from PIL import ImageDraw
from pathlib import Path
import sys
from scipy.ndimage import gaussian_filter

# Swept cross sections along a seam, curl or garment, with true surface normals.
@lru_cache(None)
def sweepmesh(points,folds):
    data=np.array(points)
    u=np.linspace(0,1,len(points))
    a=np.linspace(0,1,len(points)*6)
    sp=CubicSpline(u,data,bc_type='natural')
    x,y,z,r,s=sp(a).T[:,:,None]
    theta=np.linspace(0,2*pi,57)[None,:]
    f=1+folds*(np.sin(7*theta+3*a[:,None])+.38*np.cos(13*theta-4*a[:,None]))
    xyz=np.stack([x+r*f*np.sin(theta),y+0*theta,z+s*f*np.cos(theta)],-1)
    norm=np.cross(np.gradient(xyz,axis=1),np.gradient(xyz,axis=0))
    norm[:,0]=norm[:,-1]=(norm[:,0]+norm[:,-1])/2
    norm/=np.maximum(1e-9,np.linalg.norm(norm,axis=2,keepdims=True))
    ix=np.arange(len(a)*57).reshape(len(a),57)[:-1,:-1,None]+[0,1,57,57,58,1]
    buf=ctx.buffer(np.concatenate([xyz,norm],-1).astype('f4'))
    shapes.append(ctx.vertex_array(prog,[(buf,'3f 3f','p','n')],ctx.buffer(ix.astype('i4'))))
    return len(shapes)-1
def sweep(m,c,rows,folds=0):
    part(m,(1,1,1),c,sweepmesh(tuple(rows),folds))
def tube(m,c,r,*points):
    for p,q in zip(points,points[1:]):
        link(m,p,q,r,c)
    for p in points:ball(m,p,(r,r,r),c)
def ring(m,c,rx,rz,y,r,start=-pi,end=pi,drop=0,steps=42):
    tube(m,c,r,*[(rx*sin(q),y-drop*cos(q),rz*cos(q)) for q in np.linspace(start,end,steps)])
def stitch(m,rx,rz,y,start,end,n,c='ffdc91'):
    for v in np.linspace(start,end,n):
        link(m,(rx*sin(v-.032),y,rz*cos(v-.032)),(rx*sin(v+.032),y,rz*cos(v+.032)),.004,c)
skin='ffc491'; umber='572a22'; hair='793318'; chestnut='a64c20'; black='2e1721'
white='fff0cf'; linen='ecc087'; jade='218c81'; dark='125060'; brass='ffb632'; leather='ab5022'
def face(m,t,hit):
    # Full cheeks and taper under the jaw.
    sweep(m,skin,[(0,-.426,.101,.002,.003),(0,-.39,.084,.196,.221),
        (0,-.31,.052,.361,.361),(0,-.187,.038,.473,.455),(0,.009,.01,.512,.497),
        (0,.263,-.035,.462,.445),(0,.427,-.035,.288,.299),(0,.49,0,.001,.001)])
    ball(m,(0,.083,-.126),(.55,.51,.492),umber)
    blink=1-.98*max(0,1-abs(t-.78)*24)
    for i in (-1,1):
        ear=m@Y(1.36*i)
        ball(ear,(0,-.13,.506),(.116,.14,.096),skin)
        ball(ear,(0,-.131,.582),(.07,.088,.029),'df7145')
        ball(ear,(.01,-.159,.608),(.048,.044,.02),'ffac76')
        eye=m@Y(i*.421)@T(0,-.067,.498)@X(.12)
        if blink>.1:
            ball(eye,(0,0,0),(.065,.111*blink,.026),'482225')
            ball(eye,(0,-.011*blink,.016),(.052,.088*blink,.02),'843916')
            ball(eye,(0,.014*blink,.022),(.05,.075*blink,.018),black)
            ball(eye,(-.017,.042*blink,.04),(.02,.024*blink,.008),'ffffff')
            ball(eye,(.019,-.04*blink,.039),(.009,.009,.003),'ffe895')
        tube(eye,black,.011,(-.06,.035*blink,.006),(-.032,.09*blink,.012),(.012,.105*blink,.012),(.065,.059*blink,.002))
        brow=eye@T(0,.176,-.003)@Z(i*(hit*.28-.09))
        tube(brow,umber,.017,(-.069,0,0),(-.02,.028,.005),(.038,.023,.005),(.069,0,0))
        cheek=m@Y(.65*i)@T(0,-.189,.482)@X(.27)
        ball(cheek,(0,0,0),(.087,.038,.014),'ff9370')
        for j in (-1,0,1):ball(cheek,(.036*j,.008+.006*(j%2),.014),(.008,.008,.005),'bc5934')
        for j in range(4):
            curl=m@Y(i*(1.28+j*.42))@T(0,0,-.05)
            sweep(curl,hair if j%2 else umber,[(.09,-.35,.468,.001,.001),(0,-.247,.454,.136,.075),(0,-.066,.479,.171,.106),(0,.19,.438,.17,.13),(0,.36,.39,.001,.001)])
    ball(m,(0,-.184,.489),(.035,.024,.02),'f09057')
    mouth=m@T(0,-.271,.444)@X(.61)
    if hit<.62:
        ball(mouth,(0,0,0),(.102,.058,.016),black)
        ball(mouth,(0,-.024,.012),(.073,.031,.009),'ff6860')
        ball(mouth,(0,.045,.011),(.122,.037,.014),skin)
        tube(mouth,umber,.009,(-.103,.027,.015),(0,.011,.018),(.103,.027,.015))
    else:tube(mouth,umber,.012,(-.074,0,0),(0,.022,.007),(.074,0,0))
    for i,(angle,length) in enumerate([(-1.05,.38),(-.76,.25),(-.45,.18),(-.12,.19),(.3,.155),(.63,.17),(.95,.35)]):
        curl=m@Y(angle)@T(0,.28,-.021)@Z(.21)
        sweep(curl,[hair,chestnut,umber][i%3],[(.09,-length,.526,.001,.002),(.038,-length*.77,.524,.08,.059),(-.038,-length*.34,.487,.144,.087),(-.058,.07,.412,.151,.101),(-.04,.188,.34,.002,.001)])
    scarf=m@T(0,.237,-.071)@X(-.238)@Z(-.053)
    sweep(scarf,white,[(0,-.19,0,.34,.31),(0,-.112,0,.56,.586),(0,.029,0,.59,.618),
        (0,.23,-.032,.501,.545),(0,.372,-.062,.318,.349),(0,.438,-.071,.108,.104),(0,.444,-.073,.001,.001)],.019)
    for i in range(3):
        band=scarf@Z(.115*(i-1))@X(.046*i)
        y=-.104+i*.052
        sweep(band,[linen,'f9d493',white][i],[(0,y-.061,0,.54,.568),(0,y-.035,0,.607,.649),
              (0,y,0,.617,.654),(0,y+.07,0,.595,.632)],.006)
    stitch(scarf,.618,.66,-.022,-1.37,1.42,26,'c78e50')
    knot=scarf@T(-.234,-.177,-.554)
    for i in (-1,1):
        bow=knot@X(-.59*i)@Z(.583*i)
        sweep(bow,white,[(0,0,0,.005,.005),(0,.086*i,-.16,.114,.084),(-.022,.187*i,-.28,.123,.098),(-.057,.23*i,-.41,.001,.001)],.042)
    ball(knot,(0,0,0),(.159,.148,.146),linen,2)
    # A sprout tucked behind the knot.
    sprout=scarf@Y(-1.18)@T(0,.048,.633)
    for i in (-1,1):
        sweep(sprout@Z(i*.72),'8fc538' if i==1 else '41a553',[(0,0,0,.003,.003),(0,.114,0,.069,.028),(0,.202,0,.049,.017),(0,.269,.04,.002,.001)])
    ball(sprout,(0,0,0),(.062,.063,.037),brass)
def finish():
    col=np.frombuffer(fb.read(components=4),np.uint8).reshape(N,N,4).copy()
    z=np.frombuffer(depth.read(),np.float32).reshape(N,N)
    k=max(1,N//420)
    # Multiscale contact shading, measured only between neighbouring visible surfaces.
    ao=np.zeros_like(z)
    for r in (3*k,9*k,22*k):
        for angle in np.arange(8)*pi/4:
            d=(z-np.roll(z,(round(r*sin(angle)),round(r*cos(angle))),(0,1)))*8
            ao+=np.clip((d-.006)*25,0,1)*np.clip(1-d*1.6,0,1)
    ao=gaussian_filter(ao,k*1.4)
    col[:,:,:3]=(col[:,:,:3]*np.exp(-ao[:,:,None]*V([.025,.043,.047]))).astype('u1')
    edge=(z-minimum_filter(z,2*k+1)>.019)
    rim=(z==1)&(minimum_filter(z,4*k+1)<1)
    col[edge]=[71,35,32,255]
    col[rim]=[49,24,28,255]
    return Image.fromarray(col[::-1])
def boots(m):
    ball(m,(0,.071,.055),(.173,.058,.254),'47202a',2)
    ball(m,(0,.102,.06),(.178,.047,.25),'cf7532',2)
    ball(m,(0,.164,.059),(.174,.107,.238),'9e481f',2)
    ball(m,(0,.23,-.047),(.156,.162,.151),umber,2)
    ball(m,(0,.32,-.036),(.179,.066,.168),leather,2)
    for y in [.199,.245]:
        for i in [-1,1]:
            link(m,(-.079*i,y,.147),(.077*i,y+.045,.118),.013,'ffc477')
    for i in (-1,1):
        ball(m,(.17*i,.317,.025),(.014,.037,.037),brass)
        for j in range(6):ball(m,(.169*i,.112,.042*j-.076),(.009,.006,.011),white)
def costume(m):
    sweep(m,white,[(0,.04,0,.161,.145),(0,.11,0,.311,.243),(0,.205,0,.29,.214),
        (0,.36,.013,.352,.26),(0,.487,0,.336,.229),(0,.54,0,.194,.179)],.03)
    sweep(m,jade,[(0,-.126,.019,.382,.311),(0,-.077,.018,.38,.299),(0,.088,0,.311,.261),
        (0,.178,0,.314,.263),(0,.36,0,.339,.289),(0,.415,0,.327,.275),(0,.417,0,.001,.001)],.015)
    ring(m,dark,.381,.309,-.12,.012)
    stitch(m,.38,.317,-.085,-1.43,1.42,26)
    for i in (-1,1):
        p=m@Y(.59*i)
        link(p,(0,.342,.287),(0,.516,.196),.046,leather,1)
        ball(p,(0,.363,.299),(.037,.037,.017),brass)
    ball(m,(0,.291,.292),(.109,.061,.013),dark,1)
    ball(m,(0,.311,.307),(.102,.009,.008),linen,1)
    ball(m,(0,.112,0),(.345,.062,.298),umber,1)
    ball(m,(0,.113,.298),(.096,.069,.021),brass,1)
    ball(m,(0,.112,.317),(.061,.041,.009),umber,1)
    pouch=m@Y(-1.22)@Z(-.11)
    ball(pouch,(0,.057,.351),(.151,.137,.055),leather,1)
    ball(pouch,(0,.12,.4),(.154,.065,.025),'d98037',2)
    ball(pouch,(0,.084,.428),(.027,.027,.012),brass)
    for i in (-1,1):
        part(pouch@T(i*.059,.202,.359)@Z(-i*.19),(.019,.11,.02),brass if i==1 else 'e8432a',1)
    ball(m,(0,.539,0),(.33,.082,.264),'da3322',2)
    ring(m,'fd6b32',.329,.26,.558,.018,drop=.026)
def mallet(w):
    link(w,(0,-.285,0),(0,.422,0),.052,leather)
    for j in range(10):
        ball(w,(0,-.203+.037*j,0),(.057,.024,.06),umber if j%2 else 'd58338',2)
    for y in [-.264,.246,.273,.561]:
        ball(w,(0,y,0),(.071,.022,.074),brass,2)
    ball(w,(0,.421,0),(.131,.133,.223),'4d5367',1)
    ball(w,(0,.421,0),(.142,.144,.11),'8091a1',1)
    for i in (-1,1):
        ball(w,(0,.421,i*.202),(.15,.155,.078),'adb9ca',1)
        ball(w,(0,.421,i*.269),(.129,.134,.027),'dbe1e5',1)
        ball(w,(0,.421,i*.118),(.143,.146,.018),brass,1)
        ball(w,(i*.141,.421,0),(.018,.07,.071),umber,2)
        ball(w,(i*.153,.421,0),(.015,.053,.053),brass,2)
        part(w@T(i*.17,.421,0)@X(.76),(.005,.025,.025),'fff2aa',1)
def hold(w,i):
    ball(w,(i*.076,0,-.027),(.081,.108,.089),skin)
    for j in range(4):
        finger=w@T(i*.055,.055-.038*j,.031)@Z(.11*i)
        ball(finger,(0,0,.037),(.078,.027,.036),skin,2)
        ball(finger,(-i*.055,0,.027),(.035,.026,.037),'ffb482')
    part(w@T(i*.09,.065,.048)@Z(-i*.67),(.044,.071,.044),skin)
def artisan(t):
    lift=smooth(.035,.36,t)-smooth(.38,.547,t)
    hit=smooth(.385,.55,t)-smooth(.64,.977,t)
    bounce=abs(sin(max(0,t-.55)*47))*max(0,1-abs(t-.55)*8)
    root=T(-.137,0,0)@X(.096)@Y(.993)
    hip=.628+.032*lift-.076*hit+.009*cos(2*pi*t)
    lean=-.049*lift+.375*hit+.02
    body=T(0,hip,-.059*lift+.055*hit)@X(lean)@Y(-.118*lift+.083*hit)
    for i in (-1,1):
        foot=V([i*.259,0,i*.183])
        boots(root@T(*foot)@Y(.222*i))
        leg=V([i*.161,hip,0])
        knee=(foot+leg)*.5+V([i*.042,.12,.086+.096*hit])
        link(root,leg,knee,.172,'98512d')
        link(root,knee,foot+[0,.292,0],.146,'aa5f33')
        ball(root,knee,(.169,.119,.17),'ad6333',2)
    costume(root@body)
    face(root@body@T(0,1.014,.002)@Y(-.539+.15*hit)@X(.044+.046*hit-.074*lift),t,hit)
    w=T(.094*lift,.887+.48*lift-.402*hit+.069*bounce,.654+.121*lift+.169*hit)@X(.57-.304*lift+1.082*hit-.044*bounce)
    mallet(root@w)
    # Offcut on the floor, aligned to the hammer face at full reach.
    if '--stage' in sys.argv:
        block=root@T(0,0,1.239)
        for j in range(2):
            wood=block@T(0,.043+.078*j,0)@Y(-.1+.15*j)
            part(wood,(.336,.042,.287),'cc7132' if j==0 else 'e7933c',1)
            for l in range(3):
                ball(wood,(-.335,.017*l-.018,.024*cos(l)),(.004,.005,.165+.05*sin(l)),'a54c26')
            for l in [-1,1]:
                ball(wood,(.03,.041,.18*l),(.215,.004,.008),'f8be6a')
        for j in range(7):
            u=(t-.545-.005*j)*4
            if 0<u<1:
                m=block@T(-.106-.263*u,.165+(.74+.17*(j%3))*u*(1-u),.024+(-1)**j*(.14+.259*u+.039*j*u))
                part(m@Z(j+u*7)@X(j+u*4),(.039*(1-u),.018*(1-u),.018*(1-u)),'ffcc58',1)
    for i in [-1,1]:
        shoulder=(body@V([.293*i,.421,0,1]))[:3]
        grip=w@T(0,i*.093,0)
        hand=(grip@V([.105*i,0,-.056,1]))[:3]
        d=hand-shoulder
        direction=V([i*.591,-.98,-.325])
        direction-=d*np.dot(d,direction)/np.dot(d,d)
        reach=sqrt(max(.001,.398**2-np.dot(d,d)/4))
        elbow=(hand+shoulder)*.5+reach*direction/np.linalg.norm(direction)
        link(root,shoulder,elbow,.133,white)
        ball(root,shoulder,(.14,.133,.147),white)
        link(root,elbow,hand,.086,skin)
        link(root,elbow*.79+shoulder*.21,elbow,.148,linen)
        link(root,elbow*.9+shoulder*.1,elbow,.149,white)
        link(root,elbow*.37+hand*.63,elbow*.21+hand*.79,.103,umber)
        link(root,elbow*.31+hand*.69,elbow*.27+hand*.73,.108,brass)
        hold(root@grip,i)
def frame(t):
    fb.clear()
    artisan(t)
    return finish()
if __name__=='__main__':
    out=Path('Library/Artisan')
    out.mkdir(exist_ok=True)
    for i in range(72) if '--all' in sys.argv else [0,25,40]:
        im=frame(i/72)
        print(i,im.getbbox(),flush=True)
        im.resize((768,768),Image.Resampling.LANCZOS).save(out/f'{i:02}.png')
