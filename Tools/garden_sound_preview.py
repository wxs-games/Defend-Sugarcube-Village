"""Standalone listening samples or actual Unity take with documented audio source."""
from pathlib import Path
import sys,subprocess as sp,numpy as np,json
audio=Path('Assets/Resources/DefenseAudio')
foley=Path('Assets/Resources/MiniGarden')
preview=Path('Docs/MiniatureGarden/Sound')
src=Path('D:/GardenStride-DOUYIN/GardenSound')
R=48000
def load(name):
    path=next(p for d in (audio,foley) for p in d.glob(name+'.*') if p.suffix in ['.wav','.ogg'])
    return np.frombuffer(sp.check_output(['ffmpeg','-v','error','-i',path,'-ar',str(R),'-ac','1','-f','f32le','pipe:1']),'<f4')
def mix(y,at,name,vol):
    z=load(name)
    a=y[round(at*R):round(at*R)+len(z)]
    a+=vol*z[:len(a)]
def encode(name,y):
    y=y.copy()
    y[:480]*=np.linspace(0,1,480)
    y[-9600:]*=np.linspace(1,0,9600)
    y*=min(.87/np.max(abs(y)),.11/np.std(y))
    sp.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(R),'-ac','1','-i','pipe:0','-b:a','160k',preview/(name+'.mp3')],input=y.astype('<f4').tobytes(),check=True)
    print(name,len(y)/R,np.std(y),np.max(abs(y)))
def bed(name,dur):
    y=load(name)
    return np.resize(y,int(dur*R))
if 'samples' in sys.argv:
    encode('Village',bed('PreparationLoop',36))
    x=np.arange(32*R)/R
    g=np.clip(np.minimum((x-12)/3,(28-x)/3),0,1)
    encode('Watch',bed('BattleLoop',32)*(.235-.098*g)+bed('LowIntegrityTension',32)*.245*g)
    y=np.zeros(R*14)
    for at,key,vol in [(0.15,'UiClick',.35),(.54,'UiBack',.35),(1.1,'UiUpgradeOffer',.35),(1.9,'UiUpgradeConfirm',.35),(3,'BloomCast',.21),(3.32,'Hull1',.3),(3.4,'Scatter',.23),(4,'Rustle',.28),(4.3,'Stomp',.25),(4.7,'Chitter',.28),(5.25,'UiIncomingWarning',.56),(6.3,'Bough',.38),(6.9,'Snap',.43),(7.9,'Bind',.34),(8.8,'UiVictory',.35),(11.4,'UiDefeat',.45)]:
        mix(y,at,key,vol)
    encode('Cues',y)
    sys.exit()
log=(src/'checks.txt').read_text(encoding='utf-8-sig')
assert log.strip().endswith('Done') and 'FAILED' not in log and 'OK Recovered' in log
raw=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
events=[r.split() for r in (src/'events.txt').read_text(encoding='utf-8-sig').splitlines()]
if len(raw) and np.std(raw)>.0001:
    assert abs(len(raw)-20*R)<=1024 and np.isfinite(raw).all()
    log+='Original Unity mixer stereo.\n'
else:
    log+='No usable mixer samples. Offline reconstruction from Unity event log, music gain curves and game assets. Map residents not traced.\n'
    levels=np.array([[int(l),int(r)] for i,k,l,r in (e for e in events if e[1]=='mix')])*.001
    assert len(levels)==600
    t=np.arange(20*R)/R
    y=np.r_[bed('PreparationLoop',5),bed('BattleLoop',15)]*np.interp(t*30,np.arange(600),levels[:,0])
    y[5*R:]+=bed('LowIntegrityTension',15)*np.interp(t[5*R:]*30,np.arange(600),levels[:,1])
    for i,k,g in (e for e in events if e[1]!='mix'):mix(y,int(i)/30,k,int(g)*.001)
    raw=np.repeat(y[:,None],2,axis=1)
assert np.isfinite(raw).all()
for t in range(0,20,5):
    rms=np.std(raw[t*R:(t+5)*R])
    assert rms>1e-4
    log+=f'{t}s RMS {rms:.5f}\n'
raw*=min(1.6,.93/np.max(abs(raw)))
raw[-4800:]*=np.linspace(1,0,4800)[:,None]
raw.astype('<f4').tofile(src/'output.f32')
path=preview/'Garden-Sound.mp4'
sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ar','48000','-ac','2','-i',src/'output.f32','-af','apad','-t','20','-c:v','libx264','-crf','16','-threads','6','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart',path],check=True)
v,a=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries','stream=nb_frames,width,height,duration,channels,sample_rate',path]))['streams']
assert v['nb_frames']=='600' and a['channels']==2 and abs(float(a['duration'])-20)<.03
print(log,v,a)
(preview/'Checks.txt').write_text(log+str(v)+str(a),encoding='utf8')
