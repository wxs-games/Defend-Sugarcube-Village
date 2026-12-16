"""Boot foley for the wooden tabletop. Run from the Unity project root.
Contacts are the same samples that drive the Blender pose solver.
"""
from atelier_stride import frames,contacts
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt
from scipy.io import wavfile
from atelier_sheets import dest, import_settings

rate=24000
fps=30
rng=np.random.default_rng(7307)
track=np.zeros(frames*rate//fps)
t=np.arange(int(.34*rate))/rate

def band(low,high):
    a=sosfilt(butter(2,[low,high],btype='bandpass',fs=rate,output='sos'),
              rng.standard_normal(len(t)))
    return a/a.std()

def put(frame,delay,wave):
    start=round(rate*(frame/fps+delay))
    # Carry the tail of the final step across the loop seam.
    n=min(len(track)-start,len(wave))
    track[start:start+n]+=wave[:n]
    if n<len(wave):track[:len(wave)-n]+=wave[n:]

def foot(frame,strength,side):
    # Heel, resonant board, then a softer forefoot. Avoid a fixed synthetic click.
    pitch=(1+.037*side)*rng.uniform(.968,1.038)
    attack=1-np.exp(-t*2600)
    hit=.23*band(135,725)*np.exp(-t*59)+.107*band(980,4750)*np.exp(-t*129)
    for freq,level,damp in [(125,.28,30),(212,.254,39),(341,.14,45),(584,.071,61),(985,.036,79)]:
        phase=2*np.pi*(freq*pitch*t+.196*(1-np.exp(-t*56)))
        hit+=level*np.sin(phase)*np.exp(-t*damp)
    put(frame,0,strength*hit*attack)
    sole=(.12*band(160,1220)+.062*band(1300,3560))*np.exp(-t*55)
    put(frame,rng.uniform(.038,.057),strength*sole*(1-np.exp(-t*760)))
    put(frame,-.043,.018*strength*band(780,3950)*np.exp(-((t-.034)/.024)**2))
    put(frame,.027,.068*strength*hit*attack)
    put(frame,.052,.027*strength*hit*attack)

def make():
    for i,(frame,off,weight) in enumerate(contacts):
        # Softer off-axis pivots. Cloth and sole brush during the release.
        foot(frame,weight*rng.uniform(.89,1.02),1 if i%2==0 else -1)
        put(off,.018,.023*(1.32-weight)*band(540,3550)*np.exp(-((t-.058)/.034)**2))
    mix=.89*np.tanh(track*1.33)
    out=dest/'ScoutSteps.wav'
    import_settings(out,dest/'SmithRoom.wav.meta')
    wavfile.write(out,rate,np.int16(mix*32767))
    print(out,len(mix)/rate,'s, peak',abs(mix).max(),'RMS',np.sqrt((mix**2).mean()))

if __name__=='__main__':make()

