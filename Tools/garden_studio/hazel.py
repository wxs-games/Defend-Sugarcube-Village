"""Hazel, keeper of the tin hall. Reading a rolled plan, then looking up to give directions."""
from tailor import *

class Hazel(Cast):
    def __init__(self):
        super().__init__('Hazel')
        self.take=[('Plan',60),('Welcome',36)]
        self.keys=[0,12,26,48,72,84]
        self.centre=(0,-.19,2.26);self.zoom=5.83;self.elev=2.3;self.angle=-.533
        self.legLen=.484;self.armLen=.621
        facebase(self,'Hazel')
        snow=mat('Pearl locks','eee5d9',.58,grain=97)
        silver=mat('Silver roll','c8bac1',.64)
        plum=mat('Black mulberry wool','653b64',.79,grain=111)
        damson=mat('Bilberry lapels','963e67',.66)
        lilac=mat('Raspberry thread','d77d91',.65)
        goldleaf=mat('Antique gilt','d9973c',.38,.55)
        a=self
        a.part('Crown')
        ell(silver,(0,.216,.323),(.992,.876,.954))
        ell(a.hair2,(0,.606,.0),(.884,.564,.732))
        # Rolled grey hair pinned through the crown with a sewing pin.
        for s in (-1,1):
            for j in range(5):
                y=-.802+j*.13
                taper(snow if j%2==0 else a.hair2,'Combed side wave',[(.007*s,y,.62+.114*j,.122,.152),
                    (.251*s,y-.063,.697+.087*j,.223,.152),(.569*s,y+.048,.636+.085*j,.241,.179),
                    (.832*s,y+.205,.391+.06*j,.231,.174),(.922*s,y+.363,.121+.04*j,.143,.12),
                    (.841*s,y+.533,-.092,.037,.049)])
            for j in range(3):
                x=.868+.064*j
                taper(a.hair2 if j%2 else snow,'Rolled temple',[(s*.841,-.363+.149*j,.544,.146,.136),
                    (s*x,-.305+.138*j,.209,.147,.138),(s*(x+.028),-.298+.137*j,-.038,.119,.128),
                    (s*(x-.05),-.342+.152*j,-.157,.081,.086),(s*(x-.124),-.364+.147*j,-.092,.009,.011)])
            ball(edge,(s*.924,-.122,-.309),.04)
            ball(mint,(s*.924,-.122,-.397),.073)
        ell(silver,(-.041,.49,1.081),(.611,.544,.536))
        for j in range(8):
            a0=j*tau/8
            ob=taper(snow if j%3 else a.hair2,'Chignon',[(0,-.25,.779,.074,.092),
                (.175,-.425,.969,.28,.175),(.053,-.489,1.32,.212,.168),(-.134,-.269,1.554,.184,.142),(-.088,-.014,1.612,.081,.061)])
            put(ob,T(-.042,.489,0)@Z(a0))
        roll(damson,1.062,.601,.502,.071,.435,-.056)
        tube(goldleaf,(-.91,.086,1.471),(.91,.71,.834),.036)
        ball(petrol,(-.898,.084,1.466),.133)
        ball(mint,(-.942,.027,1.514),.071)
        for s in (-1,1):
            # Lens rims wrap back toward the ears, with the eyes visible through them.
            ringfront(goldleaf,(s*.368,-.851,.002),.288,.252,.033,s*.384)
            ringfront(edge,(s*.368,-.863,.006),.281,.242,.010,s*.384)
            line(bronze,.027,(s*.648,-.743,.066),(s*.846,-.499,.061),(s*.957,-.115,.06),(s*.966,.024,-.057))
            ball(goldleaf,(s*.675,-.751,.063),.046)
            line(white,.011,(s*.202,-.939,.165,.18),(s*.259,-.923,.211),(s*.306,-.909,.22,.07))
        line(goldleaf,.028,(-.093,-.958,-.023),(0,-.993,.021),(.093,-.958,-.023))
        a.part('Hips')
        ell(plum,(0,0,.002),(.61,.482,.346))
        a.part('Coat')
        loft('Pleated bell coat',plum,[(-.622,.578,.498),(-.61,.798,.615),(-.546,.826,.659),
             (-.272,.759,.6),(.007,.677,.559),(.243,.651,.517),(.47,.684,.538),(.745,.695,.546),
             (.953,.668,.505),(1.119,.635,.442),(1.249,.462,.331),(1.276,.231,.21)],
             lambda x,y,z,u:(x*(1+.025*cos(12*u)*u01(-z*2)),y*(1+.025*cos(12*u)*u01(-z*2)),z),n=92)
        for z in (-.541,-.445):
            trim(lilac,.018,lambda u:((.819 if z<-.49 else .799)*(1+.025*cos(12*u))*sin(u),
                -(.641 if z<-.49 else .627)*(1+.025*cos(12*u))*cos(u),z))
        ell(vanilla,(0,-.316,.952),(.356,.236,.336))
        for side1 in (-1,1):
            line(damson,.096,(side1*.272,-.324,1.232),(side1*.32,-.449,.998),(side1*.073,-.558,.682))
            line(lilac,.014,(side1*.293,-.396,1.233),(side1*.364,-.51,.938),(side1*.087,-.635,.674))
            line(goldleaf,.014,(side1*.594,-.235,.841),(side1*.489,-.422,.639),(side1*.308,-.505,.541),(side1*.113,-.544,.568))
        for z in (-.317,-.045,.202,.451):
            inkdot(gold,(.047,-(.568+max(0,-z)*.19),z),.041)
        roll(damson,.092,.66,.536,.054)
        ell(gold,(0,-.602,.848),(.135,.044,.156))
        ell(teal,(0,-.645,.848),(.094,.032,.117))
        ball(mint,(-.026,-.675,.884),.029)
        ell(a.skin,(0,0,1.229),(.307,.297,.225))
        legs(self,plum,charcoal,dark,goldleaf)
        sleeves(self,plum,damson,plum)
        for s in (-1,1):grip(self,s,open_hand=s>0)
        self.part('Plan')
        # Curl the paper up on both ends. Left fingers ride on the turned roll.
        def page(x,y):return (x,y,.047+.163*abs(x/.704)**3+.054*y*y)
        sheet('Draft map',paper,[[page((k/14-1)*.704,y) for k in range(29)] for y in (-.337,-.328,-.199,0,.199,.328,.337)],.02)
        for s in (-1,1):
            tube(oak,(s*.694,-.372,.177),(s*.694,.372,.177),.061)
            tube(vanilla,(s*.694,-.343,.177),(s*.694,.343,.177),.107)
            for t in (-1,1):ball(gold,(s*.694,t*.379,.177),.064)
        for j in range(4):
            y=-.225+j*.138
            line(tan,.01,*[(x,y,page(x,y)[2]+.018) for x in (-.567,-.41,-.14,.04,.253,.529)])
        line(green,.023,(-.358,-.263,.079),(-.281,-.048,.075),(-.094,.12,.066),(-.038,.273,.066))
        for x,y in ((-.189,-.12),(.028,.104),(.39,.053)):ell(red,(x,y,page(x,y)[2]+.03),(.057,.056,.016))
    def animate(self,clip,i,n):
        reply=clip=='Welcome'
        t=i;u=t*tau/n
        scan=0 if reply else sin(u)
        greet=win(t,0,11,24,35) if reply else 0
        wave=greet*sin(t*.493)
        nod=pulse(t,28,5) if not reply else pulse(t,16,3.6)
        base=T(.017*sin(u),0,1.144+.012*sin(2*u))
        coat=base@Z(.034+.103*scan+.159*greet)@X(.054-.142*greet+.03*nod)
        standard_pose(self,base,coat,{-1:(-.317,-.023,.272),1:(.342,.038,.272)},{-1:Z(-.154),1:Z(.29)})
        head=T(p(coat,0,-.04,1.92))@Z(.172*scan-.216*greet)@X(.217+.084*nod-.301*greet+.028*cos(2*u))@Y(.052*wave)
        self.face(head,pulse(t,18 if reply else 29,1.39),.09+greet*.73,.15+1.12*greet,.021*scan)
        self.key('Crown',head)
        scroll=coat@T(-.051-.13*greet,-1.049,.617-.176*greet+.047*cos(u))@Z(.063*scan+.27*greet)@X(-.396+.209*greet)@Y(.061*scan-.039*greet)
        self.key('Plan',scroll)
        for s in (-1,1):
            sh=p(coat,s*.552,0,.975)
            hand=p(scroll,s*.666,.073,.092)
            rot=X(-.147)@Z(-.32*s)
            if s>0:
                hand=hand.lerp(p(coat,1.129+.12*wave,-.592,1.594+.153*wave),greet)
                rot=Y(.49*wave)@X(-.148-1.296*greet)@Z(-.23)
            self.arm(s,sh,hand,rot,(s*.942,.21,-1))
        return dict(greeting=round(greet,5),map=self.project(pos(scroll)))
