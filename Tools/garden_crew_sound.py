"""Original short mono Foley for the seven guards. Run from project root with numpy."""
import wave,uuid,re
from pathlib import Path
import numpy as np
folder=Path('Assets/Resources/MiniGarden')
rate=24000
for i in range(14):
    role=i%7
    heavy=i>=7
    t=np.arange(int(rate*(.83 if heavy else .39)))/rate
    y=np.zeros_like(t)
    rng=np.random.default_rng(534+i)
    def note(at,hz,end,life,gain,noise=0,soft=.004):
        u=np.maximum(0,t-at)
        env=np.exp(-u/life)*(1-np.exp(-u/soft))
        phase=2*np.pi*(end*u+(hz-end)*life*(1-np.exp(-u/life)))
        y[:]+=gain*env*(np.sin(phase)+noise*rng.standard_normal(t.size))
    if role==0:
        for n,f in enumerate([784,988,1175,1568] if heavy else [1175,1568]):
            note(n*.105,f,f,.115,.65);note(n*.105,2*f,2*f,.052,.17)
    elif role==1:
        for a in ([0,.118,.217] if heavy else [0]):
            note(a,310,74,.063,1,.24)
            for f in [835,1358,2200]:note(a,f,f*.997,.12,.195)
    elif role==2:
        for a in ([0,.095,.205] if heavy else [0,.083]):
            note(a,560,90,.027,.38,.8)
            note(a+.032,166,47,.048,1.15,.12)
    elif role==3:
        for a in ([0,.078,.154,.224] if heavy else [0]):
            note(a,183,70,.049,.87,.22)
            for k in range(6):note(a+k*.012,2100+k*120,810,.009,.22,.25)
    elif role==4:
        for a in ([0,.068,.14] if heavy else [0]):
            note(a,2440,603,.073,.47,.13,.013);note(a+.078,390,115,.04,.63)
    elif role==5:
        for n,f in enumerate([360,540,720,1080] if heavy else [526,766]):
            note(n*.081,f,f*1.83,.079,.73,.028)
            note(n*.081+.014,f*2,f*3,.04,.19)
    else:
        for a in ([0,.18,.345] if heavy else [0]):
            note(a,1330,440,.068,.29,1,.025);note(a+.04,590,1470,.084,.55,0,.022)
    y=np.convolve(y,[.1,.2,.4,.2,.1],"same")
    y*=np.clip((t[-1]-t)/.052,0,1)
    path=folder/f'CrewCue{i}.wav'
    with wave.open(str(path),'wb') as w:
        w.setparams((1,2,rate,0,'NONE',''))
        w.writeframes((y/np.max(abs(y))*23000).astype('<i2').tobytes())
    meta=Path(str(path)+'.meta')
    if not meta.exists():
        meta.write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,(folder/'BloomCast.wav.meta').read_text()))

