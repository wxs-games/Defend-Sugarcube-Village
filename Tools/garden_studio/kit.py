"""Kit, post-office runner. A real envelope with a wax seal, tag, satchel and stamp."""
from tailor import *

class Kit(Cast):
    def __init__(self):
        super().__init__('Kit')
        self.take=[('Sort',60),('Dispatch',36),('Return',24)]
        self.keys=[0,16,39,59,71,80,90,110]
        self.zoom=5.46;self.centre=(0,-.26,2.2);self.elev=2.6;self.angle=.545
        self.armLen=.654;self.legLen=.51
        facebase(self,'Kit')
        indigo=mat('Royal blue worsted','283b68',.81,grain=107)
        azure=mat('Blue thread','32679b',.71,grain=124)
        letter=mat('Cream stationery','fff2c9',.87,grain=131)
        cord=mat('Delivery red','b92e28',.52)
        flame=mat('Hat welt','fc6945',.53)
        cocoa=mat('Woven satchel','8f4024',.62,grain=50)
        self.part('Cap')
        ell(self.hair,(0,.224,.192),(.923,.741,.697))
        for j in range(13):
            a=1.113+j*.343
            lock=taper(self.hair2 if j%3==2 else self.hair,'Feathered curl',
                [(-.03,-.748,.544,.133,.081),(.01,-.869,.294,.227,.175),(.029,-.862,.077,.193,.14),
                 (.026,-.788,-.142+.22*cos(a),.162,.109),(-.141,-.821,-.236+.179*cos(a),.052,.035),(-.172,-.819,-.226+.164*cos(a),.008,.008)])
            lock.rotation_euler.z=a
        for j in range(5):
            x=(j-2)*.312;y=-.696+.354*x*x
            taper(self.hair2 if j==1 else self.hair,'Combed curls',[(x-.176,y+.145,.62,.141,.066),(x,y,.444,.204,.169),
                (x+.085,y-.06,.32+.13*abs(x),.14,.119),(x+.187,y,.298+.144*abs(x),.03,.042)])
        def tilt(x,y,z,u):return x+.13*(z-.51),y+.042*(z-.51),z-.067*x
        loft('Pillar box cap',cord,[(.414,.827,.839),(.486,.965,.927),(.559,1.128,1.084),(.661,1.146,1.082),
            (.876,1.069,1.035),(1.028,.882,.893),(1.129,.469,.469),(1.158,.115,.12)],tilt,n=68)
        ell(gold,(.082,.066,1.155),(.114,.114,.046))
        for j in range(6):
            a=tau*j/6
            line(red,.011,tilt(1.11*sin(a),-1.077*cos(a),.742,a),tilt(1.004*sin(a),-.986*cos(a),.911,a),
                tilt(.791*sin(a),-.791*cos(a),1.047,a),tilt(.479*sin(a),-.484*cos(a),1.127,a),(.082,.066,1.149))
        trim(flame,.023,lambda u:tilt(1.116*sin(u),-1.066*cos(u),.717,u))
        trim(indigo,.106,lambda u:tilt(.952*sin(u),-.899*cos(u),.479,u))
        ell(indigo,(.034,-.822,.393),(.874,.484,.076),(.065,-.048,0))
        trim(gold,.022,lambda u:(.034+.86*sin(u),-.819-.479*cos(u),.389+.041*sin(u)-.032*cos(u)))
        ell(gold,(.057,-1.071,.698),(.258,.062,.211),(.172,-.043,0))
        ell(petrol,(.057,-1.125,.698),(.215,.043,.176),(.172,-.043,0))
        box(vanilla,(.057,-1.166,.699),(.15,.017,.089),.017)
        line(tan,.014,(-.082,-1.185,.768),(.056,-1.19,.694),(.193,-1.185,.768))
        ball(red,(.059,-1.193,.68),.035)
        for s in (-1,1):
            for j in range(3):
                x=.27+.125*j
                line(edge,.035,(.045+s*x,-1.122+.055*j,.652+.017*j),(.056+s*(x+.093),-1.073+.059*j,.721+.021*j,.73))
            ell(gold,(s*.967,-.355,.472-.061*s),(.063,.058,.058))
        self.part('Hips')
        ell(indigo,(0,.01,.013),(.513,.388,.31))
        self.part('Coat')
        loft('Royal mail tunic',azure,[(-.119,.432,.334),(-.104,.587,.447),(.083,.6,.444),
             (.356,.502,.39),(.746,.57,.427),(.968,.6,.432),(1.146,.498,.347),(1.226,.321,.275)],n=56)
        roll(indigo,-.045,.587,.445,.044)
        ell(self.skin,(0,0,1.244),(.261,.272,.226))
        for s in (-1,1):
            line(indigo,.067,(s*.294,-.302,1.191),(s*.307,-.362,.986),(s*.061,-.443,.646))
            line(honey,.014,(s*.244,-.364,1.166),(s*.229,-.445,.846),(s*.033,-.488,.648))
            for j in range(3):
                ell(gold,(s*.206,-.392,.593-j*.195),(.042,.036,.041))
        roll(red,1.184,.382,.318,.097)
        ell(flame,(.066,-.387,1.138),(.139,.089,.102))
        blade((.084,-.343,1.184),(.171,-.536,.822),.117,(0,-1,0),red,copper)
        line(cocoa,.083,(-.428,.237,1.087),(-.419,.005,1.227),(-.38,-.418,1.008),(-.064,-.479,.724),
             (.354,-.393,.349),(.591,-.132,.257),(.541,.393,.367),(.209,.438,.698),(-.43,.357,1.068))
        box(gold,(-.17,-.538,.806),(.111,.029,.109),.029,(0,.78,0))
        box(cocoa,(-.17,-.57,.806),(.069,.021,.069),.014,(0,.78,0))
        self.part('Bag')
        box(cocoa,(.582,.034,.126),(.237,.408,.293),.092)
        box(tan,(.677,.031,.217),(.179,.421,.232),.079)
        for s in (-1,1):
            box(dark,(.846,.234*s,.154),(.035,.061,.22),.021)
            box(gold,(.884,.234*s,.152),(.019,.093,.089),.023)
            box(tan,(.904,.234*s,.155),(.014,.054,.054),.012)
        heartleaf(.798,-.411,.216,.295,paper,honey)
        legs(self,indigo,vanilla,dark,tan);sleeves(self,azure,indigo,azure)
        for s in (-1,1):grip(self,s,vanilla)
        self.part('Letter')
        box(letter,(0,0,0),(.489,.037,.325),.035)
        for s in (-1,1):
            line(tan,.012,(-.469,.039*s,.292),(0,.042*s,-.018),(.469,.039*s,.292))
            for sign in (-1,1):
                line(fold,.011,(sign*.46,.039*s,-.305),(sign*.148,.042*s,.053))
            ell(cord,(0,.051*s,-.029),(.107,.027,.11))
            ell(red,(0,.074*s,-.029),(.075,.012,.08))
            inkdot(edge,(0,.087*s,-.024),.03)
        box(teal,(.379,-.041,.207),(.074,.009,.08),.016)
        blade((.334,-.065,.164),(.417,-.064,.253),.032,(0,-1,0),vanilla,honey)
        self.part('Stamp')
        tube(bronze,(0,0,-.193),(0,0,-.074),.137)
        tube(cord,(0,0,-.201),(0,0,-.176),.133)
        tube(tan,(0,0,-.08),(0,0,.24),.081,.101)
        ell(wood,(0,0,.276),(.157,.157,.133))
        roll(edge,.167,.108,.104,.025)
        roll(gold,-.088,.139,.142,.012)
    def animate(self,clip,i,n):
        u=i*tau/n
        stamping=clip=='Dispatch';returned=clip=='Return'
        reach=win(i,1,9,25,35) if stamping else 0
        show=win(i,0,7,16,23) if returned else 0
        strike=win(i,10,15,17,22) if stamping else 0
        passing=win(i,3,19,36,57) if clip=='Sort' else 0
        hip=T(-.035*sin(u),.025*cos(u),1.252+.013*sin(u*2)-.097*strike)
        coat=hip@Z(.094+.119*sin(u)-.162*reach)@X(.028+.067*passing+.151*strike-.101*show)
        standard_pose(self,hip,coat,{-1:(-.331,-.08,.272),1:(.346,.14,.272)},{-1:Z(-.194),1:Z(.337)})
        head=T(p(coat,0,0,1.788))@Z(-.074+.215*passing+.21*show)@X(.183-.102*passing-.295*show+.141*strike+.036*cos(2*u))
        self.face(head,pulse(i,17 if stamping else 8 if returned else 37,1.21),.53*show-.23*strike,.1+.08*sin(u)+1.14*show,-.016+.018*show)
        self.key('Cap',head)
        self.key('Bag',hip@about((.604,0,.324),Y(.042*sin(u*2)+.135*strike)))
        paperpos=coat@T(-.227-.11*show,-1.015-.17*show,.69+.136*passing+.504*show-.228*reach)@Z(-.165+.116*sin(u))@Y(-.138+.231*show)@X(-.391-.165*passing-1.154*reach+.13*show)
        self.key('Letter',paperpos)
        hold=p(paperpos,-.437,.055,-.083)
        self.arm(-1,p(coat,-.511,0,.976),hold,X(-.335)@Z(.395))
        starthand=p(coat,.639,-.803,.569+.1*cos(u))
        dest=p(paperpos,.045,-.738+.477*strike,-.027)
        hand=starthand.lerp(dest,reach)
        rot=Z(-.162+.086*cos(u))@Y(.28*(1-reach))
        stamp=T(hand)@rot
        self.key('Stamp',stamp)
        self.arm(1,p(coat,.522,0,.982),hand+V((.046,.136,0)),rot,(1,.275,-.618))
        return dict(stamp=round(strike,5),seal=self.project(p(stamp,0,0,-.2)))
