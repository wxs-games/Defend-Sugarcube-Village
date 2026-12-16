# python Tools/atelier_film.py [Smith|Gardener]
"""Procedural action foley and a 60 fps master, using the Blender PNG sequences."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io import wavfile
import subprocess as sp, sys
sr=48000
rng=np.random.default_rng(185)
root=Path('Library/AtelierMotion')
out=Path('Docs/MiniatureGarden/Atelier')
def timeline(sec):return np.arange(round(sr*sec))/sr
def noise(t,lo,hi):
    x=sosfilt(butter(2,[lo,hi],btype='bandpass',fs=sr,output='sos'),rng.standard_normal(len(t)))
    return x/(x.std()+1e-9)
def event(bus,time,x,pan=0):
    i=round(time*sr);n=min(len(bus)-i,len(x))
    if n>0:bus[i:i+n]+=x[:n,None]*np.sqrt([1-pan,1+pan])
def env(t,start,end,fade=.08):
    return np.clip((t-start)/fade,0,1)*np.clip((end-t)/fade,0,1)
def tone(t,f):return np.sin(2*np.pi*t*f)
def forge():
    t=timeline(4);bus=np.zeros((len(t),2))
    # Soft, diffuse hearth noise and occasional charcoal pops.
    for pan in [-.7,.7]:
        event(bus,0,.011*noise(t,82,433)*(1+.16*tone(t,1.4+pan)),pan)
    for i in range(58):
        v=timeline(.047)
        event(bus,rng.uniform(0,3.94),noise(v,1450,6100)*rng.uniform(.008,.047)*np.exp(-v*203),rng.uniform(-.6,.6))
    for frame,power in [(64,1),(124,.77),(210,1.06)]:
        hit=frame/60
        v=timeline(.243)
        event(bus,hit-.206,.059*power*noise(v,281,1333)*np.exp(-((v-.153)/.052)**2),.17)
        v=timeline(.97)
        x=.46*noise(v,720,9700)*np.exp(-v*143)+.34*noise(v,123,621)*np.exp(-v*52)
        x+=.44*tone(v,115+64*np.exp(-v*48))*np.exp(-v*33)
        for freq,amp,decay in [(312,.19,22),(539,.16,18),(848,.105,11),(1176,.11,7.7),(1987,.119,5.3),(2031,.04,6),(3180,.095,7.6),(4543,.05,16),(6450,.03,22)]:
            x+=amp*tone(v,freq*rng.uniform(.999,1.001))*np.exp(-v*decay)
        x*=power
        event(bus,hit,x,.11)
        for delay,amp,pan in [(.021,.102,-.61),(.038,.072,.59),(.061,.051,-.31),(.095,.03,.51)]:
            event(bus,hit+delay,x*amp,pan)
    return bus
def garden():
    t=timeline(5);bus=np.zeros((len(t),2))
    for p in [-.72,.72]:
        event(bus,0,.009*noise(t,248,1057)*(1+.27*tone(t,.7+p*.12)),p)
        event(bus,0,env(t,1.36,3.985,.328)*(.024*noise(t,1160,6670)+.021*noise(t,385,1820)),p)
    # Small individual impacts of water on leaves, soil and the lip of the planter.
    for i in range(968):
        at=rng.uniform(1.526,4.012)
        v=timeline(.055)
        gain=env(at,1.526,4.012,.28)*rng.uniform(.011,.063)
        freq=rng.uniform(910,4910)
        pop=tone(v,freq*(1+.13*env(v,0,.08,.013)))*np.exp(-v*211)
        hiss=noise(v,2170,7600)*np.exp(-v*201)
        event(bus,at,gain*(pop+.64*hiss),rng.uniform(-.25,.64))
    for at in [.43,.83,1.02,1.42,1.63,3.81,3.96,4.17,4.49]:
        v=timeline(.186)
        event(bus,at,.112*tone(v,rng.uniform(350,1070)*(1+.21*(1-np.exp(-v*73))))*np.exp(-v*39)*(1-np.exp(-v*600)),.16)
    # Distant short bird phrases, leaving the pour clear.
    for delay,pitch in [(.11,2635),(.308,2990),(4.32,2390),(4.59,2710)]:
        v=timeline(.161)
        f=pitch+430*np.sin(np.pi*v/.15)+39*tone(v,29)
        event(bus,delay,.021*np.sin(2*np.pi*np.cumsum(f)/sr)*env(v,0,.154,.054),-.42)
    return bus
def run(*args):
    sp.run(['ffmpeg','-loglevel','error','-y',*map(str,args)],check=True)
export=['-c:v','libx264','-preset','fast','-threads','6','-pix_fmt','yuv420p','-crf','15','-c:a','aac','-b:a','192k','-movflags','+faststart']
def encode(role,track):
    src=root/role
    wav=src/'foley.wav'
    dur=len(track)/sr
    dry=track*env(timeline(dur),0,dur,.08)[:,None]
    mix=.85*np.tanh(dry*(1.54 if role=='Smith' else 1.49))
    wavfile.write(wav,sr,np.int16(mix*32767))
    print(role,'peak',abs(mix).max(),'RMS',np.sqrt((mix**2).mean()))
    if len(list((src/'take').glob('*.png')))==60*dur:
        run('-framerate',60,'-i',src/'take'/'%03d.png','-i',wav,*export,out/role/'Motion.mp4')
if __name__=='__main__':
    for name,func in [('Smith',forge),('Gardener',garden)]:
        if len(sys.argv)==1 or name in sys.argv: encode(name,func())
    if len(sys.argv)==1:
        # Two passes per craft to make the loop and individual movements easy to inspect.
        run('-framerate',60,'-i',root/'Smith'/'take'/'%03d.png','-framerate',60,'-i',root/'Gardener'/'take'/'%03d.png',
            '-i',root/'Smith'/'foley.wav','-i',root/'Gardener'/'foley.wav',
            '-filter_complex','[0:v]loop=loop=1:size=240:start=0,setpts=N/(60*TB)[v0];[1:v]loop=loop=1:size=300:start=0,setpts=N/(60*TB)[v1];[2:a]aloop=loop=1:size=192000,asetpts=N/SR/TB[a0];[3:a]aloop=loop=1:size=240000,asetpts=N/SR/TB[a1];[v0][a0][v1][a1]concat=n=2:v=1:a=1[v][a]',
            '-map','[v]','-map','[a]','-r',60,*export,out/'Garden-Crafts.mp4')
