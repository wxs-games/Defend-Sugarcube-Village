"""Silent review of original Cycles passes. No game effects or audio."""
from pathlib import Path
import subprocess as sp
from PIL import Image,ImageDraw,ImageFont
out=Path('Docs/MiniatureGarden/Crew')
font='C:/Windows/Fonts/msyhbd.ttc'
def label(d,x,y,text,size,color):
    d.text((x,y),text,font=ImageFont.truetype(font,size),anchor='mm',fill=color)
cast=[
 ('Duke','杜克','横挥','火花连锁'),
 ('Pip','皮普','左右连拳','重拳击退'),
 ('Bram','布朗','抛方糖','方糖壁垒'),
 ('Lily','莉芙','撒花种','藤蔓修补'),
 ('Fern','菲恩','甩尖叶','尖叶穿透'),
 ('Kit','奇奇','掷纸翼','纸翼回旋'),
 ('Hazel','榛婆婆','放萤火','萤火集结')]
proc=sp.Popen(['ffmpeg','-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','1080x660','-r','30','-i','-','-c:v','libx264','-pix_fmt','yuv420p','-crf','15','-preset','fast','-movflags','+faststart',out/'Duet.mp4'],stdin=sp.PIPE)
for i,(role,name,basic,special) in enumerate(cast):
    base=Image.new('RGB',(1080,660),'#134641')
    d=ImageDraw.Draw(base)
    label(d,75,47,f'0{i+1} / 07',22,'#ffce81')
    label(d,540,45,name,37,'#fff6db')
    label(d,970,47,'动作慢放',22,'#ffce81')
    for x,t,c in [(278,'普攻  ·  '+basic,'#d3efdf'),(802,'专属  ·  '+special,'#ffda99')]:
        d.rounded_rectangle((x-253,90,x+253,566),26,fill='#fbebcc')
        
        label(d,x,611,t,31,c)
    for view in (1,2):
        gallery={}
        for j in range(21,65):
            with Image.open(f'Library/Duet/{role}/{view}-{j}.png') as im:
                gallery[j]=im.resize((474,474),Image.Resampling.LANCZOS)
        sole=gallery[21].getchannel('A').point(lambda a:255 if a>160 else 0).getbbox()[3]
        for k in range(60):
            pic=base.copy()
            for x,start,count in ((278,21,18),(802,39,26)):
                layer=gallery[start+min(count-1,max(0,(k-3)//2))]
                ImageDraw.Draw(pic).ellipse((x-94,493,x+94,525),fill='#dfc9a7')
                pic.paste(layer,(x-237,518-sole),layer)
            proc.stdin.write(pic.tobytes())
proc.stdin.close()
assert proc.wait()==0
