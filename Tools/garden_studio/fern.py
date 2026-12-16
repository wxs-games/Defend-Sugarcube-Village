"""Fern, the thread-reel lookout. A collapsible brass monocular is supported by both hands."""
from tailor import *

class Fern(Cast):
    def __init__(self):
        super().__init__('Fern')
        self.take=[('Search',90),('Signal',30)]
        self.keys=[0,18,37,64,85,104]
        self.zoom=5.83;self.angle=-.656;self.centre=(0,-.32,2.37);self.elev=2.25
        self.legLen=.59;self.armLen=.675
        facebase(self,'Fern')
        blue=mat('Woad cotton','285a72',.78,grain=121)
        sea=mat('Spruce felt','0b7166',.89,grain=104)
        tip=mat('Chartreuse feather','f5ad2e',.53)
        hairlight=mat('Cinnamon streak','db733d',.61)
        self.part('Cap')
        ell(self.hair,(0,.262,.29),(.965,.803,.949))
        for ob in self.parts['Head'].objects:
            if abs(ob.location.x)>.82:ob.location.x*=.83
        for i in range(13):
            a=1.043+i*.349
            swing=.105*cos(i*1.62)
            drop=.067*sin(i*2.32)
            m=self.hair2 if i%3!=2 else self.hair
            curl=taper(m,'Bell curl',[(0,-.719,.64,.24,.147),(.024,-.904,.379,.236,.136),(.029+swing*.6,-.942,-.04,.244,.136),
                  (-.041+swing,-.915,-.436+drop,.222,.148),(-.076+swing,-.938,-.585+drop,.191,.129),(-.15+swing,-1.012,-.696+drop,.117,.082),(-.274+swing,-1.092,-.627+drop,.009,.007)])
            curl.rotation_euler.z=a
            if i%3!=2:
                strand=line(hairlight,.013,(.018,-1.021,.45,.04),(.087+swing*.49,-1.064,.157),
                    (.034+swing,-1.048,-.369+drop,.63),(-.092+swing,-1.051,-.587+drop,.025))
                strand.rotation_euler.z=a
        for j in range(5):
            x=-.679+.306*j
            y=-sqrt(max(.033,.91**2-x*x))
            taper(self.hair2 if j%2==0 else self.hair,'Pixie fringe',[(x-.218,y+.174,.771,.083,.087),
                (x-.117,y,.572,.209,.172),(x,y,.411,.205,.121),
                (x+.147,y-.047,.31+.052*j,.074,.069),(x+.21,y-.042,.377+.018*j,.009,.008)])
        for s in (-1,1):
            taper(self.hair2,'Temple',[ (s*.72,-.512,.696,.172,.135),(s*.736,-.497,.257,.154,.117),
                  (s*.761,-.404,-.083,.123,.095),(s*.807,-.396,-.303,.04,.073),(s*.839,-.424,-.356,.004,.006)])
        def cap(x,y,z,a):
            return (x-.133*(z-.52),y+.073*(z-.51),z+.097*x-.023*y)
        loft('Bell-shaped felt beret',sea,[(.462,.88,.91),(.486,.979,.946),(.584,1.079,1.029),
            (.804,1.095,1.014),(.998,.953,.838),(1.151,.746,.716),(1.215,.368,.357),(1.254,.105,.089)],cap,n=80,sub=2)
        trim(petrol,.076,lambda a:cap(.973*sin(a),-.917*cos(a),.54,a))
        trim(mint,.015,lambda a:cap(.994*sin(a),-.952*cos(a),.574,a))
        for j in range(7):
            a=tau*j/7
            line(teal,.016,cap(1.069*sin(a),-1.009*cos(a),.711,a),cap(.995*sin(a),-.925*cos(a),.929,a),
                cap(.683*sin(a),-.669*cos(a),1.148,a),cap(.25*sin(a),-.234*cos(a),1.232,a))
        ell(bronze,(-.116,.045,1.249),(.114,.096,.069))
        line(dark,.048,(-.124,.044,1.227),(-.158,.058,1.334),(-.06,.099,1.409,.71))
        # Tiny ornamental compass and a feather attached just above the hairline.
        ell(gold,(-.651,-.841,.638),(.208,.077,.218),(0,0,-.622))
        ell(petrol,(-.694,-.891,.639),(.155,.064,.164),(0,0,-.622))
        for j in range(4):
            u=j*pi/2+.35
            line(edge,.032,(-.732,-.945,.644),(-.732+.079*sin(u),-.945-.045*sin(u),.644+.122*cos(u),.05))
        self.part('Feather')
        blade((-.748,-.757,.682),(-1.235,-.461,1.607),.152,(-.59,-.807,0),tip,vanilla)
        for j in range(3):
            y=.079*j
            line(honey,.017,(-.923-y*.619,-.666+y,.98+y*1.78),(-1.054-y*.516,-.628+y,1.014+y*1.8,.1))
        self.part('Hips')
        ell(charcoal,(0,0,.03),(.519,.398,.329))
        self.part('Coat')
        loft('Scout rain jacket',blue,[(-.165,.692,.466),(-.118,.73,.476),(.131,.618,.426),(.276,.489,.37),
            (.659,.529,.403),(.948,.61,.422),(1.129,.548,.369),(1.237,.338,.273),(1.28,.241,.178)],n=54)
        roll(tan,.181,.598,.433,.076);box(gold,(0,-.455,.184),(.136,.031,.101),.033)
        box(dark,(0,-.485,.184),(.086,.015,.055),.013)
        roll(sky,-.105,.71,.47,.019)
        for s in (-1,1):
            box(blue,(s*.389,-.36,.018),(.154,.054,.135),.039,(0,s*.092,s*.45))
            ell(edge,(s*.39,-.409,.041),(.033,.023,.033))
        for z in (.476,.716,.947):ball(gold,(.033,-.42,z),.045)
        for sign in (-1,1):
            seam(honey,.011,lambda f:(sign*(.300+.059*f),-.321-.028*f-.011*sin(pi*f),.424+.522*f),9)
        for i in range(3):
            box(edge,(-.257+.059*i,-.398,.81),(.024,.019,.068),.009,(0,.19,-.27))
        ell(gold,(-.198,-.416,.744),(.072,.024,.065))
        ell(self.skin,(0,0,1.204),(.273,.271,.254))
        roll(honey,1.168,.494,.379,.107);roll(tip,1.08,.547,.422,.087)
        blade((-.33,-.341,1.149),(-.295,-.519,.66),.129,(0,-1,0),tip,vanilla)
        self.part('Loose scarf')
        taper(honey,'Wind scarf',[(-.42,.235,1.17,.111,.061),(-.689,.428,1.13,.156,.047),
            (-.899,.577,.91,.153,.055),(-1.054,.694,.892,.183,.043),(-1.212,.84,1.001,.134,.022)],(0,-1,0))
        legs(self,charcoal,dark,tan,honey)
        sleeves(self,blue,honey,blue)
        for s in (-1,1):grip(self,s,vanilla)
        self.part('Scope')
        lens=mat('Marine glass','115783',.16,.4)
        for j,(a1,a2,r,m) in enumerate([(0,.201,.128,dark),(.149,.504,.153,gold),(.49,1.011,.197,teal),
                     (.948,1.342,.227,bronze),(1.301,1.423,.249,gold)]):
            tube(m,(0,-a1,0),(0,-a2,0),r)
        for u,r in ((.05,.142),(.198,.16),(.43,.17),(.513,.214),(.939,.214),(.989,.23),(1.25,.244),(1.4,.265)):
            tube(edge,(0,-u,0),(0,-u-.037,0),r)
        ell(lens,(0,-1.442,0),(.23,.054,.23));ringfront(petrol,(0,-1.459,0),.225,.225,.025)
        ell(sky,(-.077,-1.493,.108),(.085,.009,.036),(0,-.55,0));inkdot(white,(-.129,-1.496,.043),.02)
    def animate(self,clip,i,n):
        signal=clip=='Signal';t=i;u=t*tau/n
        look=0 if signal else win(t,4,20,67,86)
        sweep1=0 if signal else (ease(t,17,35)-1.64*ease(t,38,63)+.64*ease(t,64,81))
        wave=win(t,1,9,21,28) if signal else 0
        hips=T(.021*sin(u),0,1.359+.015*sin(2*u))
        coat=hips@Z(-.076+.307*sweep1)@X(.052+.064*look+.053*wave)
        standard_pose(self,hips,coat,{-1:(-.349,-.091,.272),1:(.39,.16,.272)},{-1:Z(-.22),1:Z(.29)})
        head=T(p(coat,0,-.036,1.813))@Z(-.082+.504*sweep1-.36*wave)@X(.088-.098*look+.042*sin(2*u)+.055*wave)
        self.face(head,pulse(t,13,1.31) if signal else max(pulse(t,9,1.28),pulse(t,78,1.35)),.27*look+.57*wave,1.42*wave,-.015*look)
        self.key('Cap',head)
        self.key('Feather',head@about((-.748,-.757,.682),Y(.094*sin(2*u)+.123*wave)@X(.084*cos(3*u))))
        self.key('Loose scarf',coat@about((-.432,.23,1.17),X(.143*sin(2*u)+.13*look)@Z(.103*sin(3*u))))
        # Lock the eye cup to the face at full extension and build both grips from the instrument.
        eye=p(head,-.372,-.816,.031)
        rest=p(coat,-.337,-.706,.68)
        scope=T(rest.lerp(eye,look))@Z(-.282*(1-look)+.505*sweep1-.082*look)@X(.602*(1-look)+(-.013+.042*sin(2*u))*look)
        self.key('Scope',scope)
        for s in (-1,1):
            sh=p(coat,s*.536,0,.984)
            if s<0:
                hand=p(scope,-.185,-.319,-.096)
            else:
                hand=p(scope,.107,-.764,-.155)
                hand=hand.lerp(p(coat,1.034+.157*sin(3*u),-.619,1.863+.08*cos(3*u)),wave)
            self.arm(s,sh,hand,X(-.21-.85*wave*(s>0))@Z(-s*.54),(s*.78,.32,-1))
        return dict(glass=self.project(p(scope,0,-1.46,0)),up=round(look,4))
