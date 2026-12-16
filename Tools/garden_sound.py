"""Original miniature village score and Foley. Render at project root, no samples."""
from pathlib import Path
import numpy as np, soundfile as sf
from scipy.signal import butter,sosfilt
R=32000
rng=np.random.default_rng(67211)
base=Path('Assets/Resources/DefenseAudio')
foley=Path('Assets/Resources/MiniGarden')
preview=Path('Docs/MiniatureGarden/Sound')
preview.mkdir(exist_ok=True,parents=True)
tau=2*np.pi
def t(d):return np.arange(round(d*R))/R
def hz(n):return 440*2**((n-69)/12)
def air(x,lo,hi):
    z=sosfilt(butter(2,[lo,hi],fs=R,btype='band',output='sos'),rng.standard_normal(x.size))
    return z/(z.std()+1e-9)
def put(a,start,z):
    i=round(start*R)%len(a)
    k=min(len(z),len(a)-i)
    a[i:i+k]+=z[:k]
    if k<len(z):a[:len(z)-k]+=z[k:]
def note(kind,n,d):
    x=t(d)
    f=hz(n)
    p=tau*x*f
    end=np.minimum(1,(d-x)/min(.08,d*.32))
    if kind=='pipe':
        q=p+.075*np.sin(tau*5.1*x)*np.minimum(1,4*x)+.14*np.exp(-x*42)
        return (np.sin(q)+.145*np.sin(q*2)+.068*np.sin(q*3)+.041*air(x,950,4400))*np.minimum(x/.047,1)*end**1.6*(.76+.24*np.exp(-7*x))
    if kind=='bow':
        q=p+.09*np.sin(tau*4.9*x)
        return sum(np.sin(q*j)/j**1.48 for j in range(1,7))*np.minimum(x/.075,1)*end*np.exp(-.8*x)
    a,b,c,fall={'seed':(2.008,3.012,.33,5.4),'bass':(2,3,.45,4.5),'wood':(3.93,9.12,.22,11),'glass':(2.72,4.1,.16,3.1)}[kind]
    q=p+.15*(1-np.exp(-100*x))
    return (np.sin(q)+c*np.sin(a*q)*np.exp(-7*x)+.14*np.sin(b*q)*np.exp(-17*x)+.068*air(x,850,6000)*np.exp(-95*x))*np.minimum(1,x*360)*end*np.exp(-fall*x)
def drum(n=60):
    x=t(.36)
    return (np.sin(tau*(n*x+1.7*(1-np.exp(-51*x))))+.33*air(x,190,1300)*np.exp(-39*x))*np.exp(-14*x)*np.minimum(1,900*x)
def leaves(d=.18,lo=2600,hi=9500):
    x=t(d)
    return air(x,lo,hi)*np.sin(np.pi*x/d)**1.6
def room(y):
    for s,g in [(.043,.13),(.089,.091),(.142,.068),(.229,.052),(.316,.043),(.417,.026)]:
        y+=np.roll(y,round(R*s))*g
    return y
def finish(y,level):
    y-=y.mean()
    y=np.tanh(y*level/np.std(y))
    return y
def save(name,y,folder=base):
    if name.endswith('.ogg'):
        import subprocess
        subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(R),'-ac','1','-i','pipe:0','-c:a','libvorbis','-q:a','6',folder/name],input=y.astype('<f4').tobytes(),check=True)
    else:sf.write(folder/name,y,R)
    print(name,len(y)/R,round(np.max(abs(y)),3),round(y.std(),3))
def score(mode):
    home=mode=='home'
    danger=mode=='danger'
    unit=.375 if home else .25
    beats=6 if home else 8
    a=np.zeros(round(16*beats*unit*R))
    chords=[(38,57,62,66),(33,57,61,64),(35,54,59,62),(31,55,59,62),(38,57,62,66),(40,55,59,64),(31,55,59,62),(33,57,61,64)] if home else [(35,54,59,62),(31,55,59,62),(38,57,62,66),(33,57,61,64),(35,54,59,62),(31,55,59,62),(40,55,59,64),(30,54,58,61)]
    melody=([[66,69,71,69,0,66],[64,0,0,61,64,0],[62,66,69,71,0,0],[67,0,66,62,0,0],[69,0,74,73,71,69],[67,0,64,59,0,0],[62,64,67,69,0,67],[64,0,0,0,0,0],
             [78,0,76,74,0,69],[73,0,71,69,0,64],[66,69,71,74,0,73],[71,0,0,0,0,0],[69,0,66,62,66,69],[71,0,69,67,0,64],[62,0,67,66,64,62],[61,0,64,0,0,0]] if home else
            [[66,69,71,0,74,0,71,0],[67,0,66,64,62,0,0,0],[66,69,74,0,73,0,69,0],[64,0,0,0,61,64,69,0],[71,0,74,0,78,76,74,71],[67,0,71,0,74,0,0,0],[76,74,71,0,67,0,64,0],[66,0,0,0,0,0,0,0],
             [59,62,66,0,71,0,69,66],[67,0,62,0,59,0,62,0],[66,69,74,0,78,0,76,74],[73,0,69,0,64,0,0,0],[71,74,78,0,76,0,74,0],[71,0,67,0,62,66,67,71],[76,0,74,71,67,0,64,0],[66,0,70,0,73,0,0,0]])
    for bar,line in enumerate(melody):
        root,*ch=chords[bar%8]
        for i,m in enumerate(line):
            at=unit*(bar*beats+i)
            def play(kind,n,g,d=.85,lag=0):
                put(a,at+lag+rng.uniform(-.005,.005),note(kind,n,d)*g*rng.uniform(.9,1.07))
            if danger:
                if i%2==0:put(a,at,drum(77 if i else 56)*.61)
                play('bow',root+12 if i%2==0 else ch[0],.45 if i%2==0 else .27,.21)
                for j in (0,.125):play('seed',ch[(i+int(j>0))%3],.23,.23,j)
                if i in [3,6,7]:put(a,at,leaves(.125,450,3200)*.11)
                if i==0:play('bow',root,.57,1.97)
                continue
            if i in ([0,3] if home else [0,3,4,6]):
                play('bass',root+(7 if i in (3,6) else 0),.54 if i==0 else .39,1)
            if home:
                play('seed',ch[[0,1,2,1,2,1][i]],.21 if i else .34,.93)
                if i==0:play('bow',ch[1],.066,2.2)
                if i==3:put(a,at,leaves(.22)*.024)
                if bar in [1,5,11,15] and i in (3,5):play('glass',ch[i%3]+12,.085,1.4)
            else:
                if i in (0,4,7):put(a,at,drum()*(.48 if i!=7 else .22))
                if i in (2,6):
                    put(a,at,leaves(.102,450,3400)*.115)
                    play('wood',57,.23,.15)
                put(a,at+.106,leaves(.082)*.032)
                if i in (1,3,5,6):
                    for j,n in enumerate(ch):play('seed',n,.164,.34,j*.011)
                if i==0:play('bow',root+12,.16,1.25)
            if m:
                hold=next((k for k in range(i+1,beats) if line[k]),beats)-i
                inst=('pipe' if bar in (2,3,6,8,9,10,12,13,14) else 'seed') if home else ('wood' if bar%4 in (1,3) else 'pipe')
                play(inst,m,.225 if inst=='pipe' else .39,min(1.18,hold*unit*.94) if inst=='pipe' else .86,.013)
                if i==0:play('wood',m-12,.13,.42)
    if home:
        for at in (3.6,14.8,29.5):
            for j in range(2):
                x=t(.155)
                put(a,at+j*.215,.017*np.sin(tau*((1820+230*j)*x+2220*x*x))*np.sin(np.pi*x/.155)**2)
        for at in (1,8,18,26,33):put(a,at,leaves(4,700,4000)*.005)
    return finish(room(a),.158 if home else .17)
home,battle,danger=[score(k) for k in ('home','battle','danger')]
save('PreparationLoop.wav',home)
save('BattleLoop.wav',battle)
save('LowIntegrityTension.ogg',danger)

def effect(key,d,events,out=foley,level=.73):
    a=t(d)*0
    for at,z in events:
        start=round(at*R)
        m=min(len(a)-start,len(z))
        a[start:start+m]+=z[:m]
    a*=np.minimum(1,t(d)[::-1]*32)
    save(key+'.wav',level*a/max(.001,np.max(abs(a))),out)
def wood(n):return note('wood',n,.38)
def tick(n):return wood(n)+.42*note('seed',n-12,.38)
def pop(n):
    x=t(.16)
    return np.sin(tau*n*(x-.43*x*x/.16))*np.minimum(1,x*490)*np.exp(-27*x)
def cue(name,notes,gap,d,kind,level=.74):
    seq=[]
    for j,n in enumerate(notes):
        seq.extend([(j*gap,note(kind,n,.94)),(j*gap+.009,.36*note('seed',n-12,.72))])
    if d>1:
        for j,n in enumerate(([50,57,62,66] if name=='Victory' else [47,54,62])):
            seq.append(((len(notes)-1)*gap+.018*j,.48*note('bow',n,1.03)))
    effect('Ui'+name,d,seq,base,level)
effect('UiClick',.13,[(0,tick(78)),(.008,leaves(.033)*.21)],base,.57)
effect('UiBack',.21,[(0,wood(71)),(.054,tick(62)*.84)],base,.59)
cue('UpgradeOffer',[62,69,71],.085,.65,'wood')
cue('UpgradeConfirm',[69,74,78],.068,.83,'glass',.59)
cue('Victory',[62,66,69,74,71,78,76,74],.126,2.08,'seed')
cue('Defeat',[71,69,66,62,59],.224,2.05,'seed')
effect('UiIncomingWarning',.97,[(0,drum(109)),(.145,drum(92)),(.33,drum(75)),(.05,.49*leaves(.59,180,620)),(.34,.45*note('bow',47,.59))],base,.69)
for j,n in enumerate([524,467,610]):
    effect('Hull'+str(j),.18,[(0,pop(n)),(0,wood(65+j*2)*.64),(.006,leaves(.052,900,6700)*.26)],level=.68)
effect('Scatter',.29,[(0,pop(350)),(.025,.41*leaves(.13)),(.06,.81*pop(709)),(.123,.45*pop(926))])
effect('Rustle',.154,[(0,leaves(.038)*.38),(.046,leaves(.067,930,3900)*.39),(.02,.42*wood(60))],level=.39)
effect('Stomp',.24,[(0,drum(112)),(.024,.32*leaves(.07,800,4100)),(.07,.23*wood(49))])
effect('Bough',.45,[(0,drum(95)),(.013,tick(53)),(.043,.45*leaves(.098,460,3100)),(.102,.5*wood(58))])
effect('Snap',.82,[(j*.073,leaves(.094,370,3900)*.43+note('wood',63-j*3,.094)) for j in range(6)]+[(.06,drum(72)),(.38,drum(52))])
effect('Bind',.55,[(0,leaves(.17,520,3500)*.23),(.078,tick(62)),(.196,tick(69))])
effect('Chitter',.56,[(.078*j,pop(570-46*j)) for j in range(5)]+[(.06,leaves(.39,600,1700)*.32)])
effect('Scramble',.55,[(0,leaves(.48,500,4300)*.44)]+[(j*.07,wood(48+j*2)*.53) for j in range(5)])
