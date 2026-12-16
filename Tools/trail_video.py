"""Real Unity recording and a separate animation reference from Blender takes."""
from trail_cast import root,roles
import sys,json,re
from pathlib import Path
import subprocess as sp
import numpy as np
from PIL import Image,ImageDraw,ImageFont
out=Path("Docs/MiniatureGarden")
src=root/"Combat"
if 'garden' in sys.argv:
    out=root/'GardenPreview'
    out.mkdir(parents=True,exist_ok=True)
suffix='-Garden' if 'garden' in sys.argv else '-Arms' if 'arms' in sys.argv else '-V2' if 'v2' in sys.argv else ''
settings=['-c:v','libx264','-threads','5','-crf','15','-preset','fast','-pix_fmt','yuv420p','-movflags','+faststart']
def lineup():
    title,caption,small=[ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',s) for s in (38,26,19)]
    code=Path('Assets/Scripts/DefensePrototype.OrganicCombat.cs').read_text(encoding='utf8')
    names=dict(re.findall(r'new HordeVariant\("(\w+)", "([^"]+)"',code))
    keys=list(roles)
    names.update(zip(keys,'盾甲虫 疾行兽 卷角兽 门冠守卫 小螯兽 巨角兽 炽尾兽 骨甲巨怪 驮箱虫 月翼虫 岩甲卫'.split()))
    groups=[[4,11,14,17,13,16],[0,12,8,1,18,23],[2,19,26,6,28,5],[9,15,20,24,25,10],[3,7,21,22,27,29]]
    titles=['螯足与高脚','甲片与疾跑','低头冲锋','振翅与巡行','重步与摆臂']
    assert sorted(sum(groups,[]))==list(range(len(keys)))
    cmd=['ffmpeg','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','1200x900','-r','30','-i','-',*settings,out/('Trail-Studies'+suffix+'.mp4')]
    with sp.Popen(cmd,stdin=sp.PIPE) as enc:
        for page,ids in enumerate(groups):
            base=Image.new('RGB',(1200,900),'#183c3c')
            d=ImageDraw.Draw(base)
            d.text((47,28),titles[page],font=title,fill='#ffe29b')
            d.text((1150,56),f'步态研究    /    0{page+1}    05',font=small,fill='#ffefc9',anchor='rm')
            actors=[]
            for j,i in enumerate(ids):
                key=keys[i]
                rig,_,_,_,speed,_,duty,size=roles[key]
                x,y=42+j%3*378,104+j//3*380
                d.rounded_rectangle((x,y,x+358,y+358),24,fill='#ffedcf')
                d.text((x+179,y+318),names[key],font=caption,fill='#3c302d',anchor='mm')
                frames=[Image.open(f).resize((316,316),Image.Resampling.LANCZOS) for f in sorted((root/key).glob('??.png'))]
                hz=speed if rig=='moth' else 1.02 if size>=200 else 1.32/duty*.58
                actors.append((frames,hz,x+21,y-4))
            for t in range(120):
                im=base.copy()
                for frames,hz,x,y in actors:
                    f=frames[round(t*hz*len(frames)/30)%len(frames)]
                    im.paste(f,(x,y),f)
                enc.stdin.write(im.tobytes())
    assert enc.returncode==0
def combat():
    log=(src/'checks.txt').read_text(encoding='utf-8-sig')
    assert log.strip().endswith('Done') and 'FAILED' not in log and 'Audio 48000' in log and log.count('OK Take')==30,log
    pcm=np.fromfile(src/'mix.f32','<f4').reshape(-1,2)
    assert abs(len(pcm)-40*48000)<=1024 and np.isfinite(pcm).all()
    for start in range(0,40,8):
        rms=np.sqrt(np.mean(pcm[start*48000:(start+8)*48000]**2))
        assert rms>1e-4
        log+=f'Combat at {start}s rms {rms:.5f}\n'
    path=out/('Trail-Combat'+suffix+'.mp4')
    sp.run(['ffmpeg','-v','error','-y','-framerate','30','-i',src/'%03d.jpg','-f','f32le','-ar','48000','-ac','2','-i',src/'mix.f32','-af','apad','-t','40',*settings,'-c:a','aac','-b:a','192k',path],check=True)
    v,a=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_entries','stream=nb_frames,width,height,r_frame_rate,duration,channels,sample_rate',path]))['streams']
    assert v['height']==2340 and v['nb_frames']=='1200' and a['channels']==2 and abs(float(a['duration'])-40)<.03
    print(v,a)
    (out/('Trail-Combat'+suffix+'-checks.txt')).write_text(log+str(v)+'\n'+str(a),encoding='utf8')
def carrier_compare():
    # Match the two 30 fps recordings frame for frame. No interpolated poses.
    filters=[]
    for i,title in enumerate(('调整前','调整后')):
        filters.append(f"[{i}:v]trim=start_frame=778:end_frame=828,setpts=4*(PTS-STARTPTS),"
                       "crop=320:352:380:'390+6.45*n',scale=640:704:flags=lanczos,"
                       "pad=640:778:0:74:color=0x183c3c,"
                       f"drawtext=fontfile='C\\:/Windows/Fonts/msyhbd.ttc':text='{title}':fontsize=36:fontcolor=0xffedcf:x=(w-tw)/2:y=17[v{i}]")
    filters.append('[v0][v1]hstack=inputs=2,fps=30[out]')
    sp.run(['ffmpeg','-y','-v','error','-i',out/'Trail-Combat.mp4','-i',out/'Trail-Combat-V2.mp4',
            '-filter_complex',';'.join(filters),'-map','[out]',*settings,out/'Trail-Carrier-Compare.mp4'],check=True)
def stance_study():
    title,caption,small=[ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',s) for s in (43,31,24)]
    cast=[('Boss','门冠守卫','背手踱步'),('IronHeel','铁踵守卫','单侧护身'),('BoneRavager','碎骨狂徒','屈肘疾跑'),
          ('Tideback','潮背重兽','展鳍平衡'),('BoneOgre','骨甲巨怪','抬拳侧身'),('Stonekin','岩甲卫','沉肩垂臂'),('MossColossus','万苔巨兽','长臂随步摆动')]
    cmd=['ffmpeg','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','1200x746','-r','30','-i','-',*settings,out/'Trail-Arm-Study.mp4']
    with sp.Popen(cmd,stdin=sp.PIPE) as enc:
        for page,(key,name,stance) in enumerate(cast):
            base=Image.new('RGB',(1200,746),'#163b39')
            d=ImageDraw.Draw(base)
            d.text((48,31),name,font=title,fill='#ffe2a6')
            d.text((1150,62),f'{stance}     /     0{page+1}   07',font=caption,fill='#fff4dc',anchor='rm')
            actors=[]
            for j,folder in enumerate([root/'BeforeArms',root]):
                x=36+j*575
                d.rounded_rectangle((x,118,x+552,711),25,fill='#fff0d4')
                d.text((x+276,652),['调整前','调整后'][j],font=caption,fill='#49372b',anchor='mm')
                frames=[Image.open(f).resize((530,530),Image.Resampling.LANCZOS) for f in sorted((folder/key).glob('??.png'))]
                assert len(frames)==(24 if roles[key][-1]>=200 else 16)
                actors.append((frames,x+11))
            for t in range(90):
                im=base.copy()
                for frames,x in actors:
                    f=frames[round(t*len(frames)*(4 if key=='BoneRavager' else 3)/90)%len(frames)]
                    im.paste(f,(x,99),f)
                enc.stdin.write(im.tobytes())
    assert enc.returncode==0
if 'study' in sys.argv:stance_study()
elif 'compare' in sys.argv:carrier_compare()
elif 'lineup' in sys.argv:lineup()
else:combat()
