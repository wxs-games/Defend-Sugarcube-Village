"""Run with audio or art. Clock and Foley events use 24 Hz."""
import sys, wave
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from PIL import Image
from atelier_scout_pack import compact
from atelier_sheets import dest,import_settings
base=Path('Library/Echo')
sr=24000
rng=np.random.default_rng(804)
def audio(name,n):
    mix=np.zeros(n*1000)
    def add(at,sig):
        k=int(at*1000)
        mix[k:k+len(sig)]+=sig[:max(0,len(mix)-k)]
    def brush(at,d,g,hz):
        x=np.arange(int(sr*d))/sr
        v=sosfilt(butter(2,[hz,hz*2],fs=sr,btype='bandpass',output='sos'),rng.normal(size=len(x)))
        add(at,g*v*np.sin(np.pi*x/d)**2)
    def hit(at,base,g,decay):
        x=np.arange(sr)/sr
        tone=sum(np.sin(2*np.pi*base*m*x)*a*np.exp(-x/(decay/k)) for m,a,k in [(1,1,1),(1.52,.43,1.3),(2.78,.35,2),(4.13,.14,3)])
        tip=rng.normal(size=sr)*np.exp(-x*390)*.48
        a=(tone+tip)*(1-np.exp(-x*1700))
        add(at,g*a)
        for delay,amp in [(1.6,.13),(2.4,.08),(3.9,.06)]:add(at+delay,g*amp*a)
    def answer(start):
        for i,h in enumerate([580,736,525]):
            hit(start+i*5,h,.18,.113)
            hit(start+i*5+.21,h*.5,.08,.124)
    if name=='EchoKnock':
        answer(.45);brush(8,.24,.055,1700)
        for i,h in enumerate([857,935,787]):
            hit(17+5*i,h,.38,.087);hit(17+5*i,209,.202,.046)
        brush(29,.22,.048,930);answer(35)
    elif name=='EchoRivet':
        for f,g in [(20,1),(40,.72)]:
            brush(f-6,.23,.104,860);hit(f,1486,.34*g,.18);hit(f,188,.38*g,.082)
            hit(f+1.95,1710,.056,.065)
        brush(47,.26,.112,1150)
        hit(55,972,.21,.061);hit(57,1366,.17,.058)
        for i,h in enumerate([523.25,659.25,784]):hit(59+i*3,h,.13,.174)
    else:answer(0)
    mix[-600:]*=np.linspace(1,0,600)
    p=dest/(name+'.wav')
    with wave.open(str(p),'wb') as w:
        w.setparams((1,2,sr,0,'NONE','NONE'))
        w.writeframes((np.tanh(mix)*32000).astype('<i2').tobytes())
    import_settings(p,dest/'BloomCast.wav.meta')
    print(name,len(mix)/sr,p.stat().st_size)
if 'audio' in sys.argv:
    for name,n in [('EchoKnock',48),('EchoRivet',72),('EchoDistant',20)]:audio(name,n)
if 'art' in sys.argv:
    for role,source in [('EchoMilo',[('Milo',i) for i in range(48)]),
                        ('EchoDuke',[('Duke',i) for i in range(48)]+[('Milo',i) for i in range(48,72)])]:
        data=bytearray()
        for page in range(len(source)//24):
            frames=[]
            for folder,i in source[24*page:24*page+24]:
                with Image.open(base/folder/f'{i:03}.png') as art:
                    assert art.mode=='RGBA' and art.size==(576,576) and art.getbbox()
                    frames.append(art.resize((352,352),Image.Resampling.LANCZOS))
            sheet,idx=compact(frames)
            path=dest/(role+(str(page) if page else '')+'.png')
            sheet.save(path,compress_level=7)
            import_settings(path,dest/'Smith.png.meta')
            data+=idx
            print(path,sheet.size,path.stat().st_size)
        p=dest/(role+'Layout.bytes')
        p.write_bytes(data)
        import_settings(p,dest/'BramLayout.bytes.meta')
