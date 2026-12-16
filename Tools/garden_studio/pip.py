"""Pip, bottle-cap gym. Punches, settle and independent recovery breath."""
from tailor import *

class Pip(Cast):
    def __init__(self):
        super().__init__('Pip')
        self.take=[('Practice',84),('Rest',24),('LowerGloves',12)]
        self.keys=[0,11,17,29,45,56,78,93]
        self.zoom=5.46;self.angle=1.145;self.centre=(0,-.40,2.14);self.elev=2.94
        self.armLen=.627;self.legLen=.554
        facebase(self,'Pip')
        cherry=mat('Lacquer red gloves','cd321f',.38,grain=99)
        cord=mat('Cherry red patch','8b251e',.61)
        blue=mat('Indigo silk','264d7a',.63,grain=130)
        ocean=mat('Lagoon stripes','2a898c',.65)
        sun=mat('Marigold knit','ec8a22',.75,grain=122)
        self.part('Quiff')
        ell(self.hair,(0,.136,.429),(.911,.829,.761))
        ell(self.hair,(0,.38,.007),(.818,.548,.534))
        # Individually swept coils keep a clear profile when viewed from the side.
        for i in range(13):
            a=1.1+4.08*i/12
            ob=taper(self.hair2 if i%4==2 else self.hair,'Nape curl',[
                (0,-.704,.587,.135,.12),(.048,-.804,.32,.206,.17),
                (.042,-.83,.12+.108*cos(a),.188,.125),(-.043,-.784,-.116+.214*cos(a),.108,.097),
                (-.117,-.686,-.212+.291*cos(a),.01,.02)])
            ob.rotation_euler.z=a
        for i in range(9):
            t=(i-4)/4
            x=t*.833;y=-.62+.37*t*t
            h=1.26-.43*abs(t)**1.6+.067*sin(i*3)
            m=self.hair if i%3!=1 else self.hair2
            taper(m,'Crest',[(x*.86,y+.094,.51,.195,.151),(x,y,.707,.231,.219),
                (x+.086,y-.025,h-.182,.25,.225),(x+.011,y+.117,h-.016,.155,.154),
                (x-.117,y+.272,h,.059,.081),(x-.167,y+.318,h-.058,.008,.009)])
            if i%2==0:line(self.hair2,.017,(x+.02,y-.199,.79,.04),(x+.054,y-.212,h-.14,.9),(x-.026,y+.035,h-.009,.02))
        for j in range(8):
            a=tau*j/8;ell(self.hair,(.664*sin(a),-.61*cos(a)+.09,.808),(.283,.308,.267+.06*cos(3*a)))
        def band(a,h,r=0):
            return ((.965+r)*sin(a),.02-(.894+r)*cos(a),h+.085*cos(a)-.033*sin(a))
        rings('Folded headband',blue,[[band(a*tau/72,z,r) for a in range(72)] for z,r in
             [(.244,-.112),(.25,.001),(.31,.037),(.422,.028),(.517,.025),(.547,-.064)]],2,False)
        for z,r in ((.279,.018),(.491,.013)):trim(sky,r,lambda a:band(a,z,.03))
        for j in range(3):
            a=.99+.104*j
            line(vanilla,.027,band(a,.31,.046),band(a+.07,.46,.046))
        ball(blue,(.354,.837,.289),.195)
        self.part('Band tails')
        for j in range(2):
            taper(blue,'Silk tail',[(.339,.839,.279,.088,.066),(.446,.991,.196,.14,.061),
                (.44+.12*j,1.214,.08-.21*j,.165,.044),(.544,1.448-.18*j,.154-.449*j,.101,.035),
                (.61,1.561-.2*j,.201-.485*j,.014,.012)],(1,0,0))
        self.part('Hips')
        ell(blue,(0,.02,.015),(.58,.403,.321))
        self.part('Coat')
        loft('Raglan jersey',sun,[(-.074,.422,.33),(.02,.524,.378),(.219,.5,.389),(.413,.47,.359),
            (.71,.588,.412),(.968,.637,.458),(1.102,.624,.354),(1.226,.368,.308),(1.24,.216,.156)])
        loft('Ribbed sash',blue,[(-.05,.488,.398),(-.036,.576,.425),(.037,.592,.431),(.207,.542,.402),(.212,.466,.34)])
        for z in (.011,.132):roll(sky,z,.574-z*.16,.428-.155*z,.017)
        roll(vanilla,1.146,.396,.323,.083)
        ell(self.skin,(0,0,1.204),(.295,.295,.23))
        for s in (-1,1):
            line(blue,.043,(s*.4,-.212,1.17),(s*.459,-.294,.945),(s*.426,-.236,.549),(s*.416,-.219,.202))
            line(vanilla,.017,(s*.333,-.287,1.14),(s*.397,-.349,.946),(s*.366,-.255,.527),(s*.361,-.273,.189))
        ell(vanilla,(.029,-.417,.819),(.245,.038,.216))
        heartleaf(.029,-.459,.778,.57,ocean,petrol)
        legs(self,blue,vanilla,cherry,honey,True)
        sleeves(self,sun,blue,vanilla,True,True)
        for s in (-1,1):
            self.part('Hand'+side(s))
            loft('Padded glove collar',cord,[(-.184,.137,.139),(-.149,.207,.193),(.028,.222,.202),(.116,.182,.177)])
            ell(cherry,(0,-.087,.21),(.296,.31,.324),(.264,0,0))
            ell(cherry,(-s*.168,-.219,.126),(.177,.187,.188))
            ell(cord,(0,-.076,-.002),(.204,.154,.072))
            roll(edge,-.119,.204,.195,.016)
            box(vanilla,(s*.202,-.029,-.048),(.023,.125,.072),.021)
            for j in range(3):
                ball(honey,(s*.226,-.099+.059*j,-.05),.018)
            line(cord,.014,(s*.101,.17,.079),(s*.223,.094,.215),(s*.248,-.049,.366),(s*.167,-.237,.429),(s*.06,-.335,.364))
            line(copper,.013,(s*.13,.172,.101),(s*.25,.061,.219),(s*.262,-.057,.332))
    def animate(self,clip,i,n):
        active=clip=='Practice'
        lower=clip=='LowerGloves'
        t=i if active else (0 if lower else i*84/n)
        w=t*tau/84
        def hit(t,c):return win(t,c-7,c,c+1.1,c+10)
        def jab(t):return (hit(t,17),hit(t,32)+hit(t,58)) if active else (0,0)
        l,r=jab(t);eff=l+r
        antic=sum(pulse(t,c-7,4) for c in (17,32,58)) if active else 0
        recover=sum(pulse(t,c+7,4) for c in (17,32,58)) if active else 0
        bob=.036*sin(3*w-.3) if active else .016*sin(w)
        hip=T(.023*sin(w*2)+.051*(l-r),.057*antic-.293*eff,1.232+bob-.07*antic-.037*recover)
        torso=hip@Z(.044+.51*(l-r))@X(.065+.23*eff-.107*antic+.036*sin(w*2))
        standard_pose(self,hip,torso,{-1:(-.385,-.45,.272),1:(.413,.429,.272)},
                      {-1:Z(-.13),1:Z(.49)})
        head=T(p(torso,0,-.034,1.77))@Z(.123+.083*(r-l)+.097*cos(w))@X(.021+.11*recover+.03*sin(w))
        blink=max(pulse(t,7,1.38),pulse(t,44,1.44)) if active else pulse(t,42,3.6)
        self.face(head,blink,.25-.71*eff,.32+1.17*recover,-.008)
        self.key('Quiff',head@about((0,0,.36),X(.037*sin(w*3)+.047*recover)))
        self.key('Band tails',head@about((.339,.84,.286),X(.2*sin(w*3-.8)+.47*eff-.196*recover)@Z(.18*cos(w*2))))
        fists=[]
        for s in (-1,1):
            ext=l if s<0 else r
            sh=p(torso,s*.525,0,.974)
            home=p(torso,s*.54,-.792,1.052+.066*s+.052*sin(w*3+s))
            drop=0 if active else (ease(i+.5+(s<0),0,12) if lower else 1)
            idle=p(torso,s*.744,-.442,.229+.042*cos(w+s))
            home=home.lerp(idle,drop)
            home.y-=.124*sin(pi*drop)
            home.x+=s*.083*sin(pi*drop)
            # Both mitts meet the same pad from different depth planes.
            goal=V((s*.323,-1.948-.153*s,2.434+.038*s))
            wrist=home.lerp(goal,ext)
            glove=X(.35+.88*ext+2.37*drop)@Y(s*.19)@Z(-s*.23)
            self.arm(s,sh,wrist,glove,(s*.63,.05,-1))
            fists.append(self.project(wrist+glove.to_3x3()@V((0,-.105,.49))))
        return dict(gloves=fists,contact=round(eff,4))
