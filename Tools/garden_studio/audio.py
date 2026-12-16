"""Original 24 kHz village Foley. Run from project root with --publish."""
from pathlib import Path
import sys, wave
import numpy as np
from scipy.signal import butter, sosfilt
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from atelier_sheets import dest, import_settings

rate=24000
rng=np.random.default_rng(8592)
folder=dest if '--publish' in sys.argv else Path('Library/VillageStudio/Foley')
folder.mkdir(parents=True,exist_ok=True)

def cue(name,duration,peak):
    t=np.arange(round(duration*rate))/rate
    out=np.zeros_like(t)
    def add(start,attack,decay,gain,f,end=None):
        x=np.maximum(0,t-start)
        env=(1-np.exp(-x/attack))*np.exp(-x/decay)
        if isinstance(f,tuple):
            signal=sosfilt(butter(2,f,fs=rate,btype='bandpass',output='sos'),rng.normal(size=len(t)))
            signal/=np.std(signal)
        else:
            end=end or f
            signal=np.sin(2*np.pi*(end*x+(f-end)*.021*(1-np.exp(-x/.021))))
        out[:]+=signal*env*gain
    if name.startswith('Pad'):
        # Short leather scuff over a damped canvas drum and hollow wooden base.
        low=name=='PadHook'
        add(0,.0007,.011,.38,(740,3960))
        add(.002,.001,.054,1.2,202 if low else 269,82 if low else 105)
        add(.004,.002,.034,.52,(145,545))
        add(.008,.001,.029,.23,404,286)
        add(.019,.003,.062,.12,(560,1550))
        add(.044,.002,.022,.1,785)
    elif name=='Postmark':
        add(0,.0004,.008,.43,(1200,7420))
        add(.001,.0006,.028,.89,586,336)
        add(.003,.001,.04,.87,188,141)
        add(.009,.001,.022,.3,(350,890))
        add(.038,.0006,.014,.26,874,681)
        add(.071,.004,.032,.09,(2450,5540))
    elif name=='MapFold':
        for start in (.001,.031,.056,.117,.168):
            add(start,.006,.037,.4,(1250,4580))
            add(start,.004,.031,.16,(259,764))
        add(.068,.015,.061,.23,(4180,8190))
    else:
        for start,g in ((0,.8),(.043,1)):
            add(start,.0005,.013,.39*g,(718,3870))
            for f,d,a in ((944,.027,.54),(2056,.049,.28),(3352,.043,.15)):
                add(start,.001,d,g*a,f*(.89 if not start else 1))
    out[-480:]*=np.linspace(1,0,480)
    out*=peak/np.max(np.abs(out))
    pcm=np.rint(out*32767).astype('<i2')
    path=folder/(name+'.wav')
    with wave.open(str(path),'wb') as file:
        file.setparams((1,2,rate,0,'NONE','NONE'))
        file.writeframes(pcm.tobytes())
    if folder==dest:import_settings(path,dest/'BramSet.wav.meta')
    assert pcm[0]==pcm[-1]==0
    print(name,len(pcm),round(np.sqrt(np.mean(out**2)),4))

for args in [('PadJab',.28,.78),('PadHook',.32,.86),('Postmark',.25,.81),('MapFold',.39,.54),('ScopeCatch',.29,.49)]:
    cue(*args)
